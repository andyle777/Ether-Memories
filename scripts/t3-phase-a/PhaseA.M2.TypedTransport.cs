using System;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M2;
using EtherMemories.PhaseA.R16B;

// Disposable managed composition on the same original controller. No process,
// Job, token, child handles, native factory or final production-context issuer.
public sealed partial class PhaseAIndependentControl {
 partial void BeforeM2FinalContextAccess(M2OfflineInvocation invocation,string operation,ref bool allow);
 partial void BeforeM1FinalContextCleanup(M1Preparation preparation,ref bool allow);
 void RequireM2FinalContextAccess(M2OfflineInvocation invocation,string operation){bool allow=true;BeforeM2FinalContextAccess(invocation,operation,ref allow);if(!allow)throw new InvalidOperationException("M6_ORIGINAL_CONTEXT_ENTRY_REQUIRED");}
 partial void BeforeM2CoreForComposition(M2OfflineInvocation invocation);
 partial void BeforeM2RunForComposition(M2OfflineInvocation invocation,ref bool allow);
 partial void AfterM2CoreForComposition(M2OfflineInvocation invocation,M2BoundObservation observation);
 partial void BeforeM2PublicationForComposition(M2OfflineInvocation invocation,ref bool allow);
 partial void BeforeM2CleanupForComposition(M2OfflineInvocation invocation,ref bool allow);
 partial void AfterM2CleanupForComposition(M2OfflineInvocation invocation);
 internal void PrepareM2ResourcesForComposition(M2OfflineInvocation invocation,M2FixedWorker worker){if(!OwnsM2Execution(invocation,worker))throw new InvalidOperationException("M2_ENTRY_INVALID");BeforeM2CoreForComposition(invocation);}
 sealed class M2ControllerSnapshot {
  internal string State;internal bool WorkerStarted,StartConfirmed,Released,DecisionCompleted;
  internal Thread Thread;internal IPhaseAControlledWorker Worker;internal ManualResetEvent Completion;
  internal long Reservation,Creation,Dispatch,Decision,Deadline,Uncertainty;
 }
 sealed class M2Owned {
  internal readonly M2OfflineInvocation Invocation;internal readonly M1Reservation Original;internal readonly long OriginalStart;
  internal readonly RequestDecoder Decoder;internal string Phase="RECEIVING",Decision="NOT_RUN";internal bool RunReturned,OutputTerminal,Published;
  internal long AcceptedAt;internal M2ControllerSnapshot Snapshot;internal M2BoundObservation Observation;
  internal M2Owned(M2OfflineInvocation invocation,M1Reservation original,long start){Invocation=invocation;Original=original;OriginalStart=start;Decoder=new RequestDecoder(invocation.Request);}
 }
 readonly Dictionary<M1Reservation,long> m2OriginalStarts=new Dictionary<M1Reservation,long>();
 readonly Dictionary<M2OfflineInvocation,M2Owned> m2Owned=new Dictionary<M2OfflineInvocation,M2Owned>();
 readonly HashSet<M1Preparation> m2M1Closing=new HashSet<M1Preparation>();
 partial void OnM1ReservedForComposition(M1Reservation reservation,long originalStart){m2OriginalStarts.Add(reservation,originalStart);}
 partial void BeforeM1ReconcileForComposition(M1Preparation preparation,ref bool allow){
  BeforeM1FinalContextCleanup(preparation,ref allow);if(!allow)return;
  foreach(var item in m2Owned.Values)if(Object.ReferenceEquals(item.Invocation.Preparation,preparation)&&item.Phase!="RELEASED"){allow=false;return;}
  m2M1Closing.Add(preparation); // Atomic closing intent prevents a concurrent new handoff.
 }
 M2Owned OwnM2(M2OfflineInvocation invocation){
  M2Owned owned;if(invocation==null||!m2Owned.TryGetValue(invocation,out owned)||!OriginalM1(invocation.Binding,invocation.OriginalRequest,invocation.Preparation,invocation.Binding.RunId)||!Object.ReferenceEquals(owned.Original.Manager,this)||!Object.ReferenceEquals(owned.Original.Session,m1Session)||!Object.ReferenceEquals(owned.Invocation,invocation))throw new InvalidOperationException("M2_ORIGINAL_CONTEXT_INVALID");return owned;
 }
 internal M2OfflineInvocation OpenM2Offline(M1PrelaunchBinding binding,M1Request request,M1Preparation preparation,string run,M2OfflineConfiguration configuration,M2OfflineData data){
  if(configuration==null||data==null)throw new ArgumentException("M2_COMPONENT_UNAVAILABLE");
  lock(gate){
   if(!OriginalM1(binding,request,preparation,run)||m2M1Closing.Contains(preparation)||m2Owned.Count!=0||!Object.ReferenceEquals(retainedWorker,preparation)||!threadStartConfirmed||!decisionCompleted||retainedThread==null||retainedThread.IsAlive)throw new InvalidOperationException("M2_ORIGINAL_CONTEXT_INVALID");
   preparation.RequireCurrent();var descriptor=configuration.Worker;
   if(descriptor==null||descriptor.Worker==null||!Object.ReferenceEquals(descriptor,descriptor.Worker.Descriptor))throw new ArgumentException("M2_WORKER_TYPE_MISMATCH");
   M1Reservation original=m1Bindings[binding];long start;if(!m2OriginalStarts.TryGetValue(original,out start))throw new InvalidOperationException("M2_ORIGINAL_CLOCK_UNAVAILABLE");
   data.RequireSuppliedBinding(binding,descriptor.Worker);var invocation=M2OfflineInvocation.Create(binding,configuration,data);
   if(!descriptor.Worker.Bind(this,invocation))throw new InvalidOperationException("M2_WORKER_ALREADY_BOUND");m2Owned.Add(invocation,new M2Owned(invocation,original,start));return invocation;
  }
 }
 internal void FeedM2Offline(M2OfflineInvocation invocation,byte[] input,int offset,int count){
  lock(gate){var owned=OwnM2(invocation);RequireM2FinalContextAccess(invocation,"REQUEST");if(owned.Phase!="RECEIVING")throw new InvalidOperationException("M2_REQUEST_TERMINAL");try{invocation.Preparation.RequireCurrent();owned.Decoder.Feed(input,offset,count);}catch{owned.Phase="INPUT_REJECTED";owned.Decoder.Expire();throw;}}
 }
 M2ControllerSnapshot SaveM2Controller(){return new M2ControllerSnapshot{State=state,WorkerStarted=workerStarted,StartConfirmed=threadStartConfirmed,Released=retainedReleased,DecisionCompleted=decisionCompleted,Thread=retainedThread,Worker=retainedWorker,Completion=retainedCompletion,Reservation=reservationTimestamp,Creation=creationTimestamp,Dispatch=dispatchTimestamp,Decision=decisionTimestamp,Deadline=deadlineTimestamp,Uncertainty=deadlineUncertaintyTicks};}
 void RestoreM2Controller(M2ControllerSnapshot original){state=original.State;workerStarted=original.WorkerStarted;threadStartConfirmed=original.StartConfirmed;retainedReleased=original.Released;decisionCompleted=original.DecisionCompleted;retainedThread=original.Thread;retainedWorker=original.Worker;retainedCompletion=original.Completion;reservationTimestamp=original.Reservation;creationTimestamp=original.Creation;dispatchTimestamp=original.Dispatch;decisionTimestamp=original.Decision;deadlineTimestamp=original.Deadline;deadlineUncertaintyTicks=original.Uncertainty;}
 internal string RunM2Offline(M2OfflineInvocation invocation){
  M2Owned owned;
  lock(gate){owned=OwnM2(invocation);RequireM2FinalContextAccess(invocation,"DISPATCH");if(owned.Phase!="RECEIVING")throw new InvalidOperationException("M2_REQUEST_TERMINAL");
   bool allow=true;BeforeM2RunForComposition(invocation,ref allow);if(!allow)throw new InvalidOperationException("M2_RESOURCE_PREPARATION_UNAVAILABLE");
   try{invocation.Preparation.RequireCurrent();owned.Decoder.CompleteInput();}catch{owned.Phase="INPUT_REJECTED";throw;}
   if(!Object.ReferenceEquals(retainedWorker,invocation.Preparation)||retainedThread==null||retainedThread.IsAlive)throw new InvalidOperationException("M2_M1_OWNERSHIP_CHANGED");
   owned.Snapshot=SaveM2Controller();owned.Phase="RUNNING";state="RESERVED";workerStarted=false;threadStartConfirmed=false;retainedReleased=false;decisionCompleted=false;retainedThread=null;retainedWorker=null;retainedCompletion=null;
  }
  string decision=RunWorker(invocation.Configuration.Worker.Worker,invocation.OriginalRequest.BudgetMs,true,true,owned.OriginalStart);
  lock(gate){owned.Decision=decision;owned.RunReturned=true;owned.Phase="RETAINED";}return decision;
 }
 internal bool OwnsM2Execution(M2OfflineInvocation invocation,M2FixedWorker worker){lock(gate){try{var owned=OwnM2(invocation);return owned.Snapshot!=null&&(owned.Phase=="RUNNING"||owned.Phase=="RETAINED")&&Object.ReferenceEquals(Thread.CurrentThread,retainedThread)&&Object.ReferenceEquals(invocation.Configuration.Worker.Worker,worker)&&Object.ReferenceEquals(retainedWorker,worker);}catch{return false;}}}
 internal void RecordM2OriginalReturn(M2OfflineInvocation invocation,M2FixedWorker worker,M2BoundObservation observation){
  lock(gate){var owned=OwnM2(invocation);if(!Object.ReferenceEquals(invocation.Configuration.Worker.Worker,worker)||!Object.ReferenceEquals(retainedWorker,worker)||!Object.ReferenceEquals(Thread.CurrentThread,retainedThread)||!worker.IsOriginalReturn(invocation,observation)||owned.Observation!=null||observation==null||!Object.ReferenceEquals(observation.Invocation,invocation))throw new InvalidOperationException("M2_SOURCE_ASSOCIATION_INVALID");owned.Observation=observation;AfterM2CoreForComposition(invocation,observation);}
 }
 internal M2BoundObservation ReadM2Observation(M2OfflineInvocation invocation){lock(gate)return OwnM2(invocation).Observation;}
 internal byte[] TakeM2ResultFrame(M2OfflineInvocation invocation,M2BoundObservation observation){
  byte[] frame;
  lock(gate){var owned=OwnM2(invocation);RequireM2FinalContextAccess(invocation,"RESULT");if(!Object.ReferenceEquals(owned.Observation,observation))throw new InvalidOperationException("M2_SOURCE_ASSOCIATION_INVALID");if(observation==null||observation.Mapped==null||observation.Mapped.Frame==null||!owned.RunReturned||owned.Decision!="WORKER_COMPLETE_CLEANUP_UNVERIFIED"||owned.Phase!="RETAINED"||owned.OutputTerminal||owned.Published)return null;
   bool allow=true;BeforeM2PublicationForComposition(invocation,ref allow);if(!allow)return null;
   try{invocation.Preparation.RequireCurrent();invocation.Configuration.Worker.Worker.RequireCurrent();}catch{return null;}frame=observation.Mapped.Frame;
  }
  VerifyM2OfflineResult(invocation,observation,frame);return frame;
 }
 internal WireResult VerifyM2OfflineResult(M2OfflineInvocation invocation,M2BoundObservation observation,byte[] input){
  lock(gate){var owned=OwnM2(invocation);RequireM2FinalContextAccess(invocation,"RESULT");if(observation==null||!Object.ReferenceEquals(owned.Observation,observation)||!Object.ReferenceEquals(observation.Invocation,invocation))throw new InvalidOperationException("M2_SOURCE_ASSOCIATION_INVALID");
   if(owned.Phase!="RETAINED"||!owned.RunReturned||owned.Decision!="WORKER_COMPLETE_CLEANUP_UNVERIFIED"||owned.OutputTerminal||owned.Published||observation.Mapped==null||observation.Mapped.Frame==null)throw new InvalidOperationException("M2_RESULT_UNAVAILABLE");
   try{bool allow=true;BeforeM2PublicationForComposition(invocation,ref allow);if(!allow)throw new InvalidOperationException("M2_RESOURCE_OBSERVATION_UNRESOLVED");invocation.Preparation.RequireCurrent();invocation.Configuration.Worker.Worker.RequireCurrent();var decoder=new ResultDecoder(invocation.Expected);decoder.Feed(input,0,input==null?0:input.Length);WireResult result=decoder.CompleteInput();byte[] actual=observation.Mapped.Frame;
    if(actual.Length!=input.Length)throw new ArgumentException("M2_RESULT_SOURCE_MISMATCH");for(int i=0;i<actual.Length;i++)if(actual[i]!=input[i])throw new ArgumentException("M2_RESULT_SOURCE_MISMATCH");
    invocation.Preparation.RequireCurrent();invocation.Configuration.Worker.Worker.RequireCurrent();long accepted=aggregate.ElapsedTicks;long end=BoundedAttemptDeadline(owned.OriginalStart,MillisecondsToTicks(invocation.OriginalRequest.BudgetMs,Stopwatch.Frequency),budgetTicks);if(accepted>=end)throw new InvalidOperationException("M2_DEADLINE_EXPIRED");owned.AcceptedAt=accepted;owned.Published=true;return result;
   }catch{owned.OutputTerminal=true;throw;}
  }
 }
 internal bool ReconcileM2Offline(M2OfflineInvocation invocation,int milliseconds){
  if(milliseconds<1||milliseconds>5000)return false;M2Owned owned;bool ran;
  lock(gate){try{owned=OwnM2(invocation);RequireM2FinalContextAccess(invocation,"CLEANUP");}catch{return false;}if(owned.Phase=="RELEASED"||owned.Phase=="CLOSING"||owned.Phase=="RUNNING")return false;bool allow=true;BeforeM2CleanupForComposition(invocation,ref allow);if(!allow)return false;ran=owned.Snapshot!=null;if(ran&&!owned.RunReturned)return false;owned.Phase="CLOSING";}
  if(ran&&!WaitForFixedProcessWorker(invocation.Configuration.Worker.Worker,milliseconds)){lock(gate)owned.Phase="RETAINED";return false;}
  var cleanup=invocation.Configuration.Worker.Worker.ReconcileFixture();if(cleanup.Status!="COMPLETE_OFFLINE"){lock(gate)owned.Phase=ran?"RETAINED":"INPUT_REJECTED";return false;}
  lock(gate){if(ran){if(retainedWorker!=null&&!Object.ReferenceEquals(retainedWorker,invocation.Configuration.Worker.Worker)){owned.Phase="RETAINED";return false;}ReleaseFixedProcessWorker(invocation.Configuration.Worker.Worker);RestoreM2Controller(owned.Snapshot);}owned.Phase="RELEASED";owned.OutputTerminal=true;}
  AfterM2CleanupForComposition(invocation);return true;
 }
}
