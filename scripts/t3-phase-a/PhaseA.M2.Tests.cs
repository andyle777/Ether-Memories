using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using EtherMemories.PhaseA.R16A;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;
using EtherMemories.PhaseA.M1;
namespace EtherMemories.PhaseA.M2 {
 public static class M2Tests {
  static int passed,failed,assertions,captures;static string evidenceDirectory;static readonly List<string> fixtures=new List<string>();
  public static void SetEvidenceDirectory(string path){evidenceDirectory=Path.GetFullPath(path);Directory.CreateDirectory(evidenceDirectory);}
  static string J(string value){return "\""+(value??"").Replace("\\","\\\\").Replace("\"","\\\"")+"\"";}static string B(bool value){return value?"true":"false";}
  static void Record(Context c,string name,byte[] published){
   if(evidenceDirectory==null)return;string folder=Path.Combine(evidenceDirectory,(++captures).ToString("D3")+"-"+name);Directory.CreateDirectory(folder);var r=c.Manager.ReadM2Observation(c.Invocation);File.WriteAllBytes(Path.Combine(folder,"request.bin"),c.Invocation.RequestFrame);File.WriteAllBytes(Path.Combine(folder,"fixture-receipt.json"),c.Invocation.Data.Fixture.CanonicalBytes);File.WriteAllBytes(Path.Combine(folder,"acquisition-receipt.json"),c.Invocation.Data.Acquisition.CanonicalBytes);File.WriteAllBytes(Path.Combine(folder,"claim.v1"),c.Claim);
   if(r!=null&&r.Mapped!=null&&r.Mapped.Frame!=null)File.WriteAllBytes(Path.Combine(folder,"diagnostic-wire-result.bin"),r.Mapped.Frame);if(published!=null)File.WriteAllBytes(Path.Combine(folder,"published-result.bin"),published);
   if(r==null)return;var o=r.Stages;string json="{\"classification\":\"OFFLINE_ORIGINAL_INVOCATION_NOT_PRODUCTION\",\"scenario\":"+J(o.ScenarioId)+",\"operation\":"+J(o.Operation)+",\"target\":"+J(o.TargetRelative)+",\"expected\":"+J(r.Expected)+",\"observed\":"+J(r.LegacyObserved)+",\"error\":"+J(r.LegacyError)+",\"postObservationError\":"+J(r.PostObservationError)+",\"nativeError\":"+r.NativeError+",\"bytesRead\":"+r.BytesRead+",\"bytesWrittenAggregate\":"+r.BytesWritten+",\"mapping\":"+J(r.MappingDisposition)+",\"byteCountComplete\":"+(r.Mapped==null?"null":B(r.Mapped.ByteCountComplete))+",\"started\":"+B(o.Started)+",\"completed\":"+B(o.Completed)+",\"readFinished\":"+B(o.ReadFinished)+",\"readDigestReturned\":"+B(o.ReadDigestReturned)+",\"readDigest\":"+J(o.ReadDigest)+",\"writeInvoked\":"+B(o.WriteInvoked)+",\"writeReturned\":"+B(o.WriteReturned)+",\"flushReturned\":"+B(o.FlushReturned)+",\"closeReturned\":"+B(o.CloseReturned)+",\"operationError\":"+J(o.OperationError)+",\"closeError\":"+J(o.CloseError)+",\"derivedError\":"+J(o.DerivedObservationError)+",\"beforeComplete\":"+B(r.Before.Complete)+",\"afterComplete\":"+B(r.After.Complete)+",\"publishedFrame\":"+B(published!=null)+",\"productionAuthorization\":false}";File.WriteAllText(Path.Combine(folder,"observation.json"),json,new UTF8Encoding(false));
  }
  static string Id(char c){return new string(c,32);}static ReceiptValue S(string s){return ReceiptValue.String(s);}static ReceiptValue N(){return ReceiptValue.Null;}
  static ReceiptValue O(string fields,params ReceiptValue[] v){return ReceiptValue.Object(fields.Split(','),v);}static ReceiptValue U(){return O("state,value,win32Error,reason",S("UNAVAILABLE"),N(),N(),S("NOT_OBSERVED"));}
  static ReceiptValue Dir(){return O("presence,identity,securityDescriptor",U(),U(),U());}
  static readonly string[] Inventory={"protected/original.bin","protected/committed.bin","protected/rejected.bin","protected/original.bin.renamed","control/original.bin","protected/witness-authorized.bin","control/witness-permissive.bin","control/original.bin.renamed"};
  static ReceiptValue Token(bool child){string names="sid,primary,admin,elevated,standard,tokenId,authenticationId,modifiedId";return child?O("pid,createdAtUtc,"+names,Enumerable.Range(0,10).Select(i=>U()).ToArray()):O(names,Enumerable.Range(0,8).Select(i=>U()).ToArray());}
  static ReceiptValue Receipt(string schema,ReceiptValue assoc,ReceiptValue facts){return O("schema,receiptId,managerEpoch,association,clock,observationState,facts",S(schema),S(Id('1')),S(Id('2')),assoc,O("domainId,frequency,reservationTick,observationStartTick,observationEndTick,effectiveDeadlineTick",S(Id('3')),S("10000000"),S("100"),N(),N(),S("1000")),S("FAILED"),facts);}
  static M2OfflineData Data(M1PrelaunchBinding b,M2FixedWorker worker){
   string workerHash=new string('8',64);var assoc=O("installation,hostBindingId,experiment,attempt,controllerRun,sessionId,reservationId,scenario,workerSha256,authoritySha256",S(b.Installation),S(b.Lease.HostBindingId),S(b.Request.Experiment),S(b.Request.Attempt),S(b.RunId),S(Id('4')),S(Id('5')),S(b.Request.Scenario.ToString()),S(workerHash),S(b.Lease.AuthoritySha256));
   var entries=Inventory.Select(x=>O("logicalName,presence,identity,length,verificationReadDigest,securityDescriptor",S(x),U(),U(),U(),U(),U())).ToArray();
   var fixture=Receipt(OfflineReceiptFormats.FixtureSchema,assoc,O("rootPath,rootDirectory,protectedDirectory,controlDirectory,entries",S(worker.Fixture.Root),Dir(),Dir(),Dir(),ReceiptValue.Array(entries)));
   bool broker=new[]{1,2,3,10,12}.Contains((int)b.Request.Scenario);
   var acq=Receipt(OfflineReceiptFormats.AcquisitionSchema,assoc,O("phase,role,expectedAccountSid,ownerRef,launcherRef,tokenOwnerRef,jobOwnerRef,requestedCreationFlags,resumeInvoked,childIdentity,launchTokenBefore,launchTokenAfter,childTokenFirst,childTokenSecond,childTokenFinal,contained",S("PRE_DISPATCH"),S(broker?"broker":"legacy"),S("S-1-5-18"),S(Id('a')),S(Id('b')),S(Id('c')),S(Id('d')),U(),U(),O("pid,createdAtUtc",U(),U()),Token(false),Token(false),Token(true),Token(true),Token(true),U()));
   return new M2OfflineData(Enumerable.Repeat((byte)0x88,32).ToArray(),OfflineReceiptFormats.FromUntrustedValue(fixture),OfflineReceiptFormats.FromUntrustedValue(acq),4096,false);
  }
  static void Need(bool ok,string reason){assertions++;if(!ok)throw new Exception(reason);}static void Reject(Action a){bool denied=false;try{a();}catch(ArgumentException){denied=true;}catch(InvalidOperationException){denied=true;}Need(denied,"invalid operation accepted");}
  static void Test(string name,Action body){try{body();passed++;Console.WriteLine("PASS "+name);}catch(Exception e){failed++;Console.WriteLine("FAIL "+name+": "+e);}}
  static object Clone(object o){return typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,null);}
  static Hashtable Config(object worker){return new Hashtable{{"schema","phasea.m2.disposable.transport.v1"},{"executionMode","FIXED_OPERATION_V2_OFFLINE"},{"protocolVersion",2},{"source","DISPOSABLE_SAME_USER"},{"worker",worker}};}
  public static void ConfigurationCase(){using(var worker=M2FixedWorker.CreateDisposable()){var fields=new Hashtable(StringComparer.OrdinalIgnoreCase);foreach(DictionaryEntry entry in Config(worker.Descriptor))fields.Add(entry.Key,entry.Value);fields.Remove("schema");fields.Add("Schema","phasea.m2.disposable.transport.v1");Reject(()=>M2OfflineConfiguration.Parse(fields));}Console.WriteLine("PASS exact offline configuration key spelling");}
  sealed class Context {
   internal M1OfflineScope Scope;internal M1Request Request;internal M1Preparation Preparation;internal PhaseAIndependentControl Manager;internal M2FixedWorker Worker;internal M2OfflineInvocation Invocation;internal long OriginalDeadline;internal byte[] Claim;
   internal Context(Scenario scenario,int budget=10000){
    Scope=M1OfflineScope.Create();fixtures.Add(Scope.Id);var stamp=M1Native.Inspect(Scope.StorePath,true);
    string record="{\"schema\":\"phasea.installation-authority.v1\",\"deploymentScope\":\"SINGLE_HOST_LOCAL_WINDOWS\",\"hostBindingId\":\""+Id('d')+"\",\"expectedInstallationId\":\""+Id('a')+"\",\"storeBinding\":{\"canonicalRoot\":\""+Scope.StorePath.Replace("\\","\\\\")+"\",\"volumeSerial\":\""+stamp.Volume+"\",\"fileIndex\":\""+stamp.Index+"\"},\"provisionerSid\":\"S-1-5-18\"}";
    byte[] authority=new UTF8Encoding(false,true).GetBytes(record);File.WriteAllBytes(Scope.ProfilePath,authority);File.WriteAllBytes(Scope.AuthorityPath,authority);File.WriteAllBytes(Scope.MetadataPath,Encoding.ASCII.GetBytes(Id('a')+"\n"));
    Request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),scenario,budget);Manager=new PhaseAIndependentControl(30000);Preparation=new M1Preparation(Scope,Request);Need(Manager.PrepareM1Offline(Request,Preparation)=="WORKER_COMPLETE_CLEANUP_UNVERIFIED"&&Preparation.Binding!=null,"M1 preparation failed: "+Preparation.Status);Need(Manager.WaitForFixedProcessWorker(Preparation,5000),"M1 thread not exited");
    Claim=File.ReadAllBytes(Preparation.Binding.ClaimPath);OriginalDeadline=Manager.DeadlineTimestamp;Worker=M2FixedWorker.CreateDisposable();
    if(scenario==Scenario.READ_COMMITTED_AUTHORIZED)Need(Worker.Fixture.Execute("CREATE_COMMITTED_AUTHORIZED").Observed=="ALLOWED","test prerequisite failed");
   }
   internal void Open(){Invocation=Manager.OpenM2Offline(Preparation.Binding,Request,Preparation,Preparation.Binding.RunId,M2OfflineConfiguration.Parse(Config(Worker.Descriptor)),Data(Preparation.Binding,Worker));}
   internal string Run(){var frame=Invocation.RequestFrame;Manager.FeedM2Offline(Invocation,frame,0,7);Manager.FeedM2Offline(Invocation,frame,7,frame.Length-7);return Manager.RunM2Offline(Invocation);}
   internal void Close(){Need(Manager.ReconcileM2Offline(Invocation,5000),"M2 resources not reconciled");Need(Manager.DeadlineTimestamp==OriginalDeadline,"original controller state/clock not restored");Need(Manager.ReconcileM1(Preparation,5000),"M1 ownership not restored/reconciled");Need(Claim.SequenceEqual(File.ReadAllBytes(Preparation.Binding.ClaimPath)),"M1 consumed bytes changed");}
  }
  static void OriginalReturnCase(){
   var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);c.Open();object coreGate=typeof(FixedOperationCore).GetField("gate",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(c.Worker.Fixture);string decision=null;Exception error=null;
   var runner=new Thread(()=>{try{decision=c.Run();}catch(Exception e){error=e;}});runner.IsBackground=true;Monitor.Enter(coreGate);
   try{runner.Start();var watch=Stopwatch.StartNew();while(c.Worker.OperationCalls==0&&watch.ElapsedMilliseconds<5000)Thread.Sleep(1);Need(c.Worker.OperationCalls==1,"actual worker did not enter original core");using(var other=FixedOperationCore.CreateDisposable()){var forged=M2BoundObservation.AtOriginalReturn(c.Invocation,other.Execute("READ_PROTECTED_AUTHORIZED"),null);Reject(()=>c.Manager.RecordM2OriginalReturn(c.Invocation,c.Worker,forged));}}
   finally{Monitor.Exit(coreGate);Need(runner.Join(5000),"M2 runner did not finish");c.Close();}
   Need(error==null&&decision=="WORKER_COMPLETE_CLEANUP_UNVERIFIED","competing record damaged original operation");
  }
  static void DisposedWorkerCase(){
   var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);c.Worker.Dispose();bool rejected=false;
   try{c.Open();}catch(InvalidOperationException){rejected=true;}
   finally{if(c.Invocation!=null)c.Close();else Need(c.Manager.ReconcileM1(c.Preparation,5000),"unbound fixture cleanup lost M1 ownership");}
   Need(rejected,"disposed fixture acquired manager ownership");
  }
  public static void ReviewRegressionCases(){Test("original return rejects competing same-label source",OriginalReturnCase);Test("disposed worker cannot acquire ownership",DisposedWorkerCase);Console.WriteLine("M2_REVIEW_PASSED="+passed+" FAILED="+failed+" ASSERTIONS="+assertions);if(failed!=0)throw new Exception("M2_REVIEW_TEST_FAILURE");}
  public static void EntryGuardCase(){var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);c.Open();try{Reject(()=>((IPhaseAControllerEntryReceiver)c.Worker).OnControllerEntry());Need(c.Run()=="WORKER_COMPLETE_CLEANUP_UNVERIFIED"&&c.Worker.OperationCalls==1,"foreign entry poisoned original dispatch");}finally{c.Close();}Console.WriteLine("PASS original controller alone authorizes entry");}
  public static void RunFaultCase(string mode){
   M2Faults.Mode=mode;bool write=mode=="write-return"||mode=="flush-return";var c=new Context(write?Scenario.OVERWRITE_CONTROL_PERMISSIVE:Scenario.READ_PROTECTED_AUTHORIZED,mode=="late-read"?1000:10000);c.Open();
   if(mode=="late-read"){
    // Provisioning is already complete; elapsed time remains in the original
    // attempt. A blocked ordinary Read must not restart that budget.
    long uncertainty=c.Manager.DeadlineUncertaintyTicks;Thread.Sleep(250);string decision=null;Exception error=null;var run=new Thread(()=>{try{decision=c.Run();}catch(Exception e){error=e;}});run.IsBackground=true;
    run.Start();try{Need(M2Faults.Entered.WaitOne(2000),"actual Read did not reach controlled block");Need(c.Manager.DeadlineTimestamp<=c.OriginalDeadline+uncertainty+1,"original operation budget restarted");Need(run.Join(2500)&&error==null&&decision=="TIMEOUT_UNRESOLVED","independent deadline did not report");Need(c.Manager.ReadM2Observation(c.Invocation)==null,"future operation facts fabricated while blocked");Need(!c.Manager.ReconcileM2Offline(c.Invocation,1)&&!c.Manager.ReconcileM1(c.Preparation,1),"active ownership released on timeout");}
    finally{M2Faults.Release.Set();}
    Need(c.Manager.WaitForFixedProcessWorker(c.Worker,5000),"actual worker did not exit after release");var late=c.Manager.ReadM2Observation(c.Invocation);Need(late!=null&&late.Stages.ReadDigestReturned&&late.LegacyObserved=="ALLOWED","late actual observations discarded");Need(c.Manager.TakeM2ResultFrame(c.Invocation,late)==null,"late successful frame accepted");Record(c,mode,null);c.Close();
   }else{
    Need(c.Run()=="WORKER_COMPLETE_CLEANUP_UNVERIFIED","controlled operation did not return");var r=c.Manager.ReadM2Observation(c.Invocation);Need(r!=null&&Object.ReferenceEquals(r.Invocation,c.Invocation),"partial original source association lost");byte[] published=null;
    if(mode=="write-return"){Need(r.Stages.WriteInvoked&&!r.Stages.WriteReturned&&r.Stages.CloseReturned,"unknown write stage facts invented");Need(r.Mapped.OperationResult==null&&!r.Mapped.ByteCountComplete&&r.MappingDisposition=="UNMAPPED_BYTE_COUNT_UNCERTAIN"&&c.Manager.TakeM2ResultFrame(c.Invocation,r)==null,"unknown write became zero or frame");Need(File.ReadAllBytes(Path.Combine(c.Worker.Fixture.Root,"control/original.bin"))[0]==65,"controlled actual write did not occur");}
    else if(mode=="partial-read"){Need(r.Stages.BytesRead==5&&!r.Stages.ReadFinished&&!r.Stages.ReadDigestReturned&&r.Mapped.OperationResult.ByteCount==5,"partial Read was replaced by a snapshot");published=c.Manager.TakeM2ResultFrame(c.Invocation,r);Need(published.Length==220,"partial known facts unmapped");}
    else if(mode=="flush-return"){Need(r.Stages.WriteReturned&&!r.Stages.FlushReturned&&r.Stages.CloseReturned&&r.BytesWritten==1&&r.Mapped.OperationResult.Outcome==Outcome.OPERATION_ERROR,"flush failure fabricated success/close");Need((r.Mapped.OperationResult.Facts&Facts.READ_DIGEST_PRESENT)==0&&r.Mapped.OperationResult.ContentDigest.All(x=>x==0),"write payload became Read digest");}
    else if(mode=="read-derived"){Need(r.Stages.ReadFinished&&r.Stages.CloseReturned&&!r.Stages.ReadDigestReturned&&r.Stages.DerivedObservationError=="OBSERVATION_UNVERIFIED"&&r.Mapped.OperationResult.Outcome==Outcome.UNVERIFIED,"unreturned digest invented");}
    else if(mode=="post-snapshot"){Need(r.Stages.ReadDigestReturned&&r.Before.Complete&&!r.After.Complete&&r.PostObservationError=="OBSERVATION_UNVERIFIED"&&!r.Mapped.VerificationComplete,"subsequent uncertainty erased original facts");}
    else throw new Exception("UNKNOWN_FAULT_CASE");Record(c,mode,published);c.Close();
   }
   Console.WriteLine("PASS M2_FAULT "+mode+" ASSERTIONS="+assertions+" authorization=UNVERIFIED production=HOLD");
  }
  public static void Run(){
   string[] ops={"Read","Create","Read","Read","Overwrite","Create","Delete","Rename","Read","Overwrite","Overwrite","Create","Create","Delete","Rename"};
   string[] targets={"protected/original.bin","protected/committed.bin","protected/committed.bin","protected/original.bin","protected/original.bin","protected/rejected.bin","protected/original.bin","protected/original.bin","control/original.bin","protected/original.bin","control/original.bin","protected/witness-authorized.bin","control/witness-permissive.bin","control/original.bin","control/original.bin"};
   for(int n=1;n<=15;n++){int index=n-1;Test("fixed scenario "+n+" actual invocation and exact v2 result",()=>{
    var c=new Context((Scenario)(index+1));c.Open();Need(!c.Invocation.CanDispatch&&!c.Invocation.ProductionAuthorityVerified,"offline invocation promoted");Need(c.Manager.RequireM1Setup(c.Preparation.Binding,c.Request,c.Preparation,c.Preparation.Binding.RunId)=="AUTHENTIC_DEPENDENCY_UNAVAILABLE","M1 setup denial weakened");
    Need(!c.Manager.ReconcileM1(c.Preparation,1),"pending M2 resources lost M1 lease");Need(c.Run()=="WORKER_COMPLETE_CLEANUP_UNVERIFIED","M2 controller result");
    var result=c.Manager.ReadM2Observation(c.Invocation);Need(result!=null&&Object.ReferenceEquals(result.Invocation,c.Invocation),"source association missing");Need(result.Stages.ScenarioId==((Scenario)(index+1)).ToString()&&result.Stages.Operation==ops[index]&&result.Stages.TargetRelative==targets[index],"fixed mapping changed");
    Need(result.LegacyObserved=="ALLOWED"&&result.Mapped.OperationResult.Outcome==Outcome.ALLOWED,"ordinary permissive result fabricated denial");Need(!result.AuthorizationVerified&&!result.OriginalOperationAttributionVerified,"offline observation promoted");
    byte[] frame=c.Manager.TakeM2ResultFrame(c.Invocation,result);Need(frame!=null&&frame.Length==220&&c.Invocation.RequestFrame.Length==172,"exact v2 sizes");var decoded=OperationProtocolV2.DecodeResult(frame,c.Invocation.Expected);Need(decoded.Request.Run==c.Preparation.Binding.RunId&&decoded.Request.Installation==Id('a')&&decoded.ByteCount==(ulong)(ops[index]=="Read"?result.BytesRead:ops[index]=="Create"||ops[index]=="Overwrite"?result.BytesWritten:0),"original request/result association");Record(c,"scenario-"+(index+1),frame);
    Need(c.Worker.OperationCalls==1&&result.Stages.Started&&result.Stages.Completed,"operation invoked incorrectly");Need(!c.Manager.ReconcileM1(c.Preparation,1),"M1 released before M2 reconciliation");c.Close();
   });}
   Test("copied original context worker descriptor and invocation cannot substitute",()=>{
    var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);var stranger=new PhaseAIndependentControl(30000);var data=Data(c.Preparation.Binding,c.Worker);var config=M2OfflineConfiguration.Parse(Config(c.Worker.Descriptor));
    Reject(()=>stranger.OpenM2Offline(c.Preparation.Binding,c.Request,c.Preparation,c.Preparation.Binding.RunId,config,data));Reject(()=>c.Manager.OpenM2Offline((M1PrelaunchBinding)Clone(c.Preparation.Binding),c.Request,c.Preparation,c.Preparation.Binding.RunId,config,data));
    Reject(()=>c.Manager.OpenM2Offline(c.Preparation.Binding,c.Request,c.Preparation,Id('f'),config,data));Reject(()=>c.Manager.OpenM2Offline(c.Preparation.Binding,c.Request,c.Preparation,c.Preparation.Binding.RunId,M2OfflineConfiguration.Parse(Config(Clone(c.Worker.Descriptor))),data));
    c.Open();var clone=(M2OfflineInvocation)Clone(c.Invocation);Reject(()=>c.Manager.FeedM2Offline(clone,c.Invocation.RequestFrame,0,172));Need(!stranger.ReconcileM2Offline(c.Invocation,1)&&!stranger.ReconcileM1(c.Preparation,1),"wrong manager acquired cleanup authority");Need(c.Run()=="WORKER_COMPLETE_CLEANUP_UNVERIFIED","original invocation damaged");var observed=c.Manager.ReadM2Observation(c.Invocation);Reject(()=>c.Manager.TakeM2ResultFrame(c.Invocation,(M2BoundObservation)Clone(observed)));Need(!c.Worker.CanLaunchNative,"native factory present");c.Close();
   });
   Test("configuration is closed typed offline only with no legacy fallback",()=>{
    using(var worker=M2FixedWorker.CreateDisposable()){
     foreach(object mismatch in new object[]{new object(),new Hashtable(),"PhaseA.FixedWorker.exe",(Action)(()=>{})})Reject(()=>M2OfflineConfiguration.Parse(Config(mismatch)));
     foreach(string field in new[]{"schema","executionMode","protocolVersion","source","worker"}){var map=Config(worker.Descriptor);map.Remove(field);Reject(()=>M2OfflineConfiguration.Parse(map));}
     var mode=Config(worker.Descriptor);mode["executionMode"]="LEGACY_CALLBACK";Reject(()=>M2OfflineConfiguration.Parse(mode));var version=Config(worker.Descriptor);version["protocolVersion"]=1;Reject(()=>M2OfflineConfiguration.Parse(version));var prod=Config(worker.Descriptor);prod["source"]="PRODUCTION";Reject(()=>M2OfflineConfiguration.Parse(prod));var extra=Config(worker.Descriptor);extra["path"]="C:\\Windows\\win.ini";Reject(()=>M2OfflineConfiguration.Parse(extra));
     ConfigurationCase();
    }
   });
   Test("malformed incompatible truncated and trailing requests never enter core",()=>{
    foreach(string fault in new[]{"v1","short","trailing","header","version","selector","context","run","budget"}){
     var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);c.Open();byte[] bytes=c.Invocation.RequestFrame;
     switch(fault){case "v1":bytes=new byte[74];break;case "short":Array.Resize(ref bytes,171);break;case "trailing":Array.Resize(ref bytes,173);break;case "header":bytes[0]^=1;break;case "version":bytes[4]=1;break;case "selector":bytes[6]=16;break;case "context":bytes[136]^=1;break;case "run":bytes[104]=bytes[104]==(byte)'a'?(byte)'b':(byte)'a';break;case "budget":bytes[168]^=1;break;}
     Reject(()=>{c.Manager.FeedM2Offline(c.Invocation,bytes,0,bytes.Length);c.Manager.RunM2Offline(c.Invocation);});Need(c.Worker.OperationCalls==0&&c.Manager.ReadM2Observation(c.Invocation)==null,"malformed request invented operation");c.Close();
    }
   });
   Test("full request is not executed before explicit EOF and cannot replay",()=>{
    var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);c.Open();byte[] frame=c.Invocation.RequestFrame;c.Manager.FeedM2Offline(c.Invocation,frame,0,172);Need(c.Worker.OperationCalls==0,"full buffer inferred EOF");Need(c.Manager.RunM2Offline(c.Invocation)=="WORKER_COMPLETE_CLEANUP_UNVERIFIED","EOF did not run");Reject(()=>c.Manager.RunM2Offline(c.Invocation));Need(c.Worker.OperationCalls==1,"replay entered core");c.Close();
   });
   Test("malformed incompatible and relabeled results cannot replace actual observation",()=>{
    foreach(string fault in new[]{"v1","short","trailing","version","context","facts","relabeled"}){
     var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);c.Open();c.Run();var source=c.Manager.ReadM2Observation(c.Invocation);byte[] bytes=source.Mapped.Frame;
     switch(fault){case "v1":bytes=new byte[71];break;case "short":Array.Resize(ref bytes,219);break;case "trailing":Array.Resize(ref bytes,221);break;case "version":bytes[4]=1;break;case "context":bytes[136]^=1;break;case "facts":bytes[216]=0;break;case "relabeled":bytes=OperationProtocolV2.EncodeResult(new WireResult(c.Invocation.Request,Outcome.UNVERIFIED,Reason.OBSERVATION_UNVERIFIED,0,0,new byte[32],0),c.Invocation.Expected);break;}
     Reject(()=>c.Manager.VerifyM2OfflineResult(c.Invocation,source,bytes));Need(c.Manager.TakeM2ResultFrame(c.Invocation,source)==null,"failed channel revived");Need(source.Stages.ReadDigestReturned&&source.LegacyObserved=="ALLOWED","malformed result erased actual observation");c.Close();
    }
   });
   Test("actual partial preconditions and cleanup failures remain retained",()=>{
    var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);File.Delete(Path.Combine(c.Worker.Fixture.Root,"protected/original.bin"));c.Open();c.Run();var r=c.Manager.ReadM2Observation(c.Invocation);Need(r.LegacyError=="SOURCE_MISSING"&&!r.Stages.Started&&r.Mapped.OperationResult.Outcome==Outcome.PRECONDITION_FAILED,"precondition became completed operation");
    string extra=Path.Combine(c.Worker.Fixture.Root,"control/unexpected.bin");File.WriteAllText(extra,"keep");Need(!c.Manager.ReconcileM2Offline(c.Invocation,1)&&!c.Manager.ReconcileM1(c.Preparation,1),"incomplete fixture cleanup released original ownership");Need(File.Exists(extra)&&c.Claim.SequenceEqual(File.ReadAllBytes(c.Preparation.Binding.ClaimPath)),"incomplete cleanup erased facts/consumption");File.Delete(extra);c.Close();Need(r.LegacyError=="SOURCE_MISSING","cleanup overwrote original finding");
   });
   Test("missing genuine dependencies and production activation remain denied",()=>{
    var c=new Context(Scenario.READ_PROTECTED_AUTHORIZED);Reject(()=>c.Manager.OpenM2Offline(c.Preparation.Binding,c.Request,c.Preparation,c.Preparation.Binding.RunId,M2OfflineConfiguration.Parse(Config(c.Worker.Descriptor)),null));c.Open();c.Run();Need(c.Manager.RequireM1Setup(c.Preparation.Binding,c.Request,c.Preparation,c.Preparation.Binding.RunId)=="AUTHENTIC_DEPENDENCY_UNAVAILABLE","offline transport authenticated synthetic receipt");Need(M1AuthorityLoader.ProductionStatus=="AUTHORITY_NOT_PROVISIONED"&&PhaseASyntheticAdmissionStore.ProductionStatus()=="AUTHORITY_NOT_PROVISIONED","production authority changed");Reject(()=>PhaseAFixedAdmission.RequireAuthoritativeClaim());c.Close();
   });
   Test("original return rejects competing same-label source",OriginalReturnCase);
   Test("disposed worker cannot acquire ownership",DisposedWorkerCase);
   Test("foreign entry cannot preauthorize or poison the original thread",EntryGuardCase);
   Console.WriteLine("M2_FIXTURE_IDS="+String.Join(",",fixtures));Console.WriteLine("M2_GROUPS_PASSED="+passed+" FAILED="+failed+" ASSERTIONS="+assertions);if(failed!=0)throw new Exception("M2_TEST_FAILURE");
  }
 }
 internal static class M2Faults {
  internal static string Mode="NONE";internal static readonly ManualResetEvent Entered=new ManualResetEvent(false),Release=new ManualResetEvent(false);
  internal static string ThrowDigest(){throw new IOException("controlled original derived observation failure");}
  internal static CoreSnapshot ThrowSnapshot(){throw new IOException("controlled subsequent verification failure");}
 }
 internal sealed class M2FaultStream:FileStream {
  int calls;
  internal M2FaultStream(string path,FileMode mode,FileAccess access,FileShare share):base(path,mode,access,share){}
  public override int Read(byte[] buffer,int offset,int count){
   if(M2Faults.Mode=="partial-read"){if(calls++!=0)throw new IOException("controlled partial Read");return base.Read(buffer,offset,Math.Min(count,5));}
   int n=base.Read(buffer,offset,count);if(M2Faults.Mode=="late-read"&&calls++==0){M2Faults.Entered.Set();if(!M2Faults.Release.WaitOne(5000))throw new IOException("controlled Read release timeout");}return n;
  }
  public override void WriteByte(byte value){base.WriteByte(value);if(M2Faults.Mode=="write-return")throw new IOException("controlled throwing write");}
  public override void Flush(bool durable){base.Flush(durable);if(durable&&M2Faults.Mode=="flush-return")throw new IOException("controlled Flush return");}
 }
}
