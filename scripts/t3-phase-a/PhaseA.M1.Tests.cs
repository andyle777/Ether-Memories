using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3A;
namespace EtherMemories.PhaseA.M1 {
 public static class M1Tests {
  static int passed,failed,assertions;static readonly System.Collections.Generic.List<string> fixtures=new System.Collections.Generic.List<string>();
  static string Id(char c){return new string(c,32);}
  static void Need(bool value,string reason){assertions++;if(!value)throw new Exception(reason);}
  static void Test(string name,Action body){try{body();passed++;Console.WriteLine("PASS "+name);}catch(Exception e){failed++;Console.WriteLine("FAIL "+name+": "+e);}}
  static void Reject(Action body){bool rejected=false;try{body();}catch{rejected=true;}Need(rejected,"expected rejection");}
  static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
  static string Record(M1OfflineScope s,string installation){var stamp=M1Native.Inspect(s.StorePath,true);return "{\"schema\":\"phasea.installation-authority.v1\",\"deploymentScope\":\"SINGLE_HOST_LOCAL_WINDOWS\",\"hostBindingId\":\""+Id('d')+"\",\"expectedInstallationId\":\""+installation+"\",\"storeBinding\":{\"canonicalRoot\":\""+s.StorePath.Replace("\\","\\\\")+"\",\"volumeSerial\":\""+stamp.Volume+"\",\"fileIndex\":\""+stamp.Index+"\"},\"provisionerSid\":\"S-1-5-18\"}";}
  static M1OfflineScope Fixture(string installation=null){installation=installation??Id('a');var s=M1OfflineScope.Create();fixtures.Add(s.Id);byte[] authority=Utf8.GetBytes(Record(s,installation));File.WriteAllBytes(s.ProfilePath,authority);File.WriteAllBytes(s.AuthorityPath,authority);File.WriteAllBytes(s.MetadataPath,Encoding.ASCII.GetBytes(installation+"\n"));return s;}
  public static string NewProcessFixture(){return Fixture().Id;}
  public static string ProbeFixture(string id){PhaseAIndependentControl c;var p=Prepare(M1OfflineScope.Reopen(id),Request(),out c);string result=p.Status;Close(c,p);return result;}
  static M1Request Request(string e=null,string t=null,int budget=10000){return new M1Request(e??Id('b'),t??Id('c'),Scenario.READ_PROTECTED_AUTHORIZED,budget);}
  static M1Preparation Prepare(M1OfflineScope scope,M1Request q,out PhaseAIndependentControl control){control=new PhaseAIndependentControl(30000);var prep=new M1Preparation(scope,q);string decision=control.PrepareM1Offline(q,prep);Need(decision=="WORKER_COMPLETE_CLEANUP_UNVERIFIED","controller preparation did not complete: "+decision);return prep;}
  static void Close(PhaseAIndependentControl c,M1Preparation p){Need(c.ReconcileM1(p,5000),"actual preparation ownership unreconciled");}
  static int Claims(M1OfflineScope s){return Directory.GetFiles(s.StorePath,"claim-*.v1").Length;}
  public static void Child(string fixtureId,string experiment,string attempt){PhaseAIndependentControl c;var s=M1OfflineScope.Reopen(fixtureId);var p=Prepare(s,Request(experiment,attempt),out c);Console.WriteLine("M1_CHILD_STATUS="+p.Status);Close(c,p);}
  public static void Run(){
   Test("positive actual independent authority consumption and original binding",()=>{
    var s=Fixture();var q=Request();PhaseAIndependentControl c;var p=Prepare(s,q,out c);
    Need(p.Status=="CONSUMED_OFFLINE_PRELAUNCH_ONLY"&&p.Binding!=null,"first unused attempt denied: "+p.Status);
    var b=p.Binding;Need(b.Installation==Id('a')&&!b.CanDispatch&&!b.CanCreateChild&&!b.ProductionAuthorityVerified,"offline binding promoted");
    Need(c.ValidateM1Binding(b,q,p,b.RunId)=="M1_BINDING_CURRENT","original binding not current");
    Need(c.RequireM1Setup(b,q,p,b.RunId)=="AUTHENTIC_DEPENDENCY_UNAVAILABLE","missing genuine producers allowed setup");
    Need(Claims(s)==1,"claim count");var body=OfflineClaimBodyCodec.Parse(File.ReadAllBytes(b.ClaimPath));Need(body.Installation==Id('a')&&body.Experiment==q.Experiment&&body.Attempt==q.Attempt&&body.Run==b.RunId,"exact body association");
    Need(Path.GetFileName(b.ClaimPath)=="claim-314d9c53a6a2e913839ad854377630890941138b6805e7fd1ec452fb58e4d500.v1","historical I/E/T namespace/key changed");
    Need(c.ReservationTimestamp>0&&c.DeadlineTimestamp>c.ReservationTimestamp,"existing clock not used");Close(c,p);Need(c.ValidateM1Binding(b,q,p,b.RunId)!="M1_BINDING_CURRENT","released lease usable");Need(Claims(s)==1,"cleanup erased claim");
   });
   Test("A B A rejects before another claim and original bytes survive restart",()=>{
    var s=Fixture();var q=Request();PhaseAIndependentControl a;var first=Prepare(s,q,out a);Need(first.Binding!=null,"first consumption missing");var path=first.Binding.ClaimPath;var original=File.ReadAllBytes(path);Close(a,first);
    File.WriteAllBytes(s.MetadataPath,Encoding.ASCII.GetBytes(Id('e')+"\n"));PhaseAIndependentControl b;var changed=Prepare(M1OfflineScope.Reopen(s.Id),Request(),out b);Need(changed.Status=="INSTALLATION_IDENTITY_MISMATCH"&&changed.Binding==null&&Claims(s)==1,"well formed substitution did not deny before claim");Close(b,changed);
    File.WriteAllBytes(s.MetadataPath,Encoding.ASCII.GetBytes(Id('a')+"\n"));PhaseAIndependentControl restored;var last=Prepare(M1OfflineScope.Reopen(s.Id),Request(),out restored);Need(last.Status=="ATTEMPT_CONSUMED"&&last.Binding==null,"new run/controller restored eligibility");Close(restored,last);Need(original.SequenceEqual(File.ReadAllBytes(path)),"consumed bytes changed");
    var separate=Fixture(Id('f'));PhaseAIndependentControl fresh;var unused=Prepare(separate,Request(),out fresh);Need(unused.Binding!=null&&unused.Binding.Installation==Id('f'),"separately provisioned different installation first unused attempt denied");Close(fresh,unused);
   });
   Test("original manager request worker run copied-binding and nonce substitution",()=>{
    var s=Fixture();var q=Request();PhaseAIndependentControl c;var p=Prepare(s,q,out c);var b=p.Binding;Need(b!=null,"no binding");
    var other=new PhaseAIndependentControl(30000);Need(other.ValidateM1Binding(b,q,p,b.RunId)=="MANAGER_CONTEXT_INVALID","different manager accepted");Need(c.ValidateM1Binding(b,Request(),p,b.RunId)=="MANAGER_CONTEXT_INVALID","reconstructed request accepted");Need(c.ValidateM1Binding(b,q,new M1Preparation(s,q),b.RunId)=="MANAGER_CONTEXT_INVALID","different worker accepted");Need(c.ValidateM1Binding(b,q,p,Id('f'))=="MANAGER_CONTEXT_INVALID","different run accepted");
    var copy=(M1PrelaunchBinding)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(b,null);Need(c.ValidateM1Binding(copy,q,p,b.RunId)=="MANAGER_CONTEXT_INVALID","copied binding accepted");byte[] nonce=b.Nonce;nonce[0]^=255;Need(!nonce.SequenceEqual(b.Nonce),"nonce aliases input");Reject(()=>p.Execute());Close(c,p);
   });
   Test("authority is loaded before mutable metadata and no auto provision occurs",()=>{
    var s=Fixture();File.Delete(s.AuthorityPath);File.WriteAllText(s.MetadataPath,"also invalid");PhaseAIndependentControl c;var p=Prepare(s,Request(),out c);Need(p.Status=="AUTHORITY_NOT_PROVISIONED"&&p.Binding==null&&Claims(s)==0,"missing authority fallback or wrong sequence");Close(c,p);Need(!File.Exists(s.AuthorityPath),"authority recreated");Need(M1AuthorityLoader.ProductionStatus=="AUTHORITY_NOT_PROVISIONED","production activated");Reject(()=>M1OfflineScope.Reopen("C:\\ProgramData\\EtherMemories"));
   });
   Test("wrong manager reconciliation cannot close original owned authority",()=>{
    var s=Fixture();var q=Request();PhaseAIndependentControl owner;var p=Prepare(s,q,out owner);Need(p.Binding!=null,"no original binding");var stranger=new PhaseAIndependentControl(30000);
    Need(!stranger.ReconcileM1(p,1),"wrong manager reconciled another preparation");Need(stranger.PrepareM1Offline(q,p)=="OWNERSHIP_UNCONFIRMED","already-bound worker accepted");Need(!stranger.ReconcileM1(p,1),"failed rebinding acquired cleanup ownership");Need(owner.ValidateM1Binding(p.Binding,q,p,p.Binding.RunId)=="M1_BINDING_CURRENT","wrong cleanup invalidated original lease");Close(owner,p);
   });
   Test("in-flight authority ownership survives timeout until actual preparation exit",()=>{
    var s=Fixture();var q=Request(budget:1000);var owner=new PhaseAIndependentControl(30000);var p=new M1Preparation(s,q);
    object publicationGate=typeof(M1Preparation).GetField("leaseGate",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(p);
    var registry=typeof(M1AuthorityLease).GetField("issued",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);var count=registry.GetType().GetProperty("Count");int before=(int)count.GetValue(registry,null);
    string decision=null;var done=new System.Threading.ManualResetEvent(false);var thread=new System.Threading.Thread(()=>{decision=owner.PrepareM1Offline(q,p);done.Set();});thread.IsBackground=true;
    System.Threading.Monitor.Enter(publicationGate);
    try{thread.Start();var watch=System.Diagnostics.Stopwatch.StartNew();while((int)count.GetValue(registry,null)<=before&&watch.ElapsedMilliseconds<800)System.Threading.Thread.Sleep(1);Need((int)count.GetValue(registry,null)>before,"preparation did not acquire actual files before stall");Need(done.WaitOne(2000)&&decision=="TIMEOUT_UNRESOLVED","original independent deadline escaped");Need(p.Binding==null&&!owner.ReconcileM1(p,1),"active ownership released on timeout");Reject(()=>File.WriteAllText(s.AuthorityPath,"replacement"));}
    finally{System.Threading.Monitor.Exit(publicationGate);}
    Need(thread.Join(5000),"controller caller retained");Close(owner,p);Need(p.Binding==null&&Claims(s)==0,"late success or claim after expired original deadline");
   });
   Test("authority metadata and actual root inconsistencies deny without consuming",()=>{
    foreach(string fault in new[]{"authority","profile","root","metadata","zero","authority-large","different-authority"}){
     var s=Fixture();switch(fault){case "authority":File.WriteAllText(s.AuthorityPath,"{}");break;case "profile":File.WriteAllText(s.ProfilePath,"{}");break;case "root":File.WriteAllText(s.AuthorityPath,Record(s,Id('a')).Replace(M1Native.Inspect(s.StorePath,true).Index,"ffffffffffffffff"));break;case "metadata":File.WriteAllText(s.MetadataPath,Id('a'));break;case "zero":File.WriteAllText(s.MetadataPath,Id('0')+"\n");break;case "different-authority":File.WriteAllText(s.AuthorityPath,Record(s,Id('e')));break;default:File.WriteAllBytes(s.AuthorityPath,new byte[32769]);break;}
     PhaseAIndependentControl c;var p=Prepare(s,Request(),out c);Need(p.Binding==null&&Claims(s)==0,"invalid "+fault+" accepted");Close(c,p);
    }
   });
   Test("retained file and ancestor handles prevent write and replacement",()=>{
    var s=Fixture();var q=Request();PhaseAIndependentControl c;var p=Prepare(s,q,out c);Need(p.Binding!=null,"no held lease");
    Reject(()=>File.WriteAllText(s.AuthorityPath,"replacement"));Reject(()=>File.WriteAllText(s.MetadataPath,Id('e')+"\n"));Reject(()=>Directory.Move(s.StorePath,s.StorePath+"-replaced"));Reject(()=>File.Move(s.AuthorityPath,s.AuthorityPath+".replaced"));Need(c.ValidateM1Binding(p.Binding,q,p,p.Binding.RunId)=="M1_BINDING_CURRENT","blocked replacement damaged valid lease");Close(c,p);
   });
   Test("legacy unknown partial and new existing claims remain consumed unchanged",()=>{
    foreach(byte[] original in new[]{new byte[0],Encoding.ASCII.GetBytes("partial"),new byte[1025],Encoding.ASCII.GetBytes("phasea-synthetic-claim-v1|"+Id('a')+"|"+Id('b')+"|"+Id('c')+"|"+Id('d')+"|S-1-5-18|SYNTHETIC_OFFLINE|CONTROLLED_WAIT|CLAIMED_UNRESOLVED\n"),OfflineClaimBodyCodec.Serialize(Id('a'),Id('b'),Id('c'),Id('d'),"S-1-5-18",Scenario.READ_PROTECTED_AUTHORIZED)}){
     var s=Fixture();var path=Path.Combine(s.StorePath,M1ClaimIdentity.Name(Id('a'),Id('b'),Id('c')));File.WriteAllBytes(path,original);PhaseAIndependentControl c;var p=Prepare(s,Request(),out c);Need(p.Status=="ATTEMPT_CONSUMED"&&p.Binding==null,"existing body restored eligibility");Close(c,p);Need(original.SequenceEqual(File.ReadAllBytes(path)),"existing body rewritten");
    }
   });
   Test("partial IO failure retains actual bytes and future consumption is denied",()=>{
    foreach(string stage in new[]{"write","flush","readback","mismatch"}){
     var s=Fixture();string path=Path.Combine(s.StorePath,M1ClaimIdentity.Name(Id('a'),Id('b'),Id('c')));byte[] body=OfflineClaimBodyCodec.Serialize(Id('a'),Id('b'),Id('c'),Id('d'),"S-1-5-18",Scenario.READ_PROTECTED_AUTHORIZED);
     using(var actual=new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None))using(var fault=new FaultStream(actual,stage))Reject(()=>M1ClaimIo.Complete(fault,body,()=>actual.Flush(true)));
     byte[] failedBytes=File.ReadAllBytes(path);Need(failedBytes.Length==(stage=="write"?7:body.Length),"partial observations not preserved");PhaseAIndependentControl c;var p=Prepare(s,Request(),out c);Need(p.Status=="ATTEMPT_CONSUMED"&&p.Binding==null,"failure refund");Close(c,p);Need(failedBytes.SequenceEqual(File.ReadAllBytes(path)),"failure record changed");
    }
   });
   Test("locked uncertain claims and expired aggregate deny eligibility",()=>{
    var s=Fixture();string path=Path.Combine(s.StorePath,M1ClaimIdentity.Name(Id('a'),Id('b'),Id('c')));using(var hold=new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){PhaseAIndependentControl c;var p=Prepare(s,Request(),out c);Need(p.Binding==null,"locked claim accepted");Close(c,p);}Need(File.Exists(path),"uncertain claim erased");
    var q=Request();var expired=new PhaseAIndependentControl(1);System.Threading.Thread.Sleep(20);var prep=new M1Preparation(Fixture(),q);Need(expired.PrepareM1Offline(q,prep)=="AGGREGATE_EXPIRED"&&prep.Binding==null,"aggregate deadline restarted");Need(!expired.WorkerStarted,"expired preparation entered");
   });
   Test("prepare-only boundary exposes no final context operation or child authority",()=>{
    var s=Fixture();var q=Request();PhaseAIndependentControl c;var p=Prepare(s,q,out c);Need(c.RequireM1Setup(p.Binding,q,p,p.Binding.RunId)=="AUTHENTIC_DEPENDENCY_UNAVAILABLE","setup allowed without producers");Need(!p.Binding.CanCreateChild&&!p.Binding.CanDispatch,"native or operation eligibility");Close(c,p);
   });
   Test("ordinary input cannot select authority installation or fabricate scope",()=>{
    foreach(int budget in new[]{0,60001})Reject(()=>Request(budget:budget));Reject(()=>Request(Id('0')));Reject(()=>Request(Id('A')));Reject(()=>new M1Request(Id('b'),Id('c'),(Scenario)0,1000));Reject(()=>M1OfflineScope.Reopen(Id('0')));
    var scope=Fixture();var copy=(M1OfflineScope)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(scope,null);Reject(()=>new M1Preparation(copy,Request()));
   });
   Console.WriteLine("M1_FIXTURE_IDS="+String.Join(",",fixtures));Console.WriteLine("M1_GROUPS_PASSED="+passed+" FAILED="+failed+" ASSERTIONS="+assertions);if(failed!=0)throw new Exception("M1_TEST_FAILURE");
  }
  sealed class FaultStream:Stream {
   readonly Stream inner;readonly string stage;internal FaultStream(Stream stream,string fault){inner=stream;stage=fault;}public override bool CanRead{get{return true;}}public override bool CanWrite{get{return true;}}public override bool CanSeek{get{return true;}}public override long Length{get{return inner.Length;}}public override long Position{get{return inner.Position;}set{inner.Position=value;}}public override void Flush(){if(stage=="flush")throw new IOException("injected flush");inner.Flush();}public override int Read(byte[] b,int at,int n){if(stage=="readback")throw new IOException("injected readback");int got=inner.Read(b,at,n);if(stage=="mismatch"&&got>0)b[at]^=1;return got;}public override void Write(byte[] b,int at,int n){if(stage=="write"){inner.Write(b,at,7);inner.Flush();throw new IOException("injected partial write");}inner.Write(b,at,n);}public override long Seek(long n,SeekOrigin origin){return inner.Seek(n,origin);}public override void SetLength(long n){throw new NotSupportedException();}
  }
 }
}
