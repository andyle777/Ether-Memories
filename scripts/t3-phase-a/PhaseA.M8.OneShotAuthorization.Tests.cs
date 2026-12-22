using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;

public static class OneShotAuthorizationTests {
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Need(bool ok,string error){if(!ok)throw new Exception(error);}
 static object Call(object target,string name,params object[] args){
  try{return target.GetType().GetMethod(name,Hidden).Invoke(target,args);}
  catch(TargetInvocationException e){throw e.InnerException;}
 }
 static ReceiptValue Put(ReceiptValue value,string name,ReceiptValue replacement){
  var index=Enumerable.Range(0,value.Count).ToArray();
  return ReceiptValue.Object(index.Select(value.Name).ToArray(),index.Select(i=>value.Name(i)==name?replacement:value.Get(i)).ToArray());
 }
 static byte[] Hex(string s){return Enumerable.Range(0,32).Select(i=>Convert.ToByte(s.Substring(i*2,2),16)).ToArray();}
 static ReceiptValue Text(long n){return ReceiptValue.String(n.ToString(CultureInfo.InvariantCulture));}
 sealed class Fixture:IDisposable {
  internal readonly PhaseAIndependentControl Manager=new PhaseAIndependentControl(30000);
  internal readonly PhaseAIndependentControl.M8Preparation Preparation;
  internal readonly M1Request Request;
  internal readonly RSACng Signer=new RSACng(3072);
  internal readonly UntrustedAuthorizationHandoff Payload;
  internal Fixture(byte[] profile,int budget=5000){
   var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,profile);
   Request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_PROTECTED_AUTHORIZED,budget);
   Need(Manager.PrepareM8Offline(Request,scope,out Preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","CP04_BOOTSTRAP");
   Need(Manager.RetainM8OfflineLaunchToken(Preparation,Request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
    Manager.AcquireM8OfflineJobPipes(Preparation,Request)=="JOB_PIPES_RETAINED_DISPOSABLE"&&
    Manager.AcquireM8OfflineSuspendedProcess(Preparation,Request,null)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&
    Manager.AcquireM8OfflineChildToken(Preparation,Request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","CP04_ACQUISITION");
   Need(Manager.GetType().GetMethod("AuthorizeM8DisposableHandoff",Hidden)!=null,"CP04_MANAGER_ONE_SHOT_AUTHORIZATION_MISSING");
   var record=(ReceiptValue)Call(Manager,"ReadM8DisposableAcquisitionEvidence",Preparation,Request);
   byte[] digest;using(var sha=SHA256.Create())digest=sha.ComputeHash(ReceiptCanonicalJson.Encode(record));
   var shape=(ReceiptValue)typeof(AuthorizationHandoffTests).GetMethod("Build",BindingFlags.Static|BindingFlags.NonPublic)
    .Invoke(null,new object[]{(byte)1,(byte)2,(byte)3,'b'});
   var a=shape.Get("association");
   a=Put(a,"experiment",ReceiptValue.String(Request.Experiment));a=Put(a,"attempt",ReceiptValue.String(Request.Attempt));
   a=Put(a,"sourceId",record.Get("sourceId"));a=Put(a,"recordId",record.Get("recordId"));
   a=Put(a,"budgetMs",ReceiptValue.UInt((uint)budget));
   a=Put(a,"acquisitionReceiptSha256",ReceiptValue.String(BitConverter.ToString(digest).Replace("-","").ToLowerInvariant()));
   byte[] context=OperationProtocolV2.ComputeContextDigest(Request.Scenario,a.Get("installation").AsString(),Request.Experiment,
    Request.Attempt,a.Get("controllerRun").AsString(),(uint)budget,Hex(a.Get("workerSha256").AsString()),
    Hex(a.Get("fixtureReceiptSha256").AsString()),digest,Convert.FromBase64String(a.Get("nonce").AsString()));
   a=Put(a,"v2ContextDigest",ReceiptValue.String(BitConverter.ToString(context).Replace("-","").ToLowerInvariant()));
   var clock=(ReceiptValue)Call(Manager,"ReadM8DisposableAuthorizationClock",Preparation,Request);
   Payload=UntrustedAuthorizationHandoff.FromUntrustedValue(Put(Put(Put(shape,"association",a),"child",record.Get("child")),"clock",clock));
  }
  internal byte[] Authorize(UntrustedAuthorizationHandoff value=null){
   return (byte[])Call(Manager,"AuthorizeM8DisposableHandoff",Preparation,Request,value??Payload,Signer.Key,Signer.ExportParameters(false));
  }
  internal string State {get{return (string)Preparation.GetType().GetField("authorizationState",Hidden).GetValue(Preparation);}}
  public void Dispose(){
   var before=(ReceiptValue)Call(Manager,"ReadM8DisposableAuthorizationOutcome",Preparation,Request);
   if(Manager.OwnsM8Preparation(Preparation,Request))
    Need(Manager.ReconcileM8Preparation(Preparation,5000),"CP04_CLEANUP");
   var a=Manager.ReadM8Accounting(Preparation,Request);
   Need(a.PoolBytes==16384&&a.RetainedEvidenceBytes==16384&&!Manager.ReconcileM8Preparation(Preparation,5000),"CP04_DOUBLE_RELEASE");
   Need(Manager.ReadM8Accounting(Preparation,Request).PoolBytes==a.PoolBytes,"CP04_ACCOUNTING_CHANGED");
   var after=(ReceiptValue)Call(Manager,"ReadM8DisposableAuthorizationOutcome",Preparation,Request);
   Need(ReceiptCanonicalJson.Encode(before).SequenceEqual(ReceiptCanonicalJson.Encode(after)),"CP04_OUTCOME_LOST_DURING_CLEANUP");
   Console.WriteLine("Cleanup state={0} pool={1} evidence={2}",State,a.PoolBytes,a.RetainedEvidenceBytes);
   Signer.Dispose();
  }
 }
 public static void Run(byte[] profile){
  using(var f=new Fixture(profile)){
   var copied=new M1Request(f.Request.Experiment,f.Request.Attempt,f.Request.Scenario,f.Request.BudgetMs);
   var foreign=new PhaseAIndependentControl(30000);
   Need(Call(foreign,"AuthorizeM8DisposableHandoff",f.Preparation,f.Request,f.Payload,f.Signer.Key,f.Signer.ExportParameters(false))==null&&
    Call(f.Manager,"AuthorizeM8DisposableHandoff",f.Preparation,copied,f.Payload,f.Signer.Key,f.Signer.ExportParameters(false))==null&&
    f.State=="AVAILABLE","CP04_FOREIGN_OR_COPIED_CONTEXT");
   long charged=f.Manager.ReadM8Accounting(f.Preparation,f.Request).PoolBytes;
   var first=f.Authorize();Need(first!=null&&f.State=="CONSUMED","CP04_FIRST_AUTHORIZATION");
   var outcome=(ReceiptValue)Call(f.Manager,"ReadM8DisposableAuthorizationOutcome",f.Preparation,f.Request);
   Need(ReceiptCanonicalJson.Encode(outcome).Length<=4096&&
    f.Manager.ReadM8Accounting(f.Preparation,f.Request).PoolBytes==charged,"CP04_OUTCOME_ACCOUNTING");
   Need(!f.Preparation.ProductionAuthorityVerified&&!f.Preparation.SetupPermitIssued,"CP04_DISPOSABLE_AUTHORITY_PROMOTED");
   long start=Int64.Parse(outcome.Get("reservedTick").AsString(),CultureInfo.InvariantCulture);
   long finished=Int64.Parse(outcome.Get("finishedTick").AsString(),CultureInfo.InvariantCulture);
   long cutoff=Int64.Parse(f.Payload.Root.Get("clock").Get("effectiveDeadlineTick").AsString(),CultureInfo.InvariantCulture);
   Need(start<=finished&&finished+1<cutoff,"CP04_AMBIGUOUS_RELEASE_BOUNDARY");
   Console.WriteLine("Authorization QPC reserved={0} finished={1} cutoff={2} frequency={3}",start,finished,cutoff,
    f.Payload.Root.Get("clock").Get("frequency").AsString());
   Need(AuthorizationHandoffSignature.VerifyUntrusted(f.Payload,first,f.Signer.ExportParameters(false)),"CP04_SIGNATURE");
   Need(f.Authorize()==null,"CP04_SEQUENTIAL_REPLAY");
   bool oldPathRejected=false;
   try{Call(f.Manager,"SignM8DisposableProvenance",f.Preparation,f.Request,f.Payload,f.Signer.Key);}
   catch(InvalidOperationException){oldPathRejected=true;}
   Need(oldPathRejected,"CP04_CP03_SIGNING_REPLAY");
   var renewed=UntrustedAuthorizationHandoff.FromUntrustedValue(Put(f.Payload.Root,"childChallenge",
    ReceiptValue.String(Convert.ToBase64String(Enumerable.Repeat((byte)17,32).ToArray()))));
   Need(f.Authorize(renewed)==null,"CP04_CHALLENGE_RENEWAL");
  }
  using(var f=new Fixture(profile)){
   byte[] one=null,two=null;
   using(var start=new ManualResetEvent(false)){
    var a=new Thread(()=>{start.WaitOne();one=f.Authorize();});
    var b=new Thread(()=>{start.WaitOne();two=f.Authorize();});
    a.Start();b.Start();start.Set();
    Need(a.Join(6000)&&b.Join(6000)&&(one==null)!=(two==null)&&f.State=="CONSUMED","CP04_CONCURRENT_AUTHORIZATION");
    Console.WriteLine("Concurrent authorization successes={0}",(one==null?0:1)+(two==null?0:1));
   }
  }
  using(var f=new Fixture(profile)){
   var signerField=f.Preparation.GetType().GetField("authorizationSigner",Hidden);
   using(var entered=new ManualResetEvent(false))
   using(var release=new ManualResetEvent(false)){
    signerField.SetValue(f.Preparation,new Func<UntrustedAuthorizationHandoff,CngKey,byte[]>((p,k)=>{
     entered.Set();release.WaitOne();return AuthorizationHandoffSignature.SignDisposable(p,k);
    }));
    byte[] result=null;var t=new Thread(()=>result=f.Authorize());t.Start();
    try{
     Need(entered.WaitOne(3000)&&f.State=="RESERVED","CP04_SIGNING_NOT_RESERVED");
     Need(!f.Manager.ReconcileM8Preparation(f.Preparation,30)&&f.Authorize()==null,"CP04_RECONCILIATION_RACE");
    }finally{release.Set();Need(t.Join(5000),"CP04_SIGNING_STUCK");}
    Need(result!=null&&f.State=="CONSUMED","CP04_RACE_LOST_AUTHORIZATION");
   }
  }
  foreach(string stage in new[]{"sign","verify"}){
   using(var f=new Fixture(profile)){
    bool stageEntered=false;
    Action expire=()=>{
     stageEntered=true;
     long deadline=Int64.Parse(f.Payload.Root.Get("clock").Get("effectiveDeadlineTick").AsString(),CultureInfo.InvariantCulture);
     while(Stopwatch.GetTimestamp()<=deadline+2)Thread.Sleep(1);
    };
    if(stage=="sign")f.Preparation.GetType().GetField("authorizationSigner",Hidden).SetValue(f.Preparation,
     new Func<UntrustedAuthorizationHandoff,CngKey,byte[]>((p,k)=>{var s=AuthorizationHandoffSignature.SignDisposable(p,k);expire();return s;}));
    else f.Preparation.GetType().GetField("authorizationVerifier",Hidden).SetValue(f.Preparation,
     new Func<UntrustedAuthorizationHandoff,byte[],RSAParameters,bool>((p,s,k)=>{expire();return AuthorizationHandoffSignature.VerifyUntrusted(p,s,k);}));
    Need(f.Authorize()==null&&stageEntered&&f.State=="ABORTED"&&f.Authorize()==null,"CP04_LATE_"+stage);
    Console.WriteLine("Expired during {0}, no signature released",stage);
   }
  }
  using(var f=new Fixture(profile)){
   object resources=f.Preparation.GetType().GetField("resourceGate",Hidden).GetValue(f.Preparation);
   object gate=f.Manager.GetType().GetField("gate",Hidden).GetValue(f.Manager);
   var closing=(System.Collections.Generic.HashSet<PhaseAIndependentControl.M8Preparation>)
    f.Manager.GetType().GetField("m8Closing",Hidden).GetValue(f.Manager);
   bool cleaned=false;
   var cleanup=new Thread(()=>cleaned=f.Manager.ReconcileM8Preparation(f.Preparation,5000));
   lock(resources){
    cleanup.Start();
    Need(SpinWait.SpinUntil(()=>{lock(gate)return closing.Contains(f.Preparation);},3000),"CP04_CLEANUP_NOT_RESERVED");
    Need(f.Authorize()==null&&f.State=="ABORTED","CP04_AUTHORIZED_AFTER_CLEANUP_RESERVATION");
   }
   Need(cleanup.Join(6000)&&cleaned,"CP04_RECONCILIATION_DID_NOT_FINISH");
  }
  using(var f=new Fixture(profile)){
   f.Preparation.GetType().GetField("authorizationSigner",Hidden).SetValue(f.Preparation,
    new Func<UntrustedAuthorizationHandoff,CngKey,byte[]>((p,k)=>{throw new InvalidOperationException("AMBIGUOUS_SIGNING");}));
   Need(f.Authorize()==null&&f.State=="ABORTED"&&f.Authorize()==null,"CP04_AMBIGUOUS_REPLAY");
  }
  using(var f=new Fixture(profile)){
   f.Preparation.GetType().GetField("authorizationSigner",Hidden).SetValue(f.Preparation,
    new Func<UntrustedAuthorizationHandoff,CngKey,byte[]>((p,k)=>{
     var signature=AuthorizationHandoffSignature.SignDisposable(p,k);
     long reserved=(long)f.Preparation.GetType().GetField("authorizationReservedTick",Hidden).GetValue(f.Preparation);
     f.Preparation.GetType().GetField("authorizationTimestamp",Hidden).SetValue(f.Preparation,new Func<long>(()=>reserved-10));
     return signature;
    }));
   Need(f.Authorize()==null&&f.State=="ABORTED"&&f.Authorize()==null,"CP04_BACKWARD_TIMESTAMP_RELEASED");
  }
  foreach(bool extended in new[]{false,true}){
   using(var f=new Fixture(profile)){
    var clock=f.Payload.Root.Get("clock");
    long end=Int64.Parse(clock.Get("effectiveDeadlineTick").AsString(),CultureInfo.InvariantCulture);
    var replacement=Put(clock,"effectiveDeadlineTick",Text(extended?end+10:end-10));
    if(extended)replacement=Put(replacement,"reservationTick",Text(Int64.Parse(clock.Get("reservationTick").AsString(),CultureInfo.InvariantCulture)+10));
    var changed=UntrustedAuthorizationHandoff.FromUntrustedValue(Put(f.Payload.Root,"clock",replacement));
    Need(f.Authorize(changed)==null&&f.State=="REJECTED"&&f.Authorize()==null,"CP04_SUBSTITUTED_OR_EXTENDED_DEADLINE");
   }
  }
  foreach(string fault in new[]{"unavailable","frequency","overflow","boundary","renewal"}){
   using(var f=new Fixture(profile)){
    long end=Int64.Parse(f.Payload.Root.Get("clock").Get("effectiveDeadlineTick").AsString(),CultureInfo.InvariantCulture);
    var timestamp=f.Preparation.GetType().GetField("authorizationTimestamp",Hidden);
    if(fault=="unavailable")timestamp.SetValue(f.Preparation,new Func<long>(()=>{throw new InvalidOperationException("QPC_UNAVAILABLE");}));
    else if(fault=="frequency")f.Preparation.GetType().GetField("authorizationFrequencyValue",Hidden).SetValue(f.Preparation,0L);
    else if(fault=="overflow")timestamp.SetValue(f.Preparation,new Func<long>(()=>Int64.MaxValue));
    else if(fault=="boundary")timestamp.SetValue(f.Preparation,new Func<long>(()=>end-1));
    else{
     var original=f.Preparation.GetType().GetField("clock",Hidden).GetValue(f.Preparation);
     Call(f.Preparation,"CaptureAuthorizationDeadline",original,Int64.MaxValue);
    }
    Need(f.Authorize()==null&&f.State=="REJECTED"&&f.Authorize()==null,"CP04_INVALID_CLOCK_"+fault);
    Console.WriteLine("Rejected clock fault={0}",fault);
   }
  }
  Console.WriteLine("PASS CP-04 one-shot authorization, concurrent cleanup, deadline expiry and accounting");
 }
}
