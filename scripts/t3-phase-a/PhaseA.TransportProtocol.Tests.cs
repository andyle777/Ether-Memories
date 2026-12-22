using System;
using System.Collections;
using System.Text;
public static class PhaseATransportProtocolTests {
 static void Assert(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Reject(Action a,string label){try{a();}catch(ArgumentException){Console.WriteLine("PASS " + label);return;}throw new Exception("ACCEPTED_"+label);}
 static PhaseAWorkerRequest Request(){return PhaseAWorkerRequest.Parse(new Hashtable { {"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",new string('b',32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",200},{"role","SYNTHETIC"},{"source","SYNTHETIC"} });}
 public static void Run(){
  var q=Request(); var encoded=PhaseATransportProtocol.EncodeRequest(q); var read=PhaseATransportProtocol.DecodeRequest(encoded); Assert(read.Attempt==q.Attempt && read.Experiment==q.Experiment && read.BudgetMs==200,"ROUND_TRIP"); Console.WriteLine("PASS request round trip");
  using(var stream=new System.IO.MemoryStream(encoded,false)){var bytes=new byte[encoded.Length];int offset=0;while(offset<bytes.Length){int n=stream.Read(bytes,offset,Math.Min(3,bytes.Length-offset));if(n==0)throw new Exception("EARLY_EOF");offset+=n;}Assert(PhaseATransportProtocol.DecodeRequest(bytes).Attempt==q.Attempt,"STREAM_ROUND_TRIP");Console.WriteLine("PASS in-memory short reads");}
  var badVersion=(byte[])encoded.Clone();badVersion[4]=2;Reject(()=>PhaseATransportProtocol.DecodeRequest(badVersion),"VERSION");
  var zeroBudget=(byte[])encoded.Clone();zeroBudget[70]=0;zeroBudget[71]=0;zeroBudget[72]=0;zeroBudget[73]=0;Reject(()=>PhaseATransportProtocol.DecodeRequest(zeroBudget),"ZERO_BUDGET");
  var badLength=(byte[])encoded.Clone();badLength[0]--;Reject(()=>PhaseATransportProtocol.DecodeRequest(badLength),"LENGTH");
  var invalid=(byte[])encoded.Clone();invalid[5]=99;Reject(()=>PhaseATransportProtocol.DecodeRequest(invalid),"UNKNOWN_OPERATION");
  Reject(()=>PhaseATransportProtocol.DecodeRequest(new byte[PhaseATransportProtocol.MaxRequestBytes+1]),"OVERSIZE_REQUEST");
  var response=PhaseATransportProtocol.EncodeSyntheticResponse(q,true); var decoder=new PhaseAResponseDecoder(q);
  for(int i=0;i<response.Length;i++)decoder.Feed(response,i,1); Assert(decoder.CompleteInput()=="SYNTHETIC_SUCCESS","PARTIAL_READ"); Console.WriteLine("PASS partial reads and EOF");
  Reject(()=>decoder.Feed(response,0,response.Length),"DUPLICATE_RESPONSE");
  var trunc=new PhaseAResponseDecoder(q);trunc.Feed(response,0,response.Length-1);Reject(()=>trunc.CompleteInput(),"TRUNCATED");
  var other=PhaseAWorkerRequest.Parse(new Hashtable {{"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",new string('c',32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",200},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});var wrong=new PhaseAResponseDecoder(other); wrong.Feed(response,0,response.Length);Reject(()=>wrong.CompleteInput(),"WRONG_ATTEMPT");
  var late=new PhaseAResponseDecoder(q);late.Expire();Reject(()=>late.Feed(response,0,response.Length),"LATE_RESPONSE");
  var over=new PhaseAResponseDecoder(q);Reject(()=>over.Feed(new byte[PhaseATransportProtocol.MaxResponseBytes+1],0,PhaseATransportProtocol.MaxResponseBytes+1),"OVERSIZE_RESPONSE");
  Reject(()=>over.Feed(response,0,response.Length),"OVERSIZE_FAILURE_STICKY");
  var invalidByte=(byte[])response.Clone();invalidByte[10]=255;var b=new PhaseAResponseDecoder(q);b.Feed(invalidByte,0,invalidByte.Length);Reject(()=>b.CompleteInput(),"INVALID_ENCODING");
  var two=new PhaseAResponseDecoder(q);two.Feed(response,0,response.Length);Reject(()=>two.Feed(response,0,response.Length),"MULTIPLE_FRAMES");
 }
}
