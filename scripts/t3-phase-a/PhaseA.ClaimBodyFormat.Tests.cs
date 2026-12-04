using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using EtherMemories.PhaseA.R16B;

namespace EtherMemories.PhaseA.R16C3A {
 public static class ClaimBodyFormatTests {
  static int passed,failed,assertions;
  static readonly string I=new string('1',32),E=new string('2',32),T=new string('3',32),RunId=new string('4',32);
  const string Sid="S-1-5-18";
  static void Need(bool b,string m){assertions++;if(!b)throw new Exception(m);}
  static void Reject(Action a){bool rejected=false;try{a();}catch(ArgumentException){rejected=true;}Need(rejected,"invalid format accepted");}
  static void Test(string n,Action a){try{a();passed++;Console.WriteLine("PASS "+n);}catch(Exception e){failed++;Console.WriteLine("FAIL "+n+": "+e.Message);}}
  static byte[] Bytes(string s){return new UTF8Encoding(false,true).GetBytes(s);}
  static string Body(){return "phasea-production-claim-v1|"+I+"|"+E+"|"+T+"|"+RunId+"|"+Sid+"|PRODUCTION|READ_PROTECTED_AUTHORIZED|CLAIMED_UNRESOLVED\n";}
  static string Legacy(){return "phasea-synthetic-claim-v1|"+I+"|"+E+"|"+T+"|"+RunId+"|"+Sid+"|SYNTHETIC_OFFLINE|CONTROLLED_WAIT|CLAIMED_UNRESOLVED\n";}
  static byte[] Serialize(Scenario s){return OfflineClaimBodyCodec.Serialize(I,E,T,RunId,Sid,s);}
  static void Untrusted(OfflineClaimCompatibilityResult r){Need(!r.AuthorizationVerified&&!r.OperationCompleted&&!r.EligibilityRestored&&!r.CanDispatch&&!r.DurabilityVerified&&!r.ReplayPreventionVerified&&!r.CanCreateProductionClaim,"classification became authority");}
  public static void Run(){passed=failed=assertions=0;
   Test("all fifteen canonical scenarios serialize parse and round-trip",()=>{
    foreach(Scenario scenario in Enum.GetValues(typeof(Scenario))){byte[] b=Serialize(scenario);var r=OfflineClaimBodyCodec.Parse(b);
     Need(r.Installation==I&&r.Experiment==E&&r.Attempt==T&&r.Run==RunId&&r.ManagerSid==Sid&&r.Scenario==scenario,"roundtrip identifiers");
     string exact="phasea-production-claim-v1|"+I+"|"+E+"|"+T+"|"+RunId+"|"+Sid+"|PRODUCTION|"+scenario+"|CLAIMED_UNRESOLVED\n";
     Need(b.SequenceEqual(Bytes(exact))&&r.RawBytes.SequenceEqual(b)&&b.Length<=1024,"noncanonical output");
     Need(!r.AuthorizationVerified&&!r.OperationCompleted&&!r.DurabilityVerified&&!r.ReplayPreventionVerified&&r.EvidenceClass=="OFFLINE_FORMAT_ONLY_UNTRUSTED","valid parsed body promoted");
     var c=OfflineClaimCompatibility.Classify(OfflineClaimObjectState.ExistingFile,b);Need(c.Disposition=="ATTEMPT_CONSUMED"&&c.RecordKind==OfflineClaimRecordKind.ProductionFormatOnly,"valid existing classification");Untrusted(c);
    }
   });
   Test("disposable fixture read preserves bytes and consumed diagnostic",()=>{
    string root=Path.Combine(Path.GetTempPath(),"phasea-claim-format-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
    try{string path=Path.Combine(root,"untrusted-body.fixture");byte[] body=Serialize((Scenario)1);File.WriteAllBytes(path,body);var record=OfflineClaimBodyCodec.Parse(File.ReadAllBytes(path));var c=OfflineClaimCompatibility.Classify(OfflineClaimObjectState.ExistingFile,record.RawBytes);Need(File.ReadAllBytes(path).SequenceEqual(body)&&c.Disposition=="ATTEMPT_CONSUMED","fixture changed or reeligible");Untrusted(c);}finally{Directory.Delete(root,true);}
   });
   Test("missing trailing extra fields embedded controls and wrong literals reject",()=>{
    string s=Body();foreach(string bad in new[]{s.TrimEnd('\n'),s+"\n",s+"x",s.Replace("|PRODUCTION|","||"),s.Replace("|PRODUCTION|","|SYNTHETIC_OFFLINE|"),s.Replace("|PRODUCTION|","|PRODUCTION|extra|"),s.Replace("CLAIMED_UNRESOLVED","COMPLETED"),s.Replace("CLAIMED_UNRESOLVED","RECONCILED"),s.Replace("phasea-production-claim-v1","phasea-production-claim-v2"),s.Replace("|PRODUCTION|","|PROD\nUCTION|"),s.Replace("|PRODUCTION|","|PROD\rUCTION|"),s.Replace("|PRODUCTION|","|PROD\0UCTION|"),s.Replace("|PRODUCTION|","|PROD\tUCTION|")," "+s,s.Replace("\n","\r\n"),Legacy()})Reject(()=>OfflineClaimBodyCodec.Parse(Bytes(bad)));
   });
   Test("invalid identifiers SID and enum aliases reject in both directions",()=>{
    foreach(string id in new[]{new string('0',32),new string('A',32),new string('1',31),new string('1',33),"NOT_PROVISIONED"}){
     foreach(string original in new[]{I,E,T,RunId})Reject(()=>OfflineClaimBodyCodec.Parse(Bytes(Body().Replace(original,id))));
     Reject(()=>OfflineClaimBodyCodec.Serialize(id,E,T,RunId,Sid,(Scenario)1));Reject(()=>OfflineClaimBodyCodec.Serialize(I,id,T,RunId,Sid,(Scenario)1));Reject(()=>OfflineClaimBodyCodec.Serialize(I,E,id,RunId,Sid,(Scenario)1));Reject(()=>OfflineClaimBodyCodec.Serialize(I,E,T,id,Sid,(Scenario)1));
    }
    foreach(string sid in new[]{null,"","NOT_PROVISIONED","s-1-5-18","S-1-05-18","S-1-5-018","S-1-5-18|x","S-1-5-18\n"}){Reject(()=>OfflineClaimBodyCodec.Serialize(I,E,T,RunId,sid,(Scenario)1));if(sid!=null)Reject(()=>OfflineClaimBodyCodec.Parse(Bytes(Body().Replace(Sid,sid))));}
    foreach(string name in new[]{"1","01","read_protected_authorized"," READ_PROTECTED_AUTHORIZED","READ_PROTECTED_AUTHORIZED ","READ_PROTECTED_AUTHORIZED,CREATE_COMMITTED_AUTHORIZED","UNSUPPORTED"})Reject(()=>OfflineClaimBodyCodec.Parse(Bytes(Body().Replace("READ_PROTECTED_AUTHORIZED",name))));
    foreach(int n in new[]{0,16,255})Reject(()=>Serialize((Scenario)n));
   });
   Test("byte bound UTF8 BOM NUL and every truncation reject",()=>{
    Reject(()=>OfflineClaimBodyCodec.Parse(null));Reject(()=>OfflineClaimBodyCodec.Parse(new byte[0]));Reject(()=>OfflineClaimBodyCodec.Parse(new byte[1025]));Reject(()=>OfflineClaimBodyCodec.Parse(new byte[1024]));Reject(()=>OfflineClaimBodyCodec.Parse(new byte[]{0xc0,0xaf}));Reject(()=>OfflineClaimBodyCodec.Parse(new byte[]{0xef,0xbb,0xbf}.Concat(Bytes(Body())).ToArray()));
    byte[] b=Bytes(Body());for(int n=0;n<b.Length;n++){int length=n;Reject(()=>OfflineClaimBodyCodec.Parse(b.Take(length).ToArray()));}
    Reject(()=>OfflineClaimBodyCodec.Parse(Bytes(Body().Replace("PRODUCTION","PROD\u03bbUCTION"))));
   });
   Test("parsed record and bounded diagnostic snapshots are immutable",()=>{
    byte[] b=Serialize((Scenario)1);var r=OfflineClaimBodyCodec.Parse(b);var c=OfflineClaimCompatibility.Classify(OfflineClaimObjectState.ExistingFile,b);b[0]=0;Need(r.RawBytes[0]==112&&c.RawBytes[0]==112,"input byte alias");var rb=r.RawBytes;rb[0]=0;var cb=c.RawBytes;cb[0]=0;Need(r.RawBytes[0]==112&&c.RawBytes[0]==112,"output alias");
    foreach(Type t in new[]{typeof(OfflineClaimBody),typeof(OfflineClaimCompatibilityResult)})Need(t.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).All(f=>f.IsInitOnly),"mutable field "+t.Name);
   });
   Test("valid legacy remains synthetic never parsed or relabeled as production",()=>{
    byte[] b=Bytes(Legacy());var c=OfflineClaimCompatibility.Classify(OfflineClaimObjectState.ExistingFile,b);Need(c.RecordKind==OfflineClaimRecordKind.LegacySynthetic&&c.Disposition=="ATTEMPT_CONSUMED"&&c.OriginalEvidenceMarker=="SYNTHETIC_OFFLINE"&&c.RawBytes.SequenceEqual(b),"legacy evidence classification lost");Untrusted(c);Reject(()=>OfflineClaimBodyCodec.Parse(b));
    var bad=OfflineClaimCompatibility.Classify(OfflineClaimObjectState.ExistingFile,Bytes(Legacy().Replace("SYNTHETIC_OFFLINE","PRODUCTION")));Need(bad.RecordKind==OfflineClaimRecordKind.UnknownOrMalformed&&bad.Disposition=="ATTEMPT_CONSUMED","malformed legacy promoted");
   });
   Test("unknown partial corrupt and unreadable existing files stay consumed",()=>{
    foreach(byte[] b in new byte[][]{null,new byte[0],Bytes("partial-corrupt-record"),Bytes(Body().Substring(0,100)),new byte[]{0xff},Bytes(Body().Replace("phasea-production-claim-v1","unknown-version"))}){
     var c=OfflineClaimCompatibility.Classify(OfflineClaimObjectState.ExistingFile,b);Need(c.Disposition=="ATTEMPT_CONSUMED"&&c.RecordKind==OfflineClaimRecordKind.UnknownOrMalformed,"bad body restored eligibility");Need(c.BodyLength==(b==null?(int?)null:b.Length),"unknown length fabricated");Untrusted(c);
    }
   });
   Test("non-file inaccessible ambiguous and supplied absence cannot authorize",()=>{
    foreach(var state in new[]{OfflineClaimObjectState.ExistingOtherObject,OfflineClaimObjectState.UnavailableOrAmbiguous,OfflineClaimObjectState.ReportedAbsent})foreach(byte[] b in new byte[][]{null,new byte[0],Serialize((Scenario)1)}){var c=OfflineClaimCompatibility.Classify(state,b);Need(c.Disposition=="UNVERIFIED"&&c.RecordKind==OfflineClaimRecordKind.UnknownOrMalformed,"untrusted object state became proof");Untrusted(c);}
    Reject(()=>OfflineClaimCompatibility.Classify((OfflineClaimObjectState)255,null));
   });
   Test("oversized diagnostic input is bounded never parsed or changed",()=>{
    byte[] b=Enumerable.Repeat((byte)65,1025).ToArray();var c=OfflineClaimCompatibility.Classify(OfflineClaimObjectState.ExistingFile,b);Need(c.Disposition=="ATTEMPT_CONSUMED"&&c.BodyLength==1025&&!c.HasCompleteBodyBytes&&c.RawBytes==null&&b.All(x=>x==65),"oversized input copied/promoted/changed");Untrusted(c);
   });
   Console.WriteLine("CLAIM_BODY_GROUPS_PASSED="+passed+" FAILED="+failed+" ASSERTIONS="+assertions);if(failed!=0)throw new Exception("CLAIM_BODY_OFFLINE_TEST_FAILURE");
  }
 }
}
