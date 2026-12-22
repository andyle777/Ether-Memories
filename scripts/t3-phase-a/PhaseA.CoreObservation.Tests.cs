using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using EtherMemories.PhaseA.R16A;
using EtherMemories.PhaseA.R16B;

namespace EtherMemories.PhaseA.R16C1 {
 public static class CoreObservationTests {
  static int passed,failed,assertions;
  static void Need(bool value,string message){assertions++;if(!value)throw new Exception(message);}
  static void Reject(Action action){bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}Need(rejected,"invalid association accepted");}
  static void Test(string name,Action body){try{body();passed++;Console.WriteLine("PASS "+name);}catch(Exception e){failed++;Console.WriteLine("FAIL "+name+": "+e.Message);}}
  static string Hex(byte[] data){return BitConverter.ToString(data).Replace("-","").ToLowerInvariant();}
  static string Hash(byte[] data){using(var h=SHA256.Create())return Hex(h.ComputeHash(data));}
  static WireRequest Request(string id){return new WireRequest((Scenario)Enum.Parse(typeof(Scenario),id,false),new string('a',32),new string('b',32),new string('c',32),new string('d',32),Enumerable.Repeat((byte)17,32).ToArray(),1000);}
  static ResponseExpectation Expected(string id){return new ResponseExpectation(Request(id),4096,false);}
  static OfflineMappedResult Map(CoreResult result,string fixtureId){return OfflineCoreResultAdapter.Map(result,Expected(result.ScenarioId),fixtureId);}
  static void Untrusted(OfflineMappedResult r){Need(!r.AuthorizationVerified&&!r.OriginalOperationAttributionVerified&&!r.SuccessEligibilityVerified&&r.EvidenceClass=="OFFLINE_DISPOSABLE_UNTRUSTED","offline evidence promoted");}
  public static void Run(){
   passed=failed=assertions=0;
   foreach(string scenario in FixedOperationCore.ScenarioIds){string id=scenario;Test("actual stages and v2 frame "+id,()=>{
    using(var core=FixedOperationCore.CreateDisposable()){
     if(id=="READ_COMMITTED_AUTHORIZED")core.Execute("CREATE_COMMITTED_AUTHORIZED");
     var r=core.Execute(id);var o=r.Stages;Need(o!=null&&o.Started&&o.Completed,"actual operation stages missing");
     Need(o.FixtureId==core.FixtureId&&o.ScenarioId==id&&o.Operation==r.Operation&&o.TargetRelative==r.TargetRelative,"actual observation association");
     Need(o.BytesRead==r.BytesRead&&o.BytesWritten==r.BytesWritten&&o.OperationError=="NONE"&&o.CloseError=="NONE","aggregate facts changed");
     var m=Map(r,core.FixtureId);var decoded=OperationProtocolV2.DecodeResult(m.Frame,Expected(id));Untrusted(m);
     Need(m.OperationResult.Outcome==Outcome.ALLOWED&&decoded.Outcome==Outcome.ALLOWED,"scenario expectation replaced actual outcome");
     Need(m.VerificationComplete&&m.LegacyObserved=="ALLOWED"&&m.Before==r.Before&&m.After==r.After,"verification diagnostic separation");
     if(r.Operation=="Read"){
      Need(o.StreamOpened&&o.ReadFinished&&o.CloseReturned&&o.ReadDigestReturned&&!o.FlushReturned&&!o.WriteInvoked,"Read stage returns");
      Need(o.ReadDigest==r.Digest&&decoded.ByteCount==(ulong)r.BytesRead&&Hex(decoded.ContentDigest)==r.Digest&&decoded.Facts==(Facts)23,"actual Read digest/count mapping");
     }else if(r.Operation=="Create"||r.Operation=="Overwrite"){
      Need(o.StreamOpened&&o.WriteInvoked&&o.WriteReturned&&o.FlushReturned&&o.CloseReturned&&!o.ReadDigestReturned,"write stage returns");
      Need(r.Digest==Hash(new byte[]{65})&&m.LegacyDigest==r.Digest,"legacy payload hash lost");
      Need(decoded.ByteCount==1&&decoded.ContentDigest.All(x=>x==0)&&decoded.Facts==(Facts)27,"payload hash promoted to readback");
     }else{Need(!o.StreamOpened&&!o.CloseReturned&&!o.FlushReturned&&!o.ReadDigestReturned&&decoded.ByteCount==0&&decoded.Facts==(Facts)3,"nonstream facts invented");}
     Need(r.Expected==(id.EndsWith("_DENIED",StringComparison.Ordinal)?"DENIED":"ALLOWED"),"existing expected aggregate changed");
    }
   });}
   Test("preconditions do not inherit snapshot IO or positive operation facts",()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     File.Delete(Path.Combine(c.Root,"protected/original.bin"));var r=c.Execute("READ_PROTECTED_DENIED");var m=Map(r,c.FixtureId);
     Need(!r.Stages.Started&&!r.Stages.Completed&&!r.Stages.StreamOpened&&!r.Stages.CloseReturned&&r.Stages.PreflightError=="SOURCE_MISSING","precondition became operation");
     Need(m.OperationResult.Outcome==Outcome.PRECONDITION_FAILED&&m.OperationResult.Reason==Reason.SOURCE_MISSING&&(uint)m.OperationResult.Facts==0,"source absence became denial");
    }
    using(var c=FixedOperationCore.CreateDisposable()){
     c.Execute("CREATE_COMMITTED_AUTHORIZED");var r=c.Execute("CREATE_COMMITTED_AUTHORIZED");var m=Map(r,c.FixtureId);
     Need(m.OperationResult.Outcome==Outcome.PRECONDITION_FAILED&&m.OperationResult.Reason==Reason.TARGET_EXISTS&&r.BytesWritten==0,"existing create mutated/relabelled");
    }
   });
   Test("verification Read failure never becomes original-operation denial",()=>{
    using(var c=FixedOperationCore.CreateDisposable())using(var held=new FileStream(Path.Combine(c.Root,"protected/original.bin"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
     var r=c.Execute("READ_PROTECTED_DENIED");var m=Map(r,c.FixtureId);
     Need(r.Observed=="ERROR"&&r.Error=="IO_ERROR"&&r.NativeError==32,"legacy preflight IO observation changed");
     Need(!r.Stages.Started&&!r.Stages.Completed&&!r.Stages.CloseReturned&&m.OperationResult.Outcome==Outcome.UNVERIFIED&&m.OperationResult.NativeError==32&&(uint)m.OperationResult.Facts==0,"snapshot failure promoted to operation");
    }
   });
   Test("snapshot-only oversize fixture is a precondition",()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     File.WriteAllBytes(Path.Combine(c.Root,"protected/original.bin"),new byte[4097]);var r=c.Execute("READ_PROTECTED_AUTHORIZED");var m=Map(r,c.FixtureId);
     Need(!r.Stages.Started&&m.OperationResult.Outcome==Outcome.PRECONDITION_FAILED&&m.OperationResult.Reason==Reason.SIZE_LIMIT&&m.OperationResult.ByteCount==0,"preflight read counted as operation");
    }
   });
   Test("association, immutable publication and no count rewriting",()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     var r=c.Execute("READ_PROTECTED_AUTHORIZED");var e=Expected(r.ScenarioId);
     Reject(()=>OfflineCoreResultAdapter.Map(r,e,"other-fixture"));Reject(()=>OfflineCoreResultAdapter.Map(r,Expected("READ_CONTROL_PERMISSIVE"),c.FixtureId));
     Reject(()=>OfflineCoreResultAdapter.Map(new CoreResult(),e,c.FixtureId));Reject(()=>OfflineCoreResultAdapter.Map(null,e,c.FixtureId));Reject(()=>OfflineCoreResultAdapter.Map(r,null,c.FixtureId));
     Reject(()=>OfflineCoreResultAdapter.Map(r,new ResponseExpectation(e.Request,1,false),c.FixtureId));
     var m=Map(r,c.FixtureId);var bytes=m.Frame;bytes[0]=0;Need(m.Frame[0]==216,"frame aliases mutable caller bytes");
     Need(typeof(CoreOperationObservation).GetFields().All(f=>f.IsInitOnly)&&typeof(CoreOperationObservation).GetConstructors().Length==0,"stage observations mutable/publicly constructible");
     r.BytesRead++;Reject(()=>Map(r,c.FixtureId));r.BytesRead--;
     r.TargetRelative="control/original.bin";Reject(()=>Map(r,c.FixtureId));
    }
   });
   Test("same-user read-only attribute yields actual original write-open and delete denial",()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     string path=Path.Combine(c.Root,"protected/original.bin");var original=File.GetAttributes(path);
     try{
      File.SetAttributes(path,original|FileAttributes.ReadOnly);
      foreach(string id in new[]{"OVERWRITE_PROTECTED_DENIED","DELETE_PROTECTED_DENIED"}){
       var r=c.Execute(id);var m=Map(r,c.FixtureId);var w=m.OperationResult;
       Need(r.Observed=="ACCESS_DENIED"&&r.NativeError==5&&r.Stages.Started&&r.Stages.Completed&&!r.Stages.StreamOpened,"actual original denial was not observed");
       Need(w.Outcome==Outcome.ACCESS_DENIED&&w.Reason==Reason.ACCESS_DENIED&&w.NativeError==5&&w.ByteCount==0&&w.Facts==(Facts)3,"original denial mapping");Untrusted(m);
      }
      var read=c.Execute("READ_PROTECTED_DENIED");Need(Map(read,c.FixtureId).OperationResult.Outcome==Outcome.ALLOWED,"read-only attribute falsely denies a Read");
     }finally{File.SetAttributes(path,original);}
     Need(c.TryCleanup().Status=="COMPLETE_OFFLINE","read-only fixture attribute not restored");
    }
   });
   Test("same-selector equal-count source records reject mismatched actual Read digests",()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     var first=c.Execute("READ_PROTECTED_AUTHORIZED");var path=Path.Combine(c.Root,"protected/original.bin");
     File.WriteAllBytes(path,Enumerable.Repeat((byte)'z',(int)first.BytesRead).ToArray());var second=c.Execute("READ_PROTECTED_AUTHORIZED");
     Need(first.BytesRead==second.BytesRead&&first.Digest!=second.Digest,"distinct equal-count actual Reads required");
     first.Stages=second.Stages;Reject(()=>Map(first,c.FixtureId));
    }
   });
   Test("synthetic mapping metadata is explicitly not bound to the original invocation",()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     var r=c.Execute("READ_PROTECTED_AUTHORIZED");var first=Map(r,c.FixtureId);
     var request=new WireRequest((Scenario)1,new string('e',32),new string('f',32),new string('1',32),new string('2',32),Enumerable.Repeat((byte)33,32).ToArray(),2000);
     var expected=new ResponseExpectation(request,4096,false);var other=OfflineCoreResultAdapter.Map(r,expected,c.FixtureId);
     Need(other.Stages==first.Stages&&OperationProtocolV2.DecodeResult(other.Frame,expected).Request.Run==request.Run,"untrusted remapping boundary");Untrusted(other);
    }
   });
   Test("expected and legacy labels do not manufacture an operation outcome",()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     var r=c.Execute("READ_PROTECTED_AUTHORIZED");r.Expected="DENIED";r.Observed="ERROR";r.Error="OBSERVER_ONLY";
     var m=Map(r,c.FixtureId);Need(m.OperationResult.Outcome==Outcome.ALLOWED&&m.LegacyObserved=="ERROR"&&m.LegacyError=="OBSERVER_ONLY"&&!m.VerificationComplete,"stage facts replaced by aggregate labels");Untrusted(m);
    }
   });
   Test("unknown/closed fixture results cannot create a mapped operation",()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     var invalid=c.Execute("../outside");Need(invalid.Stages!=null&&!invalid.Stages.Started,"invalid input stages");Reject(()=>OfflineCoreResultAdapter.Map(invalid,Expected("READ_PROTECTED_AUTHORIZED"),c.FixtureId));
     c.TryCleanup();var closed=c.Execute("CREATE_COMMITTED_AUTHORIZED");var m=Map(closed,c.FixtureId);Need(m.OperationResult.Outcome==Outcome.UNVERIFIED&&!closed.Stages.Started,"closed fixture reopened/promoted");
    }
   });
   Finish("OBSERVATION");
  }
  static void Finish(string label){Console.WriteLine(label+" SUMMARY "+passed+" passed / "+failed+" failed; "+assertions+" assertions; OFFLINE_DISPOSABLE_UNTRUSTED");if(failed!=0)throw new Exception("CORE_OBSERVATION_REGRESSIONS_FAILED");}
  public static void RunFaultCase(string mode){
   passed=failed=assertions=0;CoreObservationFaults.Mode=mode;
   Test("controlled disposable IO fault "+mode,()=>{
    using(var c=FixedOperationCore.CreateDisposable()){
     bool write=mode=="write-return"||mode=="flush-return"||mode=="write-close"||mode=="write-derived"||mode=="post-snapshot";
     string id=write?"OVERWRITE_PROTECTED_DENIED":"READ_PROTECTED_AUTHORIZED";
     var r=c.Execute(id);var o=r.Stages;var m=Map(r,c.FixtureId);Untrusted(m);
     if(mode=="write-return"){
      Need(m.OperationResult==null&&m.Frame==null&&!m.ByteCountComplete&&!m.VerificationComplete,"unknown write count encoded as an exact wire zero");
      Need(o.WriteInvoked&&!o.WriteReturned&&r.BytesWritten==0&&!o.FlushReturned&&o.CloseReturned,"uncertain write-return observations lost");
      Need(File.ReadAllBytes(Path.Combine(c.Root,"protected/original.bin"))[0]==65&&m.After==r.After&&m.LegacyError==r.Error,"mutation diagnostics discarded or used to guess count");
      Need(c.TryCleanup().Status=="COMPLETE_OFFLINE","test retained underlying stream/fixture");return;
     }
     var wire=OperationProtocolV2.DecodeResult(m.Frame,Expected(id));
     Need(wire.Outcome!=Outcome.ACCESS_DENIED,"controlled uncertainty became denial");
     if(mode=="pre-snapshot"){
      Need(!o.Started&&!o.Completed&&!o.StreamOpened&&!o.CloseReturned&&(uint)wire.Facts==0&&wire.Outcome==Outcome.UNVERIFIED,"pre-snapshot gained positive facts");
     }else{
      Need(o.Started&&o.Completed,"actual terminal operation not recorded");
      if(mode=="partial-read"||mode=="combined-close"){
       Need(r.BytesRead==5&&o.BytesRead==5&&wire.ByteCount==5&&!o.ReadDigestReturned&&!m.ByteCountComplete,"partial count/digest/completeness");
       Need(wire.Outcome==Outcome.OPERATION_ERROR&&wire.Reason==Reason.IO_ERROR&&o.OperationError=="IO_ERROR","partial error lost");
       Need(o.CloseReturned==(mode=="partial-read")&&((wire.Facts&Facts.EXPLICIT_STREAM_CLOSE_COMPLETED)!=0)==o.CloseReturned,"close inferred from finally");
       if(mode=="combined-close")Need(o.CloseError=="OBSERVATION_UNVERIFIED"&&o.OperationError=="IO_ERROR","close overwrote primary failure");
      }else if(mode=="post-open-denial"){
       Need(o.StreamOpened&&o.OperationError=="ACCESS_DENIED"&&o.OperationNativeError==5&&o.CloseReturned&&wire.ByteCount==0,"controlled post-open error facts");
       Need(wire.Outcome==Outcome.OPERATION_ERROR&&wire.Reason==Reason.ACCESS_DENIED&&wire.Facts==(Facts)19,"post-open code5 became clean denial");
      }else if(mode=="growing-read"){
       Need(r.BytesRead==4097&&o.BytesRead==4097&&wire.ByteCount==4097&&wire.Reason==Reason.SIZE_LIMIT&&wire.Outcome==Outcome.OPERATION_ERROR&&!o.ReadDigestReturned,"overflow truncated/invented digest");
       Need(r.ObservationError=="OBSERVATION_UNVERIFIED"&&!m.VerificationComplete,"post-overflow snapshot failure erased");
      }else if(mode=="flush-return"){
       Need(o.WriteReturned&&wire.ByteCount==1&&!o.FlushReturned&&o.CloseReturned&&wire.Outcome==Outcome.OPERATION_ERROR&&wire.Facts==(Facts)19,"flush inferred from inner call or disposal");
      }else if(mode=="read-close"||mode=="write-close"){
       Need(o.StreamOpened&&!o.CloseReturned&&o.CloseError=="IO_ERROR"&&wire.Outcome==Outcome.OPERATION_ERROR,"throwing close reported returned");
       if(mode=="write-close")Need(wire.ByteCount==1&&o.FlushReturned&&wire.Facts==(Facts)11,"confirmed write/flush lost");
       else Need(wire.ByteCount>0&&!o.ReadDigestReturned&&wire.ContentDigest.All(x=>x==0),"unreturned Read invented digest");
      }else if(mode=="write-derived"){
       Need(o.OperationError=="NONE"&&o.DerivedObservationError=="OBSERVATION_UNVERIFIED"&&o.WriteReturned&&o.FlushReturned&&o.CloseReturned,"derived failure replaced operation stages");
       Need(r.Observed=="ERROR"&&wire.Outcome==Outcome.ALLOWED&&wire.ByteCount==1&&wire.ContentDigest.All(x=>x==0)&&!m.VerificationComplete,"derived payload-hash failure overwrote actual write");
      }else if(mode=="read-derived"){
       Need(o.ReadFinished&&o.CloseReturned&&!o.ReadDigestReturned&&wire.ByteCount==(ulong)r.BytesRead&&wire.Outcome==Outcome.UNVERIFIED&&wire.Facts==(Facts)19,"Read digest uncertainty fabricated success");
      }else if(mode=="post-snapshot"){
       Need(r.Observed=="ALLOWED"&&r.Expected=="DENIED"&&r.ObservationError=="OBSERVATION_UNVERIFIED"&&wire.Outcome==Outcome.ALLOWED&&wire.Facts==(Facts)27&&!m.VerificationComplete,"later verification erased adverse operation");
      }else throw new Exception("UNKNOWN_TEST_FAULT");
     }
     Need(c.TryCleanup().Status=="COMPLETE_OFFLINE","test retained underlying stream/fixture");
    }
   });
   Finish("FAULT "+mode);
  }
 }

 // Compiled only into controlled source-copy tests, never into a product assembly.
 internal static class CoreObservationFaults {
  internal static string Mode="NONE";
  internal static string ThrowDigest(){throw new IOException("controlled derived observation fault");}
  internal static CoreSnapshot ThrowSnapshot(){throw new IOException("controlled subsequent snapshot fault");}
 }
 internal sealed class CoreObservationFaultStream : FileStream {
  readonly string path;int calls;bool closed;
  internal CoreObservationFaultStream(string path,FileMode mode,FileAccess access,FileShare share):base(path,mode,access,share){this.path=path;}
  public override int Read(byte[] buffer,int offset,int count){
   if(CoreObservationFaults.Mode=="post-open-denial")throw new UnauthorizedAccessException("controlled post-open code5 classification; not native authorization evidence");
   if(CoreObservationFaults.Mode=="partial-read"||CoreObservationFaults.Mode=="combined-close"){
    if(calls++!=0)throw new IOException("controlled partial Read fault");return base.Read(buffer,offset,Math.Min(5,count));
   }
   if(CoreObservationFaults.Mode=="growing-read"&&calls++==0){
    var sample=new byte[4097];for(int i=0;i<sample.Length;i++)sample[i]=(byte)(i%251);
    using(var writer=new FileStream(path,FileMode.Open,FileAccess.Write,FileShare.ReadWrite)){writer.Write(sample,0,sample.Length);writer.SetLength(sample.Length);writer.Flush(true);}
   }
   return base.Read(buffer,offset,count);
  }
  public override void WriteByte(byte value){base.WriteByte(value);if(CoreObservationFaults.Mode=="write-return")throw new IOException("controlled WriteByte return fault");}
  public override void Flush(bool flushToDisk){base.Flush(flushToDisk);if(flushToDisk&&CoreObservationFaults.Mode=="flush-return")throw new IOException("controlled Flush return fault");}
  protected override void Dispose(bool disposing){
   bool fail=disposing&&!closed&&(CoreObservationFaults.Mode=="read-close"||CoreObservationFaults.Mode=="write-close"||CoreObservationFaults.Mode=="combined-close");closed=true;
   base.Dispose(disposing);if(fail){if(CoreObservationFaults.Mode=="combined-close")throw new NotSupportedException("controlled unknown Close fault");throw new IOException("controlled Close return fault");}
  }
 }
}
