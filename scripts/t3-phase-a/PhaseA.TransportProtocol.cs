using System;
using System.Collections;
using System.Text;

// Synthetic wire codec only. No stream, process, ownership or LIVE authority.
// Fixed-width binary frames avoid JSON ambiguity, duplicate keys and unbounded parsing.
public static class PhaseATransportProtocol
{
    public const int MaxRequestBytes = 74;
    public const int MaxResponseBytes = 71;
    private static readonly Encoding Ascii = Encoding.GetEncoding("us-ascii", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
    private static int ReadLength(byte[] b) { return b[0] | b[1]<<8 | b[2]<<16 | b[3]<<24; }
    private static void Header(byte[] b, int payload) { b[0]=(byte)payload; b[1]=(byte)(payload>>8); b[2]=(byte)(payload>>16); b[3]=(byte)(payload>>24); b[4]=1; b[5]=1; }
    private static void Validate(byte[] b, int total)
    {
        if (b == null || b.Length != total || ReadLength(b) != total-4 || b[4] != 1 || b[5] != 1) throw new ArgumentException("FRAME_INVALID");
        for (int i=6;i<70;i++) if (!((b[i]>=48 && b[i]<=57)||(b[i]>=97 && b[i]<=102))) throw new ArgumentException("IDENTIFIER_INVALID");
    }
    public static byte[] EncodeRequest(PhaseAWorkerRequest q)
    {
        if(q == null) throw new ArgumentException("REQUEST_INVALID");
        byte[] b=new byte[MaxRequestBytes]; Header(b,70);
        Buffer.BlockCopy(Ascii.GetBytes(q.Experiment),0,b,6,32); Buffer.BlockCopy(Ascii.GetBytes(q.Attempt),0,b,38,32);
        int n=q.BudgetMs; b[70]=(byte)n; b[71]=(byte)(n>>8); b[72]=(byte)(n>>16); b[73]=(byte)(n>>24); return b;
    }
    public static PhaseAWorkerRequest DecodeRequest(byte[] b)
    {
        Validate(b,MaxRequestBytes); int n=b[70] | b[71]<<8 | b[72]<<16 | b[73]<<24;
        return PhaseAWorkerRequest.Parse(new Hashtable { {"schema","phasea.worker.synthetic.v1"},{"experiment",Ascii.GetString(b,6,32)},{"attempt",Ascii.GetString(b,38,32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",n},{"role","SYNTHETIC"},{"source","SYNTHETIC"} });
    }
    public static byte[] EncodeSyntheticResponse(PhaseAWorkerRequest q,bool success)
    {
        if(q == null) throw new ArgumentException("REQUEST_INVALID");
        byte[] b=new byte[MaxResponseBytes]; Header(b,67); Buffer.BlockCopy(Ascii.GetBytes(q.Experiment),0,b,6,32); Buffer.BlockCopy(Ascii.GetBytes(q.Attempt),0,b,38,32); b[70]=(byte)(success?1:0); return b;
    }
    internal static string DecodeResponse(byte[] b,PhaseAWorkerRequest q)
    {
        Validate(b,MaxResponseBytes); if(q==null || Ascii.GetString(b,6,32)!=q.Experiment || Ascii.GetString(b,38,32)!=q.Attempt || b[70]>1) throw new ArgumentException("RESPONSE_INVALID");
        return b[70]==1?"SYNTHETIC_SUCCESS":"SYNTHETIC_FAILURE";
    }
}
public sealed class PhaseAResponseDecoder
{
    private readonly object gate=new object();
    private readonly PhaseAWorkerRequest expected;
    private readonly byte[] bytes=new byte[PhaseATransportProtocol.MaxResponseBytes];
    private int used; private bool terminal;
    public PhaseAResponseDecoder(PhaseAWorkerRequest expected){if(expected==null)throw new ArgumentException("REQUEST_INVALID");this.expected=expected;}
    public void Feed(byte[] input,int offset,int count)
    {
        lock(gate) {
            if(terminal || input==null || offset<0 || count<0 || offset>input.Length || count>input.Length-offset || count>bytes.Length-used) { terminal=true; throw new ArgumentException("FRAME_INVALID"); }
            Buffer.BlockCopy(input,offset,bytes,used,count); used+=count;
            if(used>=4 && (bytes[0]!=67 || bytes[1]!=0 || bytes[2]!=0 || bytes[3]!=0)) {terminal=true;throw new ArgumentException("LENGTH_INVALID");}
        }
    }
    public string CompleteInput()
    {
        lock(gate) { if(terminal)throw new ArgumentException("FRAME_TERMINAL");terminal=true;if(used!=bytes.Length)throw new ArgumentException("FRAME_TRUNCATED");return PhaseATransportProtocol.DecodeResponse(bytes,expected); }
    }
    public void Expire(){lock(gate){terminal=true;}}
}
