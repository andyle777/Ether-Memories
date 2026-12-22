using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using EtherMemories.PhaseA.R16B;

namespace EtherMemories.PhaseA.R16C2 {
 public static class AuthorityContextTests {
  static int passed,failed,assertions;
  const string Host="11111111111111111111111111111111",Install="22222222222222222222222222222222",Sid="S-1-5-18";
  static readonly string Store=Path.Combine(Path.GetTempPath(),"phasea-offline-authority-model");
  static void Need(bool v,string message){assertions++;if(!v)throw new Exception(message);}
  static void Test(string n,Action body){try{body();passed++;Console.WriteLine("PASS "+n);}catch(Exception e){failed++;Console.WriteLine("FAIL "+n+": "+e.Message);}}
  static void Reject(Action body){bool denied=false;try{body();}catch(ArgumentException){denied=true;}Need(denied,"invalid input accepted");}
  static string Q(string s){return "\""+s.Replace("\\","\\\\").Replace("\"","\\\"")+"\"";}
  static string Json(string root){return "{\"schema\":\"phasea.installation-authority.v1\",\"deploymentScope\":\"SINGLE_HOST_LOCAL_WINDOWS\",\"hostBindingId\":"+Q(Host)+",\"expectedInstallationId\":"+Q(Install)+",\"storeBinding\":{\"canonicalRoot\":"+Q(root)+",\"volumeSerial\":\"1234abcd\",\"fileIndex\":\"1234567890abcdef\"},\"provisionerSid\":"+Q(Sid)+"}";}
  static byte[] Bytes(string text){return new UTF8Encoding(false,true).GetBytes(text);}
  static ParsedAuthorityRecord Parse(string text){return AuthorityRecordParser.Parse(Bytes(text));}
  static OfflineDeploymentAssociation Profile(string root){return new OfflineDeploymentAssociation(Host,Install,root,"1234abcd","1234567890abcdef",Sid);}
  static OfflineValidatedAuthorityData Valid(){return AuthorityRecordValidator.Validate(Parse(Json(Store)),Profile(Store));}
  static OfflineContextBinding Binding(OfflineValidatedAuthorityData authority){return new OfflineContextBinding(authority,new object(),new object(),new object(),new object(),new object(),new object(),new object(),new object(),(Scenario)1,new string('3',32),new string('4',32),new string('5',32),1000,Enumerable.Repeat((byte)7,32).ToArray());}
  public static void Run(){passed=failed=assertions=0;
   Test("positive disposable authority bytes, parser then association validation",()=>{
    string folder=Path.Combine(Path.GetTempPath(),"phasea-record-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
    try{string file=Path.Combine(folder,"untrusted-record.json");File.WriteAllBytes(file,Bytes(Json(folder)));
     var p=AuthorityRecordParser.Parse(File.ReadAllBytes(file));var d=AuthorityRecordValidator.Validate(p,Profile(folder));
     Need(d.ExpectedInstallationId==Install&&d.HostBindingId==Host&&d.CanonicalRoot==folder,"valid record lost");
     Need(d.EvidenceClass=="OFFLINE_SUPPLIED_DATA_UNTRUSTED"&&!d.AuthorizationVerified&&!d.ProtectionVerified&&!d.ObjectIdentityVerified,"supplied data promoted");
    }finally{Directory.Delete(folder,true);}
   });
   Test("reordered whitespace and escaped member names",()=>{
    string j=Json(Store).Replace("\"schema\"","\"sch\\u0065ma\"").Replace("{","{\r\n\t ").Replace(",",", ");
    Need(AuthorityRecordValidator.Validate(Parse(j),Profile(Store)).ExpectedInstallationId==Install,"valid escaped JSON rejected");
    string body=Json(Store);string first="\"schema\":\"phasea.installation-authority.v1\",";body=body.Replace(first,"");body=body.Substring(0,body.Length-1)+","+first.TrimEnd(',')+"}";
    Need(Parse(body).Schema=="phasea.installation-authority.v1","member order became policy");
   });
   Test("literal and escaped duplicate properties at both levels",()=>{
    Reject(()=>Parse(Json(Store).Replace("\"schema\":","\"schema\":\"x\",\"schema\":")));
    Reject(()=>Parse(Json(Store).Replace("\"schema\":","\"sch\\u0065ma\":\"x\",\"schema\":")));
    Reject(()=>Parse(Json(Store).Replace("\"fileIndex\":","\"fileIndex\":\"x\",\"fileIndex\":")));
    Reject(()=>Parse(Json(Store).Replace("\"fileIndex\":","\"file\\u0049ndex\":\"x\",\"fileIndex\":")));
   });
   Test("unknown missing case-sensitive fields and wrong JSON types",()=>{
    foreach(string bad in new[]{Json(Store).Replace("\"schema\":","\"Schema\":"),Json(Store).Replace("\"schema\":","\"extra\":\"x\",\"schema\":"),Json(Store).Replace(",\"fileIndex\":\"1234567890abcdef\"",""),Json(Store).Replace("\"1234abcd\"","1234"),Json(Store).Replace("\"1234abcd\"","null"),Json(Store).Replace("\"1234abcd\"","[]"),Json(Store).Replace("\"1234abcd\"","true"),Json(Store).Replace("\"1234abcd\"","{}")})Reject(()=>Parse(bad));
   });
   Test("unsupported UTF8 BOM NUL JSON syntax depth and exact byte bound",()=>{
    Reject(()=>AuthorityRecordParser.Parse(null));Reject(()=>AuthorityRecordParser.Parse(new byte[0]));Reject(()=>AuthorityRecordParser.Parse(new byte[]{0xc0,0xaf}));
    Reject(()=>AuthorityRecordParser.Parse(new byte[]{0xef,0xbb,0xbf}.Concat(Bytes(Json(Store))).ToArray()));
    foreach(string s in new[]{Json(Store)+"x",Json(Store)+Json(Store),Json(Store).Replace("{","{/*x*/"),Json(Store).Replace("\"1234abcd\"","\"bad\nline\""),Json(Store).Replace("1234abcd","\\u0000"),Json(Store).Replace("1234abcd","\\uD800"),Json(Store).Replace("1234abcd","\\uDC00"),"{\"x\":"+new string('{',2000)+"}","[{}]","null"})Reject(()=>Parse(s));
    byte[] valid=Bytes(Json(Store));byte[] max=Enumerable.Repeat((byte)' ',32768).ToArray();Array.Copy(valid,max,valid.Length);Need(AuthorityRecordParser.Parse(max).Schema=="phasea.installation-authority.v1","max-size valid JSON rejected");Reject(()=>AuthorityRecordParser.Parse(max.Concat(new byte[]{32}).ToArray()));
   });
   Test("truncations invalid escapes and genuine Unicode strings",()=>{
    string j=Json(Store);for(int i=0;i<j.Length;i++)Reject(()=>Parse(j.Substring(0,i)));
    foreach(string value in new[]{"\\q","\\u123","\\u12xy","\\uD800x","\\uD800\\u0041"})Reject(()=>Parse(j.Replace("1234abcd",value)));
    string unicode=Store+"-\u03bb-\U0001f642";Need(AuthorityRecordValidator.Validate(Parse(Json(unicode)),Profile(unicode)).CanonicalRoot==unicode,"valid Unicode path rejected");
    Need(Parse(Json(Store).Replace("1234abcd","\\u0031234abcd")).VolumeSerial=="1234abcd","valid string escape rejected");
   });
   Test("invalid schema IDs and store numeric identities do not validate",()=>{
    foreach(string s in new[]{Json(Store).Replace("phasea.installation-authority.v1","phasea-synthetic-authority-v1"),Json(Store).Replace("SINGLE_HOST_LOCAL_WINDOWS","MULTI_HOST"),Json(Store).Replace(Install,new string('0',32)),Json(Store).Replace(Host,"NOT_PROVISIONED"),Json(Store).Replace(Install,new string('A',32)),Json(Store).Replace("1234abcd","1234ABCD"),Json(Store).Replace("1234567890abcdef","1234")})Reject(()=>AuthorityRecordValidator.Validate(Parse(s),Profile(Store)));
   });
   Test("unsafe Windows roots ADS aliases device UNC and reserved names",()=>{
    foreach(string root in new[]{"relative","C:relative","\\\\server\\share","\\\\?\\C:\\root","C:\\","C:\\safe\\..\\store","C:\\safe\\.\\store","C:\\safe\\store.","C:\\safe\\store ","C:\\safe\\a:stream","C:\\safe\\CON","C:\\safe\\NUL.txt","C:\\safe\\COM1","C:\\safe\\LPT9.dat","C:\\safe\\a?b","C:\\safe\\a|b","C:\\safe\\a\tb"})Reject(()=>AuthorityRecordValidator.Validate(Parse(Json(root)),Profile(root)));
   });
   Test("SID canonicality and missing/inconsistent deployment associations",()=>{
    Reject(()=>AuthorityRecordValidator.Validate(Parse(Json(Store)),null));Reject(()=>AuthorityRecordValidator.Validate(null,Profile(Store)));
    foreach(string sid in new[]{"NOT_PROVISIONED","S-1-05-18","S-1-5-018","s-1-5-18","S-1-5-999999999999999999999"})Reject(()=>AuthorityRecordValidator.Validate(Parse(Json(Store).Replace(Sid,sid)),Profile(Store)));
    var a=Parse(Json(Store));
    Reject(()=>AuthorityRecordValidator.Validate(a,new OfflineDeploymentAssociation(new string('6',32),Install,Store,"1234abcd","1234567890abcdef",Sid)));
    Reject(()=>AuthorityRecordValidator.Validate(a,new OfflineDeploymentAssociation(Host,new string('6',32),Store,"1234abcd","1234567890abcdef",Sid)));
    Reject(()=>AuthorityRecordValidator.Validate(a,Profile(Store+"-other")));
    Reject(()=>AuthorityRecordValidator.Validate(a,new OfflineDeploymentAssociation(Host,Install,Store,"00000000","1234567890abcdef",Sid)));
    Reject(()=>AuthorityRecordValidator.Validate(a,new OfflineDeploymentAssociation(Host,Install,Store,"1234abcd","0000000000000000",Sid)));
    Reject(()=>AuthorityRecordValidator.Validate(a,new OfflineDeploymentAssociation(Host,Install,Store,"1234abcd","1234567890abcdef","S-1-5-32-544")));
    Need(AuthorityRecordValidator.Validate(Parse(Json(Store.Replace('\\','/').ToUpperInvariant())),Profile(Store)).ExpectedInstallationId==Install,"Windows case/separator comparison");
   });
   Test("immutable parsed and validated data never alias caller bytes",()=>{
    byte[] b=Bytes(Json(Store));var p=AuthorityRecordParser.Parse(b);b[0]=0;Need(p.RawBytes[0]==123,"parser retained input alias");var raw=p.RawBytes;raw[0]=0;Need(p.RawBytes[0]==123,"parser raw bytes writable");
    var d=AuthorityRecordValidator.Validate(p,Profile(Store));byte[] copy=d.RawBytes;copy[0]=0;Need(d.RawBytes[0]==123,"validated raw alias");
    foreach(Type t in new[]{typeof(ParsedAuthorityRecord),typeof(OfflineValidatedAuthorityData),typeof(OfflineDeploymentAssociation)})Need(t.GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).All(f=>f.IsInitOnly),"data field mutable "+t.Name);
   });
   Test("positive complete offline context model remains untrusted and non-dispatchable",()=>{
    var b=Binding(Valid());var s=OfflineContextStateValidator.Start(b);
    foreach(OfflineContextStage next in new[]{OfflineContextStage.AuthorityAssociated,OfflineContextStage.ClaimRecordedForModel,OfflineContextStage.SuspendedSetupForModel,OfflineContextStage.EvidenceReservedForModel,OfflineContextStage.AcquisitionAssociatedForModel,OfflineContextStage.FinalContextModeled,OfflineContextStage.TerminalRetained,OfflineContextStage.ReconciledForModel})s=OfflineContextStateValidator.Advance(s,next,b);
    Need(s.Stage==OfflineContextStage.ReconciledForModel&&s.ConsumedForModel&&!s.OwnershipRetainedForModel,"model sequence invalid");Need(!s.CanDispatch&&!s.AuthorizationVerified&&s.EvidenceClass=="OFFLINE_CONTEXT_MODEL_UNTRUSTED","model capability fabricated");
    Need(OfflineContextStateValidator.ProductionDisposition=="PRODUCTION_CONTEXT_ISSUER_NOT_IMPLEMENTED","production issuer enabled");Need(OfflineContextStateValidator.MissingAuthenticDependencies.Contains("F01")&&OfflineContextStateValidator.MissingAuthenticDependencies.Contains("F02"),"missing authentic dependency omitted");
   });
   Test("context stage skip replay reconstruction and wrong originals reject",()=>{
    var b=Binding(Valid());var s=OfflineContextStateValidator.Start(b);
    Reject(()=>OfflineContextStateValidator.Advance(s,OfflineContextStage.SuspendedSetupForModel,b));Reject(()=>OfflineContextStateValidator.Advance(s,OfflineContextStage.Reserved,b));Reject(()=>OfflineContextStateValidator.Advance(s,(OfflineContextStage)255,b));Reject(()=>OfflineContextStateValidator.Advance(s,OfflineContextStage.AuthorityAssociated,Binding(Valid())));
    s=OfflineContextStateValidator.Advance(s,OfflineContextStage.AuthorityAssociated,b);s=OfflineContextStateValidator.Advance(s,OfflineContextStage.ClaimRecordedForModel,b);var terminal=OfflineContextStateValidator.Advance(s,OfflineContextStage.TerminalRetained,b);
    Need(terminal.ConsumedForModel&&terminal.OwnershipRetainedForModel,"failure refunded consumed model");Reject(()=>OfflineContextStateValidator.Advance(terminal,OfflineContextStage.FinalContextModeled,b));var reconciled=OfflineContextStateValidator.Advance(terminal,OfflineContextStage.ReconciledForModel,b);Need(reconciled.ConsumedForModel,"reconciliation refunded claim");Reject(()=>OfflineContextStateValidator.Advance(reconciled,OfflineContextStage.Reserved,b));
   });
   Test("inconsistent supplied predecessor states cannot masquerade as validated progression",()=>{
    var b=Binding(Valid());
    Reject(()=>OfflineContextStateValidator.Advance(new OfflineContextState(b,(OfflineContextStage)(-1),false,false),OfflineContextStage.Reserved,b));
    Reject(()=>OfflineContextStateValidator.Advance(new OfflineContextState(b,OfflineContextStage.AuthorityAssociated,true,false),OfflineContextStage.ClaimRecordedForModel,b));
    Reject(()=>OfflineContextStateValidator.Advance(new OfflineContextState(b,OfflineContextStage.ClaimRecordedForModel,false,false),OfflineContextStage.TerminalRetained,b));
    Reject(()=>OfflineContextStateValidator.Advance(new OfflineContextState(b,OfflineContextStage.SuspendedSetupForModel,true,false),OfflineContextStage.EvidenceReservedForModel,b));
    Reject(()=>OfflineContextStateValidator.Advance(new OfflineContextState(b,OfflineContextStage.TerminalRetained,true,false),OfflineContextStage.ReconciledForModel,b));
   });
   Test("context missing associations identifiers scenario budget nonce and copies",()=>{
    Reject(()=>OfflineContextStateValidator.Start(null));var data=Valid();object m=new object();
    Reject(()=>new OfflineContextBinding(data,null,m,m,m,m,m,m,m,(Scenario)1,new string('3',32),new string('4',32),new string('5',32),1000,new byte[32]));
    foreach(int index in Enumerable.Range(0,8)){object[] refs=Enumerable.Range(0,8).Select(x=>new object()).ToArray();refs[index]=null;Reject(()=>new OfflineContextBinding(data,refs[0],refs[1],refs[2],refs[3],refs[4],refs[5],refs[6],refs[7],(Scenario)1,new string('3',32),new string('4',32),new string('5',32),1000,Enumerable.Repeat((byte)1,32).ToArray()));}
    foreach(uint budget in new uint[]{0,60001})Reject(()=>new OfflineContextBinding(data,m,m,m,m,m,m,m,m,(Scenario)1,new string('3',32),new string('4',32),new string('5',32),budget,Enumerable.Repeat((byte)1,32).ToArray()));
    Reject(()=>new OfflineContextBinding(data,m,m,m,m,m,m,m,m,(Scenario)0,new string('3',32),new string('4',32),new string('5',32),1000,Enumerable.Repeat((byte)1,32).ToArray()));
    Reject(()=>new OfflineContextBinding(data,m,m,m,m,m,m,m,m,(Scenario)1,new string('0',32),new string('4',32),new string('5',32),1000,Enumerable.Repeat((byte)1,32).ToArray()));
    byte[] inputNonce=Enumerable.Repeat((byte)7,32).ToArray();var b=new OfflineContextBinding(data,m,m,m,m,m,m,m,m,(Scenario)1,new string('3',32),new string('4',32),new string('5',32),1000,inputNonce);inputNonce[0]=0;Need(b.ReservationNonce[0]==7,"nonce input alias");byte[] nonce=b.ReservationNonce;nonce[0]=0;Need(b.ReservationNonce[0]==7,"nonce output alias");
    foreach(byte[] invalid in new byte[][]{null,new byte[31],new byte[32],new byte[33]})Reject(()=>new OfflineContextBinding(data,m,m,m,m,m,m,m,m,(Scenario)1,new string('3',32),new string('4',32),new string('5',32),1000,invalid));
   });
   Console.WriteLine("AUTHORITY_CONTEXT_GROUPS_PASSED="+passed+" FAILED="+failed+" ASSERTIONS="+assertions);if(failed!=0)throw new Exception("AUTHORITY_CONTEXT_OFFLINE_TEST_FAILURE");
  }
 }
}
