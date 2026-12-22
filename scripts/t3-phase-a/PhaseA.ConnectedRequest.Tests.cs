using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Threading;

internal sealed class ConnectedFake : IPhaseAPipeOperations {
 internal int next=10, pairs, failPair, privateCalls, failPrivateAt; internal bool duplicate; internal IntPtr failClose;
 internal readonly HashSet<IntPtr> privateHandles=new HashSet<IntPtr>();
 internal readonly Dictionary<IntPtr,int> closes=new Dictionary<IntPtr,int>();
 internal Stream request=new MemoryStream();
 public void CreatePair(out IntPtr read,out IntPtr write) { read=new IntPtr(next++);write=duplicate?read:new IntPtr(next++);if(++pairs==failPair)throw new IOException("injected"); }
 public void MakePrivate(IntPtr h){if(++privateCalls==failPrivateAt)throw new IOException("injected private failure");privateHandles.Add(h);}
 public bool Close(IntPtr h){int n;closes.TryGetValue(h,out n);closes[h]=n+1;return h!=failClose;}
 public Stream OpenRequest(IntPtr h){return request;}
}
internal sealed class ConnectedBlockStream : Stream {
 internal readonly ManualResetEvent entered=new ManualResetEvent(false), release=new ManualResetEvent(false);
 internal readonly MemoryStream bytes=new MemoryStream();
 public override void Write(byte[] b,int o,int n){entered.Set();release.WaitOne();bytes.Write(b,o,n);}
 public override bool CanRead{get{return false;}} public override bool CanSeek{get{return false;}} public override bool CanWrite{get{return true;}}
 public override long Length{get{throw new NotSupportedException();}} public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
 public override void Flush(){} public override int Read(byte[] b,int o,int n){throw new NotSupportedException();} public override long Seek(long o,SeekOrigin s){throw new NotSupportedException();} public override void SetLength(long n){throw new NotSupportedException();}
}
internal sealed class ConnectedFailStream : Stream {
 internal int written;
 public override void Write(byte[] b,int o,int n){if(n!=1)throw new IOException("invalid count");if(written==3)throw new IOException("injected");written+=n;}
 public override bool CanRead{get{return false;}} public override bool CanSeek{get{return false;}} public override bool CanWrite{get{return true;}}
 public override long Length{get{throw new NotSupportedException();}} public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
 public override void Flush(){} public override int Read(byte[] b,int o,int n){throw new NotSupportedException();} public override long Seek(long o,SeekOrigin s){throw new NotSupportedException();} public override void SetLength(long n){throw new NotSupportedException();}
}
internal sealed class ConnectedDisposeFailStream : Stream {
 public override void Write(byte[] b,int o,int n){} protected override void Dispose(bool disposing){throw new IOException("injected dispose");}
 public override bool CanRead{get{return false;}} public override bool CanSeek{get{return false;}} public override bool CanWrite{get{return true;}}
 public override long Length{get{throw new NotSupportedException();}} public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
 public override void Flush(){} public override int Read(byte[] b,int o,int n){throw new NotSupportedException();} public override long Seek(long o,SeekOrigin s){throw new NotSupportedException();} public override void SetLength(long n){throw new NotSupportedException();}
}
// This partial is present only when compiling the connected-request fixture.
// These tests start the writer themselves to inspect its lifecycle boundaries.
public sealed partial class PhaseAIndependentControl {
 internal static FixedReservation CreateConnectedFixtureReservation(PhaseAWorkerRequest request,PhaseAFixedTransportWorker worker) {
  return new FixedReservation(fixedReservationIssuer,request,worker);
 }
}
public static class PhaseAConnectedRequestTests {
 static void Need(bool value,string name){if(!value)throw new Exception(name);}
 static byte[] Frame(){var q=PhaseAWorkerRequest.Parse(new Hashtable {{"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",new string('b',32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",500},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});return PhaseATransportProtocol.EncodeRequest(q);}
 static PhaseAEtlPipes Admitted(ConnectedFake ops,out PhaseASyntheticAdmissionStore.Permit permit,out byte[] frame){
  var q=PhaseAWorkerRequest.Parse(new Hashtable {{"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",Guid.NewGuid().ToString("N")},{"operation","CONTROLLED_WAIT"},{"budgetMs",500},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});
  var worker=new PhaseAFixedTransportWorker(ops);
  var manager=PhaseAIndependentControl.CreateConnectedFixtureReservation(q,worker);
  var result=PhaseASyntheticAdmissionStore.ClaimForWorker(q,manager,worker,manager.RunId);
  Need(result.Capability!=null,"TEST_ADMISSION_FAILED");permit=result.Capability;frame=PhaseATransportProtocol.EncodeRequest(q);
  return PhaseAEtlPipes.CreateWithRequest(1024,1024,ops,permit,manager,worker,q);
 }
 public static string Run(){
  var plainOps=new ConnectedFake();var plain=new PhaseAEtlPipes(1024,1024,false,plainOps);
  Need(plain.InitializationStatus=="READY" && plain.ChildHandles().Length==2,"T01_TWO_CHANNEL");plain.Dispose();plain.Dispose();foreach(var n in plainOps.closes.Values)Need(n==1,"T11_DOUBLE_CLOSE");
  var ops=new ConnectedFake();PhaseASyntheticAdmissionStore.Permit permit;byte[] original;var p=Admitted(ops,out permit,out original);
  Need(p.InitializationStatus=="READY","T02_READY");var child=p.ChildHandles();Need(child.Length==3,"T04_CHILD_COUNT");foreach(var h in child)Need(!ops.privateHandles.Contains(h),"T04_PARENT_INHERITED");Need(ops.privateHandles.Count==3,"T04_PRIVATE_COUNT");var inherited=EtherPhaseAAtomic.PipeHandlesForInheritance(child[2],child[0],child[1]);Need(inherited.Length==3 && inherited[0]==child[0] && inherited[1]==child[1] && inherited[2]==child[2],"T04_ACTUAL_LAUNCH_SELECTION");
  p.StartRequest(original,permit);bool duplicate=false;try{p.StartRequest(original,permit);}catch(InvalidOperationException){duplicate=true;}Need(duplicate,"T05_DUPLICATE");Need(p.WaitRequest(3000)=="WRITE_COMPLETED","T06_WRITE");Need(p.WaitRequestWorker(3000),"T06_JOIN");Need(p.TryCloseRequest(),"T06_CLOSE");Need(((MemoryStream)ops.request).ToArray().Length==74,"T06_BYTES");Need(p.EndpointStatus("requestWrite")=="CLOSED","T13_EOF_CLOSE");p.CloseParentWriters();p.Dispose();
  var failStream=new ConnectedFailStream();var writeOps=new ConnectedFake{request=failStream};PhaseASyntheticAdmissionStore.Permit writePermit;byte[] writeFrame;var writeFail=Admitted(writeOps,out writePermit,out writeFrame);writeFail.StartRequest(writeFrame,writePermit);Need(writeFail.WaitRequest(3000)=="WRITE_FAILED","T07_WRITE_FAILURE");Need(writeFail.WaitRequestWorker(3000),"T07_JOIN");Need(failStream.written==3,"T07_PARTIAL_COUNT");Need(writeFail.TryCloseRequest(),"T07_CLOSE");writeFail.Dispose();
  var disposeOps=new ConnectedFake{request=new ConnectedDisposeFailStream()};PhaseASyntheticAdmissionStore.Permit disposePermit;byte[] disposeFrame;var disposeFail=Admitted(disposeOps,out disposePermit,out disposeFrame);disposeFail.StartRequest(disposeFrame,disposePermit);Need(disposeFail.WaitRequest(3000)=="WRITE_FAILED" && disposeFail.WaitRequestWorker(3000),"DISPOSE_FAILURE_MISSING");Need(!disposeFail.TryCloseRequest(),"DISPOSE_FAILURE_RELEASED");Need(disposeFail.EndpointStatus("requestWrite")=="OWNED","DISPOSE_FAILURE_LOST_HANDLE");
  var requestCloseOps=new ConnectedFake();PhaseASyntheticAdmissionStore.Permit closePermit;byte[] closeFrame;var requestClose=Admitted(requestCloseOps,out closePermit,out closeFrame);requestClose.StartRequest(closeFrame,closePermit);Need(requestClose.WaitRequest(3000)=="WRITE_COMPLETED" && requestClose.WaitRequestWorker(3000),"REQUEST_CLOSE_SETUP");requestCloseOps.failClose=new IntPtr(15);Need(!requestClose.TryCloseRequest() && !requestClose.TryCloseRequest(),"REQUEST_CLOSE_FAILURE_HIDDEN");Need(requestClose.EndpointStatus("requestWrite")=="FAILED_UNKNOWN" && requestCloseOps.closes[requestCloseOps.failClose]==1,"REQUEST_CLOSE_RETRIED");
  var brokenOps=new ConnectedFake{failPair=3};var broken=new PhaseAEtlPipes(1024,1024,true,brokenOps);Need(broken.InitializationStatus=="INITIALIZATION_FAILED","T03_STATUS");broken.Dispose();Need(brokenOps.closes.Count==6,"T03_RETAIN_ALL");
  var privateOps=new ConnectedFake{failPrivateAt=2};var privateFail=new PhaseAEtlPipes(1024,1024,true,privateOps);Need(privateFail.InitializationStatus=="INITIALIZATION_FAILED","PRIVATE_SETUP_FAILURE");bool rejectedUnready=false;try{privateFail.ChildHandles();}catch(InvalidOperationException){rejectedUnready=true;}Need(rejectedUnready,"PRIVATE_SETUP_LAUNCHED");privateFail.Dispose();Need(privateOps.closes.Count==4,"PRIVATE_SETUP_LEAK");
  var aliasOps=new ConnectedFake{duplicate=true};var alias=new PhaseAEtlPipes(1024,1024,true,aliasOps);Need(alias.InitializationStatus=="INITIALIZATION_FAILED","ALIASED_ENDPOINT_ACCEPTED");try{alias.Dispose();}catch(InvalidOperationException){}foreach(var n in aliasOps.closes.Values)Need(n==1,"ALIASED_ENDPOINT_DOUBLE_CLOSED");
  var failOps=new ConnectedFake();var fail=new PhaseAEtlPipes(1024,1024,true,failOps);failOps.failClose=fail.ChildHandles()[0];bool failed=false;try{fail.Dispose();}catch(InvalidOperationException){failed=true;}Need(failed && fail.EndpointStatus("stdoutWrite")=="FAILED_UNKNOWN","T12_CLOSE");try{fail.Dispose();}catch(InvalidOperationException){}Need(failOps.closes[failOps.failClose]==1,"T11_FAILED_RETRY");
  var block=new ConnectedBlockStream();var slowOps=new ConnectedFake{request=block};PhaseASyntheticAdmissionStore.Permit slowPermit;byte[] frame;var slow=Admitted(slowOps,out slowPermit,out frame);slow.StartRequest(frame,slowPermit);Need(block.entered.WaitOne(3000) && slow.RequestState=="WRITE_STARTED","T08_NOT_STARTED");frame[6]=(byte)'f';Need(slow.WaitRequest(1)=="WRITE_UNRESOLVED" && slow.RequestState=="WRITE_UNRESOLVED","T08_TIMEOUT");Need(!slow.TryCloseRequest(),"T10_RELEASED_ACTIVE");bool blockedDispose=false;try{slow.Dispose();}catch(InvalidOperationException){blockedDispose=true;}Need(blockedDispose,"T10_DISPOSED_ACTIVE");block.release.Set();Need(slow.WaitRequestWorker(3000),"T09_JOIN");Need(slow.WaitRequest(1)=="WRITE_UNRESOLVED","T09_LATE_PROMOTED");Need(slow.TryCloseRequest(),"T09_CLOSE");Need(block.bytes.ToArray()[6]==(byte)'a',"T05_NOT_DETACHED");slow.Dispose();
  var concurrentStream=new ConnectedBlockStream();var concurrentOps=new ConnectedFake{request=concurrentStream};PhaseASyntheticAdmissionStore.Permit concurrentPermit;byte[] concurrentFrame;var concurrent=Admitted(concurrentOps,out concurrentPermit,out concurrentFrame);int accepted=0,rejected=0;var start=new ManualResetEvent(false);
  ThreadStart launch=()=>{start.WaitOne();try{concurrent.StartRequest(concurrentFrame,concurrentPermit);Interlocked.Increment(ref accepted);}catch(InvalidOperationException){Interlocked.Increment(ref rejected);}};
  var a=new Thread(launch);var b=new Thread(launch);a.Start();b.Start();start.Set();Need(a.Join(3000)&&b.Join(3000)&&accepted==1&&rejected==1,"DUPLICATE_CONCURRENT_ADMISSION");Need(concurrentStream.entered.WaitOne(3000),"CONCURRENT_NOT_STARTED");concurrentStream.release.Set();Need(concurrent.WaitRequest(3000)=="WRITE_COMPLETED" && concurrent.WaitRequestWorker(3000),"CONCURRENT_NOT_COMPLETE");Need(concurrent.TryCloseRequest(),"CONCURRENT_CLOSE");concurrent.Dispose();start.Dispose();
  return "PASS T01-T12 connected owner, T13 request close and detached buffer";
 }
}
