using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M2;
using EtherMemories.PhaseA.M3;
using EtherMemories.PhaseA.M4;
using EtherMemories.PhaseA.M5;
using EtherMemories.PhaseA.M6;
using EtherMemories.PhaseA.R16B;

namespace EtherMemories.PhaseA.M6 {
 // Original-object composition for disposable offline execution only. This is
 // not the missing production context issuer and cannot activate native entry.
 internal sealed class M6OfflineContext {
  internal readonly PhaseAIndependentControl Manager;
  internal readonly M5OriginalBinding Source;
  internal readonly M2OfflineInvocation Invocation;
  internal readonly M3Composition Resources;
  internal readonly M4Attachment Attachment;
  internal readonly object Session,Epoch;
  readonly Stopwatch originalClock;
  internal long ElapsedTicks{get{return originalClock.ElapsedTicks;}}
  internal bool UsesOriginalClock(Stopwatch clock){return Object.ReferenceEquals(originalClock,clock);}
  internal readonly long OriginalStart,EffectiveDeadline;
  internal readonly bool ProductionDispatchEligible=false,AuthenticProvenanceVerified=false;
  internal readonly string EvidenceClass="OFFLINE_ORIGINAL_CONTEXT_COMPOSITION_NOT_PRODUCTION";
  internal M6OfflineContext(PhaseAIndependentControl owner,M5OriginalBinding source,Stopwatch clock,long start,long deadline){Manager=owner;Source=source;Invocation=source.Invocation;Resources=source.Attachment.Resources;Attachment=source.Attachment;Session=source.Session;Epoch=source.Epoch;originalClock=clock;OriginalStart=start;EffectiveDeadline=deadline;}
 }
 internal sealed class M6ConsumedResult {
  internal readonly M6OfflineContext Context;
  internal readonly M2BoundObservation Original;
  internal readonly WireResult Wire;
  internal readonly long AcceptedElapsedTicks;
  internal readonly string EvidenceClass="OFFLINE_TYPED_RESULT_NOT_AUTHORIZATION",SecurityVerdict="UNVERIFIED";
  internal M6ConsumedResult(M6OfflineContext context,M2BoundObservation original,WireResult wire,long accepted){Context=context;Original=original;Wire=wire;AcceptedElapsedTicks=accepted;}
 }
 internal sealed class M6LifecycleView {
  internal readonly string Phase,OperationDecision,ResultDisposition;
  internal readonly bool Closing,Reconciled,Busy,CleanupBudgetExpired,ProductionDispatchEligible=false;
  internal readonly M5EvidenceView Source;
  internal readonly M3ResourceSnapshot Resources;
  internal readonly M6ConsumedResult AcceptedResult;
  internal M6LifecycleView(string phase,string decision,string result,bool closing,bool reconciled,bool busy,bool cleanupExpired,M5EvidenceView source,M3ResourceSnapshot resources,M6ConsumedResult accepted){Phase=phase;OperationDecision=decision;ResultDisposition=result;Closing=closing;Reconciled=reconciled;Busy=busy;CleanupBudgetExpired=cleanupExpired;Source=source;Resources=resources;AcceptedResult=accepted;}
 }
 internal static class M6OfflineCompositionMarker {
  internal const string Version="phasea-m6-offline-v1";
  internal static Type ControllerType{get{return typeof(PhaseAIndependentControl);}}
  internal static Type ContextType{get{return typeof(M6OfflineContext);}}
 }
}

public sealed partial class PhaseAIndependentControl {
 partial void BeforeM6EvidenceCleanup(M6OfflineContext context,ref bool allow);
 sealed class M6Owned {
  internal readonly M6OfflineContext Context;
  internal string Phase="PREPARED_OFFLINE",Decision="NOT_RUN",ResultDisposition="NOT_CONSUMED",Access;
  internal int AccessThread;
  internal bool Closing,Reconciled,Dispatched,ResultAttempted,M1CleanupComplete,CleanupBudgetExpired;
  internal M6ConsumedResult Accepted;
  internal M6Owned(M6OfflineContext context){Context=context;}
 }
 readonly Dictionary<M6OfflineContext,M6Owned> m6Contexts=new Dictionary<M6OfflineContext,M6Owned>();
 readonly Dictionary<M2OfflineInvocation,M6Owned> m6ByInvocation=new Dictionary<M2OfflineInvocation,M6Owned>();
 M6Owned OwnM6(M6OfflineContext context){M6Owned owned;if(context==null||!Object.ReferenceEquals(context.Manager,this)||!m6Contexts.TryGetValue(context,out owned)||!Object.ReferenceEquals(owned.Context,context)||!Object.ReferenceEquals(context.Session,m1Session)||!Object.ReferenceEquals(context.Epoch,m5Epoch)||!context.UsesOriginalClock(aggregate))throw new InvalidOperationException("M6_ORIGINAL_CONTEXT_INVALID");return owned;}
 void CurrentM6(M6OfflineContext context){
  OwnM5(context.Source);OwnM4(context.Attachment);OwnM3(context.Resources);var original=OwnM2(context.Invocation);
  if(!Object.ReferenceEquals(context.Source.Invocation,context.Invocation)||!Object.ReferenceEquals(context.Source.Attachment,context.Attachment)||!Object.ReferenceEquals(context.Resources.Invocation,context.Invocation)||!Object.ReferenceEquals(original.Original,context.Source.AdmissionReservation)||original.OriginalStart!=context.OriginalStart||context.Source.Aborted)throw new InvalidOperationException("M6_SOURCE_ASSOCIATION_UNAVAILABLE");
  context.Invocation.Preparation.RequireCurrent();if(aggregate.ElapsedTicks>=context.EffectiveDeadline)throw new InvalidOperationException("M6_DEADLINE_EXPIRED");
 }
 M6Owned EnterM6(M6OfflineContext context,string access){lock(gate){var owned=OwnM6(context);if(owned.Access!=null||owned.Closing||owned.Reconciled)throw new InvalidOperationException("M6_CONTEXT_BUSY_OR_TERMINAL");CurrentM6(context);owned.Access=access;owned.AccessThread=Thread.CurrentThread.ManagedThreadId;return owned;}}
 void ExitM6(M6Owned owned){lock(gate){owned.Access=null;owned.AccessThread=0;}}
 internal M6OfflineContext OpenM6Offline(M5OriginalBinding source){
  if(source==null)throw new ArgumentException("M6_ORIGINAL_SOURCE_REQUIRED");
  if(ValidateM1Binding(source.Invocation.Binding,source.Request,source.Invocation.Preparation,source.Invocation.Binding.RunId)!="M1_BINDING_CURRENT")throw new InvalidOperationException("M6_AUTHORITY_OR_DEADLINE_UNAVAILABLE");
  lock(gate){OwnM5(source);OwnM4(source.Attachment);OwnM3(source.Attachment.Resources);var original=OwnM2(source.Invocation);
   if(source.Aborted||original.Phase!="RECEIVING"||!source.Attachment.CanStart||!source.Attachment.Resources.CanStart||m3Closing.Contains(source.Attachment.Resources)||m6ByInvocation.ContainsKey(source.Invocation)||!source.Coordinator.IsPending(source.Reservation))throw new InvalidOperationException("M6_CONTEXT_NOT_ELIGIBLE");
   source.Invocation.Preparation.RequireCurrent();long end=BoundedAttemptDeadline(original.OriginalStart,MillisecondsToTicks(source.Request.BudgetMs,Stopwatch.Frequency),budgetTicks);
   var context=new M6OfflineContext(this,source,aggregate,original.OriginalStart,end);var owned=new M6Owned(context);m6Contexts.Add(context,owned);m6ByInvocation.Add(context.Invocation,owned);return context;
  }
 }
 partial void BeforeM2FinalContextAccess(M2OfflineInvocation invocation,string operation,ref bool allow){M6Owned owned;if(m6ByInvocation.TryGetValue(invocation,out owned)&&(!(owned.Access==operation)||owned.AccessThread!=Thread.CurrentThread.ManagedThreadId||owned.Reconciled||(owned.Closing&&operation!="CLEANUP")))allow=false;}
 partial void BeforeM1FinalContextCleanup(M1Preparation preparation,ref bool allow){foreach(var item in m6Contexts.Values)if(Object.ReferenceEquals(item.Context.Invocation.Preparation,preparation)&&!(item.Access=="CLEANUP"&&item.AccessThread==Thread.CurrentThread.ManagedThreadId))allow=false;}
 partial void BeforeM3FinalContextCleanup(M3Composition resources,ref bool allow){M6Owned owned;if(m6ByInvocation.TryGetValue(resources.Invocation,out owned)&&!(owned.Access=="CLEANUP"&&owned.AccessThread==Thread.CurrentThread.ManagedThreadId))allow=false;}
 partial void BeforeM4FinalContextVerification(M4Attachment attachment,ref bool allow){M6Owned owned;if(m6ByInvocation.TryGetValue(attachment.Invocation,out owned)&&!(owned.Access=="VERIFICATION"&&owned.AccessThread==Thread.CurrentThread.ManagedThreadId))allow=false;}
 internal void FeedM6Offline(M6OfflineContext context,byte[] input,int offset,int count){var owned=EnterM6(context,"REQUEST");try{lock(gate)if(owned.Dispatched)throw new InvalidOperationException("M6_REQUEST_TERMINAL");FeedM2Offline(context.Invocation,input,offset,count);}catch{lock(gate)owned.Phase="INPUT_REJECTED_RETAINED";throw;}finally{ExitM6(owned);}}
 internal string DispatchM6Offline(M6OfflineContext context){var owned=EnterM6(context,"DISPATCH");try{
  lock(gate){if(owned.Dispatched)throw new InvalidOperationException("M6_DISPATCH_REPLAY");owned.Dispatched=true;owned.Phase="RUNNING_OFFLINE";}
  if(ValidateM1Binding(context.Invocation.Binding,context.Source.Request,context.Invocation.Preparation,context.Invocation.Binding.RunId)!="M1_BINDING_CURRENT")throw new InvalidOperationException("M6_AUTHORITY_OR_DEADLINE_UNAVAILABLE");
  string result=RunM2Offline(context.Invocation);lock(gate){owned.Decision=result;owned.Phase="OPERATION_TERMINAL_OBSERVATIONS_RETAINED";}return result;
 }catch{lock(gate){if(owned.Decision=="NOT_RUN")owned.Decision="DISPATCH_REJECTED_RETAINED";owned.Phase="DISPATCH_REJECTED_RETAINED";}throw;}finally{ExitM6(owned);}}
 internal M6ConsumedResult ConsumeM6Offline(M6OfflineContext context,M2BoundObservation original,byte[] frame){var owned=EnterM6(context,"RESULT");try{
  lock(gate){if(owned.ResultAttempted||!owned.Dispatched)throw new InvalidOperationException("M6_RESULT_TERMINAL_OR_NOT_DISPATCHED");owned.ResultAttempted=true;
   var source=ReadM5Offline(context.Source,context.Source.Fixture,context.Source.Acquisition);
   if(original==null||!Object.ReferenceEquals(source.OriginalOperation,original)||!Object.ReferenceEquals(ReadM2Observation(context.Invocation),original)||source.AcquisitionCanonical==null)throw new InvalidOperationException("M6_ORIGINAL_RESULT_SOURCE_REQUIRED");}
  // Verify once through existing typed consumer; TakeM2ResultFrame would already
  // publish and must not be followed by a second verification here.
  if(frame==null||frame.Length!=OperationProtocolV2.ResultBytes)throw new ArgumentException("M6_RESULT_FRAME_LENGTH_INVALID");
  // Fixed220-byte private copy: the caller cannot mutate input between decode
  // and original-byte comparison. It fits the existing retained source/result
  // envelope; no new receipt copy pool or codec layout is introduced.
  byte[] ownedFrame=(byte[])frame.Clone();
  var wire=VerifyM2OfflineResult(context.Invocation,original,ownedFrame);
  lock(gate){var m2=OwnM2(context.Invocation);var accepted=new M6ConsumedResult(context,original,wire,m2.AcceptedAt);owned.Accepted=accepted;owned.ResultDisposition="TYPED_OFFLINE_RESULT_ACCEPTED_NOT_SECURITY_VERDICT";return accepted;}
 }catch{lock(gate)if(owned.Accepted==null)owned.ResultDisposition="RESULT_REJECTED_OR_UNAVAILABLE_RETAINED";throw;}finally{ExitM6(owned);}}
 internal M4Snapshot VerifyM6Offline(M6OfflineContext context){var owned=EnterM6(context,"VERIFICATION");try{return VerifyM4Offline(context.Attachment);}finally{ExitM6(owned);}}
 internal void CancelM6Offline(M6OfflineContext context){lock(gate){var owned=OwnM6(context);if(owned.Reconciled)throw new InvalidOperationException("M6_ALREADY_RECONCILED");owned.Closing=true;owned.Phase="CANCEL_REQUESTED_OWNERSHIP_RETAINED";}CancelM3Offline(context.Resources);AbortM5Offline(context.Source);}
 internal bool ReconcileM6Offline(M6OfflineContext context,int milliseconds){
  if(milliseconds<1||milliseconds>5000)return false;M6Owned owned;
  lock(gate){try{owned=OwnM6(context);bool allow=true;BeforeM6EvidenceCleanup(context,ref allow);if(!allow)return false;if(owned.Reconciled)return true;if(owned.Access!=null)return false;owned.Closing=true;owned.Access="CLEANUP";owned.AccessThread=Thread.CurrentThread.ManagedThreadId;owned.Phase="CLEANUP_PENDING_OWNERSHIP_RETAINED";}catch{return false;}}
  try{var watch=Stopwatch.StartNew();if(!ReconcileM3Offline(context.Resources,milliseconds)){if(watch.ElapsedMilliseconds>=milliseconds)lock(gate)owned.CleanupBudgetExpired=true;return false;}int remaining=PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds);if(remaining<1){lock(gate)owned.CleanupBudgetExpired=true;return false;}
   if(!owned.M1CleanupComplete){if(!ReconcileM1(context.Invocation.Preparation,remaining)){if(watch.ElapsedMilliseconds>=milliseconds)lock(gate){owned.CleanupBudgetExpired=true;owned.Phase="CLEANUP_BUDGET_EXPIRED_OWNERSHIP_UNRESOLVED";}return false;}lock(gate)owned.M1CleanupComplete=true;}
   // Preserve actual completed cleanup separately from timely reporting. A
   // later explicit reconciliation can use those confirmed completion facts.
   if(watch.ElapsedMilliseconds>=milliseconds){lock(gate){owned.CleanupBudgetExpired=true;owned.Phase="CLEANUP_BUDGET_EXPIRED_EVIDENCE_RETAINED";}return false;}
   lock(gate){owned.Reconciled=true;owned.Phase=owned.CleanupBudgetExpired?"OFFLINE_RECONCILED_AFTER_CLEANUP_BUDGET_EVIDENCE_RETAINED":"OFFLINE_RESOURCES_RECONCILED_EVIDENCE_RETAINED";}return true;
  }finally{ExitM6(owned);}
 }
 internal M6LifecycleView ReadM6Offline(M6OfflineContext context){string phase,decision,result;bool closing,reconciled,busy,expired;M6ConsumedResult accepted;M5EvidenceView source;
  lock(gate){var owned=OwnM6(context);phase=owned.Phase;decision=owned.Decision;result=owned.ResultDisposition;closing=owned.Closing;reconciled=owned.Reconciled;busy=owned.Access!=null;expired=owned.CleanupBudgetExpired;accepted=owned.Accepted;source=ReadM5Offline(context.Source,context.Source.Fixture,context.Source.Acquisition);}
  // Resource snapshots are observed separately, outside the controller gate.
  return new M6LifecycleView(phase,decision,result,closing,reconciled,busy,expired,source,ReadM3Offline(context.Resources),accepted);
 }
 internal string RequireM6ProductionDispatch(M6OfflineContext context){lock(gate){OwnM6(context);return "AUTHORITY_NOT_PROVISIONED";}}
}
