using System;
using System.IO;
using System.Reflection;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.R16A;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C1;
using EtherMemories.PhaseA.R16C3B;
using EtherMemories.PhaseA.M8;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using EtherMemories.PhaseA.M3;
using System.Linq;
public static class M8FixtureIntegrationTests {
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic;
 static readonly List<object> unresolved=new List<object>();
 static void Need(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static ReceiptValue Put(ReceiptValue value,string key,ReceiptValue replacement){var indices=Enumerable.Range(0,value.Count).ToArray();return ReceiptValue.Object(indices.Select(value.Name).ToArray(),indices.Select(i=>value.Name(i)==key?replacement:value.Get(i)).ToArray());}
 static byte[] BindFixtureProfile(byte[] profile,FixedOperationCore core){
  int nodes;var root=ReceiptCanonicalJson.DecodeOwned(profile,out nodes);var scope=root.Get("fixture");var identity=scope.Get("root");var stamp=core.OriginalForM4.Factory.Directories[0].Identity;
  identity=Put(identity,"canonicalPath",ReceiptValue.String(core.Root));identity=Put(identity,"volumeSerial",ReceiptValue.String(stamp.Volume));identity=Put(identity,"fileIndex",ReceiptValue.String(stamp.Index));
  identity=Put(identity,"ownerSid",ReceiptValue.String(new System.Security.AccessControl.RawSecurityDescriptor(Convert.FromBase64String(stamp.Security),0).Owner.Value));
  using(var sha=System.Security.Cryptography.SHA256.Create())identity=Put(identity,"securityDescriptorSha256",ReceiptValue.String(BitConverter.ToString(sha.ComputeHash(Convert.FromBase64String(stamp.Security))).Replace("-","").ToLowerInvariant()));
  return ReceiptCanonicalJson.Encode(Put(root,"fixture",Put(scope,"root",identity)));
 }
 static FixedOperationCore Borrow(FixedOperationCore owner){
  var method=typeof(FixedOperationCore).GetMethod("AttachOriginalFixture",Hidden);
  // Baseline has no borrowed attachment: exercise its actual owning core.
  return method==null?owner:(FixedOperationCore)method.Invoke(null,new object[]{owner});
 }
 static bool Committed(FixedOperationCore owner){
  var method=typeof(FixedOperationCore).GetMethod("HasOriginalCommittedPrecondition",Hidden);
  return method==null?File.Exists(Path.Combine(owner.Root,"protected","committed.bin")):(bool)method.Invoke(owner,null);
 }
 static string BindProvisioner(PhaseAIndependentControl manager,PhaseAIndependentControl.M8Preparation preparation,M1Request request,FixedOperationCore core){
  var method=typeof(PhaseAIndependentControl).GetMethod("BindM8DisposableFixtureProvisioner",Hidden);
  if(method==null)return "PROVISIONER_ASSOCIATION_UNAVAILABLE";
  return (string)method.Invoke(manager,new object[]{preparation,request,core});
 }
 static void Provisioner(string which,byte[] profile){
  var core=FixedOperationCore.CreateDisposable();var scope=M1OfflineScope.Create();
  string sid;using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent())sid=identity.User.Value;
  int nodes;var parsed=ReceiptCanonicalJson.DecodeOwned(BindFixtureProfile(profile,core),out nodes);
  parsed=Put(parsed,"principals",Put(parsed.Get("principals"),"provisioner",ReceiptValue.String(which=="provisioner-wrong-identity"?"S-1-5-18":sid)));
  File.WriteAllBytes(scope.ProfilePath,ReceiptCanonicalJson.Encode(parsed));var claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());
  var manager=new PhaseAIndependentControl(30000);var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_CONTROL_PERMISSIVE,which=="provisioner-deadline"?1000:20000);
  PhaseAIndependentControl.M8Preparation preparation;var prepare=typeof(PhaseAIndependentControl).GetMethod("PrepareM8DisposableProvisionedFixtureExecution",Hidden);
  if(prepare==null)Need(manager.PrepareM8DisposableFixtureExecution(request,scope,claim,core,out preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","CP06_PROVISIONER_PREPARE");
  else{object[] arguments={request,scope,claim,core,null};Need((string)prepare.Invoke(manager,arguments)=="BOOTSTRAP_PARSED_UNVERIFIED","CP06_PROVISIONER_PREPARE");preparation=(PhaseAIndependentControl.M8Preparation)arguments[4];}
  long initial=preparation.ReadAccounting().PoolBytes;
  if(which=="provisioner-deadline"){
   object sync=preparation.executionFixture.Metadata.GetType().GetField("sync",Hidden).GetValue(preparation.executionFixture.Metadata);string timed=null;
   var bindThread=new Thread(()=>{timed=BindProvisioner(manager,preparation,request,core);});
   Monitor.Enter(sync);try{bindThread.Start();Need(bindThread.Join(3000),"CP06_PROVISIONER_DEADLINE_RESTARTED");}
   finally{Monitor.Exit(sync);}
   Need(timed=="TIMEOUT_UNRESOLVED","CP06_PROVISIONER_DEADLINE_UNCLASSIFIED_"+timed);
   Need(!preparation.executionFixture.Ready&&preparation.FixedAdapterAcquisitions==0,"CP06_EXPIRED_PROVISIONER_AUTHORIZED");
   Need(manager.ReconcileM8Preparation(preparation,5000)&&preparation.ReadAccounting().PoolBytes==0,"CP06_EXPIRED_PROVISIONER_CLEANUP");
   Need(core.TryCleanup().Status=="COMPLETE_OFFLINE","CP06_EXPIRED_ORIGINAL_FIXTURE_RETURN");return;
  }
  if(which=="provisioner-unbound"){
   bool rejected=false;try{preparation.executionFixture.Borrow().Execute("READ_CONTROL_PERMISSIVE");}catch(InvalidOperationException){rejected=true;}
   Need(rejected,"CP06_UNBOUND_PROVISIONER_ALLOWED_FIXTURE_OPERATION");
   Need(manager.ReconcileM8Preparation(preparation,5000)&&preparation.ReadAccounting().PoolBytes==0,"CP06_UNBOUND_PROVISIONER_RELEASE");
   Need(core.TryCleanup().Status=="COMPLETE_OFFLINE","CP06_UNBOUND_ORIGINAL_PRODUCER_CLEANUP");return;
  }
  if(which=="provisioner-foreign"){
   var other=new PhaseAIndependentControl(30000);var copied=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);var substitute=FixedOperationCore.CreateDisposable();
   try{Need(BindProvisioner(other,preparation,request,core)=="PROVISIONER_ORIGINAL_ASSOCIATION_REQUIRED"&&
     BindProvisioner(manager,preparation,copied,core)=="PROVISIONER_ORIGINAL_ASSOCIATION_REQUIRED"&&
     BindProvisioner(manager,preparation,request,substitute)=="PROVISIONER_ORIGINAL_ASSOCIATION_REQUIRED","CP06_FOREIGN_PROVISIONER_ASSOCIATION_ACCEPTED");}
   finally{substitute.TryCleanup();}
  }
  Console.WriteLine("PROVISIONER_TEST binding original current-user context; original logical reservation="+initial);
  string bound=BindProvisioner(manager,preparation,request,core);
  Console.WriteLine("PROVISIONER_TEST binding result="+bound);
  if(which=="provisioner-wrong-identity"){
   Need(bound=="PROVISIONER_IDENTITY_MISMATCH","CP06_SUBSTITUTED_PROVISIONER_IDENTITY_ACCEPTED_"+bound);
   Need(preparation.ReadAccounting().PoolBytes==initial,"CP06_FAILED_PROVISIONER_ACQUISITION_UNCHARGED");
   Need(BindProvisioner(manager,preparation,request,core)=="PROVISIONER_BINDING_UNAVAILABLE","CP06_FAILED_PROVISIONER_BINDING_REPLAYED");
   Need(manager.ReconcileM8Preparation(preparation,5000)&&preparation.ReadAccounting().PoolBytes==0,"CP06_FAILED_PROVISIONER_CHECKED_CLOSE");
   Need(core.TryCleanup().Status=="COMPLETE_OFFLINE","CP06_FAILED_PROVISIONER_SOURCE_CLEANUP");return;
  }
  Need(bound=="DISPOSABLE_PROVISIONER_BOUND_UNVERIFIED_PROTECTION","CP06_ORIGINAL_PROVISIONER_NOT_BOUND_"+bound);
  Need(manager.ValidateM8OriginalToken(preparation,request),"CP06_PROVISIONER_SUBSTITUTED_ORIGINAL_CALLER_TOKEN");
  Need(preparation.ReadAccounting().PoolBytes==initial&&preparation.ReadAccounting().OwnedBytes==initial,"CP06_PROVISIONER_DOUBLE_CHARGED");
  Need(BindProvisioner(manager,preparation,request,core)=="PROVISIONER_BINDING_UNAVAILABLE","CP06_PROVISIONER_REPLACEMENT_ACCEPTED");
  var fixture=preparation.executionFixture;
  if(which=="provisioner-unconfirmed-start"){
   // Modeled unresolved helper-start state. No native startup failure claimed.
   fixture.GetType().GetField("provisionerThread",Hidden).SetValue(fixture,new Thread(()=>{}));
   bool threw=false,closed=false;try{closed=manager.ReconcileM8Preparation(preparation,150);}catch(ThreadStateException){threw=true;}
   Need(!threw&&!closed&&preparation.ReadAccounting().PoolBytes==initial,"CP06_UNCONFIRMED_PROVISIONER_START_NOT_RETAINED");
   Need(!fixture.Ready&&!manager.ReconcileM8Preparation(preparation,150)&&preparation.ReadAccounting().PoolBytes==initial,"CP06_UNCONFIRMED_PROVISIONER_START_REAUTHORIZED");
   unresolved.Add(manager);Console.WriteLine("MODELED unconfirmed helper-start state; original tokens/fixture/accounting retained="+initial+" root="+core.Root);return;
  }
  if(which=="provisioner-delete-deferred"||which=="provisioner-close-deferred"){
   int closes=0;bool actualCloseFailure=false;int delayAt=which=="provisioner-delete-deferred"?1:2;
   fixture.GetType().GetField("provisionerCloseNative",Hidden).SetValue(fixture,new Func<IntPtr,bool>(handle=>{
    bool closed=M1AuthorityLease.CloseM8Native(handle);if(!closed)actualCloseFailure=true;
    int count=Interlocked.Increment(ref closes);if(count==delayAt)Thread.Sleep(250);return closed;
   }));
   Need(!manager.ReconcileM8Preparation(preparation,150)&&!Directory.Exists(core.Root)&&preparation.ReadAccounting().PoolBytes==initial,"CP06_CONFIRMED_DELETION_TIMEOUT_NOT_RETAINED");
   Need(!fixture.Ready,"CP06_CLEANING_PROVISIONER_REMAINED_ELIGIBLE");
   Need(manager.ReconcileM8Preparation(preparation,5000)&&preparation.ReadAccounting().PoolBytes==0,"CP06_DEFERRED_PROVISIONER_CLOSURE_CANNOT_RESUME");
   Need(!actualCloseFailure&&closes==3&&!manager.ReconcileM8Preparation(preparation,5000)&&closes==3,"CP06_CONFIRMED_PROVISIONER_CLOSE_RETRIED");
   Console.WriteLine("INJECTED deadline after actual successful deletion/close; subsequent bounded reconciliation completes; real native closes="+closes+" logical="+initial+" -> 0");return;
  }
  if(which=="provisioner-token-substitution"){
   var tokens=(Microsoft.Win32.SafeHandles.SafeFileHandle[])fixture.GetType().GetField("provisionerTokens",Hidden).GetValue(fixture);var retained=tokens[1];
   // Inject the REAL original token in place of its distinct derived token.
   // No token is invented or reopened by PID; neither native handle is closed.
   tokens[1]=tokens[0];bool rejected=false;
   try{fixture.Borrow().Execute("READ_CONTROL_PERMISSIVE");}catch(InvalidOperationException){rejected=true;}finally{tokens[1]=retained;}
   Need(rejected&&!fixture.Ready,"CP06_SUBSTITUTED_OR_RESTORED_PROVISIONER_REAUTHORIZED");
   Need(!manager.ReconcileM8Preparation(preparation,5000)&&preparation.ReadAccounting().PoolBytes==initial&&Directory.Exists(core.Root),"CP06_SUBSTITUTED_PROVISIONER_EVIDENCE_RELEASED");
   unresolved.Add(manager);Console.WriteLine("INJECTED actual-token substitution rejected; original resources/accounting retained="+initial+" root="+core.Root);return;
  }
  if(which=="provisioner-actor-rejection"){
   var tokens=(Microsoft.Win32.SafeHandles.SafeFileHandle[])fixture.GetType().GetField("provisionerTokens",Hidden).GetValue(fixture);bool rejected=false;
   try{fixture.RequireSeparateProvisioner(tokens[0],tokens[0]);}catch(InvalidOperationException){rejected=true;}
   Need(rejected&&preparation.FixedAdapterAcquisitions==0,"CP06_PROVISIONER_AUTHORITY_ACCEPTED_AS_ACTOR");
  }
  if(which=="provisioner-active"){
   object sync=fixture.Metadata.GetType().GetField("sync",Hidden).GetValue(fixture.Metadata);var clock=Stopwatch.StartNew();
   Monitor.Enter(sync);try{
    fixture.ObserveAfter(clock,100);
    Need(!manager.ReconcileM8Preparation(preparation,150)&&preparation.ReadAccounting().PoolBytes==initial,"CP06_ACTIVE_PROVISIONER_RESOURCES_CLOSED");
    var tokens=(Microsoft.Win32.SafeHandles.SafeFileHandle[])fixture.GetType().GetField("provisionerTokens",Hidden).GetValue(fixture);
    Need(!tokens[0].IsClosed&&!tokens[1].IsClosed,"CP06_ACTIVE_PROVISIONER_TOKEN_CLOSED");
   }finally{Monitor.Exit(sync);}
   Need(!manager.ReconcileM8Preparation(preparation,5000)&&preparation.ReadAccounting().PoolBytes==initial,"CP06_EXPIRED_OBSERVATION_ERASED");
   unresolved.Add(manager);Console.WriteLine("ACTUAL active context defers closure; expired original observation retained="+initial+" root="+core.Root);return;
  }
  if(which=="provisioner-uncertain-close"){
   int calls=0;fixture.GetType().GetField("provisionerCloseNative",Hidden).SetValue(fixture,new Func<IntPtr,bool>(handle=>{calls++;return false;}));
   Need(!manager.ReconcileM8Preparation(preparation,5000)&&calls>0,"CP06_PROVISIONER_CLOSE_UNCERTAINTY_RELEASED");int attempted=calls;
   Need(!manager.ReconcileM8Preparation(preparation,5000)&&calls==attempted&&preparation.ReadAccounting().PoolBytes==initial,"CP06_PROVISIONER_CLOSE_RETRIED_OR_UNCHARGED");
   unresolved.Add(manager);Console.WriteLine("INJECTED provisioner uncertain close calls="+calls+" retainedLogical="+initial);return;
  }
  var actual=fixture.Borrow().Execute("READ_CONTROL_PERMISSIVE");Need(actual.Stages.Started&&actual.Observed=="ALLOWED","CP06_BOUND_PROVISIONER_OPERATION");fixture.ObserveAfter();
  Need(manager.ValidateM8OriginalToken(preparation,request),"CP06_PROVISIONER_CHANGED_CALLER_AFTER_OBSERVATION");
  Need(fixture.Before.Complete&&fixture.After.Complete,"CP06_PROVISIONER_INDEPENDENT_OBSERVATION");
  Need(!preparation.ProductionAuthorityVerified&&!preparation.SetupPermitIssued,"CP06_PROVISIONER_PROMOTED_PRODUCTION_AUTHORITY");
  Need(manager.ReconcileM8Preparation(preparation,5000)&&!Directory.Exists(core.Root)&&preparation.ReadAccounting().PoolBytes==0,"CP06_PROVISIONER_CLEANUP_OR_ACCOUNTING");
  Need(BindProvisioner(manager,preparation,request,core)=="PROVISIONER_ORIGINAL_ASSOCIATION_REQUIRED"&&!manager.ReconcileM8Preparation(preparation,5000),"CP06_RECONCILED_PROVISIONER_REUSED");
  Console.WriteLine("PASS actual disposable same-user provisioner token/context, observation and checked closure; NO elevated/protected fixture claim; logical="+initial+" -> 0");
 }
 public static void Run(string which,byte[] profile){
  if(which.StartsWith("provisioner-",StringComparison.Ordinal)){Provisioner(which,profile);return;}
  if(which=="policy-order"){
   bool sealedBeforeCapture=false;FixedOperationCore core=null;
   var method=typeof(FixedOperationCore).GetMethod("CreateDisposableForFixtureManager",Hidden);
   if(method==null)core=FixedOperationCore.CreateDisposable();
   else core=(FixedOperationCore)method.Invoke(null,new object[]{new Action<FixedOperationCore>(created=>{Need(created.OriginalForM4==null,"CP06_ORIGIN_CAPTURED_BEFORE_FIXTURE_POLICY");sealedBeforeCapture=true;})});
   try{Need(sealedBeforeCapture&&core.OriginalForM4!=null&&core.OriginalForM4.Factory.Complete,"CP06_FIXTURE_POLICY_NOT_APPLIED_BEFORE_ORIGIN");}
   finally{core.TryCleanup();}
  }else if(which=="attachment"){
   var owner=FixedOperationCore.CreateDisposable();try{
    var view=Borrow(owner);var result=view.TryCleanup();
    Need(Directory.Exists(owner.Root)&&result.Status=="DEFERRED_TO_ORIGINAL_FIXTURE_OWNER","CP06_BORROWER_DELETED_ORIGINAL_FIXTURE");
    Need(view.FixtureId==owner.FixtureId,"CP06_ATTACHMENT_ORIGINAL_FIXTURE_SUBSTITUTED");
   }finally{Need(owner.TryCleanup().Status=="COMPLETE_OFFLINE","CP06_ORIGINAL_FIXTURE_CLEANUP");}
  }else if(which=="read"){
   var owner=FixedOperationCore.CreateDisposable();try{
    var view=Borrow(owner);var path=Path.Combine(owner.Root,"protected","original.bin");
    using(var held=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
     var result=view.Execute("READ_PROTECTED_DENIED");
     Need(result.Stages.Started&&result.Stages.Completed&&result.Stages.OperationError=="IO_ERROR"&&result.Stages.OperationNativeError==32&&result.BytesRead==0,
      "CP06_OBSERVATION_FAILURE_PREVENTED_ORIGINAL_READ");
     Need(result.ObservationError=="OBSERVATION_UNVERIFIED","CP06_OBSERVATION_FAILURE_ERASED");
    }
   }finally{Need(owner.TryCleanup().Status=="COMPLETE_OFFLINE","CP06_READ_FIXTURE_CLEANUP");}
  }else if(which=="committed"){
   var owner=FixedOperationCore.CreateDisposable();try{
    string path=Path.Combine(owner.Root,"protected","committed.bin");File.WriteAllBytes(path,new byte[]{65});
    Need(!Committed(owner),"CP06_UNATTRIBUTED_COMMITTED_SEED_ACCEPTED");File.Delete(path);
    var created=owner.Execute("CREATE_COMMITTED_AUTHORIZED");
    Need(created.Observed=="ALLOWED"&&Committed(owner),"CP06_ORIGINAL_COMMITTED_OPERATION_NOT_RETAINED");
    var time=File.GetCreationTimeUtc(path);File.Delete(path);File.WriteAllBytes(path,new byte[]{65});File.SetCreationTimeUtc(path,time);
    Need(!Committed(owner),"CP06_SUBSTITUTED_COMMITTED_OBJECT_ACCEPTED");
   }finally{Need(owner.TryCleanup().Status=="COMPLETE_OFFLINE","CP06_COMMITTED_FIXTURE_CLEANUP");}
  }else if(which=="capacity"){
   var core=FixedOperationCore.CreateDisposable();var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,BindFixtureProfile(profile,core));
   var claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());var manager=new PhaseAIndependentControl(30000);var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_CONTROL_PERMISSIVE,20000);
   var pool=(M3OfflineAccounting)typeof(PhaseAIndependentControl).GetField("m8PreparationAccounting",Hidden).GetValue(manager);
   using(var held=pool.BeginEvidenceWork(M3OfflineAccounting.CapacityBytes,new object())){
    PhaseAIndependentControl.M8Preparation preparation;string result=manager.PrepareM8DisposableFixtureExecution(request,scope,claim,core,out preparation);
    Need(result!="BOOTSTRAP_PARSED_UNVERIFIED"&&preparation.executionFixture==null&&!core.FixtureCleanupReserved&&preparation.FixedAdapterAcquisitions==0,"CP06_CAPACITY_DENIAL_ACQUIRED_FIXTURE_OR_PROCESS");
    Need(manager.ReconcileM8Preparation(preparation,5000)&&pool.Snapshot().ChargedBytes==M3OfflineAccounting.CapacityBytes,"CP06_CAPACITY_DENIAL_RELEASED_FOREIGN_RESERVATION");held.Complete(0);
   }
   Need(pool.Snapshot().ChargedBytes==0&&core.TryCleanup().Status=="COMPLETE_OFFLINE","CP06_CAPACITY_SOURCE_NOT_PRESERVED");
  }else if(which=="cleanup"||which=="concurrent"||which=="deferred"||which=="uncertain-close"||which=="foreign"){
   var core=FixedOperationCore.CreateDisposable();var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,BindFixtureProfile(profile,core));
   var claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());var manager=new PhaseAIndependentControl(30000);
   var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_CONTROL_PERMISSIVE,20000);
   PhaseAIndependentControl.M8Preparation preparation;string status;
   var method=typeof(PhaseAIndependentControl).GetMethod("PrepareM8DisposableFixtureExecution",Hidden);
   if(method==null)status=manager.PrepareM8DisposableExecution(request,scope,claim,out preparation);
   else {object[] args={request,scope,claim,core,null};status=(string)method.Invoke(manager,args);preparation=(PhaseAIndependentControl.M8Preparation)args[4];}
   try{
    Need(status=="BOOTSTRAP_PARSED_UNVERIFIED","CP06_FIXTURE_PREPARATION_FAILED_"+status);
    Need(preparation.ReadAccounting().PoolBytes==preparation.ReadAccounting().OwnedBytes,"CP06_FIXTURE_ACCOUNTING_CONSERVATION");
    long live=preparation.ReadAccounting().PoolBytes;Console.WriteLine("logicalBefore="+live);
    if(which=="foreign"){
     var other=new PhaseAIndependentControl(30000);PhaseAIndependentControl.M8Preparation denied;
     Need(other.PrepareM8DisposableFixtureExecution(request,scope,claim,core,out denied)=="FIXTURE_OWNERSHIP_UNAVAILABLE"&&denied==null,"CP06_FOREIGN_MANAGER_TOOK_FIXTURE");
     Need(!other.ReconcileM8Preparation(preparation,5000)&&Directory.Exists(core.Root),"CP06_FOREIGN_MANAGER_CLOSED_FIXTURE");
     var copied=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);bool copiedRejected=false;
     try{manager.RunM8DisposableFixedWorker(preparation,copied,"unused",null,new System.Security.Cryptography.RSAParameters(),"none");}catch(InvalidOperationException){copiedRejected=true;}
     Need(copiedRejected&&preparation.FixedAdapterAcquisitions==0,"CP06_COPIED_REQUEST_ACQUIRED_NATIVE_OWNER");
    }
    if(which=="uncertain-close"){
     int calls=0;preparation.executionFixture.Metadata.GetType().GetField("closeNative",Hidden).SetValue(preparation.executionFixture.Metadata,new Func<IntPtr,bool>(handle=>{calls++;return false;}));
     Need(!manager.ReconcileM8Preparation(preparation,5000)&&calls>0&&preparation.ReadAccounting().PoolBytes==live,"CP06_UNCERTAIN_FIXTURE_CLOSE_RELEASED");int attempted=calls;
     Need(!manager.ReconcileM8Preparation(preparation,5000)&&calls==attempted&&preparation.ReadAccounting().PoolBytes==live,"CP06_FAILED_NATIVE_CLOSE_RETRIED");
     unresolved.Add(manager);Console.WriteLine("INJECTED closeUncertain calls="+calls+" retainedLogical="+live);return;
    }
    if(which=="deferred"){
     object sync=preparation.executionFixture.Metadata.GetType().GetField("sync",Hidden).GetValue(preparation.executionFixture.Metadata);bool result=true;var thread=new Thread(()=>{result=manager.ReconcileM8Preparation(preparation,150);});
     Monitor.Enter(sync);try{thread.Start();Need(thread.Join(3000)&&!result&&preparation.ReadAccounting().PoolBytes==live,"CP06_ACTIVE_FIXTURE_USE_NOT_DEFERRED");}finally{Monitor.Exit(sync);}
    }
    if(which=="concurrent"){
     bool first=false,second=false;var one=new Thread(()=>{first=manager.ReconcileM8Preparation(preparation,5000);});var two=new Thread(()=>{second=manager.ReconcileM8Preparation(preparation,5000);});one.Start();two.Start();
     Need(one.Join(6000)&&two.Join(6000)&&first!=second,"CP06_CONCURRENT_FIXTURE_RELEASE_NOT_EXCLUSIVE");
    }else
    Need(manager.ReconcileM8Preparation(preparation,5000),"CP06_FIXTURE_RECONCILIATION_UNVERIFIED");
    Need(!Directory.Exists(core.Root),"CP06_MANAGER_DID_NOT_RECONCILE_ORIGINAL_FIXTURE");
    long charge=preparation.ReadAccounting().PoolBytes;
    Console.WriteLine("logicalAfter="+charge);
    Need(!manager.ReconcileM8Preparation(preparation,5000)&&preparation.ReadAccounting().PoolBytes==charge,"CP06_FIXTURE_DOUBLE_RELEASE");
   }finally{if(Directory.Exists(core.Root))core.TryCleanup();}
  }else if(which=="manager-observations"){
   foreach(var scenario in new[]{Scenario.READ_CONTROL_PERMISSIVE,Scenario.OVERWRITE_CONTROL_PERMISSIVE,Scenario.CREATE_CONTROL_PROBE,Scenario.DELETE_CONTROL_PERMISSIVE,Scenario.RENAME_CONTROL_PERMISSIVE}){
    var core=FixedOperationCore.CreateDisposable();var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,BindFixtureProfile(profile,core));var claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());
    var manager=new PhaseAIndependentControl(30000);var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),scenario,20000);PhaseAIndependentControl.M8Preparation preparation;
    Need(manager.PrepareM8DisposableFixtureExecution(request,scope,claim,core,out preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","CP06_OBSERVER_PREPARATION");
    var fixture=preparation.executionFixture;var result=fixture.Borrow().Execute(scenario.ToString());fixture.ObserveAfter();
    // Modeled v2 association around REAL filesystem IO. No child/signature,
    // native acquisition provenance or dispatch authorization is fabricated.
    var wire=new WireRequest(scenario,Guid.NewGuid().ToString("N"),request.Experiment,request.Attempt,Guid.NewGuid().ToString("N"),Enumerable.Repeat((byte)1,32).ToArray(),(uint)request.BudgetMs);
    var mapped=OfflineCoreResultAdapter.Map(result,new ResponseExpectation(wire,4096,false),core.FixtureId);
    Need(!mapped.AuthorizationVerified&&manager.ReconcileM8Preparation(preparation,5000),"CP06_OBSERVATION_CLEANUP");
    Need(fixture.AcceptsOriginalResult(mapped.OperationResult),"CP06_ORIGINAL_OPERATION_NOT_CORROBORATED_"+scenario);
    if(scenario==Scenario.READ_CONTROL_PERMISSIVE){var bad=new WireResult(wire,Outcome.ALLOWED,Reason.NONE,0,mapped.OperationResult.ByteCount,Enumerable.Repeat((byte)2,32).ToArray(),mapped.OperationResult.Facts);Need(!fixture.AcceptsOriginalResult(bad),"CP06_SUBSTITUTED_READ_DIGEST_ACCEPTED");}
    Need(preparation.ReadAccounting().PoolBytes==0,"CP06_MODEL_OPERATION_CHARGE_LEAK");
   }
   Console.WriteLine("MODELED typed associations; actual original-owner before/after observations and checked cleanup; no native child execution");
  }else if(which=="binding"||which=="attached-operations"){
   string[] scenarios=which=="binding"?new[]{"READ_CONTROL_PERMISSIVE"}:new[]{"READ_CONTROL_PERMISSIVE","OVERWRITE_CONTROL_PERMISSIVE","CREATE_CONTROL_PROBE","DELETE_CONTROL_PERMISSIVE","RENAME_CONTROL_PERMISSIVE"};
   foreach(string scenario in scenarios){
    var owner=FixedOperationCore.CreateDisposable();var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,BindFixtureProfile(profile,owner));
    var metadata=new M8FixtureMetadata();
    try{
     metadata.Open(scope.ProfilePath);var digest=M8FixtureMetadata.Digest(metadata.SetupBytes());
     metadata.RequireSignedBinding(metadata.ProfileSha256,digest);
     bool rejected=false;try{metadata.RequireSignedBinding(metadata.ProfileSha256,new string('0',64));}catch(InvalidOperationException){rejected=true;}
     Need(rejected,"CP06_SUBSTITUTED_FIXTURE_DIGEST_ACCEPTED");
     rejected=false;try{metadata.RequireSignedBinding(new string('0',64),digest);}catch(InvalidOperationException){rejected=true;}
     Need(rejected,"CP06_SUBSTITUTED_PROFILE_DIGEST_ACCEPTED");
     var core=metadata.Borrow();var result=core.Execute(scenario);
     Need(result.Observed=="ALLOWED"&&result.Stages.Started&&result.Stages.Completed,"CP06_ATTACHED_OPERATION_FAILED_"+scenario+":"+result.Error);
     Need(core.TryCleanup().Status=="DEFERRED_TO_ORIGINAL_FIXTURE_OWNER","CP06_ATTACHED_WORKER_CLEANUP_NOT_DEFERRED");
    }finally{Need(metadata.Reconcile(Stopwatch.StartNew(),5000),"CP06_METADATA_CHECKED_CLOSE");Need(owner.TryCleanup().Status=="COMPLETE_OFFLINE","CP06_ATTACHED_OWNER_CLEANUP");}
   }
  }else throw new ArgumentException("FIXTURE_TEST_CASE");
  Console.WriteLine("PASS CP-06 fixture gate="+which+"; disposable filesystem behavior only; no protected-token or production authority claim");
 }
}
