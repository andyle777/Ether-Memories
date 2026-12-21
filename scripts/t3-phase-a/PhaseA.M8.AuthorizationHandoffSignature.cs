using System;
using System.Security.Cryptography;
using System.Text;

namespace EtherMemories.PhaseA.M8 {
 internal static class AuthorizationHandoffSignature {
  static readonly byte[] Purpose=Encoding.ASCII.GetBytes("PHASEA-M8-AUTHORIZATION-HANDOFF-1\n");

  internal static byte[] SignDisposable(UntrustedAuthorizationHandoff handoff,CngKey disposableKey){
   return M8RsaPss.SignDisposable(SignatureInput(handoff),disposableKey);
  }

  // Only a cryptographic check. The expected key comes through a separate
  // input, and the handoff remains untrusted data after a successful check.
  internal static bool VerifyUntrusted(UntrustedAuthorizationHandoff handoff,byte[] signature,RSAParameters expectedPublicKey){
   return M8RsaPss.Verify(SignatureInput(handoff),signature,expectedPublicKey);
  }

  static byte[] SignatureInput(UntrustedAuthorizationHandoff handoff){
   if(handoff==null)throw new ArgumentNullException("handoff");
   byte[] canonical=handoff.CanonicalBytes;
   var input=new byte[Purpose.Length+canonical.Length];
   Buffer.BlockCopy(Purpose,0,input,0,Purpose.Length);
   Buffer.BlockCopy(canonical,0,input,Purpose.Length,canonical.Length);
   return input;
  }
 }
}
