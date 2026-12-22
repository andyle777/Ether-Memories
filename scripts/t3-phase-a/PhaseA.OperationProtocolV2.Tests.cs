using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

// Synthetic wire values and association expectations only. No fixture or authority issuer.
namespace EtherMemories.PhaseA.R16B {
 public static class ProtocolV2Tests {
  static int passed, failed, assertions;
  static readonly byte[] ReadA=Hex("559aead08264d5795d3909718cdd05abd49572e84fe55590eef31a88a08fdffd");
  static readonly byte[] Empty=Hex("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855");
  static void Need(bool value,string message){assertions++;if(!value)throw new Exception(message);}
  static void Reject(Action action){bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}Need(rejected,"invalid wire data accepted");}
  static void Test(string name,Action body){try{body();passed++;Console.WriteLine("PASS "+name);}catch(Exception e){failed++;Console.WriteLine("FAIL "+name+": "+e.Message);}}
  static byte[] Fill(byte value){var b=new byte[32];for(int i=0;i<b.Length;i++)b[i]=value;return b;}
  static byte[] Hex(string text){var b=new byte[text.Length/2];for(int i=0;i<b.Length;i++)b[i]=Convert.ToByte(text.Substring(i*2,2),16);return b;}
  static string HexText(byte[] b){return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
  static byte[] Copy(byte[] b){return (byte[])b.Clone();}
  static byte[] Join(byte[] a,byte[] b){var c=new byte[a.Length+b.Length];Buffer.BlockCopy(a,0,c,0,a.Length);Buffer.BlockCopy(b,0,c,a.Length,b.Length);return c;}
  static WireRequest Request(int scenario){return new WireRequest((Scenario)scenario,new string('a',32),new string('b',32),new string('c',32),new string('d',32),Fill(17),1000);}
  static ResponseExpectation Expect(WireRequest q){return new ResponseExpectation(q,4096,false);}
  static WireResult Result(WireRequest q,Outcome o,Reason reason,uint error,ulong count,byte[] digest,Facts facts){return new WireResult(q,o,reason,error,count,digest,facts);}
  static WireResult Allowed(WireRequest q){
   Operation op=OperationProtocolV2.OperationOf(q.Scenario);
   if(op==Operation.Read)return Result(q,Outcome.ALLOWED,Reason.NONE,0,1,ReadA,(Facts)23);
   if(op==Operation.Create||op==Operation.Overwrite)return Result(q,Outcome.ALLOWED,Reason.NONE,0,1,new byte[32],(Facts)27);
   return Result(q,Outcome.ALLOWED,Reason.NONE,0,0,new byte[32],(Facts)3);
  }
  static byte[] RequestBytes(){return OperationProtocolV2.EncodeRequest(Request(1));}
  static byte[] ResultBytes(){var q=Request(1);return OperationProtocolV2.EncodeResult(Allowed(q),Expect(q));}
  static void BadResult(WireRequest q,Outcome o,Reason r,uint error,ulong count,byte[] digest,Facts flags){Reject(()=>OperationProtocolV2.EncodeResult(Result(q,o,r,error,count,digest,flags),Expect(q)));}
  public static void Run(){
   passed=failed=assertions=0;
   Test("closed enum tables and operation mapping",()=>{
    string[] ids={"READ_PROTECTED_AUTHORIZED","CREATE_COMMITTED_AUTHORIZED","READ_COMMITTED_AUTHORIZED","READ_PROTECTED_DENIED","OVERWRITE_PROTECTED_DENIED","CREATE_REJECTED_DENIED","DELETE_PROTECTED_DENIED","RENAME_PROTECTED_DENIED","READ_CONTROL_PERMISSIVE","OVERWRITE_PROTECTED_AUTHORIZED_CONTROL","OVERWRITE_CONTROL_PERMISSIVE","CREATE_AUTHORIZED_PROBE","CREATE_CONTROL_PROBE","DELETE_CONTROL_PERMISSIVE","RENAME_CONTROL_PERMISSIVE"};
    Operation[] ops={Operation.Read,Operation.Create,Operation.Read,Operation.Read,Operation.Overwrite,Operation.Create,Operation.Delete,Operation.Rename,Operation.Read,Operation.Overwrite,Operation.Overwrite,Operation.Create,Operation.Create,Operation.Delete,Operation.Rename};
    Need(Enum.GetValues(typeof(Scenario)).Length==15&&Enum.GetValues(typeof(Outcome)).Length==5&&Enum.GetValues(typeof(Reason)).Length==14&&Enum.GetValues(typeof(Facts)).Length==5,"closed table size");
    for(int i=0;i<15;i++)Need(((Scenario)(i+1)).ToString()==ids[i]&&OperationProtocolV2.OperationOf((Scenario)(i+1))==ops[i],"selector mapping");
    Reject(()=>OperationProtocolV2.OperationOf((Scenario)0));Reject(()=>OperationProtocolV2.OperationOf((Scenario)16));
   });
   for(int i=1;i<=15;i++){int selector=i;
    Test("selector "+selector+" request and actual ALLOWED/denied round trips",()=>{
     var q=Request(selector);var frame=OperationProtocolV2.EncodeRequest(q);var decoded=OperationProtocolV2.DecodeRequest(frame,q);
     Need(frame.Length==172&&frame[0]==168&&frame[4]==2&&frame[5]==1&&frame[6]==selector&&frame[7]==0,"request boundaries");
     Need(decoded.Scenario==q.Scenario&&decoded.Installation==q.Installation&&decoded.Experiment==q.Experiment&&decoded.Attempt==q.Attempt&&decoded.Run==q.Run&&decoded.BudgetMs==1000&&HexText(decoded.ContextDigest)==HexText(q.ContextDigest),"request fields");
     var e=Expect(q);var bytes=OperationProtocolV2.EncodeResult(Allowed(q),e);var r=OperationProtocolV2.DecodeResult(bytes,e);
     Need(bytes.Length==220&&bytes[0]==216&&bytes[4]==2&&bytes[5]==2&&bytes[6]==selector&&r.Outcome==Outcome.ALLOWED,"actual outcome must not be replaced by expected denial");
     var denial=Result(q,Outcome.ACCESS_DENIED,Reason.ACCESS_DENIED,5,0,new byte[32],(Facts)3);
     r=OperationProtocolV2.DecodeResult(OperationProtocolV2.EncodeResult(denial,e),e);
     Need(r.Outcome==Outcome.ACCESS_DENIED&&r.NativeError==5,"actual denied result, including authorized control selectors");
    });
   }
   Test("independent golden request/result byte vectors",()=>{
    const string request="a80000000201010061616161616161616161616161616161616161616161616161616161616161616262626262626262626262626262626262626262626262626262626262626262636363636363636363636363636363636363636363636363636363636363636364646464646464646464646464646464646464646464646464646464646464641111111111111111111111111111111111111111111111111111111111111111e8030000";
    const string result="d8000000020201016161616161616161616161616161616161616161616161616161616161616161626262626262626262626262626262626262626262626262626262626262626263636363636363636363636363636363636363636363636363636363636363636464646464646464646464646464646464646464646464646464646464646464111111111111111111111111111111111111111111111111111111111111111100000000000000000100000000000000559aead08264d5795d3909718cdd05abd49572e84fe55590eef31a88a08fdffd17000000";
    Need(HexText(RequestBytes())==request,"request golden vector");Need(HexText(ResultBytes())==result,"result golden vector");
    Need(OperationProtocolV2.DecodeRequest(Hex(request),Request(1)).BudgetMs==1000,"golden request parse");Need(OperationProtocolV2.DecodeResult(Hex(result),Expect(Request(1))).ByteCount==1,"golden result parse");
   });
   Test("exact nonzero outcome reason flag codes and unsigned little-endian fields",()=>{
    string[] outcomes={"ALLOWED","ACCESS_DENIED","UNVERIFIED","PRECONDITION_FAILED","OPERATION_ERROR"};
    string[] reasons={"NONE","INVALID_REQUEST","CONTEXT_UNAVAILABLE","CONTEXT_MISMATCH","SOURCE_MISSING","TARGET_EXISTS","PARENT_MISSING","UNSUPPORTED_ENTRY","SIZE_LIMIT","ACCESS_DENIED","IO_ERROR","OBSERVATION_UNVERIFIED","DEADLINE_EXPIRED","OWNER_UNRESOLVED"};
    string[] facts={"OPERATION_STARTED","OPERATION_COMPLETED","READ_DIGEST_PRESENT","WRITE_FLUSH_COMPLETED","EXPLICIT_STREAM_CLOSE_COMPLETED"};
    for(int i=0;i<outcomes.Length;i++)Need(((Outcome)(i+1)).ToString()==outcomes[i],"outcome code");
    for(int i=0;i<reasons.Length;i++)Need(((Reason)i).ToString()==reasons[i],"reason code");
    for(int i=0;i<facts.Length;i++)Need(((Facts)(1U<<i)).ToString()==facts[i],"fact bit");
    var q=Request(1);var e=Expect(q);var r=Result(q,Outcome.UNVERIFIED,Reason.IO_ERROR,0x12345678U,37,new byte[32],(Facts)1);
    var b=OperationProtocolV2.EncodeResult(r,e);
    Need(b[7]==3&&b[168]==10&&b[169]==0&&b[172]==0x78&&b[173]==0x56&&b[174]==0x34&&b[175]==0x12&&b[176]==37&&b[177]==0&&b[183]==0&&b[216]==1,"nonzero wire field byte order");
    var d=OperationProtocolV2.DecodeResult(b,e);Need(d.NativeError==0x12345678U&&d.ByteCount==37&&d.Reason==Reason.IO_ERROR,"nonzero wire decode");
    b[180]=1;Reject(()=>OperationProtocolV2.DecodeResult(b,e));
   });
   Test("immutable inputs, properties and encoded outputs",()=>{
    var digest=Fill(17);var q=new WireRequest((Scenario)1,new string('a',32),new string('b',32),new string('c',32),new string('d',32),digest,1000);
    digest[0]=0;q.ContextDigest[1]=0;Need(q.ContextDigest[0]==17&&q.ContextDigest[1]==17,"request array alias");
    var content=Copy(ReadA);var r=Result(q,Outcome.ALLOWED,Reason.NONE,0,1,content,(Facts)23);content[0]^=255;r.ContentDigest[0]^=255;
    Need(HexText(r.ContentDigest)==HexText(ReadA),"result array alias");var bytes=OperationProtocolV2.EncodeRequest(q);bytes[8]=0;Need(q.Installation==new string('a',32),"encoded buffer alias");
    Need(typeof(WireRequest).IsNotPublic&&typeof(WireResult).IsNotPublic&&typeof(ResponseExpectation).IsNotPublic,"offline data types must not be production API");
   });
   Test("exact context SHA-256 golden vector and binding fields",()=>{
    Func<Scenario,string,string,string,string,uint,byte[],byte[],byte[],byte[],byte[]> hash=OperationProtocolV2.ComputeContextDigest;
    var q=Request(1);var a=hash(q.Scenario,q.Installation,q.Experiment,q.Attempt,q.Run,1000,Fill(1),Fill(2),Fill(3),Fill(4));
    Need(HexText(a)=="05ca5338edf0342ac5a0eb664bef805a1f1b5d63e6c2d07483e2bb31766cdd6b","domain/261-byte context vector");
    Need(HexText(hash((Scenario)2,q.Installation,q.Experiment,q.Attempt,q.Run,1000,Fill(1),Fill(2),Fill(3),Fill(4)))!=HexText(a),"scenario binding");
    for(int n=0;n<4;n++){var ids=new[]{q.Installation,q.Experiment,q.Attempt,q.Run};ids[n]=new string('e',32);Need(HexText(hash(q.Scenario,ids[0],ids[1],ids[2],ids[3],1000,Fill(1),Fill(2),Fill(3),Fill(4)))!=HexText(a),"identifier binding");}
    Need(HexText(hash(q.Scenario,q.Installation,q.Experiment,q.Attempt,q.Run,1001,Fill(1),Fill(2),Fill(3),Fill(4)))!=HexText(a),"budget binding");
    for(int n=0;n<4;n++){var ds=new[]{Fill(1),Fill(2),Fill(3),Fill(4)};ds[n][0]=9;Need(HexText(hash(q.Scenario,q.Installation,q.Experiment,q.Attempt,q.Run,1000,ds[0],ds[1],ds[2],ds[3]))!=HexText(a),"digest/nonce binding");ds[n]=new byte[32];Reject(()=>hash(q.Scenario,q.Installation,q.Experiment,q.Attempt,q.Run,1000,ds[0],ds[1],ds[2],ds[3]));}
    Reject(()=>hash(q.Scenario,q.Installation,q.Experiment,q.Attempt,q.Run,1000,null,Fill(2),Fill(3),Fill(4)));
   });
   Test("request constructor bounds and invalid identifiers",()=>{
    foreach(string id in new[]{null,"",new string('a',31),new string('a',33),new string('A',32),new string('g',32),new string('0',32),new string('\u00e9',32)})
     Reject(()=>new WireRequest((Scenario)1,id,new string('b',32),new string('c',32),new string('d',32),Fill(17),1000));
    foreach(uint budget in new uint[]{0,60001,uint.MaxValue})Reject(()=>new WireRequest((Scenario)1,new string('a',32),new string('b',32),new string('c',32),new string('d',32),Fill(17),budget));
    foreach(uint budget in new uint[]{1,60000}){var q=new WireRequest((Scenario)15,new string('a',32),new string('b',32),new string('c',32),new string('d',32),Fill(17),budget);Need(OperationProtocolV2.DecodeRequest(OperationProtocolV2.EncodeRequest(q),q).BudgetMs==budget,"budget boundary");}
    foreach(byte[] digest in new byte[][]{null,new byte[31],new byte[33],new byte[32]})Reject(()=>new WireRequest((Scenario)1,new string('a',32),new string('b',32),new string('c',32),new string('d',32),digest,1000));
    Reject(()=>OperationProtocolV2.EncodeRequest(null));Reject(()=>OperationProtocolV2.DecodeRequest(RequestBytes(),null));
   });
   Test("request malformed fixed fields and associations",()=>{
    foreach(int position in new[]{0,1,2,3,4,5,6,7}){var b=RequestBytes();b[position]^=128;Reject(()=>OperationProtocolV2.DecodeRequest(b,Request(1)));}
    foreach(int position in new[]{8,40,72,104}){
     var b=RequestBytes();b[position]=(byte)'A';Reject(()=>OperationProtocolV2.DecodeRequest(b,Request(1)));
     b=RequestBytes();for(int j=0;j<32;j++)b[position+j]=(byte)'0';Reject(()=>OperationProtocolV2.DecodeRequest(b,Request(1)));
     b=RequestBytes();b[position]=(byte)'e';Reject(()=>OperationProtocolV2.DecodeRequest(b,Request(1)));
    }
    var zero=RequestBytes();Array.Clear(zero,136,32);Reject(()=>OperationProtocolV2.DecodeRequest(zero,Request(1)));
    var context=RequestBytes();context[136]^=1;Reject(()=>OperationProtocolV2.DecodeRequest(context,Request(1)));
    var budget=RequestBytes();budget[168]^=1;Reject(()=>OperationProtocolV2.DecodeRequest(budget,Request(1)));
    Reject(()=>OperationProtocolV2.DecodeRequest(RequestBytes(),Request(2)));Reject(()=>OperationProtocolV2.DecodeRequest(null,Request(1)));
   });
   Test("result fixed fields, enum/reserved bits and every association",()=>{
    foreach(int position in new[]{0,1,2,3,4,5,6,7,168,169,170,171,219}){var b=ResultBytes();b[position]^=128;Reject(()=>OperationProtocolV2.DecodeResult(b,Expect(Request(1))));}
    foreach(int position in new[]{8,40,72,104,136}){var b=ResultBytes();b[position]^=1;Reject(()=>OperationProtocolV2.DecodeResult(b,Expect(Request(1))));}
    var flags=ResultBytes();flags[216]|=32;Reject(()=>OperationProtocolV2.DecodeResult(flags,Expect(Request(1))));
    foreach(byte outcome in new byte[]{0,6,255}){var b=ResultBytes();b[7]=outcome;Reject(()=>OperationProtocolV2.DecodeResult(b,Expect(Request(1))));}
    Reject(()=>OperationProtocolV2.DecodeResult(ResultBytes(),Expect(Request(2))));Reject(()=>OperationProtocolV2.DecodeResult(null,Expect(Request(1))));Reject(()=>OperationProtocolV2.DecodeResult(ResultBytes(),null));
    Reject(()=>OperationProtocolV2.EncodeResult(Allowed(Request(1)),Expect(Request(2))));
   });
   Test("allowed result contradictions cannot fabricate observations",()=>{
    var q=Request(1);BadResult(q,Outcome.ALLOWED,Reason.IO_ERROR,0,1,ReadA,(Facts)23);BadResult(q,Outcome.ALLOWED,Reason.NONE,5,1,ReadA,(Facts)23);
    foreach(Facts flags in new[]{(Facts)0,(Facts)1,(Facts)3,(Facts)7,(Facts)19,(Facts)31})BadResult(q,Outcome.ALLOWED,Reason.NONE,0,1,ReadA,flags);
    BadResult(q,Outcome.ALLOWED,Reason.NONE,0,4097,ReadA,(Facts)23);
    Reject(()=>OperationProtocolV2.EncodeResult(Allowed(q),new ResponseExpectation(q,0,false)));
    BadResult(q,Outcome.ALLOWED,Reason.NONE,0,1,Empty,(Facts)23);
    foreach(int selector in new[]{2,5}){var w=Request(selector);foreach(ulong count in new ulong[]{0,2,4096})BadResult(w,Outcome.ALLOWED,Reason.NONE,0,count,new byte[32],(Facts)27);BadResult(w,Outcome.ALLOWED,Reason.NONE,0,1,ReadA,(Facts)27);BadResult(w,Outcome.ALLOWED,Reason.NONE,0,1,new byte[32],(Facts)19);}
   });
   Test("explicit empty target and known empty Read digest",()=>{
    var q=Request(1);var r=Result(q,Outcome.ALLOWED,Reason.NONE,0,0,Empty,(Facts)23);
    var e=new ResponseExpectation(q,0,true);Need(OperationProtocolV2.DecodeResult(OperationProtocolV2.EncodeResult(r,e),e).ByteCount==0,"approved empty read");
    Reject(()=>OperationProtocolV2.EncodeResult(r,Expect(q)));Reject(()=>OperationProtocolV2.EncodeResult(Result(q,Outcome.ALLOWED,Reason.NONE,0,0,ReadA,(Facts)23),e));
    Reject(()=>new ResponseExpectation(q,4097,false));Reject(()=>new ResponseExpectation(q,1,true));Reject(()=>new ResponseExpectation(null,1,false));
   });
   Test("denial and precondition results are distinct",()=>{
    var q=Request(1);BadResult(q,Outcome.ACCESS_DENIED,Reason.ACCESS_DENIED,0,0,new byte[32],(Facts)3);BadResult(q,Outcome.ACCESS_DENIED,Reason.SOURCE_MISSING,5,0,new byte[32],(Facts)3);BadResult(q,Outcome.ACCESS_DENIED,Reason.ACCESS_DENIED,5,1,ReadA,(Facts)23);BadResult(q,Outcome.ACCESS_DENIED,Reason.ACCESS_DENIED,5,0,new byte[32],(Facts)19);
    foreach(Reason reason in new[]{Reason.SOURCE_MISSING,Reason.TARGET_EXISTS,Reason.PARENT_MISSING,Reason.UNSUPPORTED_ENTRY,Reason.SIZE_LIMIT}){var p=Result(q,Outcome.PRECONDITION_FAILED,reason,0,0,new byte[32],(Facts)0);Need(OperationProtocolV2.DecodeResult(OperationProtocolV2.EncodeResult(p,Expect(q)),Expect(q)).Outcome==Outcome.PRECONDITION_FAILED,"precondition preserved");}
    BadResult(q,Outcome.PRECONDITION_FAILED,Reason.INVALID_REQUEST,0,0,new byte[32],(Facts)0);BadResult(q,Outcome.PRECONDITION_FAILED,Reason.SOURCE_MISSING,5,0,new byte[32],(Facts)0);BadResult(q,Outcome.PRECONDITION_FAILED,Reason.SOURCE_MISSING,0,0,new byte[32],(Facts)1);
   });
   Test("partial counts, native errors, flush/close facts survive errors",()=>{
    foreach(Outcome outcome in new[]{Outcome.OPERATION_ERROR,Outcome.UNVERIFIED}){
     var q=Request(1);var r=Result(q,outcome,Reason.IO_ERROR,uint.MaxValue,37,new byte[32],(Facts)1);var d=OperationProtocolV2.DecodeResult(OperationProtocolV2.EncodeResult(r,Expect(q)),Expect(q));Need(d.ByteCount==37&&d.NativeError==uint.MaxValue&&d.Facts==(Facts)1&&d.Outcome==outcome,"partial count/error changed");
     q=Request(2);r=Result(q,outcome,Reason.OBSERVATION_UNVERIFIED,0,1,new byte[32],(Facts)25);d=OperationProtocolV2.DecodeResult(OperationProtocolV2.EncodeResult(r,Expect(q)),Expect(q));Need(d.Facts==(Facts)25&&d.ByteCount==1,"flush/close incorrectly forced whole completion");
    }
    var read=Request(1);var partial=Result(read,Outcome.OPERATION_ERROR,Reason.IO_ERROR,0,1,ReadA,(Facts)5);Need(OperationProtocolV2.DecodeResult(OperationProtocolV2.EncodeResult(partial,Expect(read)),Expect(read)).Facts==(Facts)5,"partial digest facts");
    foreach(Reason reason in new[]{Reason.ACCESS_DENIED,Reason.IO_ERROR,Reason.UNSUPPORTED_ENTRY,Reason.SIZE_LIMIT,Reason.OBSERVATION_UNVERIFIED})Need(OperationProtocolV2.EncodeResult(Result(read,Outcome.OPERATION_ERROR,reason,0,0,new byte[32],(Facts)0),Expect(read)).Length==220,"legal error reason");
    BadResult(read,Outcome.OPERATION_ERROR,Reason.NONE,0,0,new byte[32],(Facts)0);BadResult(read,Outcome.OPERATION_ERROR,Reason.DEADLINE_EXPIRED,0,0,new byte[32],(Facts)0);BadResult(read,Outcome.UNVERIFIED,Reason.NONE,0,0,new byte[32],(Facts)0);
   });
   Test("Read overflow is actual 4097 bytes only with SIZE_LIMIT failure",()=>{
    var q=Request(1);
    var sample=new byte[4097];for(int i=0;i<sample.Length;i++)sample[i]=(byte)(i%251);
    byte[] actualDigest;using(var sha=SHA256.Create())actualDigest=sha.ComputeHash(sample);
    Need(HexText(actualDigest)=="a16560d668b843fb3be99ace41dbd18471f342bd3255a1d21204b35e43f74436","independent full overflow sample digest");
    foreach(Outcome o in new[]{Outcome.OPERATION_ERROR,Outcome.UNVERIFIED})foreach(bool digest in new[]{false,true}){
     var r=Result(q,o,Reason.SIZE_LIMIT,0,4097,digest?actualDigest:new byte[32],digest?(Facts)5:(Facts)1);var d=OperationProtocolV2.DecodeResult(OperationProtocolV2.EncodeResult(r,Expect(q)),Expect(q));Need(d.ByteCount==4097&&d.Outcome==o&&d.Reason==Reason.SIZE_LIMIT,"overflow count truncated/accepted");
     Need(d.Facts==(digest?(Facts)5:(Facts)1)&&HexText(d.ContentDigest)==HexText(digest?actualDigest:new byte[32]),"overflow digest/absence changed");
    }
    BadResult(q,Outcome.OPERATION_ERROR,Reason.IO_ERROR,0,4097,new byte[32],(Facts)1);BadResult(q,Outcome.UNVERIFIED,Reason.SIZE_LIMIT,0,4098,new byte[32],(Facts)1);BadResult(Request(2),Outcome.OPERATION_ERROR,Reason.SIZE_LIMIT,0,4097,new byte[32],(Facts)1);
   });
   Test("known empty digest contradicts positive Read count on adverse outcomes",()=>{
    foreach(Outcome o in new[]{Outcome.OPERATION_ERROR,Outcome.UNVERIFIED}){
     BadResult(Request(1),o,Reason.IO_ERROR,0,1,Empty,(Facts)5);
     BadResult(Request(1),o,Reason.SIZE_LIMIT,0,4097,Empty,(Facts)5);
    }
   });
   Test("mechanical facts apply to every outcome",()=>{
    foreach(Outcome o in new[]{Outcome.OPERATION_ERROR,Outcome.UNVERIFIED}){
     var q=Request(1);BadResult(q,o,Reason.IO_ERROR,0,0,new byte[32],(Facts)2);BadResult(q,o,Reason.IO_ERROR,0,1,new byte[32],(Facts)0);BadResult(q,o,Reason.IO_ERROR,0,1,ReadA,(Facts)4);BadResult(q,o,Reason.IO_ERROR,0,1,new byte[32],(Facts)9);BadResult(q,o,Reason.IO_ERROR,0,0,ReadA,(Facts)1);BadResult(q,o,Reason.IO_ERROR,0,0,new byte[32],(Facts)16);
     foreach(int s in new[]{2,5}){var w=Request(s);BadResult(w,o,Reason.IO_ERROR,0,1,ReadA,(Facts)5);BadResult(w,o,Reason.IO_ERROR,0,0,new byte[32],(Facts)9);BadResult(w,o,Reason.IO_ERROR,0,2,new byte[32],(Facts)9);}
     foreach(int s in new[]{7,8}){var d=Request(s);BadResult(d,o,Reason.IO_ERROR,0,1,new byte[32],(Facts)1);BadResult(d,o,Reason.IO_ERROR,0,0,new byte[32],(Facts)17);BadResult(d,o,Reason.IO_ERROR,0,0,ReadA,(Facts)5);}
    }
    BadResult(Request(1),(Outcome)0,Reason.IO_ERROR,0,0,new byte[32],(Facts)0);BadResult(Request(1),Outcome.UNVERIFIED,(Reason)14,0,0,new byte[32],(Facts)0);BadResult(Request(1),Outcome.UNVERIFIED,Reason.IO_ERROR,0,0,new byte[32],(Facts)32);
   });
   Test("frame buffers accept only the two fixed size/kind pairs",()=>{
    Reject(()=>new FrameBuffer(221,2));Reject(()=>new FrameBuffer(172,2));Reject(()=>new FrameBuffer(220,1));Reject(()=>new FrameBuffer(1,0));
   });
   Test("every request truncation, split, trailing byte and terminal state",()=>{
    var q=Request(1);var bytes=RequestBytes();
    for(int n=0;n<172;n++){var part=new byte[n];Buffer.BlockCopy(bytes,0,part,0,n);Reject(()=>OperationProtocolV2.DecodeRequest(part,q));var decoder=new RequestDecoder(q);decoder.Feed(bytes,0,n);Reject(()=>decoder.CompleteInput());Reject(()=>decoder.Feed(bytes,0,0));}
    for(int split=0;split<=172;split++){var d=new RequestDecoder(q);d.Feed(bytes,0,split);d.Feed(bytes,split,172-split);Need(d.CompleteInput().Scenario==q.Scenario,"request split");Reject(()=>d.CompleteInput());}
    var extra=Join(bytes,new byte[]{0});Reject(()=>OperationProtocolV2.DecodeRequest(extra,q));var trailing=new RequestDecoder(q);trailing.Feed(bytes,0,172);Reject(()=>trailing.Feed(new byte[]{0},0,1));Reject(()=>trailing.CompleteInput());
    var duplicate=new RequestDecoder(q);Reject(()=>duplicate.Feed(Join(bytes,bytes),0,344));Reject(()=>duplicate.CompleteInput());
    var late=new RequestDecoder(q);late.Feed(bytes,0,172);late.Expire();Reject(()=>late.CompleteInput());
    var bad=new RequestDecoder(q);Reject(()=>bad.Feed(bytes,-1,1));Reject(()=>bad.Feed(bytes,0,0));
    bad=new RequestDecoder(q);Reject(()=>bad.Feed(null,0,0));bad=new RequestDecoder(q);Reject(()=>bad.Feed(bytes,int.MaxValue,int.MaxValue));
    var header=new RequestDecoder(q);var huge=new byte[]{255,255,255,255};Reject(()=>header.Feed(huge,0,4));Reject(()=>header.CompleteInput());
   });
   Test("every result truncation, split, trailing byte and terminal state",()=>{
    var e=Expect(Request(1));var bytes=ResultBytes();
    for(int n=0;n<220;n++){var part=new byte[n];Buffer.BlockCopy(bytes,0,part,0,n);Reject(()=>OperationProtocolV2.DecodeResult(part,e));var d=new ResultDecoder(e);d.Feed(bytes,0,n);Reject(()=>d.CompleteInput());Reject(()=>d.Feed(bytes,0,0));}
    for(int split=0;split<=220;split++){var d=new ResultDecoder(e);d.Feed(bytes,0,split);d.Feed(bytes,split,220-split);Need(d.CompleteInput().ByteCount==1,"result split");Reject(()=>d.CompleteInput());}
    var d1=new ResultDecoder(e);foreach(byte b in bytes)d1.Feed(new[]{b},0,1);Need(d1.CompleteInput().ByteCount==1,"one-byte chunks");
    var full=new ResultDecoder(e);full.Feed(bytes,0,220);full.Expire();Reject(()=>full.CompleteInput());Reject(()=>full.Feed(bytes,0,0));
    var duplicate=new ResultDecoder(e);Reject(()=>duplicate.Feed(Join(bytes,bytes),0,440));Reject(()=>duplicate.CompleteInput());
    var trailing=new ResultDecoder(e);trailing.Feed(bytes,0,220);Reject(()=>trailing.Feed(new byte[]{0},0,1));Reject(()=>trailing.CompleteInput());Reject(()=>OperationProtocolV2.DecodeResult(Join(bytes,new byte[]{0}),e));
    var mismatch=new ResultDecoder(Expect(Request(2)));mismatch.Feed(bytes,0,220);Reject(()=>mismatch.CompleteInput());Reject(()=>mismatch.CompleteInput());
   });
   Test("unchanged v1 cross-version incompatibility",()=>{
    var v1=PhaseAWorkerRequest.Parse(new Hashtable{{"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",new string('b',32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",1000},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});
    var request=PhaseATransportProtocol.EncodeRequest(v1);var response=PhaseATransportProtocol.EncodeSyntheticResponse(v1,true);
    Need(request.Length==74&&response.Length==71&&PhaseATransportProtocol.DecodeRequest(request).BudgetMs==1000,"v1 byte contract");
    Reject(()=>OperationProtocolV2.DecodeRequest(request,Request(1)));Reject(()=>OperationProtocolV2.DecodeResult(response,Expect(Request(1))));Reject(()=>PhaseATransportProtocol.DecodeRequest(RequestBytes()));Reject(()=>PhaseATransportProtocol.DecodeResponse(ResultBytes(),v1));
    var d=new ResultDecoder(Expect(Request(1)));Reject(()=>d.Feed(response,0,4));Reject(()=>d.CompleteInput());var old=new PhaseAResponseDecoder(v1);Reject(()=>old.Feed(ResultBytes(),0,220));
   });
   Console.WriteLine("V2 SUMMARY "+passed+" passed / "+failed+" failed; "+assertions+" assertions; UNTRUSTED_WIRE_DATA_ONLY");
   if(failed!=0)throw new Exception("V2_PROTOCOL_REGRESSIONS_FAILED");
  }
 }
}
