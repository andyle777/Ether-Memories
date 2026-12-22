using System;
using System.Reflection;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
public static class M8EvidenceSignatureTests {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct PssInfo { [MarshalAs(UnmanagedType.LPWStr)] public string Algorithm;public int Salt; }
 [DllImport("ncrypt.dll")]static extern int NCryptSignHash(SafeNCryptKeyHandle key,ref PssInfo info,byte[] hash,int hashLength,byte[] signature,int signatureLength,out int written,int flags);
 static byte[] SignSalt(RSACng signer,byte[] data,int salt){byte[] hash;using(var s=SHA256.Create())hash=s.ComputeHash(data);var p=new PssInfo{Algorithm="SHA256",Salt=salt};var sig=new byte[384];int written;int error=NCryptSignHash(signer.Key.Handle,ref p,hash,hash.Length,sig,sig.Length,out written,8);Need(error==0&&written==384,"NCryptSignHash failed "+error);return sig;}
 static MethodInfo Method(){var t=typeof(M8EvidenceSignatureTests).Assembly.GetType("EtherMemories.PhaseA.M8.EvidenceSignature");if(t==null)throw new Exception("RED_EVIDENCE_SIGNATURE_MISSING");return t.GetMethod("VerifyUntrusted",BindingFlags.NonPublic|BindingFlags.Static);}
 static bool Verify(byte[] data,RSAParameters key){try{return (bool)Method().Invoke(null,new object[]{data,key});}catch(TargetInvocationException e){throw e.InnerException;}}
 static void Need(bool x,string m){if(!x)throw new Exception(m);}
 public static string Run(byte[] frame){using(var signer=new RSACng(3072)){Need(signer.Key.IsEphemeral,"NOT_EPHEMERAL");var key=signer.ExportParameters(false);var signed=(byte[])frame.Clone();byte[] content=new byte[signed.Length-384];Buffer.BlockCopy(signed,0,content,0,content.Length);var sig=signer.SignData(content,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);Buffer.BlockCopy(sig,0,signed,content.Length,384);
 Need(Verify(signed,key),"VALID_SIGNATURE_REJECTED");signed[36]^=1;Need(!Verify(signed,key),"TAMPER_ACCEPTED");signed[36]^=1;signed[signed.Length-1]^=1;Need(!Verify(signed,key),"SIGNATURE_TAMPER_ACCEPTED");signed[signed.Length-1]^=1;
 foreach(int salt in new[]{20,32,48}){var alternate=SignSalt(signer,content,salt);Buffer.BlockCopy(alternate,0,signed,content.Length,384);Need(Verify(signed,key)==(salt==32),"SALT_LENGTH_NOT_ENFORCED_"+salt);}
 var pkcs=signer.SignData(content,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);Buffer.BlockCopy(pkcs,0,signed,content.Length,384);Need(!Verify(signed,key),"PADDING_FALLBACK_ACCEPTED");Need(!Verify(frame,key),"ZERO_SIGNATURE_ACCEPTED");
 var wrong=key;wrong.Exponent=new byte[]{3};try{Verify(signed,wrong);throw new Exception("WRONG_EXPONENT_ACCEPTED");}catch(ArgumentException){}
 }return "PASS disposable CNG PSS salt20/32/48, tampering, padding and key rejection; no production authority";}
}
