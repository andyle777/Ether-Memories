using System;
using System.Security.Cryptography;

namespace EtherMemories.PhaseA.M8 {
 internal static class M8RsaPss {
  internal const int SignatureBytes=384;
  const int KeyBits=3072;

  internal static bool Verify(byte[] data,byte[] signature,RSAParameters publicKey){
   if(signature==null||signature.Length!=SignatureBytes)
    throw new ArgumentException("M8_PSS_SIGNATURE_LENGTH");
   byte[] ownedSignature=(byte[])signature.Clone();
   RSAParameters ownedKey=SnapshotPublicKey(publicKey);
   using(var verifier=new RSACng()){
    verifier.ImportParameters(ownedKey);
    RequireProvider(verifier);
    // CNG PSS uses the digest algorithm for MGF1. The managed PSS mode
    // selects a salt with the same length as the digest.
    return verifier.VerifyData(data,ownedSignature,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
   }
  }

  internal static byte[] SignDisposable(byte[] data,CngKey key){
   if(key==null||!key.IsEphemeral)throw new ArgumentException("M8_PSS_EPHEMERAL_KEY_REQUIRED");
   using(var signer=new RSACng(key)){
    RequireProvider(signer);
    SnapshotPublicKey(signer.ExportParameters(false));
    byte[] signature=signer.SignData(data,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
    if(signature.Length!=SignatureBytes)throw new CryptographicException("M8_PSS_SIGNATURE_LENGTH");
    return signature;
   }
  }

  static RSAParameters SnapshotPublicKey(RSAParameters key){
   if(key.Modulus==null||key.Modulus.Length!=SignatureBytes||key.Exponent==null||key.Exponent.Length!=3||
      key.D!=null||key.P!=null||key.Q!=null||key.DP!=null||key.DQ!=null||key.InverseQ!=null)
    throw new ArgumentException("M8_PSS_PUBLIC_KEY_INVALID");
   var owned=new RSAParameters{
    Modulus=(byte[])key.Modulus.Clone(),
    Exponent=(byte[])key.Exponent.Clone()
   };
   if(owned.Modulus[0]<128||owned.Exponent[0]!=1||owned.Exponent[1]!=0||owned.Exponent[2]!=1)
    throw new ArgumentException("M8_PSS_PUBLIC_KEY_INVALID");
   return owned;
  }

  static void RequireProvider(RSACng rsa){
   if(rsa.Key.Provider!=CngProvider.MicrosoftSoftwareKeyStorageProvider||rsa.KeySize!=KeyBits)
    throw new CryptographicException("M8_PSS_PROVIDER_OR_KEY_SIZE_UNSUPPORTED");
  }
 }
}
