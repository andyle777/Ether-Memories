using System;
using System.Text;

// Framing only: no signature verification, semantic validation or authority.
namespace EtherMemories.PhaseA.M8 {
 internal sealed class UntrustedEvidenceFrame {
  readonly byte[] raw;
  internal readonly bool AuthenticationVerified=false;
  internal readonly int PayloadLength;
  internal UntrustedEvidenceFrame(byte[] bytes,int length){raw=(byte[])bytes.Clone();PayloadLength=length;}
  internal byte[] RawBytes {get{return (byte[])raw.Clone();}}
 }
 internal static class EvidenceFrame {
  static readonly byte[] Header=Encoding.ASCII.GetBytes("PHASEA-M8-PRODUCTION-EVIDENCE-1\n");
  internal static UntrustedEvidenceFrame ReadUntrusted(byte[] input){
   if(input==null||input.Length<421||input.Length>1048576)throw new ArgumentException("EVIDENCE_FRAME_SIZE");
   byte[] owned=(byte[])input.Clone();
   for(int i=0;i<Header.Length;i++)if(owned[i]!=Header[i])throw new ArgumentException("EVIDENCE_FRAME_HEADER");
   uint length=(uint)owned[32]|((uint)owned[33]<<8)|((uint)owned[34]<<16)|((uint)owned[35]<<24);
   if(length==0||length>1048156||length+420U!=(uint)owned.Length)throw new ArgumentException("EVIDENCE_FRAME_LENGTH");
   return new UntrustedEvidenceFrame(owned,(int)length);
  }
 }
}
