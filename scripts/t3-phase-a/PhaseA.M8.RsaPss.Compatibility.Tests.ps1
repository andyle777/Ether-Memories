param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
# Algorithm/provider evaluation only. No named key, production signing producer,
# profile approval, key import or durable-evidence format is installed or selected.
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($EvidenceDirectory);if(Test-Path -LiteralPath (Join-Path $root 'RSA-PSS-COMPATIBILITY.json')){throw 'PRESERVE_CRYPTO_EVIDENCE'}
[IO.Directory]::CreateDirectory($root)|Out-Null
Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
public static class PhaseAM8PssCompatibilityTest {
 static void Need(bool value,string message){if(!value)throw new Exception(message);}
 public static Dictionary<string,object> Run(){
  byte[] data=Encoding.ASCII.GetBytes("phasea-m8-ephemeral-compatibility-probe-v1\n");var timings=new List<object>();var result=new Dictionary<string,object>();AppDomain.MonitoringIsEnabled=true;long allocated=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize,heap=GC.GetTotalMemory(true);var watch=Stopwatch.StartNew();
  using(var signer=new RSACng(3072)){
   Need(signer.Key.IsEphemeral,"CNG_KEY_NOT_EPHEMERAL");result["keyGenerationMilliseconds"]=watch.Elapsed.TotalMilliseconds;result["provider"]=signer.Key.Provider.Provider;result["algorithm"]=signer.Key.Algorithm.Algorithm;result["keyBits"]=signer.KeySize;result["ephemeral"]=signer.Key.IsEphemeral;
   var publicParameters=signer.ExportParameters(false);Need(publicParameters.Modulus.Length==384&&publicParameters.D==null&&publicParameters.P==null&&publicParameters.Q==null,"PUBLIC_PARAMETERS_INVALID");
   using(var verifier=new RSACng()){
    verifier.ImportParameters(publicParameters);byte[] first=null;
    for(int i=0;i<10;i++){
     watch.Restart();byte[] signature=signer.SignData(data,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);double sign=watch.Elapsed.TotalMilliseconds;watch.Restart();Need(verifier.VerifyData(data,signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pss),"PSS_PUBLIC_VERIFY_FAILED");double verify=watch.Elapsed.TotalMilliseconds;Need(signature.Length==384,"PSS_SIGNATURE_LENGTH");
     var changed=(byte[])data.Clone();changed[0]^=1;Need(!verifier.VerifyData(changed,signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pss),"PSS_CHANGED_DATA_ACCEPTED");signature[0]^=1;Need(!verifier.VerifyData(data,signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pss),"PSS_CHANGED_SIGNATURE_ACCEPTED");signature[0]^=1;Need(!verifier.VerifyData(data,signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1),"PADDING_CONFUSION_ACCEPTED");if(first==null)first=signature;
     timings.Add(new Dictionary<string,object>{{"trial",i+1},{"signMilliseconds",sign},{"verifyMilliseconds",verify}});
    }
    bool signingDenied=false;try{verifier.SignData(data,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);}catch(CryptographicException){signingDenied=true;}Need(signingDenied,"PUBLIC_ONLY_VERIFIER_SIGNED");result["publicOnlySigningDenied"]=true;result["publicParameterVector"]=new Dictionary<string,object>{{"classification","EPHEMERAL_PUBLIC_TEST_VALUES_NOT_PRODUCTION_AUTHORITY"},{"modulus",Convert.ToBase64String(publicParameters.Modulus)},{"exponent",Convert.ToBase64String(publicParameters.Exponent)},{"data",Convert.ToBase64String(data)},{"signature",Convert.ToBase64String(first)}};
   }
  }
  var parameters=new CspParameters(24);parameters.Flags=CspProviderFlags.CreateEphemeralKey;
  using(var csp=new RSACryptoServiceProvider(3072,parameters)){
   csp.PersistKeyInCsp=false;bool rejected=false;string reason=null;try{csp.SignData(data,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);}catch(CryptographicException error){rejected=true;reason=error.GetType().FullName;}Need(rejected,"UNEXPECTED_CSP_PSS_SUPPORT_REQUIRES_REVIEW");result["existingCspPssRejected"]=rejected;result["cspPssRejectionType"]=reason;byte[] original=csp.SignData(data,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);Need(csp.VerifyData(data,original,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1),"EXISTING_PKCS1_COMPATIBILITY_FAILED");result["existingPkcs1Unchanged"]=true;
  }
  result["trials"]=timings.ToArray();result["managedAllocatedBytes"]=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize-allocated;result["retainedManagedHeapDelta"]=GC.GetTotalMemory(true)-heap;result["privateKeyExported"]=false;result["productionKeyProvisioned"]=false;result["productionAuthorityVerified"]=false;result["productionFormatSelected"]=false;result["fallbackUsed"]=false;return result;
 }
}
'@
$observations=[PhaseAM8PssCompatibilityTest]::Run()
$environment=@{scope='READ_ONLY_DEVELOPMENT_RUNTIME_NOT_APPROVED_PRODUCTION_HOST';os=[Environment]::OSVersion.VersionString;powershell=$PSVersionTable.PSVersion.ToString();clr=[Environment]::Version.ToString();logicalProcessors=[Environment]::ProcessorCount;frameworkRelease=(Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full').Release}
try{$environment.approximateProcessorLoadPercent=@(Get-CimInstance Win32_Processor -ErrorAction Stop|Select-Object -ExpandProperty LoadPercentage)}catch{$environment.approximateProcessorLoadPercent='UNAVAILABLE'}
[IO.File]::WriteAllText((Join-Path $root 'RSA-PSS-COMPATIBILITY.json'),(ConvertTo-Json -InputObject @{classification='EPHEMERAL_OFFLINE_ALGORITHM_COMPATIBILITY_ONLY_NOT_PRODUCTION_AUTHENTICATION';environment=$environment;observations=$observations;limitations='10 observed signatures; no R8 acceptance campaign, production key/provider custody, protected producer provenance, signing format approval or native performance certification'} -Depth 8))
Write-Output 'PASS CNG RSA3072/SHA256 PSS; ten public-verifier/tamper/padding cases; public signing denied; existing CSP PKCS1 unchanged and PSS rejected; no fallback or named key'
