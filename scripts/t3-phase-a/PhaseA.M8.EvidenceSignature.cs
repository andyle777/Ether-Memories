using System;
using System.Security.Cryptography;

// Cryptographic diagnostic only. Caller-provided key material does not become
// the protected verification authority or grant provenance/dispatch eligibility.
namespace EtherMemories.PhaseA.M8 {
 internal static class EvidenceSignature {
  internal static bool VerifyUntrusted(byte[] supplied,RSAParameters key){
   var frame=EvidenceFrame.ReadUntrusted(supplied);byte[] bytes=frame.RawBytes;
   if(key.Modulus!=null)key.Modulus=(byte[])key.Modulus.Clone();if(key.Exponent!=null)key.Exponent=(byte[])key.Exponent.Clone();
   if(key.Modulus==null||key.Modulus.Length!=384||key.Modulus[0]<128||key.Exponent==null||key.Exponent.Length!=3||key.Exponent[0]!=1||key.Exponent[1]!=0||key.Exponent[2]!=1||key.D!=null||key.P!=null||key.Q!=null||key.DP!=null||key.DQ!=null||key.InverseQ!=null)throw new ArgumentException("EVIDENCE_PUBLIC_KEY_INVALID");
   byte[] data=new byte[bytes.Length-384];byte[] signature=new byte[384];Buffer.BlockCopy(bytes,0,data,0,data.Length);Buffer.BlockCopy(bytes,data.Length,signature,0,384);
   using(var verifier=new RSACng()){
    verifier.ImportParameters(key);
    if(verifier.Key.Provider.Provider!="Microsoft Software Key Storage Provider"||verifier.KeySize!=3072)throw new CryptographicException("EVIDENCE_PROVIDER_UNSUPPORTED");
    return verifier.VerifyData(data,signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
   }
  }
 }
}
