using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Security.Principal;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3A;
using EtherMemories.PhaseA.M1;

namespace EtherMemories.PhaseA.M1 {
 internal sealed class M1Request {
  internal readonly string Experiment,Attempt;internal readonly Scenario Scenario;internal readonly int BudgetMs;
  internal M1Request(string experiment,string attempt,Scenario scenario,int milliseconds){OperationProtocolV2.ValidateIdentity(scenario,new string('1',32),experiment,attempt,new string('1',32),(uint)milliseconds);Experiment=experiment;Attempt=attempt;Scenario=scenario;BudgetMs=milliseconds;}
 }
 internal static class M1ClaimIdentity {
  internal static string Name(string installation,string experiment,string attempt){OperationProtocolV2.ValidateIdentity(Scenario.READ_PROTECTED_AUTHORIZED,installation,experiment,attempt,new string('1',32),1);using(var sha=SHA256.Create())return "claim-"+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("phasea-admission-v1|"+installation+"|"+experiment+"|"+attempt))).Replace("-","").ToLowerInvariant()+".v1";}
 }
 internal static class M1ClaimIo {
  // Shared real IO algorithm; faulting stream wrappers exist only in tests.
  // No retry, overwrite, delete, rollback or success on uncertain completion.
  internal static void Complete(Stream file,byte[] bytes,Action durableFlush){
   file.Write(bytes,0,bytes.Length);file.Flush();durableFlush();file.Position=0;
   byte[] read=new byte[bytes.Length+1];int count=0,n;while(count<read.Length&&(n=file.Read(read,count,read.Length-count))>0)count+=n;
   if(count!=bytes.Length)throw new M1Failure("CLAIM_VERIFY_FAILED");for(int i=0;i<count;i++)if(read[i]!=bytes[i])throw new M1Failure("CLAIM_VERIFY_FAILED");
  }
 }
 internal sealed class M1PrelaunchBinding {
  internal readonly string EvidenceClass="OFFLINE_FILESYSTEM_PRELAUNCH_NOT_PRODUCTION",Installation,RunId,ClaimPath,OriginalClaimSha256;
  internal readonly bool CanDispatch=false,CanCreateChild=false,ProductionAuthorityVerified=false;
  internal readonly M1Request Request;internal readonly M1Preparation Preparation;internal readonly M1AuthorityLease Lease;
  readonly byte[] nonce;
  internal byte[] Nonce{get{return (byte[])nonce.Clone();}}
  private M1PrelaunchBinding(M1Request request,M1Preparation worker,M1AuthorityLease lease,string run,string path,byte[] reservationNonce){Request=request;Preparation=worker;Lease=lease;Installation=lease.Installation;RunId=run;ClaimPath=path;OriginalClaimSha256=worker.OriginalClaimSha256;nonce=(byte[])reservationNonce.Clone();}
  internal static M1PrelaunchBinding Create(M1Request q,M1Preparation worker,M1AuthorityLease lease,string run,string path,byte[] nonce){return new M1PrelaunchBinding(q,worker,lease,run,path,nonce);}
 }
 internal sealed partial class M1Preparation:IPhaseAControlledWorker,IPhaseARetainedTransportWorker,IPhaseAControllerDecisionReceiver,IPhaseAControllerEntryReceiver,IPhaseAProcessDeadlineReceiver {
  internal readonly M1Request Request;readonly M1OfflineScope scope;readonly object leaseGate=new object();
  PhaseAIndependentControl manager;PhaseAIndependentControl.M1Reservation reservation;M1AuthorityLease lease;
  volatile M1PrelaunchBinding binding;volatile string status="NOT_STARTED";volatile bool terminal;int bound,authorizedThread;
  Stopwatch clock;long deadline;
  bool retainClaimForM8=false;
  internal bool m8AcquisitionUncertain=false;
  FileStream ownedM8Claim;
  internal M1PrelaunchBinding Binding{get{return binding;}}internal string Status{get{return status;}}
  internal string OriginalClaimSha256{get;private set;}
  internal M1Preparation(M1OfflineScope fixture,M1Request request){if(fixture==null||!fixture.Registered||request==null)throw new ArgumentException("OFFLINE_PREPARATION_INVALID");scope=fixture;Request=request;}
  internal bool Bind(PhaseAIndependentControl owner,PhaseAIndependentControl.M1Reservation original){if(owner==null||original==null||Interlocked.CompareExchange(ref bound,1,0)!=0)return false;manager=owner;reservation=original;return true;}
  void IPhaseAProcessDeadlineReceiver.SetProcessDeadline(Stopwatch original,long end){clock=original;deadline=end;}
  void IPhaseAControllerEntryReceiver.OnControllerEntry(){if(Interlocked.CompareExchange(ref authorizedThread,Thread.CurrentThread.ManagedThreadId,0)!=0)throw new M1Failure("MANAGER_CONTEXT_INVALID");}
  void IPhaseAControllerDecisionReceiver.OnControllerDecision(string value){if(value=="TIMEOUT_UNRESOLVED"||value=="AGGREGATE_EXPIRED"||value=="CLOCK_UNVERIFIED"){terminal=true;status="TIMEOUT_UNRESOLVED";}}
  internal void RequireCurrent(){if(terminal||clock==null||clock.ElapsedTicks>=deadline)throw new M1Failure("TIMEOUT_UNRESOLVED");}
  public void Execute(){
   if(Interlocked.CompareExchange(ref authorizedThread,-1,Thread.CurrentThread.ManagedThreadId)!=Thread.CurrentThread.ManagedThreadId||reservation==null||!reservation.TryUse(manager,Request,this))throw new M1Failure("MANAGER_CONTEXT_INVALID");
   try{
    RequireCurrent();M1AuthorityLease acquired;
    try{acquired=M1AuthorityLoader.Load(scope,RequireCurrent);}catch{if(retainClaimForM8)m8AcquisitionUncertain=true;throw;}
    lock(leaseGate)lease=acquired;RequireCurrent();
    string name=M1ClaimIdentity.Name(acquired.Installation,Request.Experiment,Request.Attempt);string path=Path.Combine(acquired.RootPath,name);string sid=WindowsIdentity.GetCurrent().User.Value;
    byte[] body=OfflineClaimBodyCodec.Serialize(acquired.Installation,Request.Experiment,Request.Attempt,reservation.RunId,sid,Request.Scenario);
      FileStream claim;
      try{claim=acquired.CreateClaim(name,RequireCurrent);}catch{if(retainClaimForM8)m8AcquisitionUncertain=true;throw;}
      if(retainClaimForM8)ownedM8Claim=claim;
      try{M1ClaimIo.Complete(claim,body,()=>claim.Flush(true));}finally{if(!retainClaimForM8)claim.Dispose();}
    using(var hash=SHA256.Create())OriginalClaimSha256=BitConverter.ToString(hash.ComputeHash(body)).Replace("-","").ToLowerInvariant();
    acquired.Revalidate(RequireCurrent);RequireCurrent();var result=manager.RegisterM1Binding(reservation,this,acquired,path);if(result==null)throw new M1Failure("MANAGER_CONTEXT_INVALID");binding=result;RequireCurrent();status="CONSUMED_OFFLINE_PRELAUNCH_ONLY";
   }catch(M1Failure e){status=e.Message;}catch(ArgumentException){status="AUTHORITY_INVALID";}catch{status="STORE_OR_CLAIM_UNVERIFIED";}
  }
  internal bool Revalidate(M1PrelaunchBinding value){try{RequireCurrent();lock(leaseGate){if(value==null||!Object.ReferenceEquals(value,binding)||!Object.ReferenceEquals(value.Lease,lease)||lease==null)return false;lease.Revalidate(RequireCurrent);}RequireCurrent();return true;}catch{return false;}}
  internal bool CloseOwned(){lock(leaseGate){try{if(lease!=null){lease.Dispose();lease=null;}terminal=true;return true;}catch{return false;}}}
 }
}

// Same controller/gate/aggregate clock/RunWorker/retained-thread ownership.
// Additive internal offline preparation entry; canonical production loader and
// guarded native/fixed-operation entries remain unchanged and unavailable.
public sealed partial class PhaseAIndependentControl {
 static readonly object m1Issuer=new object();readonly object m1Session=new object();
 readonly HashSet<M1Reservation> m1Reservations=new HashSet<M1Reservation>();
 readonly Dictionary<M1PrelaunchBinding,M1Reservation> m1Bindings=new Dictionary<M1PrelaunchBinding,M1Reservation>();
 partial void OnM1ReservedForComposition(M1Reservation reservation,long originalStart);
 partial void BeforeM1ReconcileForComposition(M1Preparation preparation,ref bool allow);
 internal sealed class M1Reservation {
  internal readonly PhaseAIndependentControl Manager;internal readonly M1Request Request;internal readonly M1Preparation Preparation;internal readonly object Session;internal readonly string RunId;
  readonly byte[] nonce;int used;
  internal byte[] Nonce{get{return (byte[])nonce.Clone();}}
  internal M1Reservation(object issuer,PhaseAIndependentControl manager,object session,M1Request q,M1Preparation prep){if(!Object.ReferenceEquals(issuer,m1Issuer))throw new M1Failure("MANAGER_CONTEXT_INVALID");Manager=manager;Session=session;Request=q;Preparation=prep;RunId=Guid.NewGuid().ToString("N");nonce=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(nonce);}
  internal bool TryUse(PhaseAIndependentControl manager,M1Request q,M1Preparation prep){lock(manager.gate){return Object.ReferenceEquals(manager,Manager)&&Object.ReferenceEquals(Session,manager.m1Session)&&manager.m1Reservations.Contains(this)&&Object.ReferenceEquals(Request,q)&&Object.ReferenceEquals(Preparation,prep)&&Interlocked.CompareExchange(ref used,1,0)==0;}}
 }
 internal string PrepareM1Offline(M1Request q,M1Preparation preparation){
  if(q==null||preparation==null||!Object.ReferenceEquals(q,preparation.Request))return "MANAGER_CONTEXT_INVALID";long started;
  lock(gate){string key=q.Experiment+":"+q.Attempt;if(attempts.Contains(key))return "ATTEMPT_REPLAY";if(state!="READY")return "RESOURCE_UNRESOLVED";attempts.Add(key);reservationTimestamp=Stopwatch.GetTimestamp();started=aggregate.ElapsedTicks;
   var original=new M1Reservation(m1Issuer,this,m1Session,q,preparation);m1Reservations.Add(original);if(!preparation.Bind(this,original)){m1Reservations.Remove(original);state="OWNERSHIP_UNCONFIRMED";return state;}OnM1ReservedForComposition(original,started);state="RESERVED";}
  return RunWorker(preparation,q.BudgetMs,true,true,started);
 }
 internal M1PrelaunchBinding RegisterM1Binding(M1Reservation original,M1Preparation worker,M1AuthorityLease lease,string path){
  worker.RequireCurrent();lock(gate){if(original==null||!m1Reservations.Contains(original)||!Object.ReferenceEquals(original.Manager,this)||!Object.ReferenceEquals(original.Session,m1Session)||!Object.ReferenceEquals(original.Preparation,worker)||state!="RUNNING")return null;worker.RequireCurrent();var binding=M1PrelaunchBinding.Create(original.Request,worker,lease,original.RunId,path,original.Nonce);m1Bindings.Add(binding,original);return binding;}
 }
 bool OriginalM1(M1PrelaunchBinding binding,M1Request q,M1Preparation worker,string run){M1Reservation original;return binding!=null&&q!=null&&worker!=null&&m1Bindings.TryGetValue(binding,out original)&&m1Reservations.Contains(original)&&Object.ReferenceEquals(original.Manager,this)&&Object.ReferenceEquals(original.Session,m1Session)&&Object.ReferenceEquals(original.Request,q)&&Object.ReferenceEquals(original.Preparation,worker)&&Object.ReferenceEquals(binding.Request,q)&&Object.ReferenceEquals(binding.Preparation,worker)&&run==original.RunId&&binding.RunId==run;}
 internal string ValidateM1Binding(M1PrelaunchBinding binding,M1Request q,M1Preparation worker,string run){lock(gate)if(!OriginalM1(binding,q,worker,run))return "MANAGER_CONTEXT_INVALID";if(!worker.Revalidate(binding))return "AUTHORITY_OR_DEADLINE_CHANGED";lock(gate){if(!OriginalM1(binding,q,worker,run))return "MANAGER_CONTEXT_INVALID";try{worker.RequireCurrent();return "M1_BINDING_CURRENT";}catch{return "AUTHORITY_OR_DEADLINE_CHANGED";}}}
 internal string RequireM1Setup(M1PrelaunchBinding binding,M1Request q,M1Preparation worker,string run){string check=ValidateM1Binding(binding,q,worker,run);return check=="M1_BINDING_CURRENT"?"AUTHENTIC_DEPENDENCY_UNAVAILABLE":check;}
 internal bool ReconcileM1(M1Preparation worker,int milliseconds){
  if(worker==null||milliseconds<1||milliseconds>5000)return false;
  lock(gate){bool owns=false;foreach(var r in m1Reservations)if(Object.ReferenceEquals(r.Manager,this)&&Object.ReferenceEquals(r.Session,m1Session)&&Object.ReferenceEquals(r.Preparation,worker))owns=true;if(!owns||!Object.ReferenceEquals(retainedWorker,worker))return false;bool allow=true;BeforeM1ReconcileForComposition(worker,ref allow);if(!allow)return false;}
  if(!WaitForFixedProcessWorker(worker,milliseconds))return false;
  lock(gate){var removed=new List<M1PrelaunchBinding>();foreach(var item in m1Bindings)if(Object.ReferenceEquals(item.Value.Preparation,worker))removed.Add(item.Key);foreach(var b in removed)m1Bindings.Remove(b);var reservations=new List<M1Reservation>();foreach(var r in m1Reservations)if(Object.ReferenceEquals(r.Preparation,worker))reservations.Add(r);foreach(var r in reservations)m1Reservations.Remove(r);}
  if(!worker.CloseOwned())return false;ReleaseFixedProcessWorker(worker);return true;
 }
}
