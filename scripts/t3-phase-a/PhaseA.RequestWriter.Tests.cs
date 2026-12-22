using System;
using System.IO;
using System.Threading;
internal sealed class BlockedRequestStream : Stream {
 internal readonly ManualResetEvent Entered=new ManualResetEvent(false), Release=new ManualResetEvent(false);
 public override void Write(byte[] b,int o,int n){Entered.Set(); Release.WaitOne();}
 public override bool CanRead {get{return false;}} public override bool CanSeek {get{return false;}} public override bool CanWrite {get{return true;}}
 public override long Length {get{throw new NotSupportedException();}} public override long Position {get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
 public override void Flush(){} public override int Read(byte[] b,int o,int n){throw new NotSupportedException();} public override long Seek(long o,SeekOrigin s){throw new NotSupportedException();} public override void SetLength(long n){throw new NotSupportedException();}
}
public static class PhaseARequestWriterTests {
 public static string Run() {
  var q=PhaseAWorkerRequest.Parse(new System.Collections.Hashtable {{"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",new string('b',32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",500},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});
  byte[] frame=PhaseATransportProtocol.EncodeRequest(q);
  var output=new MemoryStream();var w=new PhaseARequestWriter(output,frame);w.Start();
  if(w.WaitDecision(3000)!="WRITE_COMPLETED" || !w.WaitWorker(3000) || !w.TryClose() || !w.TryClose())throw new Exception("NORMAL_FAILED");
  if(output.ToArray().Length!=74)throw new Exception("LENGTH_FAILED");
  var blocked=new BlockedRequestStream();var pending=new PhaseARequestWriter(blocked,frame);pending.Start();
  if(!blocked.Entered.WaitOne(3000) || pending.WaitDecision(1)!="WRITE_UNRESOLVED" || pending.TryClose())throw new Exception("PENDING_NOT_RETAINED");
  blocked.Release.Set();if(!pending.WaitWorker(3000) || pending.WaitDecision(1)!="WRITE_UNRESOLVED" || !pending.TryClose())throw new Exception("LATE_PROMOTED");
  return "PASS request writing, timeout retention and late completion";
 }
}
