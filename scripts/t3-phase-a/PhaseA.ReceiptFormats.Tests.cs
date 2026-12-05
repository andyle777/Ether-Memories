using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Globalization;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Diagnostics;
using System.Collections.Generic;
using EtherMemories.PhaseA.R16B;

namespace EtherMemories.PhaseA.R16C3B {
 public static class ReceiptFormatsTests {
  static int passed,failed,assertions;
  static ReceiptValue S(string s){return ReceiptValue.String(s);}static ReceiptValue U(uint n){return ReceiptValue.UInt(n);}static ReceiptValue B(bool b){return ReceiptValue.Bool(b);}static ReceiptValue N(){return ReceiptValue.Null;}
  static ReceiptValue O(string fields,params ReceiptValue[] values){return ReceiptValue.Object(fields.Split(','),values);}static ReceiptValue A(params ReceiptValue[] values){return ReceiptValue.Array(values);}
  static ReceiptValue Obs(ReceiptValue v){return O("state,value,win32Error,reason",S("OBSERVED"),v,N(),S("NONE"));}
  static ReceiptValue Unknown(string reason){return O("state,value,win32Error,reason",S("UNAVAILABLE"),N(),N(),S(reason));}
  static ReceiptValue Error(string reason,uint? error){return O("state,value,win32Error,reason",S("FAILED"),N(),error.HasValue?U(error.Value):N(),S(reason));}
  static string Id(char c){return new string(c,32);}static string Hash(char c){return new string(c,64);}
  static ReceiptValue Association(){return O("installation,hostBindingId,experiment,attempt,controllerRun,sessionId,reservationId,scenario,workerSha256,authoritySha256",S(Id('1')),S(Id('2')),S(Id('3')),S(Id('4')),S(Id('5')),S(Id('6')),S(Id('7')),S("READ_PROTECTED_AUTHORIZED"),S(Hash('8')),S(Hash('9')));}
  static ReceiptValue Clock(){return O("domainId,frequency,reservationTick,observationStartTick,observationEndTick,effectiveDeadlineTick",S(Id('a')),S("10000000"),S("100"),S("110"),S("120"),S("1000"));}
  static ReceiptValue Identity(bool directory){return O("volumeSerial,fileIndex,attributes,links",S("1234abcd"),S("0000000000000001"),S(directory?"00000010":"00000080"),U(1));}
  static string Sd(){var sd=new RawSecurityDescriptor("O:SYG:SYD:(A;;FR;;;WD)");byte[] b=new byte[sd.BinaryLength];sd.GetBinaryForm(b,0);return Convert.ToBase64String(b);}
  static string LargeSd(){var acl=new RawAcl(2,3274);for(int i=0;i<3274;i++)acl.InsertAce(i,new CommonAce(AceFlags.None,AceQualifier.AccessAllowed,1,new SecurityIdentifier(i==0?"S-1-5-32-545":"S-1-1-0"),false,null));var system=new SecurityIdentifier("S-1-5-18");var sd=new RawSecurityDescriptor(ControlFlags.SelfRelative|ControlFlags.DiscretionaryAclPresent,system,system,null,acl);byte[] bytes=new byte[sd.BinaryLength];sd.GetBinaryForm(bytes,0);if(bytes.Length!=65536)throw new Exception("large in-memory descriptor size "+bytes.Length);return Convert.ToBase64String(bytes);}
  static ReceiptValue DirectoryFact(string descriptor){return O("presence,identity,securityDescriptor",Obs(B(true)),Obs(Identity(true)),Obs(S(descriptor)));}
  static readonly string[] Inventory={"protected/original.bin","protected/committed.bin","protected/rejected.bin","protected/original.bin.renamed","control/original.bin","protected/witness-authorized.bin","control/witness-permissive.bin","control/original.bin.renamed"};
  static ReceiptValue Fixture(string descriptor){
   var entries=Inventory.Select(name=>O("logicalName,presence,identity,length,verificationReadDigest,securityDescriptor",S(name),Obs(B(true)),Obs(Identity(false)),Obs(S("0")),Obs(S(Hash('0'))),Obs(S(descriptor)))).ToArray();
   return Receipt("phasea.fixture-binding.receipt.v1",O("rootPath,rootDirectory,protectedDirectory,controlDirectory,entries",S("C:\\untrusted-receipt-fixture"),DirectoryFact(descriptor),DirectoryFact(descriptor),DirectoryFact(descriptor),A(entries)));
  }
  static ReceiptValue Token(bool child){
   var values=new[]{Obs(S("S-1-5-18")),Obs(B(true)),Obs(B(false)),Obs(B(false)),Obs(B(true)),Obs(S("0000000000000001")),Obs(S("0000000000000002")),Obs(S("0000000000000003"))};
   string names="sid,primary,admin,elevated,standard,tokenId,authenticationId,modifiedId";
   return child?O("pid,createdAtUtc,"+names,new[]{Obs(U(123)),Obs(S("2026-12-05T01:02:03.1234567Z"))}.Concat(values).ToArray()):O(names,values);
  }
  static ReceiptValue Acquisition(){return Receipt("phasea.acquisition-binding.receipt.v1",O("phase,role,expectedAccountSid,ownerRef,launcherRef,tokenOwnerRef,jobOwnerRef,requestedCreationFlags,resumeInvoked,childIdentity,launchTokenBefore,launchTokenAfter,childTokenFirst,childTokenSecond,childTokenFinal,contained",S("PRE_DISPATCH"),S("broker"),S("S-1-5-18"),S(Id('b')),S(Id('c')),S(Id('d')),S(Id('e')),Obs(S("00000004")),Obs(B(false)),O("pid,createdAtUtc",Obs(U(123)),Obs(S("2026-12-05T01:02:03.1234567Z"))),Token(false),Token(false),Token(true),Token(true),Token(true),Obs(B(true))));}
  static ReceiptValue Receipt(string schema,ReceiptValue facts){return O("schema,receiptId,managerEpoch,association,clock,observationState,facts",S(schema),S(Id('f')),S(Id('a')),Association(),Clock(),S("COMPLETE"),facts);}
  static ReceiptValue Change(ReceiptValue root,string path,ReceiptValue value){return ChangeAt(root,path.Split('.'),0,value);}
  static ReceiptValue ChangeAt(ReceiptValue node,string[] path,int at,ReceiptValue value){
   if(at==path.Length)return value;var children=Enumerable.Range(0,node.Count).Select(i=>node.Get(i)).ToArray();
   if(node.Kind==ReceiptKind.Array){int n=int.Parse(path[at],CultureInfo.InvariantCulture);children[n]=ChangeAt(children[n],path,at+1,value);return A(children);}
   var names=Enumerable.Range(0,node.Count).Select(i=>node.Name(i)).ToArray();int index=Array.IndexOf(names,path[at]);if(index<0)throw new Exception("bad test path "+path[at]);children[index]=ChangeAt(children[index],path,at+1,value);return ReceiptValue.Object(names,children);
  }
  static ReceiptValue AllUnknown(ReceiptValue n){
   if(n.Kind==ReceiptKind.Object&&n.Count==4&&n.Name(0)=="state"&&n.Name(1)=="value")return Unknown("NOT_OBSERVED");
   if(n.Kind==ReceiptKind.Array)return A(Enumerable.Range(0,n.Count).Select(i=>AllUnknown(n.Get(i))).ToArray());
   if(n.Kind==ReceiptKind.Object)return ReceiptValue.Object(Enumerable.Range(0,n.Count).Select(i=>n.Name(i)).ToArray(),Enumerable.Range(0,n.Count).Select(i=>AllUnknown(n.Get(i))).ToArray());return n;
  }
  static void Need(bool b,string m){assertions++;if(!b)throw new Exception(m);}static void Reject(Action a){bool rejected=false;try{a();}catch(ArgumentException){rejected=true;}Need(rejected,"invalid receipt accepted");}
  static void Test(string n,Action a){try{a();passed++;Console.WriteLine("PASS "+n);}catch(Exception e){failed++;Console.WriteLine("FAIL "+n+": "+e.Message);}}
  static void Untrusted(OfflineReceipt r){Need(!r.AuthorityVerified&&!r.AuthenticProducerVerified&&!r.CanDispatch&&r.EvidenceClass=="OFFLINE_RECEIPT_FORMAT_UNTRUSTED","format promoted to authority");}
  static string Text(byte[] b){return new UTF8Encoding(false,true).GetString(b);}static byte[] Bytes(string s){return new UTF8Encoding(false,true).GetBytes(s);}
  public static void Run(){passed=failed=assertions=0;
   Test("both exact schemas positive canonical roundtrip",()=>{foreach(var root in new[]{Fixture(Sd()),Acquisition()}){var r=OfflineReceiptFormats.FromUntrustedValue(root);var p=OfflineReceiptFormats.Parse(r.CanonicalBytes);Untrusted(p);Need(p.ObservationState=="COMPLETE"&&p.CanonicalBytes.SequenceEqual(r.CanonicalBytes),"roundtrip");Need(Text(p.CanonicalBytes).EndsWith("}\n",StringComparison.Ordinal)&&p.CanonicalBytes.Count(x=>x==10)==1,"project canonical terminator");if(p.Schema==OfflineReceiptFormats.FixtureSchema)Need(Text(p.CanonicalBytes).Contains("\"rootPath\":\"C:\\\\untrusted-receipt-fixture\""),"literal backslash-u path encoding");}});
   Test("partial failed adverse and genuine zero observations preserved",()=>{
    var a=Change(Acquisition(),"facts.childTokenFirst.primary",Obs(B(false)));a=Change(a,"facts.contained",Obs(B(false)));a=Change(a,"facts.childTokenFinal.sid",Error("API_ERROR",5));a=Change(a,"observationState",S("PARTIAL"));var p=OfflineReceiptFormats.Parse(OfflineReceiptFormats.Serialize(a));Untrusted(p);Need(!p.Root.Get("facts").Get("childTokenFirst").Get("primary").Get("value").AsBool()&&!p.Root.Get("facts").Get("contained").Get("value").AsBool(),"adverse false erased");Need(p.Root.Get("facts").Get("childTokenFinal").Get("sid").Get("win32Error").AsUInt()==5,"native error erased");
    var failedRecord=Change(AllUnknown(Acquisition()),"observationState",S("FAILED"));Need(OfflineReceiptFormats.FromUntrustedValue(failedRecord).ObservationState=="FAILED","failed observations fabricated");
    var zero=Change(Acquisition(),"facts.launchTokenAfter.tokenId",Obs(S(new string('0',16))));Need(OfflineReceiptFormats.FromUntrustedValue(zero).Root.Get("facts").Get("launchTokenAfter").Get("tokenId").Get("value").AsString()==new string('0',16),"observed zero became unknown");
   });
   Test("absent entry applicability and directory digest",()=>{
    var f=Fixture(Sd());f=Change(f,"facts.entries.1.presence",Obs(B(false)));foreach(string field in new[]{"identity","length","verificationReadDigest","securityDescriptor"})f=Change(f,"facts.entries.1."+field,Unknown("NOT_APPLICABLE"));Need(OfflineReceiptFormats.FromUntrustedValue(f).ObservationState=="COMPLETE","observed absence became partial");
    Reject(()=>OfflineReceiptFormats.Serialize(Change(Fixture(Sd()),"facts.entries.0.identity",Unknown("NOT_APPLICABLE"))));
    var dir=Change(Fixture(Sd()),"facts.entries.0.identity",Obs(Identity(true)));dir=Change(dir,"facts.entries.0.verificationReadDigest",Unknown("NOT_APPLICABLE"));Need(OfflineReceiptFormats.FromUntrustedValue(dir).ObservationState=="COMPLETE","directory digest applicability");
   });
   Test("invalid observation declarations state reasons values and codes",()=>{
    var a=Acquisition();foreach(var invalid in new[]{Unknown("NONE"),Error("NOT_OBSERVED",5),O("state,value,win32Error,reason",S("OBSERVED"),N(),N(),S("NONE")),O("state,value,win32Error,reason",S("UNAVAILABLE"),N(),U(5),S("NOT_OBSERVED")),Unknown("NOT_APPLICABLE")})Reject(()=>OfflineReceiptFormats.Serialize(Change(a,"facts.contained",invalid)));
    Reject(()=>OfflineReceiptFormats.Serialize(Change(a,"observationState",S("PARTIAL"))));Reject(()=>OfflineReceiptFormats.Serialize(Change(a,"observationState",S("FAILED"))));
    var partial=Change(Change(a,"facts.contained",Unknown("NOT_OBSERVED")),"observationState",S("PARTIAL"));Need(OfflineReceiptFormats.FromUntrustedValue(partial).ObservationState=="PARTIAL","partial rejected");
   });
   Test("canonical properties order escaping whitespace UTF8 and terminator",()=>{
    byte[] bytes=OfflineReceiptFormats.Serialize(Fixture(Sd()));string s=Text(bytes);
    foreach(string bad in new[]{" "+s,s+"\n",s.TrimEnd('\n'),s.Replace("{\"schema\"","{ \"schema\""),s.Replace("\"schema\"","\"sch\\u0065ma\""),s.Replace("C:\\\\untrusted","C:\\u005cuntrusted"),s.Replace("\"schema\":","\"schema\":\"x\",\"schema\":"),s.Replace("\"schema\":","\"extra\":null,\"schema\":"),s.Replace("\"schema\"","\"Schema\""),s.Replace("\n","\r\n")})Reject(()=>OfflineReceiptFormats.Parse(Bytes(bad)));
    Reject(()=>OfflineReceiptFormats.Parse(new byte[]{0xef,0xbb,0xbf}.Concat(bytes).ToArray()));Reject(()=>OfflineReceiptFormats.Parse(new byte[]{0xc0,0xaf}));Reject(()=>OfflineReceiptFormats.Parse(new byte[]{0}));
    var unicode=Change(Fixture(Sd()),"facts.rootPath",S("C:\\untrusted-\u03bb-\U0001f642"));Need(Text(OfflineReceiptFormats.Serialize(unicode)).Contains("\u03bb"),"Unicode normalized/escaped");
   });
   Test("shared type bounds closed members and fixed inventory",()=>{
    var f=Fixture(Sd());foreach(string id in new[]{"NOT_PROVISIONED",new string('0',32),new string('A',32)})Reject(()=>OfflineReceiptFormats.Serialize(Change(f,"association.installation",S(id))));
    foreach(string tick in new[]{"01","-1","9223372036854775808"})Reject(()=>OfflineReceiptFormats.Serialize(Change(f,"clock.frequency",S(tick))));
    Reject(()=>OfflineReceiptFormats.Serialize(Change(f,"clock.frequency",S("0"))));Reject(()=>OfflineReceiptFormats.Serialize(Change(f,"facts.entries.0.length",Obs(S("18446744073709551616")))));
    Reject(()=>OfflineReceiptFormats.Serialize(Change(f,"facts.entries.0.logicalName",S("caller/selected.bin"))));Reject(()=>OfflineReceiptFormats.Serialize(Change(f,"facts.entries",A(f.Get("facts").Get("entries").Get(0)))));
    Reject(()=>OfflineReceiptFormats.Serialize(Change(Acquisition(),"facts.role",S("legacy"))));Reject(()=>OfflineReceiptFormats.Serialize(Change(Acquisition(),"facts.childIdentity.pid",Obs(U(0)))));Reject(()=>OfflineReceiptFormats.Serialize(Change(Acquisition(),"facts.childIdentity.createdAtUtc",Obs(S("2026-02-30T00:00:00.0000000Z")))));
    Reject(()=>OfflineReceiptFormats.Serialize(Change(f,"facts.rootDirectory.securityDescriptor",Obs(S(Convert.ToBase64String(new byte[20]))))));Reject(()=>OfflineReceiptFormats.Serialize(Change(f,"facts.rootDirectory.securityDescriptor",Obs(S(Sd()+"\n")))));
   });
   Test("clock consistency unknown timestamps late data not eligibility",()=>{
    var a=Acquisition();Reject(()=>OfflineReceiptFormats.Serialize(Change(a,"clock.observationStartTick",S("99"))));Reject(()=>OfflineReceiptFormats.Serialize(Change(a,"clock.observationEndTick",S("109"))));
    var unknown=Change(Change(a,"clock.observationStartTick",N()),"observationState",S("PARTIAL"));Need(OfflineReceiptFormats.FromUntrustedValue(unknown).ObservationState=="PARTIAL","unknown time fabricated");
    var late=Change(a,"clock.observationEndTick",S("1000"));var r=OfflineReceiptFormats.FromUntrustedValue(late);Need(r.ObservationState=="COMPLETE"&&!r.CanDispatch,"late facts erased or success eligibility granted");
   });
   Test("supplied association matches data only rejects each mismatched identity",()=>{
    var f=OfflineReceiptFormats.FromUntrustedValue(Fixture(Sd()));var a=OfflineReceiptFormats.FromUntrustedValue(Acquisition());OfflineReceiptFormats.RequireSameSuppliedContext(f,a);Untrusted(f);Untrusted(a);
    foreach(string field in new[]{"installation","hostBindingId","experiment","attempt","controllerRun","sessionId","reservationId"}){var changed=OfflineReceiptFormats.FromUntrustedValue(Change(Acquisition(),"association."+field,S(Id('b'))));Reject(()=>OfflineReceiptFormats.RequireSameSuppliedContext(f,changed));}
    foreach(string field in new[]{"workerSha256","authoritySha256"})Reject(()=>OfflineReceiptFormats.RequireSameSuppliedContext(f,OfflineReceiptFormats.FromUntrustedValue(Change(Acquisition(),"association."+field,S(Hash('b'))))));
    foreach(string field in new[]{"frequency","reservationTick","effectiveDeadlineTick"}){string replacement=field=="frequency"?"20000000":field=="reservationTick"?"99":"2000";Reject(()=>OfflineReceiptFormats.RequireSameSuppliedContext(f,OfflineReceiptFormats.FromUntrustedValue(Change(Acquisition(),"clock."+field,S(replacement)))));}
    Reject(()=>OfflineReceiptFormats.RequireSameSuppliedContext(f,OfflineReceiptFormats.FromUntrustedValue(Change(Acquisition(),"managerEpoch",S(Id('b'))))));Reject(()=>OfflineReceiptFormats.RequireSameSuppliedContext(f,OfflineReceiptFormats.FromUntrustedValue(Change(Acquisition(),"clock.domainId",S(Id('b'))))));
   });
   Test("immutable tree input and byte copies plus no producer surface",()=>{
    string[] names={"x"};ReceiptValue[] children={S("original")};var v=ReceiptValue.Object(names,children);names[0]="changed";children[0]=S("changed");Need(v.Name(0)=="x"&&v.Get(0).AsString()=="original","tree aliases caller arrays");
    byte[] b=OfflineReceiptFormats.Serialize(Acquisition());var r=OfflineReceiptFormats.Parse(b);b[0]=0;var copy=r.CanonicalBytes;copy[0]=0;Need(r.CanonicalBytes[0]==123,"receipt aliases input/output");
    var constructors=typeof(OfflineReceipt).GetConstructors(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);Need(constructors.Length==1&&constructors[0].IsPrivate,"raw representation construction bypasses validated factories");
    var direct=OfflineReceiptFormats.FromUntrustedValue(Acquisition());var directCopy=direct.CanonicalBytes;directCopy[0]=0;Need(direct.CanonicalBytes[0]==123,"immutable representation aliases factory output");
    Need(OfflineReceiptFormats.Parse(direct.CanonicalBytes).Schema==direct.Schema,"factory root/canonical mismatch");
    foreach(Type type in new[]{typeof(ReceiptValue),typeof(OfflineReceipt)})Need(type.GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).All(x=>x.IsInitOnly),"mutable field");
   });
   Test("oversize malicious structure and truncated data reject",()=>{
    Reject(()=>OfflineReceiptFormats.Parse(null));Reject(()=>OfflineReceiptFormats.Parse(new byte[1048577]));Reject(()=>OfflineReceiptFormats.Parse(new byte[0]));
    Reject(()=>OfflineReceiptFormats.Parse(Bytes(new string('[',100)+new string(']',100)+"\n")));Reject(()=>OfflineReceiptFormats.Parse(Bytes("["+String.Join(",",Enumerable.Repeat("null",100))+ "]\n")));
    byte[] bytes=OfflineReceiptFormats.Serialize(Acquisition());foreach(int length in new[]{1,4,100,bytes.Length-2,bytes.Length-1})Reject(()=>OfflineReceiptFormats.Parse(bytes.Take(length).ToArray()));
    Reject(()=>ReceiptCanonicalJson.Encode(S(new string('x',1048576))));
    string wide="null";for(int depth=0;depth<4;depth++)wide="["+String.Join(",",Enumerable.Repeat(wide,8))+"]";bool nodeBound=false;try{OfflineReceiptFormats.Parse(Bytes(wide+"\n"));}catch(ArgumentException e){nodeBound=e.Message=="RECEIPT_STRUCTURE_BOUND";}Need(nodeBound,"node budget was not enforced before schema validation");
   });
   Test("near-limit complete fixture preserves all maximum descriptor bytes",()=>{
    string sd=LargeSd();byte[] encoded=OfflineReceiptFormats.Serialize(Fixture(sd));Need(encoded.Length>950000&&encoded.Length<=1048576,"large valid fixture did not exercise individual size bound");var parsed=OfflineReceiptFormats.Parse(encoded);Need(parsed.Root.Get("facts").Get("rootDirectory").Get("securityDescriptor").Get("value").AsString()==sd,"large descriptor changed/truncated");Untrusted(parsed);
    string tooLarge=Convert.ToBase64String(Convert.FromBase64String(sd).Concat(new byte[]{0}).ToArray());Reject(()=>OfflineReceiptFormats.Serialize(Change(Fixture(Sd()),"facts.rootDirectory.securityDescriptor",Obs(S(tooLarge)))));
   });
   Test("malformed descriptor offsets and canonical scalar spellings reject",()=>{
    // Owner/group/DACL are present in this descriptor. Do not treat the unused
    // SACL offset as an observed SACL or impose normalization on retained bytes.
    byte[] original=Convert.FromBase64String(Sd());foreach(int offset in new[]{4,8,16}){byte[] bad=(byte[])original.Clone();for(int i=0;i<4;i++)bad[offset+i]=255;string invalid=Convert.ToBase64String(bad);Reject(()=>OfflineReceiptFormats.Serialize(Change(Fixture(Sd()),"facts.rootDirectory.securityDescriptor",Obs(S(invalid)))));}
    string text=Text(OfflineReceiptFormats.Serialize(Acquisition()));foreach(string bad in new[]{text.Replace("\"value\":123","\"value\":0123"),text.Replace("\"value\":123","\"value\":123.0"),text.Replace("\"value\":123","\"value\":1.23e2"),text.Replace("\"value\":123","\"value\":-1")})Reject(()=>OfflineReceiptFormats.Parse(Bytes(bad)));
    Reject(()=>OfflineReceiptFormats.Serialize(Change(Acquisition(),"facts.expectedAccountSid",S("S-1-05-18"))));
   });
   Test("adverse complete receipt and known zero error remain distinct from unknown",()=>{
    var a=Change(Acquisition(),"facts.childTokenFirst.sid",Obs(S("S-1-5-32-545")));a=Change(a,"facts.launchTokenAfter.modifiedId",Obs(S("00000000000000ff")));var parsed=OfflineReceiptFormats.FromUntrustedValue(a);Need(parsed.ObservationState=="COMPLETE"&&parsed.Root.Get("facts").Get("childTokenFirst").Get("sid").Get("value").AsString()=="S-1-5-32-545","observed mismatch rejected/erased");Untrusted(parsed);
    var partial=Change(Change(a,"facts.contained",Error("API_ERROR",0)),"observationState",S("PARTIAL"));Need(OfflineReceiptFormats.FromUntrustedValue(partial).Root.Get("facts").Get("contained").Get("win32Error").AsUInt()==0,"observed error zero fabricated as unknown");
    var different=Change(Change(Acquisition(),"association.scenario",S("READ_PROTECTED_DENIED")),"facts.role",S("legacy"));Reject(()=>OfflineReceiptFormats.RequireSameSuppliedContext(OfflineReceiptFormats.FromUntrustedValue(Fixture(Sd())),OfflineReceiptFormats.FromUntrustedValue(different)));
   });
   Test("unchanged v1 v2 format boundaries reject receipt data",()=>{
    var q=PhaseAWorkerRequest.Parse(new System.Collections.Hashtable{{"schema","phasea.worker.synthetic.v1"},{"experiment",Id('1')},{"attempt",Id('2')},{"operation","CONTROLLED_WAIT"},{"budgetMs",1000},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});
    var v2=new WireRequest((Scenario)1,Id('1'),Id('2'),Id('3'),Id('4'),Enumerable.Repeat((byte)1,32).ToArray(),1000);byte[] receipt=OfflineReceiptFormats.Serialize(Acquisition());
    Reject(()=>PhaseATransportProtocol.DecodeRequest(receipt));Reject(()=>OperationProtocolV2.DecodeRequest(receipt,v2));Reject(()=>OfflineReceiptFormats.Parse(PhaseATransportProtocol.EncodeRequest(q)));Reject(()=>OfflineReceiptFormats.Parse(OperationProtocolV2.EncodeRequest(v2)));
   });
   Console.WriteLine("RECEIPT_FORMAT_GROUPS_PASSED="+passed+" FAILED="+failed+" ASSERTIONS="+assertions);if(failed!=0)throw new Exception("RECEIPT_FORMAT_TEST_FAILURE");
  }
  static int resourceSink;
  static long[] AllocationTrials(Action action,int count){var values=new long[count];for(int i=0;i<count;i++){long before=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;action();values[i]=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize-before;}return values;}
  static void Collect(){GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();}
  static string Numbers(long[] values){return "["+String.Join(",",values.Select(x=>x.ToString(CultureInfo.InvariantCulture)))+"]";}
  static string MeasureProfile(string name,ReceiptValue model){
   byte[] encoded=OfflineReceiptFormats.Serialize(model);var warm=OfflineReceiptFormats.Parse(encoded);resourceSink+=warm.ParsedNodes;
   long[] parse=AllocationTrials(()=>{var value=OfflineReceiptFormats.Parse(encoded);resourceSink+=value.ParsedNodes;},3);
   long[] serialize=AllocationTrials(()=>{var value=OfflineReceiptFormats.Serialize(model);resourceSink+=value.Length;},3);
   long[] copy=AllocationTrials(()=>{byte[] bytes=warm.CanonicalBytes;resourceSink+=bytes.Length;},3);
   Collect();long baseline=GC.GetTotalMemory(true);var retained=new List<OfflineReceipt>();for(int i=0;i<128;i++)retained.Add(OfflineReceiptFormats.Parse(encoded));long after=GC.GetTotalMemory(true);long retainedDelta=after-baseline;
   long peak,privateBytes;using(var process=Process.GetCurrentProcess()){peak=process.PeakWorkingSet64;privateBytes=process.PrivateMemorySize64;}
   GC.KeepAlive(retained);retained.Clear();retained=null;Collect();long released=GC.GetTotalMemory(true);
   return "{\"profile\":\""+name+"\",\"encodedBytes\":"+encoded.Length+",\"parsedNodes\":"+warm.ParsedNodes+",\"parseAllocatedBytes\":"+Numbers(parse)+",\"serializeAllocatedBytes\":"+Numbers(serialize)+",\"defensiveCopyAllocatedBytes\":"+Numbers(copy)+",\"retainedCount\":128,\"baselineHeapBytes\":"+baseline+",\"retainedHeapDeltaBytes\":"+retainedDelta+",\"afterReleaseHeapBytes\":"+released+",\"processPeakWorkingSetBytes\":"+peak+",\"processPrivateBytes\":"+privateBytes+"}";
  }
  public static void MeasureResources(string evidenceDirectory){
   Directory.CreateDirectory(evidenceDirectory);AppDomain.MonitoringIsEnabled=true;var clock=Stopwatch.StartNew();
   string[] rows={MeasureProfile("fixture-small",Fixture(Sd())),MeasureProfile("acquisition-complete",Acquisition()),MeasureProfile("fixture-near-limit",Fixture(LargeSd()))};
   byte[] oversized=new byte[1048577];long[] rejected=AllocationTrials(()=>{bool denied=false;try{OfflineReceiptFormats.Parse(oversized);}catch(ArgumentException){denied=true;}if(!denied)throw new Exception("oversize accepted");},3);
   long beforeBatch=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;for(int i=0;i<1000;i++){try{OfflineReceiptFormats.Parse(oversized);throw new Exception("oversize accepted");}catch(ArgumentException){}}long batchAllocated=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize-beforeBatch;
   string json="{\"classification\":\"OFFLINE_RESOURCE_OBSERVATIONS_NOT_PS_APPROVAL\",\"runtime\":\""+Environment.Version+"\",\"osVersion\":\""+Environment.OSVersion.Version+"\",\"is64BitProcess\":"+(Environment.Is64BitProcess?"true":"false")+",\"individualLimitBytes\":1048576,\"existingCoordinatorCountsChanged\":false,\"maxDepth\":16,\"maxNodes\":4096,\"maxObjectMembers\":32,\"maxArrayItems\":8,\"allocationMetric\":\"AppDomain.MonitoringTotalAllocatedMemorySize delta; allocation blocks can produce zero deltas, not zero-allocation proof\",\"profiles\":["+String.Join(",",rows)+"],\"oversizeRejectAllocatedBytes\":"+Numbers(rejected)+",\"oversizeRejectBatchCount\":1000,\"oversizeRejectBatchAllocatedBytes\":"+batchAllocated+",\"elapsedSeconds\":"+clock.Elapsed.TotalSeconds.ToString("F3",CultureInfo.InvariantCulture)+",\"aggregateProductionMemoryApproval\":\"PENDING_PS\"}";
   File.WriteAllText(Path.Combine(evidenceDirectory,"RESOURCE-OBSERVATIONS.json"),json,new UTF8Encoding(false));Console.WriteLine(json);
  }
 }
}
