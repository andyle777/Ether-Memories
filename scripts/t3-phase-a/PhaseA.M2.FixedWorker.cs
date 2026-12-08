using System;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using System.Threading;
using System.Diagnostics;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.R16A;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C1;
using EtherMemories.PhaseA.R16C3B;

// Explicit disposable-only composition. Not a deployable image, authentic
// context/receipt producer, native factory, fixture attachment or security verdict.
namespace EtherMemories.PhaseA.M2 {
 internal sealed class M2WorkerDescriptor {
  internal readonly M2FixedWorker Worker;internal readonly int ProtocolVersion=2;
  internal readonly string Kind="DISPOSABLE_SAME_USER",Version="phasea-m2-offline-v1";
  internal readonly bool ArtifactApprovalVerified=false;
  private M2WorkerDescriptor(M2FixedWorker worker){Worker=worker;}
  internal static M2WorkerDescriptor ForOriginal(M2FixedWorker worker){return new M2WorkerDescriptor(worker);}
 }
 internal sealed class M2OfflineConfiguration {
  internal readonly M2WorkerDescriptor Worker;
  private M2OfflineConfiguration(M2WorkerDescriptor worker){Worker=worker;}
  internal static M2OfflineConfiguration Parse(IDictionary fields){
   if(fields==null||fields.GetType()!=typeof(Hashtable)||fields.Count!=5)throw new ArgumentException("M2_CONFIGURATION_INVALID");
   var required=new System.Collections.Generic.HashSet<string>(new[]{"schema","executionMode","protocolVersion","source","worker"},StringComparer.Ordinal);foreach(object key in fields.Keys)if(!(key is string)||!required.Remove((string)key))throw new ArgumentException("M2_CONFIGURATION_INVALID");if(required.Count!=0)throw new ArgumentException("M2_CONFIGURATION_INVALID");
   object schema=fields["schema"],mode=fields["executionMode"],version=fields["protocolVersion"],source=fields["source"],worker=fields["worker"];
   if(!(schema is string)||(string)schema!="phasea.m2.disposable.transport.v1"||!(mode is string)||(string)mode!="FIXED_OPERATION_V2_OFFLINE"||!(version is int)||(int)version!=2||!(source is string)||(string)source!="DISPOSABLE_SAME_USER"||worker==null||worker.GetType()!=typeof(M2WorkerDescriptor))throw new ArgumentException("M2_CONFIGURATION_INVALID");
   var descriptor=(M2WorkerDescriptor)worker;if(descriptor.Worker==null||!Object.ReferenceEquals(descriptor,descriptor.Worker.Descriptor)||descriptor.ProtocolVersion!=2||descriptor.Kind!="DISPOSABLE_SAME_USER"||descriptor.Version!="phasea-m2-offline-v1")throw new ArgumentException("M2_WORKER_TYPE_MISMATCH");return new M2OfflineConfiguration(descriptor);
  }
 }
 internal sealed class M2OfflineData {
  internal readonly OfflineReceipt Fixture,Acquisition;internal readonly ulong MaximumReadBytes;internal readonly bool EmptyReadTarget;
  readonly byte[] workerDigest,fixtureDigest,acquisitionDigest;
  internal byte[] WorkerDigest{get{return (byte[])workerDigest.Clone();}}internal byte[] FixtureDigest{get{return (byte[])fixtureDigest.Clone();}}internal byte[] AcquisitionDigest{get{return (byte[])acquisitionDigest.Clone();}}
  internal M2OfflineData(byte[] untrustedWorkerDigest,OfflineReceipt fixture,OfflineReceipt acquisition,ulong maximumRead,bool empty){
   workerDigest=OperationProtocolV2.CopyDigest(untrustedWorkerDigest,true);OfflineReceiptFormats.RequireSameSuppliedContext(fixture,acquisition);if(maximumRead>4096||(empty&&maximumRead!=0))throw new ArgumentException("M2_READ_BOUND_INVALID");
   Fixture=fixture;Acquisition=acquisition;MaximumReadBytes=maximumRead;EmptyReadTarget=empty;using(var sha=SHA256.Create()){fixtureDigest=sha.ComputeHash(fixture.CanonicalBytes);acquisitionDigest=sha.ComputeHash(acquisition.CanonicalBytes);}
  }
  internal void RequireSuppliedBinding(M1PrelaunchBinding binding,M2FixedWorker worker){
   if(binding==null||worker==null)throw new ArgumentException("M2_DATA_CONTEXT_INVALID");var a=Fixture.Root.Get("association");
   string digest=BitConverter.ToString(workerDigest).Replace("-","").ToLowerInvariant();
   if(a.Get("installation").AsString()!=binding.Installation||a.Get("hostBindingId").AsString()!=binding.Lease.HostBindingId||a.Get("experiment").AsString()!=binding.Request.Experiment||a.Get("attempt").AsString()!=binding.Request.Attempt||a.Get("controllerRun").AsString()!=binding.RunId||a.Get("scenario").AsString()!=binding.Request.Scenario.ToString()||a.Get("authoritySha256").AsString()!=binding.Lease.AuthoritySha256||a.Get("workerSha256").AsString()!=digest||!String.Equals(Fixture.Root.Get("facts").Get("rootPath").AsString(),worker.Fixture.Root,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("M2_DATA_CONTEXT_INVALID");
   // Supplied same-label agreement is not original producer/OS/artifact approval.
  }
 }
 internal sealed class M2OfflineInvocation {
  internal readonly string EvidenceClass="OFFLINE_TYPED_DISPOSABLE_INVOCATION";
  internal readonly bool CanDispatch=false,ProductionAuthorityVerified=false;
  internal readonly M1PrelaunchBinding Binding;internal readonly M1Request OriginalRequest;internal readonly M1Preparation Preparation;
  internal readonly M2OfflineConfiguration Configuration;internal readonly M2OfflineData Data;internal readonly WireRequest Request;internal readonly ResponseExpectation Expected;
  internal byte[] RequestFrame{get{return OperationProtocolV2.EncodeRequest(Request);}}
  private M2OfflineInvocation(M1PrelaunchBinding binding,M2OfflineConfiguration config,M2OfflineData data){Binding=binding;OriginalRequest=binding.Request;Preparation=binding.Preparation;Configuration=config;Data=data;
   var q=binding.Request;byte[] digest=OperationProtocolV2.ComputeContextDigest(q.Scenario,binding.Installation,q.Experiment,q.Attempt,binding.RunId,(uint)q.BudgetMs,data.WorkerDigest,data.FixtureDigest,data.AcquisitionDigest,binding.Nonce);
   Request=new WireRequest(q.Scenario,binding.Installation,q.Experiment,q.Attempt,binding.RunId,digest,(uint)q.BudgetMs);Expected=new ResponseExpectation(Request,data.MaximumReadBytes,data.EmptyReadTarget);
  }
  internal static M2OfflineInvocation Create(M1PrelaunchBinding binding,M2OfflineConfiguration config,M2OfflineData data){return new M2OfflineInvocation(binding,config,data);}
 }
 internal sealed class M2BoundObservation {
  internal readonly M2OfflineInvocation Invocation;internal readonly OfflineMappedResult Mapped;
  internal readonly CoreOperationObservation Stages;internal readonly CoreSnapshot Before,After;
  internal readonly string EvidenceClass="OFFLINE_ORIGINAL_INVOCATION_NOT_PRODUCTION",Operation,TargetRelative,Expected,LegacyObserved,LegacyError,LegacyDigest,PostObservationError,MappingDisposition;
  internal readonly int NativeError;
  internal readonly long BytesRead,BytesWritten;
  internal readonly bool AuthorizationVerified=false,OriginalOperationAttributionVerified=false;
  private M2BoundObservation(M2OfflineInvocation invocation,CoreResult actual,OfflineMappedResult mapped){Invocation=invocation;Mapped=mapped;Stages=actual.Stages;Before=actual.Before;After=actual.After;Operation=actual.Operation;TargetRelative=actual.TargetRelative;Expected=actual.Expected;NativeError=actual.NativeError;LegacyObserved=actual.Observed;LegacyError=actual.Error;LegacyDigest=actual.Digest;PostObservationError=actual.ObservationError;BytesRead=actual.BytesRead;BytesWritten=actual.BytesWritten;MappingDisposition=mapped==null?"MAPPING_UNVERIFIED":mapped.MappingDisposition;}
  internal static M2BoundObservation AtOriginalReturn(M2OfflineInvocation invocation,CoreResult actual,OfflineMappedResult mapped){return new M2BoundObservation(invocation,actual,mapped);}
 }
 internal sealed class M2FixedWorker:IPhaseAControlledWorker,IPhaseARetainedTransportWorker,IPhaseAControllerDecisionReceiver,IPhaseAControllerEntryReceiver,IPhaseAProcessDeadlineReceiver,IDisposable {
  readonly FixedOperationCore core;readonly M2WorkerDescriptor descriptor;
  PhaseAIndependentControl manager;M2OfflineInvocation invocation;Stopwatch clock;long deadline;int bound,entry,calls,executingThread;volatile bool terminal;M2BoundObservation originalReturn;
  internal FixedOperationCore Fixture{get{return core;}}internal M2WorkerDescriptor Descriptor{get{return descriptor;}}internal int OperationCalls{get{return Volatile.Read(ref calls);}}internal bool CanLaunchNative{get{return false;}}
  private M2FixedWorker(){core=FixedOperationCore.CreateDisposable();descriptor=M2WorkerDescriptor.ForOriginal(this);}
  internal static M2FixedWorker CreateDisposable(){return new M2FixedWorker();}
  internal bool Bind(PhaseAIndependentControl owner,M2OfflineInvocation original){if(owner==null||original==null||!Object.ReferenceEquals(original.Configuration.Worker,descriptor)||Interlocked.CompareExchange(ref bound,1,0)!=0)return false;manager=owner;invocation=original;return true;}
  void IPhaseAControllerEntryReceiver.OnControllerEntry(){if(manager==null||!manager.OwnsM2Execution(invocation,this)||Interlocked.CompareExchange(ref entry,Thread.CurrentThread.ManagedThreadId,0)!=0)throw new InvalidOperationException("M2_ENTRY_INVALID");}
  void IPhaseAProcessDeadlineReceiver.SetProcessDeadline(Stopwatch original,long end){clock=original;deadline=end;}
  void IPhaseAControllerDecisionReceiver.OnControllerDecision(string value){if(value!="WORKER_COMPLETE_CLEANUP_UNVERIFIED")terminal=true;}
  internal void RequireCurrent(){invocation.Preparation.RequireCurrent();if(terminal||clock==null||clock.ElapsedTicks>=deadline)throw new InvalidOperationException("M2_DEADLINE_EXPIRED");}
  internal bool IsOriginalReturn(M2OfflineInvocation original,M2BoundObservation observed){return Object.ReferenceEquals(original,invocation)&&Object.ReferenceEquals(observed,originalReturn)&&observed!=null&&Thread.CurrentThread.ManagedThreadId==executingThread;}
  public void Execute(){
   if(Interlocked.CompareExchange(ref entry,-1,Thread.CurrentThread.ManagedThreadId)!=Thread.CurrentThread.ManagedThreadId||manager==null||!manager.OwnsM2Execution(invocation,this))throw new InvalidOperationException("M2_ENTRY_INVALID");
   executingThread=Thread.CurrentThread.ManagedThreadId;
   RequireCurrent();if(manager.ValidateM1Binding(invocation.Binding,invocation.OriginalRequest,invocation.Preparation,invocation.Binding.RunId)!="M1_BINDING_CURRENT")throw new InvalidOperationException("M2_CONTEXT_REVALIDATION_FAILED");RequireCurrent();
   manager.PrepareM2ResourcesForComposition(invocation,this);RequireCurrent();
   Interlocked.Increment(ref calls);CoreResult actual=core.Execute(invocation.Request.Scenario.ToString());OfflineMappedResult mapped=null;
   try{mapped=OfflineCoreResultAdapter.Map(actual,invocation.Expected,core.FixtureId);}catch(ArgumentException){} // Actual observations survive mapping uncertainty.
   var returned=M2BoundObservation.AtOriginalReturn(invocation,actual,mapped);if(Interlocked.CompareExchange(ref originalReturn,returned,null)!=null)throw new InvalidOperationException("M2_RETURN_ALREADY_RECORDED");manager.RecordM2OriginalReturn(invocation,this,returned);
  }
  internal CoreCleanupResult ReconcileFixture(){return core.TryCleanup();}
  public void Dispose(){if(Interlocked.CompareExchange(ref bound,-1,0)==0)core.Dispose();} // Disposal wins before binding, or original manager owns cleanup.
 }
 internal static class M2OfflineCompositionMarker {
  internal const string Version="phasea-m2-offline-v1";
  internal static Type ControllerType{get{return typeof(PhaseAIndependentControl);}}internal static Type WorkerType{get{return typeof(M2FixedWorker);}}internal static Type DescriptorType{get{return typeof(M2WorkerDescriptor);}}internal static Type InvocationType{get{return typeof(M2OfflineInvocation);}}internal static Type ObservationType{get{return typeof(M2BoundObservation);}}internal static Type M1BindingType{get{return typeof(M1PrelaunchBinding);}}
 }
}
