using System;
using System.Security.Cryptography;
using System.Text;

// Isolated untrusted wire data only. Not part of the canonical runtime loader.
// No trusted context issuer, production request, dispatch, IO or observation adapter.
namespace EtherMemories.PhaseA.R16B {
 internal enum Scenario : byte {
  READ_PROTECTED_AUTHORIZED=1, CREATE_COMMITTED_AUTHORIZED=2, READ_COMMITTED_AUTHORIZED=3,
  READ_PROTECTED_DENIED=4, OVERWRITE_PROTECTED_DENIED=5, CREATE_REJECTED_DENIED=6,
  DELETE_PROTECTED_DENIED=7, RENAME_PROTECTED_DENIED=8, READ_CONTROL_PERMISSIVE=9,
  OVERWRITE_PROTECTED_AUTHORIZED_CONTROL=10, OVERWRITE_CONTROL_PERMISSIVE=11,
  CREATE_AUTHORIZED_PROBE=12, CREATE_CONTROL_PROBE=13, DELETE_CONTROL_PERMISSIVE=14,
  RENAME_CONTROL_PERMISSIVE=15
 }
 internal enum Operation { Read, Create, Overwrite, Delete, Rename }
 internal enum Outcome : byte { ALLOWED=1, ACCESS_DENIED=2, UNVERIFIED=3, PRECONDITION_FAILED=4, OPERATION_ERROR=5 }
 internal enum Reason : ushort { NONE=0, INVALID_REQUEST=1, CONTEXT_UNAVAILABLE=2, CONTEXT_MISMATCH=3,
  SOURCE_MISSING=4, TARGET_EXISTS=5, PARENT_MISSING=6, UNSUPPORTED_ENTRY=7, SIZE_LIMIT=8,
  ACCESS_DENIED=9, IO_ERROR=10, OBSERVATION_UNVERIFIED=11, DEADLINE_EXPIRED=12, OWNER_UNRESOLVED=13 }
 [Flags] internal enum Facts : uint { OPERATION_STARTED=1, OPERATION_COMPLETED=2, READ_DIGEST_PRESENT=4,
  WRITE_FLUSH_COMPLETED=8, EXPLICIT_STREAM_CLOSE_COMPLETED=16 }

 internal sealed class WireRequest {
  internal readonly Scenario Scenario;
  internal readonly string Installation,Experiment,Attempt,Run;
  internal readonly uint BudgetMs;
  readonly byte[] contextDigest;
  internal byte[] ContextDigest { get { return (byte[])contextDigest.Clone(); } }
  internal WireRequest(Scenario scenario,string installation,string experiment,string attempt,string run,byte[] digest,uint budgetMs) {
   OperationProtocolV2.ValidateIdentity(scenario,installation,experiment,attempt,run,budgetMs);
   contextDigest=OperationProtocolV2.CopyDigest(digest,true);
   Scenario=scenario;Installation=installation;Experiment=experiment;Attempt=attempt;Run=run;BudgetMs=budgetMs;
  }
 }
 // This expectation checks wire association and a caller-held Read bound only.
 // Neither its constructor nor a successful comparison verifies an authority/fixture.
 internal sealed class ResponseExpectation {
  internal readonly WireRequest Request;
  internal readonly ulong MaximumReadBytes;
  internal readonly bool EmptyReadTarget;
  internal ResponseExpectation(WireRequest request,ulong maximumReadBytes,bool emptyReadTarget) {
   if(request==null||maximumReadBytes>4096||(emptyReadTarget&&maximumReadBytes!=0))throw new ArgumentException("EXPECTATION_INVALID");
   Request=request;MaximumReadBytes=maximumReadBytes;EmptyReadTarget=emptyReadTarget;
  }
 }
 internal sealed class WireResult {
  internal readonly WireRequest Request;
  internal readonly Outcome Outcome;
  internal readonly Reason Reason;
  internal readonly uint NativeError;
  internal readonly ulong ByteCount;
  internal readonly Facts Facts;
  readonly byte[] contentDigest;
  internal byte[] ContentDigest { get { return (byte[])contentDigest.Clone(); } }
  internal WireResult(WireRequest request,Outcome outcome,Reason reason,uint nativeError,ulong byteCount,byte[] digest,Facts facts) {
   if(request==null)throw new ArgumentException("REQUEST_MISSING");
   Request=request;Outcome=outcome;Reason=reason;NativeError=nativeError;ByteCount=byteCount;Facts=facts;
   contentDigest=OperationProtocolV2.CopyDigest(digest,false);
   OperationProtocolV2.ValidateResultFacts(this);
  }
 }

 internal static class OperationProtocolV2 {
  internal const int RequestBytes=172,ResultBytes=220;
  static readonly byte[] EmptyReadDigest=new byte[]{227,176,196,66,152,252,28,20,154,251,244,200,153,111,185,36,39,174,65,228,100,155,147,76,164,149,153,27,120,82,184,85};
  internal static Operation OperationOf(Scenario scenario) {
   switch(scenario) {
    case Scenario.READ_PROTECTED_AUTHORIZED:case Scenario.READ_COMMITTED_AUTHORIZED:case Scenario.READ_PROTECTED_DENIED:case Scenario.READ_CONTROL_PERMISSIVE:return Operation.Read;
    case Scenario.CREATE_COMMITTED_AUTHORIZED:case Scenario.CREATE_REJECTED_DENIED:case Scenario.CREATE_AUTHORIZED_PROBE:case Scenario.CREATE_CONTROL_PROBE:return Operation.Create;
    case Scenario.OVERWRITE_PROTECTED_DENIED:case Scenario.OVERWRITE_PROTECTED_AUTHORIZED_CONTROL:case Scenario.OVERWRITE_CONTROL_PERMISSIVE:return Operation.Overwrite;
    case Scenario.DELETE_PROTECTED_DENIED:case Scenario.DELETE_CONTROL_PERMISSIVE:return Operation.Delete;
    case Scenario.RENAME_PROTECTED_DENIED:case Scenario.RENAME_CONTROL_PERMISSIVE:return Operation.Rename;
    default:throw new ArgumentException("SCENARIO_INVALID");
   }
  }
  static void Identifier(string id) {
   if(id==null||id.Length!=32)throw new ArgumentException("IDENTIFIER_INVALID");
   bool nonzero=false;
   foreach(char c in id){if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))throw new ArgumentException("IDENTIFIER_INVALID");if(c!='0')nonzero=true;}
   if(!nonzero)throw new ArgumentException("IDENTIFIER_ZERO");
  }
  internal static void ValidateIdentity(Scenario scenario,string installation,string experiment,string attempt,string run,uint budget) {
   OperationOf(scenario);Identifier(installation);Identifier(experiment);Identifier(attempt);Identifier(run);
   if(budget<1||budget>60000)throw new ArgumentException("BUDGET_INVALID");
  }
  static bool Zero(byte[] bytes){foreach(byte b in bytes)if(b!=0)return false;return true;}
  static bool Equal(byte[] a,byte[] b){if(a.Length!=b.Length)return false;int different=0;for(int i=0;i<a.Length;i++)different|=a[i]^b[i];return different==0;}
  internal static byte[] CopyDigest(byte[] digest,bool nonzero) {
   if(digest==null||digest.Length!=32)throw new ArgumentException("DIGEST_INVALID");
   var result=(byte[])digest.Clone();if(nonzero&&Zero(result))throw new ArgumentException("DIGEST_ZERO");return result;
  }
  static void U32(byte[] b,int at,uint value){for(int i=0;i<4;i++)b[at+i]=(byte)(value>>(8*i));}
  static uint U32(byte[] b,int at){uint n=0;for(int i=0;i<4;i++)n|=(uint)b[at+i]<<(8*i);return n;}
  static void U64(byte[] b,int at,ulong value){for(int i=0;i<8;i++)b[at+i]=(byte)(value>>(8*i));}
  static ulong U64(byte[] b,int at){ulong n=0;for(int i=0;i<8;i++)n|=(ulong)b[at+i]<<(8*i);return n;}
  static void Put(byte[] b,int at,byte[] bytes){Buffer.BlockCopy(bytes,0,b,at,bytes.Length);}
  static byte[] Slice(byte[] b,int at){var bytes=new byte[32];Buffer.BlockCopy(b,at,bytes,0,32);return bytes;}
  static void Identifiers(byte[] b,WireRequest q) {
   Put(b,8,Encoding.ASCII.GetBytes(q.Installation));Put(b,40,Encoding.ASCII.GetBytes(q.Experiment));
   Put(b,72,Encoding.ASCII.GetBytes(q.Attempt));Put(b,104,Encoding.ASCII.GetBytes(q.Run));Put(b,136,q.ContextDigest);
  }
  static WireRequest Correlation(byte[] b,uint budget){return new WireRequest((Scenario)b[6],Encoding.ASCII.GetString(b,8,32),Encoding.ASCII.GetString(b,40,32),Encoding.ASCII.GetString(b,72,32),Encoding.ASCII.GetString(b,104,32),Slice(b,136),budget);}
  static void Matches(WireRequest actual,WireRequest expected) {
   if(actual==null||expected==null||actual.Scenario!=expected.Scenario||actual.Installation!=expected.Installation||actual.Experiment!=expected.Experiment||actual.Attempt!=expected.Attempt||actual.Run!=expected.Run||actual.BudgetMs!=expected.BudgetMs||!Equal(actual.ContextDigest,expected.ContextDigest))throw new ArgumentException("ASSOCIATION_MISMATCH");
  }
  static byte[] Frame(byte[] input,int size,byte kind) {
   if(input==null||input.Length!=size)throw new ArgumentException("FRAME_SIZE_INVALID");
   if(U32(input,0)!=(uint)(size-4))throw new ArgumentException("FRAME_HEADER_INVALID");
   var b=(byte[])input.Clone();
   if(U32(b,0)!=(uint)(size-4)||b[4]!=2||b[5]!=kind)throw new ArgumentException("FRAME_HEADER_INVALID");
   return b;
  }
  internal static byte[] EncodeRequest(WireRequest q) {
   if(q==null)throw new ArgumentException("REQUEST_MISSING");
   var b=new byte[RequestBytes];U32(b,0,168);b[4]=2;b[5]=1;b[6]=(byte)q.Scenario;Identifiers(b,q);U32(b,168,q.BudgetMs);return b;
  }
  internal static WireRequest DecodeRequest(byte[] input,WireRequest expected) {
   var b=Frame(input,RequestBytes,1);if(b[7]!=0)throw new ArgumentException("FLAGS_INVALID");
   var q=Correlation(b,U32(b,168));Matches(q,expected);return q;
  }
  // Pure checksum over untrusted supplied bytes. This method issues no context/capability.
  internal static byte[] ComputeContextDigest(Scenario scenario,string installation,string experiment,string attempt,string run,uint budget,byte[] worker,byte[] fixture,byte[] acquisition,byte[] nonce) {
   ValidateIdentity(scenario,installation,experiment,attempt,run,budget);
   byte[][] digests={CopyDigest(worker,true),CopyDigest(fixture,true),CopyDigest(acquisition,true),CopyDigest(nonce,true)};
   byte[] prefix=Encoding.ASCII.GetBytes("phasea.fixed-operation.context.v2\n");var input=new byte[prefix.Length+261];Put(input,0,prefix);int at=prefix.Length;
   input[at++]=(byte)scenario;
   foreach(string id in new[]{installation,experiment,attempt,run}){Put(input,at,Encoding.ASCII.GetBytes(id));at+=32;}
   U32(input,at,budget);at+=4;foreach(byte[] digest in digests){Put(input,at,digest);at+=32;}
   using(var sha=SHA256.Create())return sha.ComputeHash(input);
  }
  internal static void ValidateResultFacts(WireResult r) {
   if((byte)r.Outcome<1||(byte)r.Outcome>5||(ushort)r.Reason>13||((uint)r.Facts&~31U)!=0)throw new ArgumentException("RESULT_ENUM_INVALID");
   Operation op=OperationOf(r.Request.Scenario);bool read=op==Operation.Read,write=op==Operation.Create||op==Operation.Overwrite;
   bool started=(r.Facts&Facts.OPERATION_STARTED)!=0,completed=(r.Facts&Facts.OPERATION_COMPLETED)!=0;
   bool digest=(r.Facts&Facts.READ_DIGEST_PRESENT)!=0,flush=(r.Facts&Facts.WRITE_FLUSH_COMPLETED)!=0,close=(r.Facts&Facts.EXPLICIT_STREAM_CLOSE_COMPLETED)!=0;
   byte[] content=r.ContentDigest;
   if((completed||r.ByteCount!=0||digest||flush||close)&&!started)throw new ArgumentException("START_FACT_MISSING");
   if(!digest&&!Zero(content))throw new ArgumentException("UNOBSERVED_DIGEST");
   if(digest&&(!read||((r.ByteCount==0)!=Equal(content,EmptyReadDigest))))throw new ArgumentException("READ_DIGEST_INVALID");
   if(flush&&(!write||r.ByteCount!=1))throw new ArgumentException("FLUSH_FACT_INVALID");
   if(close&&!read&&!write)throw new ArgumentException("CLOSE_FACT_INVALID");
   if(!read&&!write&&(r.ByteCount!=0||digest||flush||close||!Zero(content)))throw new ArgumentException("NONSTREAM_FACT_INVALID");
   bool overflow=read&&r.ByteCount==4097&&(r.Outcome==Outcome.OPERATION_ERROR||r.Outcome==Outcome.UNVERIFIED)&&r.Reason==Reason.SIZE_LIMIT;
   if(r.ByteCount>4096&&!overflow)throw new ArgumentException("COUNT_INVALID");
   switch(r.Outcome) {
    case Outcome.ALLOWED:
     if(r.Reason!=Reason.NONE||r.NativeError!=0||!started||!completed)throw new ArgumentException("ALLOWED_FACT_INVALID");
     if(read&&(!digest||!close||flush))throw new ArgumentException("ALLOWED_READ_INVALID");
     if(write&&(r.ByteCount!=1||!flush||!close||digest||!Zero(content)))throw new ArgumentException("ALLOWED_WRITE_INVALID");
     break;
    case Outcome.ACCESS_DENIED:
     if(r.Reason!=Reason.ACCESS_DENIED||r.NativeError!=5||r.Facts!=(Facts)3||r.ByteCount!=0||!Zero(content))throw new ArgumentException("DENIAL_FACT_INVALID");
     break;
    case Outcome.PRECONDITION_FAILED:
     if((ushort)r.Reason<4||(ushort)r.Reason>8||r.NativeError!=0||(uint)r.Facts!=0||r.ByteCount!=0||!Zero(content))throw new ArgumentException("PRECONDITION_FACT_INVALID");
     break;
    case Outcome.OPERATION_ERROR:
     if(r.Reason!=Reason.ACCESS_DENIED&&r.Reason!=Reason.IO_ERROR&&r.Reason!=Reason.UNSUPPORTED_ENTRY&&r.Reason!=Reason.SIZE_LIMIT&&r.Reason!=Reason.OBSERVATION_UNVERIFIED)throw new ArgumentException("ERROR_REASON_INVALID");
     break;
    case Outcome.UNVERIFIED:
     if(r.Reason==Reason.NONE)throw new ArgumentException("UNVERIFIED_REASON_MISSING");
     break;
   }
  }
  static void ValidateResult(WireResult r,ResponseExpectation expected) {
   if(r==null||expected==null)throw new ArgumentException("RESULT_EXPECTATION_MISSING");Matches(r.Request,expected.Request);ValidateResultFacts(r);
   if(r.Outcome==Outcome.ALLOWED&&OperationOf(r.Request.Scenario)==Operation.Read&&(r.ByteCount>expected.MaximumReadBytes||(r.ByteCount==0&&!expected.EmptyReadTarget)))throw new ArgumentException("READ_EXPECTATION_MISMATCH");
  }
  internal static byte[] EncodeResult(WireResult r,ResponseExpectation expected) {
   ValidateResult(r,expected);var b=new byte[ResultBytes];U32(b,0,216);b[4]=2;b[5]=2;b[6]=(byte)r.Request.Scenario;b[7]=(byte)r.Outcome;Identifiers(b,r.Request);
   b[168]=(byte)r.Reason;b[169]=(byte)((ushort)r.Reason>>8);U32(b,172,r.NativeError);U64(b,176,r.ByteCount);Put(b,184,r.ContentDigest);U32(b,216,(uint)r.Facts);return b;
  }
  internal static WireResult DecodeResult(byte[] input,ResponseExpectation expected) {
   if(expected==null)throw new ArgumentException("RESULT_EXPECTATION_MISSING");var b=Frame(input,ResultBytes,2);
   if(b[170]!=0||b[171]!=0)throw new ArgumentException("RESERVED_INVALID");
   var correlation=Correlation(b,expected.Request.BudgetMs);Matches(correlation,expected.Request);
   var r=new WireResult(correlation,(Outcome)b[7],(Reason)((uint)b[168]|(uint)b[169]<<8),U32(b,172),U64(b,176),Slice(b,184),(Facts)U32(b,216));ValidateResult(r,expected);return r;
  }
 }

 // Fixed-capacity accumulation. Only the owning decoder may call this helper.
 // Filling the buffer is not EOF. A failed/expired/completed decoder stays terminal.
 internal sealed class FrameBuffer {
  readonly byte[] bytes;readonly byte kind;int used;bool terminal;
  internal FrameBuffer(int size,byte expectedKind){
   if(!((size==172&&expectedKind==1)||(size==220&&expectedKind==2)))throw new ArgumentException("FRAME_CAPACITY_INVALID");
   bytes=new byte[size];kind=expectedKind;
  }
  internal void Feed(byte[] input,int offset,int count) {
   if(terminal||input==null||offset<0||count<0||offset>input.Length||count>input.Length-offset||count>bytes.Length-used){terminal=true;throw new ArgumentException("FRAME_TERMINAL_OR_BOUNDS");}
   Buffer.BlockCopy(input,offset,bytes,used,count);used+=count;
   if((used>=4&&(bytes[0]!=bytes.Length-4||bytes[1]!=0||bytes[2]!=0||bytes[3]!=0))||(used>=5&&bytes[4]!=2)||(used>=6&&bytes[5]!=kind)){
    terminal=true;throw new ArgumentException("FRAME_HEADER_INVALID");
   }
  }
  internal byte[] CompleteInput(){if(terminal)throw new ArgumentException("FRAME_TERMINAL");terminal=true;if(used!=bytes.Length)throw new ArgumentException("FRAME_TRUNCATED");return (byte[])bytes.Clone();}
  internal void Expire(){terminal=true;}
 }
 internal sealed class RequestDecoder {
  readonly object gate=new object();readonly WireRequest expected;readonly FrameBuffer buffer=new FrameBuffer(172,1);
  internal RequestDecoder(WireRequest expectation){if(expectation==null)throw new ArgumentException("REQUEST_MISSING");expected=expectation;}
  internal void Feed(byte[] input,int offset,int count){lock(gate)buffer.Feed(input,offset,count);}
  internal WireRequest CompleteInput(){lock(gate)return OperationProtocolV2.DecodeRequest(buffer.CompleteInput(),expected);}
  internal void Expire(){lock(gate)buffer.Expire();}
 }
 internal sealed class ResultDecoder {
  readonly object gate=new object();readonly ResponseExpectation expected;readonly FrameBuffer buffer=new FrameBuffer(220,2);
  internal ResultDecoder(ResponseExpectation expectation){if(expectation==null)throw new ArgumentException("RESULT_EXPECTATION_MISSING");expected=expectation;}
  internal void Feed(byte[] input,int offset,int count){lock(gate)buffer.Feed(input,offset,count);}
  internal WireResult CompleteInput(){lock(gate)return OperationProtocolV2.DecodeResult(buffer.CompleteInput(),expected);}
  internal void Expire(){lock(gate)buffer.Expire();}
 }
}
