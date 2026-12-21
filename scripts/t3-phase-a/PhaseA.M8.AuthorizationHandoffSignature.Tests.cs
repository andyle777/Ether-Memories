using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using EtherMemories.PhaseA.R16C3B;

namespace EtherMemories.PhaseA.M8 {
 public static class AuthorizationHandoffSignatureTests {
  const BindingFlags InternalStatic=BindingFlags.NonPublic|BindingFlags.Static;
  static void Need(bool pass,string reason){if(!pass)throw new InvalidOperationException(reason);}
  static void Invalid(Action action,string reason){
   try{action();}catch(ArgumentException){return;}
   throw new InvalidOperationException(reason);
  }
  static object Invoke(MethodInfo method,params object[] arguments){
   try{return method.Invoke(null,arguments);}
   catch(TargetInvocationException error){throw error.InnerException;}
  }

  public static Dictionary<string,object> Run(byte[] evidenceFrame){
   var shape=(ReceiptValue)typeof(AuthorizationHandoffTests).GetMethod("Build",InternalStatic).Invoke(null,new object[]{(byte)1,(byte)2,(byte)3,'b'});
   var payload=UntrustedAuthorizationHandoff.FromUntrustedValue(shape);
   byte[] canonical=payload.CanonicalBytes;
   byte[] preimage=Encoding.ASCII.GetBytes("PHASEA-M8-AUTHORIZATION-HANDOFF-1\n").Concat(canonical).ToArray();
   using(var issuer=new RSACng(3072))
   using(var otherIssuer=new RSACng(3072))
   using(var independent=new RSACng()){
    Need(issuer.Key.IsEphemeral&&otherIssuer.Key.IsEphemeral,"CP02_FIXTURE_KEY_NOT_EPHEMERAL");
    RSAParameters expected=issuer.ExportParameters(false);
    independent.ImportParameters(expected);
    Func<UntrustedAuthorizationHandoff,byte[],RSAParameters,bool> verify=AuthorizationHandoffSignature.VerifyUntrusted;
    byte[] signed=AuthorizationHandoffSignature.SignDisposable(payload,issuer.Key);
    var detachedPayload=UntrustedAuthorizationHandoff.Parse(canonical);
    Need(signed.Length==384&&verify(detachedPayload,signed,expected),"CP02_ORIGINAL_SIGNATURE_REJECTED");
    Need(independent.VerifyData(preimage,signed,HashAlgorithmName.SHA256,RSASignaturePadding.Pss),
     "CP02_INDEPENDENT_EXACT_PREIMAGE_REJECTED");
    try{
     independent.SignData(preimage,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
     throw new InvalidOperationException("CP02_PUBLIC_ONLY_KEY_SIGNED");
    }catch(CryptographicException){}

    var edited=Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(canonical).Replace("\"pid\":120","\"pid\":121"));
    Need(!canonical.SequenceEqual(edited)&&!verify(UntrustedAuthorizationHandoff.Parse(edited),signed,expected),
     "CP02_MODIFIED_CANONICAL_PAYLOAD_ACCEPTED");
    var changedSignature=(byte[])signed.Clone();
    changedSignature[0]^=1;
    Need(!verify(payload,changedSignature,expected),"CP02_MODIFIED_SIGNATURE_ACCEPTED");
    RSAParameters substitute=otherIssuer.ExportParameters(false);
    var substitutedSignature=AuthorizationHandoffSignature.SignDisposable(payload,otherIssuer.Key);
    Need(!verify(payload,signed,substitute)&&!verify(payload,substitutedSignature,expected)&&
     verify(payload,substitutedSignature,substitute),"CP02_SUBSTITUTED_KEY_ACCEPTED");

    foreach(int size in new[]{0,383,385,4097})
     Invalid(()=>verify(payload,new byte[size],expected),"CP02_MALFORMED_SIGNATURE_LENGTH_"+size);
    Invalid(()=>verify(payload,null,expected),"CP02_NULL_SIGNATURE_ACCEPTED");
    Invalid(()=>verify(null,signed,expected),"CP02_MISSING_PAYLOAD_ACCEPTED");
    Invalid(()=>verify(payload,signed,new RSAParameters()),"CP02_MISSING_EXPECTED_KEY_ACCEPTED");
    Invalid(()=>UntrustedAuthorizationHandoff.Parse(new byte[4097]),"CP02_OVERSIZED_PAYLOAD_ACCEPTED");
    Need(!verify(payload,new byte[384],expected)&&!verify(payload,Enumerable.Repeat((byte)255,384).ToArray(),expected),
     "CP02_MALFORMED_SIGNATURE_VALUE_ACCEPTED");
    var badKey=expected;
    badKey.Exponent=new byte[]{3};
    Invalid(()=>verify(payload,signed,badKey),"CP02_INVALID_EXPONENT_ACCEPTED");
    badKey=expected;
    badKey.D=new byte[]{1};
    Invalid(()=>verify(payload,signed,badKey),"CP02_PRIVATE_KEY_MATERIAL_ACCEPTED");
    badKey=expected;
    badKey.Modulus=new byte[385];
    Invalid(()=>verify(payload,signed,badKey),"CP02_OVERSIZED_KEY_ACCEPTED");

    byte[] evidenceContent=evidenceFrame.Take(evidenceFrame.Length-384).ToArray();
    byte[] evidenceSignature=issuer.SignData(evidenceContent,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
    Need(EvidenceSignature.VerifyUntrusted(evidenceContent.Concat(evidenceSignature).ToArray(),expected),
     "CP02_EVIDENCE_SIGNATURE_FIXTURE_UNVERIFIED");
    Need(!verify(payload,evidenceSignature,expected)&&
     !EvidenceSignature.VerifyUntrusted(evidenceContent.Concat(signed).ToArray(),expected),
     "CP02_SIGNING_PURPOSE_CONFUSED");
    Need(!verify(payload,issuer.SignData(canonical,HashAlgorithmName.SHA256,RSASignaturePadding.Pss),expected),
     "CP02_UNPREFIXED_PAYLOAD_ACCEPTED");
    Need(!verify(payload,issuer.SignData(preimage,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1),expected),
     "CP02_PKCS1_SIGNATURE_ACCEPTED");
    Need(!verify(payload,issuer.SignData(preimage,HashAlgorithmName.SHA384,RSASignaturePadding.Pss),expected),
     "CP02_WRONG_HASH_ACCEPTED");

    var signSalt=typeof(M8EvidenceSignatureTests).GetMethod("SignSalt",InternalStatic);
    var saltAccepted=new List<bool>();
    foreach(int salt in new[]{20,32,48}){
     byte[] alternate=(byte[])Invoke(signSalt,issuer,preimage,salt);
     bool accepted=verify(payload,alternate,expected);
     Need(accepted==(salt==32),"CP02_WRONG_PSS_SALT_BEHAVIOR_"+salt);
     saltAccepted.Add(accepted);
    }
    return new Dictionary<string,object>{
     {"classification","DISPOSABLE_HANDOFF_CRYPTOGRAPHIC_COMPATIBILITY"},
     {"provider",issuer.Key.Provider.Provider},{"verificationProvider",independent.Key.Provider.Provider},
     {"keyBits",issuer.KeySize},{"ephemeral",issuer.Key.IsEphemeral},{"signatureBytes",signed.Length},
     {"payloadBytes",canonical.Length},{"saltLengths",new[]{20,32,48}},{"saltAccepted",saltAccepted.ToArray()},
     {"productionAuthorityVerified",false},
     {"publicOnlyVector",new Dictionary<string,string>{
      {"modulus",Convert.ToBase64String(expected.Modulus)},{"exponent",Convert.ToBase64String(expected.Exponent)},
      {"canonical",Convert.ToBase64String(canonical)},{"preimage",Convert.ToBase64String(preimage)},
      {"signature",Convert.ToBase64String(signed)}
     }}
    };
   }
  }
 }
}
