using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M3;

// Partial manager-owned preparation: no bootstrap IO, authority, claim or permit.
// The manager owns the only pool for this unfinished preparation path. It is
// not yet connected to production downstream composition or a trust source.
public sealed partial class PhaseAIndependentControl {
 readonly M3OfflineAccounting m8PreparationAccounting=new M3OfflineAccounting();
 readonly object m8Session=new object();
 readonly HashSet<M8Preparation> m8Preparations=new HashSet<M8Preparation>();
 internal sealed class M8Preparation:IPhaseAControlledWorker,IPhaseARetainedTransportWorker,IPhaseAControllerEntryReceiver,IPhaseAControllerDecisionReceiver,IPhaseAProcessDeadlineReceiver {
  readonly PhaseAIndependentControl owner;internal readonly M1Request Request;readonly object session;readonly object resourceGate=new object();
  Stopwatch clock;long deadline;int authorizedThread;volatile bool terminal;M3EvidenceWork work;
  internal string Status="NOT_STARTED";internal readonly bool ProductionAuthorityVerified=false,SetupPermitIssued=false;
  internal M8Preparation(PhaseAIndependentControl manager,M1Request request,object originalSession){owner=manager;Request=request;session=originalSession;}
  internal bool Original(PhaseAIndependentControl manager,M1Request request,object originalSession){return Object.ReferenceEquals(owner,manager)&&Object.ReferenceEquals(Request,request)&&Object.ReferenceEquals(session,originalSession);}
  void IPhaseAProcessDeadlineReceiver.SetProcessDeadline(Stopwatch original,long end){clock=original;deadline=end;}
  void IPhaseAControllerEntryReceiver.OnControllerEntry(){if(Interlocked.CompareExchange(ref authorizedThread,Thread.CurrentThread.ManagedThreadId,0)!=0)throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");}
  void IPhaseAControllerDecisionReceiver.OnControllerDecision(string decision){if(decision=="TIMEOUT_UNRESOLVED"||decision=="AGGREGATE_EXPIRED"||decision=="CLOCK_UNVERIFIED")terminal=true;}
  void RequireCurrent(){if(terminal||clock==null||clock.ElapsedTicks>=deadline)throw new InvalidOperationException("TIMEOUT_UNRESOLVED");}
  public void Execute(){
   if(Interlocked.CompareExchange(ref authorizedThread,-1,Thread.CurrentThread.ManagedThreadId)!=Thread.CurrentThread.ManagedThreadId||!owner.OwnsM8Preparation(this,Request))throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
   try{RequireCurrent();lock(resourceGate){work=owner.m8PreparationAccounting.BeginEvidenceWork(8L*1048576);}RequireCurrent();Status="AUTHORITY_NOT_PROVISIONED";}
   catch(InvalidOperationException e){Status=e.Message;}
  }
  // No bootstrap IO or input copies exist in this partial implementation.
  // Future allocation/IO integration must replace this release with actual
  // retained-object and uncertainty accounting before it can issue a lease.
  internal void ReleaseAfterJoin(){lock(resourceGate){if(work!=null){work.Complete(0);work.Dispose();work=null;}terminal=true;}}
 }
 internal string PrepareM8Guarded(M1Request request,out M8Preparation preparation){
  preparation=null;if(request==null)return "INVALID_REQUEST";long start;
  lock(gate){string key=request.Experiment+":"+request.Attempt;if(attempts.Contains(key))return "ATTEMPT_REPLAY";if(state!="READY")return "RESOURCE_UNRESOLVED";attempts.Add(key);reservationTimestamp=Stopwatch.GetTimestamp();start=aggregate.ElapsedTicks;preparation=new M8Preparation(this,request,m8Session);m8Preparations.Add(preparation);state="RESERVED";}
  string decision=RunWorker(preparation,request.BudgetMs,true,true,start);return decision=="WORKER_COMPLETE_CLEANUP_UNVERIFIED"?preparation.Status:decision;
 }
 internal bool OwnsM8Preparation(M8Preparation preparation,M1Request request){lock(gate)return preparation!=null&&request!=null&&m8Preparations.Contains(preparation)&&preparation.Original(this,request,m8Session);}
 internal long M8ReservedBytes(M8Preparation preparation){lock(gate){if(preparation==null||!m8Preparations.Contains(preparation)||!preparation.Original(this,preparation.Request,m8Session))throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");return m8PreparationAccounting.Snapshot().ChargedBytes;}}
 internal bool ReconcileM8Preparation(M8Preparation preparation,int milliseconds){
  if(preparation==null||milliseconds<1||milliseconds>5000)return false;lock(gate)if(!m8Preparations.Contains(preparation)||!preparation.Original(this,preparation.Request,m8Session))return false;
  if(!WaitForFixedProcessWorker(preparation,milliseconds))return false;
  try{preparation.ReleaseAfterJoin();ReleaseFixedProcessWorker(preparation);}catch{return false;}
  lock(gate){if(Object.ReferenceEquals(retainedWorker,preparation))return false;return m8Preparations.Remove(preparation);}
 }
}
