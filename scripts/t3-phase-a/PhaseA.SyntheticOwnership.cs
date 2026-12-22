using System;
// Offline state model only. Observations are synthetic and carry no native or LIVE authority.
public sealed class PhaseASyntheticProcessResource { }
public sealed class PhaseASyntheticOwnership
{
 private readonly object gate=new object();
 private PhaseAWorkerRequest attempt;
 private PhaseASyntheticProcessResource resource;
 private bool startup,acquired,exited,jobAccounted,requestIo,responseIo,diagnosticIo,handlesClosed,released;
 private string terminalReason="NONE";
 private bool Owns(PhaseASyntheticProcessResource r){return r!=null && Object.ReferenceEquals(resource,r) && !released;}
 public bool Reserve(PhaseAWorkerRequest q,PhaseASyntheticProcessResource r){lock(gate){if(q==null || r==null || attempt!=null)return false;attempt=q;resource=r;return true;}}
 public bool BeginStartup(PhaseASyntheticProcessResource r){lock(gate){if(!Owns(r) || startup || terminalReason!="NONE")return false;startup=true;return true;}}
 public bool MarkTimeout(){lock(gate){if(!startup || terminalReason!="NONE")return false;terminalReason="TIMEOUT_UNRESOLVED";return true;}}
 public bool Acquire(PhaseASyntheticProcessResource r){lock(gate){if(!Owns(r) || !startup || acquired)return false;acquired=true;return true;}}
 public bool RecordExit(PhaseASyntheticProcessResource r){lock(gate){if(!Owns(r) || !acquired || exited)return false;exited=true;return true;}}
 public bool RecordJobAccounting(PhaseASyntheticProcessResource r){lock(gate){if(!Owns(r) || !acquired || jobAccounted)return false;jobAccounted=true;return true;}}
 public bool RecordIoComplete(PhaseASyntheticProcessResource r,string operation){lock(gate){if(!Owns(r) || !acquired)return false;if(operation=="REQUEST" && !requestIo){requestIo=true;return true;}if(operation=="RESPONSE" && !responseIo){responseIo=true;return true;}if(operation=="DIAGNOSTIC" && !diagnosticIo){diagnosticIo=true;return true;}return false;}}
 public bool RecordHandlesClosed(PhaseASyntheticProcessResource r){lock(gate){if(!Owns(r) || !acquired || !exited || !jobAccounted || !requestIo || !responseIo || !diagnosticIo || handlesClosed)return false;handlesClosed=true;return true;}}
 public bool TryRelease(PhaseASyntheticProcessResource r){lock(gate){if(!Owns(r) || !acquired || !exited || !jobAccounted || !requestIo || !responseIo || !diagnosticIo || !handlesClosed)return false;released=true;resource=null;return true;}}
 public bool IsRetained{get{lock(gate){return resource!=null && !released;}}}
 public string TerminalReason{get{lock(gate){return terminalReason;}}}
}

// Offline-only fixed worker. Its private model and codec are not native evidence.
public sealed class PhaseAOwnedSyntheticWorker : IPhaseAControlledWorker
{
 public readonly System.Threading.ManualResetEvent Entered=new System.Threading.ManualResetEvent(false);
 public readonly System.Threading.ManualResetEvent Release=new System.Threading.ManualResetEvent(false);
 public readonly System.Threading.ManualResetEvent Finished=new System.Threading.ManualResetEvent(false);
 private readonly PhaseASyntheticOwnership owner=new PhaseASyntheticOwnership();
 private readonly PhaseASyntheticProcessResource resource=new PhaseASyntheticProcessResource();
 private PhaseAWorkerRequest request;
 private PhaseAResponseDecoder decoder;
 private readonly bool simulateIncompleteResponse;
 public PhaseAOwnedSyntheticWorker():this(false){}
 public PhaseAOwnedSyntheticWorker(bool simulateIncompleteResponse){this.simulateIncompleteResponse=simulateIncompleteResponse;}
 private volatile bool encoded,partial,lateRejected,responseCompleted;
 private long entryTimestamp,acknowledgedTimestamp,exitTimestamp;
 private int authorizedThread;
 internal void AuthorizeEntry(){if(System.Threading.Interlocked.CompareExchange(ref authorizedThread,System.Threading.Thread.CurrentThread.ManagedThreadId,0)!=0)throw new InvalidOperationException("ENTRY_ALREADY_AUTHORIZED");}
 public long EntryTimestamp{get{return System.Threading.Interlocked.Read(ref entryTimestamp);}}
 public long AcknowledgedTimestamp{get{return System.Threading.Interlocked.Read(ref acknowledgedTimestamp);}}
 public long ExitTimestamp{get{return System.Threading.Interlocked.Read(ref exitTimestamp);}}
 internal bool Bind(PhaseAWorkerRequest q){if(q==null || !owner.Reserve(q,resource))return false;request=q;decoder=new PhaseAResponseDecoder(q);return true;}
 internal void Decision(string decision){if(decision=="TIMEOUT_UNRESOLVED"){decoder.Expire();owner.MarkTimeout();}}
 public bool RequestEncoded{get{return encoded;}}
 public bool PartialResponseFed{get{return partial;}}
 public bool LateRejected{get{return lateRejected;}}
 public bool OwnershipRetained{get{return owner.IsRetained;}}
 internal bool ReconciliationReady{get{return Finished.WaitOne(0) && encoded && partial && responseCompleted;}}
 internal bool Reconcile(){
  if(!Finished.WaitOne(0))return false;
  if(!owner.RecordExit(resource) || !owner.RecordJobAccounting(resource))return false;
  if(!owner.RecordIoComplete(resource,"REQUEST") || !owner.RecordIoComplete(resource,"RESPONSE") || !owner.RecordIoComplete(resource,"DIAGNOSTIC"))return false;
  return owner.RecordHandlesClosed(resource) && owner.TryRelease(resource);
 }
 public void Execute(){
  int id=System.Threading.Thread.CurrentThread.ManagedThreadId;if(System.Threading.Interlocked.CompareExchange(ref authorizedThread,-1,id)!=id)throw new InvalidOperationException("ENTRY_NOT_AUTHORIZED");
  System.Threading.Interlocked.Exchange(ref entryTimestamp,System.Diagnostics.Stopwatch.GetTimestamp());
  try {
   if(!owner.BeginStartup(resource) || !owner.Acquire(resource))throw new InvalidOperationException("SYNTHETIC_OWNER_UNAVAILABLE");
   byte[] frame=PhaseATransportProtocol.EncodeRequest(request); PhaseAWorkerRequest q=PhaseATransportProtocol.DecodeRequest(frame); encoded=true;
   byte[] response=PhaseATransportProtocol.EncodeSyntheticResponse(q,true);decoder.Feed(response,0,4);partial=true;System.Threading.Interlocked.Exchange(ref acknowledgedTimestamp,System.Diagnostics.Stopwatch.GetTimestamp());Entered.Set();
   if(!Release.WaitOne(4000))throw new InvalidOperationException("SYNTHETIC_RELEASE_TIMEOUT");
   if(simulateIncompleteResponse)return;
   try{decoder.Feed(response,4,response.Length-4);decoder.CompleteInput();responseCompleted=true;}catch(ArgumentException){lateRejected=true;responseCompleted=true;}
  } finally {System.Threading.Interlocked.Exchange(ref exitTimestamp,System.Diagnostics.Stopwatch.GetTimestamp());Finished.Set();}
 }
}
public sealed partial class PhaseAIndependentControl
{
 public string RunOwnedRequest(PhaseAWorkerRequest request,PhaseAOwnedSyntheticWorker worker){
  if(request==null || worker==null || worker.GetType()!=typeof(PhaseAOwnedSyntheticWorker))return "WORKER_TYPE_REJECTED";
  long attemptStarted;
  lock(gate){string key=request.Experiment+":"+request.Attempt;if(attempts.Contains(key))return "ATTEMPT_REPLAY";if(state!="READY")return "RESOURCE_UNRESOLVED";attempts.Add(key);reservationTimestamp=System.Diagnostics.Stopwatch.GetTimestamp();attemptStarted=aggregate.ElapsedTicks;if(!worker.Bind(request)){state="OWNERSHIP_UNCONFIRMED";return state;}state="RESERVED";}
  return RunWorker(worker,request.BudgetMs,true,true,attemptStarted);
 }
 partial void OnWorkerEntry(IPhaseAControlledWorker worker){var owned=worker as PhaseAOwnedSyntheticWorker;if(owned!=null)owned.AuthorizeEntry();var receiver=worker as IPhaseAControllerEntryReceiver;if(receiver!=null)receiver.OnControllerEntry();}
 partial void OnWorkerDecision(IPhaseAControlledWorker worker,string decision){var owned=worker as PhaseAOwnedSyntheticWorker;if(owned!=null)owned.Decision(decision);var receiver=worker as IPhaseAControllerDecisionReceiver;if(receiver!=null)receiver.OnControllerDecision(decision);}
}
public sealed class PhaseAOwnedSyntheticAdapter
{
 private readonly object gate=new object();private readonly PhaseAIndependentControl control;private readonly PhaseAWorkerRequest request;private readonly PhaseAOwnedSyntheticWorker worker;private bool reconciled;
 public PhaseAOwnedSyntheticAdapter(int budget,PhaseAWorkerRequest request,PhaseAOwnedSyntheticWorker worker){if(request==null || worker==null)throw new ArgumentException("INVALID_SYNTHETIC_ADAPTER");this.request=request;this.worker=worker;control=new PhaseAIndependentControl(budget);}
 public int AttemptBudgetMs{get{return request.BudgetMs;}}
 public bool WorkerStarted{get{return control.WorkerStarted;}}
 public string State{get{return control.State;}}
 public bool OwnershipRetained{get{return worker.OwnershipRetained;}}
 public bool RequestEncoded{get{return worker.RequestEncoded;}}
 public bool PartialResponseFed{get{return worker.PartialResponseFed;}}
 public string Run(){return control.RunOwnedRequest(request,worker);}
 // This releases managed synthetic state only after its worker thread exited.
 public bool TryReconcile(){lock(gate){if(reconciled || !worker.ReconciliationReady || !control.TryReleaseCompletedWorker())return false;reconciled=worker.Reconcile();return reconciled;}}
}
