using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using EtherMemories.PhaseA.M2;
using EtherMemories.PhaseA.M3;

namespace EtherMemories.PhaseA.M3 {
 internal enum M3OfflineFault {None,PartialFirstPair,PartialSecondPair,PartialThirdPair,CreationUnknown,PausePreparation,ResumeFailure,PendingRequest,PendingResult,PendingDiagnostic,TerminationUnconfirmed,NonemptyJob,CloseFailure,AdverseExit,ParentCloseFailure}
 internal enum M3OfflineSignal {ReleasePreparation,RecoverOriginalCreation,RequestCompleted,ResultCompleted,DiagnosticCompleted,ProcessExited,JobEmpty}
 internal sealed class M3ResourceSnapshot {
  internal string Phase;internal bool Resumed,OperationObserved,RequestComplete,ResultComplete,DiagnosticComplete,CreationUncertain,CancelRequested,TerminationRequested,ResourcesReconciled,CloseUncertain,ModeledActorHeld,ModeledJobHeld;
  internal readonly bool NativeVerified=false,ProductionEligible=false;
  internal int? ModeledExitCode;internal bool ModeledGroupEmpty,ManagedSignalsClosed,CleanupBudgetExpired;
  public override string ToString(){return "CLASS=SIMULATED_RESOURCE_STATE_WITH_ACTUAL_M2_OPERATION\nPHASE="+Phase+"\nMODELED_RESUMED="+Resumed+"\nACTUAL_OPERATION_OBSERVED="+OperationObserved+"\nMODELED_REQUEST_COMPLETE="+RequestComplete+"\nMODELED_RESULT_COMPLETE="+ResultComplete+"\nMODELED_DIAGNOSTIC_COMPLETE="+DiagnosticComplete+"\nMODELED_EXIT_CODE="+(ModeledExitCode.HasValue?ModeledExitCode.Value.ToString():"UNKNOWN")+"\nMODELED_JOB_EMPTY="+ModeledGroupEmpty+"\nMODELED_ACTOR_HELD="+ModeledActorHeld+"\nMODELED_JOB_HELD="+ModeledJobHeld+"\nCREATION_UNCERTAIN="+CreationUncertain+"\nCANCEL_REQUESTED="+CancelRequested+"\nTERMINATION_REQUESTED="+TerminationRequested+"\nRESOURCE_MODEL_RECONCILED="+ResourcesReconciled+"\nCLOSE_UNCERTAIN="+CloseUncertain+"\nCLEANUP_BUDGET_EXPIRED="+CleanupBudgetExpired+"\nMANAGED_SIGNALS_CLOSED="+ManagedSignalsClosed+"\nNATIVE_VERIFIED=false";}
 }
 // Closed symbolic implementation of reviewed signatures. It owns no Windows
 // process/token/Job/pipe handles. OpenRead/OpenRequest deliberately unavailable.
 internal sealed class M3OfflineBackend:IPhaseAFixedProcessOperations,IPhaseAFixedProcess {
  internal readonly M3OfflineFault Fault;readonly List<IntPtr> acquired=new List<IntPtr>();readonly HashSet<IntPtr> closed=new HashSet<IntPtr>();
  int pair,closes;internal bool Created,Resumed,Exited,GroupEmpty,TerminationRequested,Closed,CloseUncertain,RequestComplete,ResultComplete,DiagnosticComplete;
  internal M3OfflineBackend(M3OfflineFault fault){Fault=fault;GroupEmpty=fault!=M3OfflineFault.NonemptyJob;}
  public void CreatePair(out IntPtr read,out IntPtr write){pair++;read=new IntPtr(pair*2);write=IntPtr.Zero;acquired.Add(read);if((int)Fault==pair)throw new IOException("M3_SYMBOLIC_PARTIAL_PAIR");write=new IntPtr(pair*2+1);acquired.Add(write);}
  public void MakePrivate(IntPtr handle){if(!acquired.Contains(handle))throw new InvalidOperationException("M3_SYMBOLIC_HANDLE_FOREIGN");}
  public bool Close(IntPtr handle){if(!acquired.Contains(handle)||closed.Contains(handle))throw new InvalidOperationException("M3_SYMBOLIC_CLOSE_FOREIGN_OR_REPEAT");closes++;if((Fault==M3OfflineFault.CloseFailure&&closes==4)||(Fault==M3OfflineFault.ParentCloseFailure&&closes==1)){CloseUncertain=true;return false;}closed.Add(handle);return true;}
  public Stream OpenRequest(IntPtr handle){throw new InvalidOperationException("M3_NO_NATIVE_OR_V1_ENDPOINT_ACTIVATION");}
  public Stream OpenRead(IntPtr handle){throw new InvalidOperationException("M3_NO_NATIVE_OR_V1_ENDPOINT_ACTIVATION");}
  public IPhaseAFixedProcess CreateSuspended(IntPtr[] handles){if(Created||handles==null||handles.Length!=3||handles[0]!=new IntPtr(3)||handles[1]!=new IntPtr(5)||handles[2]!=new IntPtr(6))throw new InvalidOperationException("M3_THREE_ENDPOINT_ASSOCIATION_INVALID");Created=true;return Fault==M3OfflineFault.CreationUnknown?null:this;}
  public void Resume(){if(!Created||Resumed||Fault==M3OfflineFault.ResumeFailure)throw new InvalidOperationException("M3_SYMBOLIC_RESUME_FAILED");Resumed=true;}
  public bool Wait(int milliseconds){return Exited;}
  public int ExitCode(){if(!Exited)throw new InvalidOperationException("M3_SYMBOLIC_PROCESS_PENDING");return Fault==M3OfflineFault.AdverseExit?17:0;}
  public void Terminate(){TerminationRequested=true;if(Fault!=M3OfflineFault.TerminationUnconfirmed)Exited=true;}
  public bool JobEmpty(){return Exited&&GroupEmpty;}
  public void Close(){if(!JobEmpty())throw new InvalidOperationException("M3_SYMBOLIC_GROUP_UNRESOLVED");Closed=true;}
  internal void Returned(){RequestComplete=Fault!=M3OfflineFault.PendingRequest;ResultComplete=Fault!=M3OfflineFault.PendingResult;DiagnosticComplete=Fault!=M3OfflineFault.PendingDiagnostic;Exited=Fault!=M3OfflineFault.TerminationUnconfirmed;}
 }
 internal sealed class M3Composition {
  internal readonly PhaseAIndependentControl Manager;internal readonly M2OfflineInvocation Invocation;
  internal readonly ManualResetEvent PreparationEntered=new ManualResetEvent(false);readonly ManualResetEvent preparationRelease;
  readonly object sync=new object();readonly M3OfflineBackend backend;PhaseAEtlPipes pipes;IPhaseAFixedProcess child;M3ReceiptTicket ticket;
  volatile string phase="ATTACHING";volatile bool cancel,cleanupComplete,ready,attachmentComplete,cleanupAttempted,finalized;bool creationUnknown,started,returned,actorHeld,jobHeld,cleanupBudgetExpired;M2BoundObservation observation;
  internal void NoteCleanupExpiry(){lock(sync){cleanupBudgetExpired=true;phase=finalized?"RECONCILED_AFTER_CLEANUP_BUDGET":"CLEANUP_BUDGET_EXPIRED_UNRESOLVED";}}
  internal bool AttachmentComplete{get{return attachmentComplete;}}internal bool Finalized{get{return finalized;}}internal bool CanStart{get{return attachmentComplete&&ready&&!cleanupAttempted&&!cancel;}}
  internal void BeginReconcile(){cleanupAttempted=true;} // Set only with original controller gate held, before any wait.
  internal bool ResourcesReconciled{get{return cleanupComplete;}}internal M2BoundObservation Observation{get{lock(sync)return observation;}}
  internal M3Composition(PhaseAIndependentControl manager,M2OfflineInvocation invocation,M3OfflineFault fault){Manager=manager;Invocation=invocation;backend=new M3OfflineBackend(fault);preparationRelease=new ManualResetEvent(fault!=M3OfflineFault.PausePreparation);}
  internal void ParseFixtureForAttachment(EtherMemories.PhaseA.R16C3B.OfflineReceipt receipt){if(!attachmentComplete||ticket==null||!Object.ReferenceEquals(receipt,Invocation.Data.Fixture))throw new InvalidOperationException("M4_ORIGINAL_RECEIPT_UNAVAILABLE");using(var parse=ticket.Pool.BeginParse(ticket)){if(!parse.ValidateFixture())throw new InvalidOperationException("M4_FIXTURE_PARSE_FAILED");}}
  internal void ReserveFixtureObservation(){if(!attachmentComplete||ticket==null)throw new InvalidOperationException("M4_ORIGINAL_TICKET_UNAVAILABLE");ticket.ReserveFixedObservation();}
  internal M3OfflineAccounting EvidenceAccounting{get{if(!attachmentComplete||ticket==null)throw new InvalidOperationException("M7_ORIGINAL_TICKET_UNAVAILABLE");return ticket.Pool;}}
  internal string RetainOriginalEvidenceSource(){if(!attachmentComplete||ticket==null)throw new InvalidOperationException("M5_ORIGINAL_TICKET_UNAVAILABLE");return ticket.RetainOriginalSource();}
  internal void AttachAccounting(M3OfflineAccounting accounting){try{ticket=accounting.Reserve(Invocation);ticket.Adopt(Invocation.Data.Fixture,Invocation.Data.Acquisition);ready=true;phase="PREPARED_OFFLINE";}catch{phase="CAPACITY_OR_RECEIPT_UNRESOLVED";}finally{attachmentComplete=true;}}
  void Current(){Invocation.Preparation.RequireCurrent();if(cancel||!ready||cleanupAttempted)throw new InvalidOperationException("M3_PREPARATION_NOT_ELIGIBLE");}
  internal void Prepare(){
   lock(sync){if(started||cleanupComplete||!ready)throw new InvalidOperationException("M3_PREPARATION_INVALID");started=true;phase="PREPARING_OFFLINE";}
   PreparationEntered.Set();preparationRelease.WaitOne();
   lock(sync)try{
    Current();actorHeld=true;jobHeld=true;pipes=new PhaseAEtlPipes(220,1024,true,backend);if(pipes.InitializationStatus!="READY")throw new InvalidOperationException("M3_ENDPOINT_INITIALIZATION_UNRESOLVED");Current();
    // Same reviewed ordering helper, exactly stdout/result, stderr/diagnostic,
    // stdin/request child endpoints. Only symbolic handles reach this call.
    IntPtr[] selected=pipes.ChildHandles();IntPtr[] inherited=EtherPhaseAAtomic.PipeHandlesForInheritance(selected[2],selected[0],selected[1]);
    creationUnknown=true;child=backend.CreateSuspended(inherited);if(child==null)throw new InvalidOperationException("M3_CREATION_UNCONFIRMED");creationUnknown=false;Current();pipes.CloseParentWriters();Current();Manager.BeforeM3ResumeEvidence(this);Current();child.Resume();Current();phase="EXECUTION_ELIGIBLE_OFFLINE";
   }catch{phase="PREPARATION_UNRESOLVED";throw;}
  }
  internal void ActualReturn(M2BoundObservation actual){lock(sync){if(observation!=null||!started||!Object.ReferenceEquals(actual.Invocation,Invocation))throw new InvalidOperationException("M3_ORIGINAL_RETURN_INVALID");observation=actual;returned=true;backend.Returned();phase=cancel?"CANCEL_REQUESTED_OBSERVATIONS_RETAINED":"OPERATION_RETURNED_RESOURCES_RETAINED";}}
  internal bool CanPublish{get{lock(sync)return returned&&!cancel&&!creationUnknown&&backend.RequestComplete&&backend.ResultComplete&&backend.DiagnosticComplete&&backend.Wait(0)&&backend.JobEmpty()&&backend.ExitCode()==0;}}
  internal void Cancel(){lock(sync){if(cleanupComplete)throw new InvalidOperationException("M3_ALREADY_RECONCILED");cancel=true;phase="CANCEL_REQUESTED_NOT_COMPLETION";}}
  internal void Signal(M3OfflineSignal signal){lock(sync){if(cleanupComplete)throw new InvalidOperationException("M3_ALREADY_RECONCILED");switch(signal){
   case M3OfflineSignal.ReleasePreparation:preparationRelease.Set();break;
   case M3OfflineSignal.RecoverOriginalCreation:if(!creationUnknown||!backend.Created)throw new InvalidOperationException("M3_NO_ORIGINAL_CREATION");child=backend;creationUnknown=false;break;
   case M3OfflineSignal.RequestCompleted:backend.RequestComplete=true;break;
   case M3OfflineSignal.ResultCompleted:backend.ResultComplete=true;break;
   case M3OfflineSignal.DiagnosticCompleted:backend.DiagnosticComplete=true;break;
   case M3OfflineSignal.ProcessExited:backend.Exited=true;break;
   case M3OfflineSignal.JobEmpty:backend.GroupEmpty=true;break;
   default:throw new ArgumentException("M3_SIGNAL_INVALID");
  }}}
  internal bool ReconcileModel(Stopwatch clock,int milliseconds){lock(sync){
   if(cleanupComplete)return true;if(creationUnknown)return false;
   if(child!=null){if(!child.Wait(0)){child.Terminate();if(!child.Wait(0))return false;}if(!child.JobEmpty())return false;}
   // Cancellation is merely requested; each modeled endpoint needs its own
   // completion. No pending operation storage is freed on cancel/termination.
   if(returned&&(!backend.RequestComplete||!backend.ResultComplete||!backend.DiagnosticComplete))return false;
   if(clock.ElapsedMilliseconds>=milliseconds)return false;
   try{if(pipes!=null)pipes.Dispose();if(backend.CloseUncertain)return false;if(child!=null)child.Close();}catch{phase="CLOSE_UNCERTAIN_RETAINED";return false;}
   actorHeld=false;jobHeld=false;cleanupComplete=true;phase="MODEL_RESOURCES_RECONCILED_M2_PENDING";return true;
  }}
  internal void Complete(){lock(sync){if(finalized)return;PreparationEntered.Dispose();preparationRelease.Dispose();if(ticket!=null)ticket.MarkResourcesComplete();finalized=true;phase="OFFLINE_COMPOSITION_RECONCILED";}}
  internal M3ResourceSnapshot Snapshot(){lock(sync)return new M3ResourceSnapshot{Phase=phase,Resumed=backend.Resumed,OperationObserved=observation!=null,RequestComplete=backend.RequestComplete,ResultComplete=backend.ResultComplete,DiagnosticComplete=backend.DiagnosticComplete,CreationUncertain=creationUnknown,CancelRequested=cancel,TerminationRequested=backend.TerminationRequested,ResourcesReconciled=cleanupComplete,CloseUncertain=backend.CloseUncertain,ModeledActorHeld=actorHeld,ModeledJobHeld=jobHeld,ModeledExitCode=backend.Exited?(int?)backend.ExitCode():null,ModeledGroupEmpty=backend.JobEmpty(),ManagedSignalsClosed=finalized,CleanupBudgetExpired=cleanupBudgetExpired};}
 }
 internal static class M3OfflineCompositionMarker {internal const string Version="phasea-m3-offline-v1";internal static Type ControllerType{get{return typeof(PhaseAIndependentControl);}}internal static Type CompositionType{get{return typeof(M3Composition);}}internal static Type M2InvocationType{get{return typeof(M2OfflineInvocation);}}}
}
public sealed partial class PhaseAIndependentControl {
 partial void BeforeM3FinalContextCleanup(M3Composition resources,ref bool allow);
 partial void AfterM3CleanupForEvidence(M3Composition resources);
 partial void BeforeM3ResumeForEvidence(M3Composition resources);
 internal void BeforeM3ResumeEvidence(M3Composition resources){BeforeM3ResumeForEvidence(resources);}
 partial void BeforeM3RunForAttachment(M3Composition resources,ref bool allow);
 partial void BeforeM3PrepareForAttachment(M3Composition resources);
 partial void AfterM3PrepareForAttachment(M3Composition resources);
 partial void AfterM3OriginalForAttachment(M3Composition resources,M2BoundObservation observed);
 partial void BeforeM3PublishForAttachment(M3Composition resources,ref bool allow);
 partial void ReconcileM3Attachment(M3Composition resources,ref bool allow);
 partial void BeforeM3FixtureCleanupForAttachment(M3Composition resources,ref bool allow);
 readonly Dictionary<M2OfflineInvocation,M3Composition> m3Resources=new Dictionary<M2OfflineInvocation,M3Composition>();
 readonly HashSet<M3Composition> m3Closing=new HashSet<M3Composition>();
 M3Composition OwnM3(M3Composition composition){M3Composition original;if(composition==null||!Object.ReferenceEquals(composition.Manager,this)||!m3Resources.TryGetValue(composition.Invocation,out original)||!Object.ReferenceEquals(composition,original))throw new InvalidOperationException("M3_ORIGINAL_OWNER_INVALID");return original;}
 internal M3Composition AttachM3Offline(M2OfflineInvocation invocation,M3OfflineAccounting accounting,M3OfflineFault fault){
  if(accounting==null||!Enum.IsDefined(typeof(M3OfflineFault),fault))throw new ArgumentException("M3_OFFLINE_COMPONENT_INVALID");M3Composition composition;
  lock(gate){var owned=OwnM2(invocation);if(owned.Phase!="RECEIVING"||m3Resources.ContainsKey(invocation))throw new InvalidOperationException("M3_ALREADY_STARTED_OR_ATTACHED");composition=new M3Composition(this,invocation,fault);m3Resources.Add(invocation,composition);}
  composition.AttachAccounting(accounting);return composition;
 }
 internal M3ResourceSnapshot ReadM3Offline(M3Composition composition){lock(gate)OwnM3(composition);return composition.Snapshot();}
 internal void CancelM3Offline(M3Composition composition){lock(gate)OwnM3(composition);composition.Cancel();}
 internal void SignalM3Offline(M3Composition composition,M3OfflineSignal signal){lock(gate)OwnM3(composition);composition.Signal(signal);}
 partial void BeforeM2CoreForComposition(M2OfflineInvocation invocation){M3Composition composition;lock(gate)if(!m3Resources.TryGetValue(invocation,out composition))return;BeforeM3PrepareForAttachment(composition);composition.Prepare();AfterM3PrepareForAttachment(composition);}
 partial void BeforeM2RunForComposition(M2OfflineInvocation invocation,ref bool allow){M3Composition composition;if(m3Resources.TryGetValue(invocation,out composition)){if(!composition.CanStart||m3Closing.Contains(composition))allow=false;BeforeM3RunForAttachment(composition,ref allow);}}
 partial void AfterM2CoreForComposition(M2OfflineInvocation invocation,M2BoundObservation observation){M3Composition composition;if(m3Resources.TryGetValue(invocation,out composition)){composition.ActualReturn(observation);AfterM3OriginalForAttachment(composition,observation);}}
 partial void BeforeM2PublicationForComposition(M2OfflineInvocation invocation,ref bool allow){M3Composition composition;if(m3Resources.TryGetValue(invocation,out composition)){if(!composition.CanPublish)allow=false;BeforeM3PublishForAttachment(composition,ref allow);}}
 partial void BeforeM2CleanupForComposition(M2OfflineInvocation invocation,ref bool allow){M3Composition composition;if(m3Resources.TryGetValue(invocation,out composition)){if(!composition.ResourcesReconciled)allow=false;BeforeM3FixtureCleanupForAttachment(composition,ref allow);}}
 partial void AfterM2CleanupForComposition(M2OfflineInvocation invocation){M3Composition composition;lock(gate)if(!m3Resources.TryGetValue(invocation,out composition))return;composition.Complete();AfterM3CleanupForEvidence(composition);}
 internal bool ReconcileM3Offline(M3Composition composition,int milliseconds){
  if(milliseconds<1||milliseconds>5000)return false;bool ran;lock(gate){try{OwnM3(composition);bool allow=true;BeforeM3FinalContextCleanup(composition,ref allow);if(!allow)return false;if(composition.Finalized)return true;var owned=OwnM2(composition.Invocation);if(!composition.AttachmentComplete||owned.Phase=="RUNNING"||owned.Phase=="CLOSING"||owned.Phase=="RELEASED"||!m3Closing.Add(composition))return false;composition.BeginReconcile();ran=owned.Snapshot!=null;}catch{return false;}}
  try{
   var watch=Stopwatch.StartNew();if(ran&&!WaitForFixedProcessWorker(composition.Invocation.Configuration.Worker.Worker,milliseconds)){if(watch.ElapsedMilliseconds>=milliseconds)composition.NoteCleanupExpiry();return false;}
   if(!composition.ReconcileModel(watch,milliseconds)){if(watch.ElapsedMilliseconds>=milliseconds)composition.NoteCleanupExpiry();return false;}bool allow=true;ReconcileM3Attachment(composition,ref allow);if(!allow){if(watch.ElapsedMilliseconds>=milliseconds)composition.NoteCleanupExpiry();return false;}int left=PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds);if(left<1){composition.NoteCleanupExpiry();return false;}if(!ReconcileM2Offline(composition.Invocation,left)){if(watch.ElapsedMilliseconds>=milliseconds)composition.NoteCleanupExpiry();return false;}if(watch.ElapsedMilliseconds>=milliseconds){composition.NoteCleanupExpiry();return false;}return composition.Finalized;
  }finally{lock(gate)m3Closing.Remove(composition);}
 }
}
