using System;
using System.Security.Cryptography;

// Cryptographic diagnostic only. Caller-provided key material does not become
// the protected verification authority or grant provenance/dispatch eligibility.
namespace EtherMemories.PhaseA.M8 {
 internal static class EvidenceSignature {
  internal static bool VerifyUntrusted(byte[] supplied,RSAParameters key){
   var frame=EvidenceFrame.ReadUntrusted(supplied);byte[] bytes=frame.RawBytes;
   var data=new byte[bytes.Length-M8RsaPss.SignatureBytes];
   var signature=new byte[M8RsaPss.SignatureBytes];
   Buffer.BlockCopy(bytes,0,data,0,data.Length);
   Buffer.BlockCopy(bytes,data.Length,signature,0,signature.Length);
   return M8RsaPss.Verify(data,signature,key);
  }
 }
}
