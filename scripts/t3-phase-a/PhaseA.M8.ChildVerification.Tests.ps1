param([Parameter(Mandatory)][string]$EvidenceDirectory,[switch]$RedOnly)
$ErrorActionPreference='Stop'
[void][IO.Directory]::CreateDirectory($EvidenceDirectory)
$signer=New-Object Security.Cryptography.RSACng(3072)
try{
 $modulus=[Convert]::ToBase64String($signer.ExportParameters($false).Modulus)
 $pin=Join-Path $EvidenceDirectory 'DisposableVerifierPin.cs'
 [IO.File]::WriteAllText($pin,('internal static class DisposableVerifierPin {internal const string Modulus="'+$modulus+'";}'))
 $names=@('PhaseA.ReceiptCanonicalJson.cs','PhaseA.OperationProtocolV2.cs','PhaseA.M8.AuthorizationHandoff.cs',
 'PhaseA.M8.RsaPss.cs','PhaseA.M8.AuthorizationHandoffSignature.cs','PhaseA.M8.ChildVerification.Process.Tests.cs')
 $implementation=Join-Path $PSScriptRoot 'PhaseA.M8.ChildAuthorization.cs'
 if(Test-Path $implementation){$names+='PhaseA.M8.ChildAuthorization.cs'}
 $sources=@($names|ForEach-Object {Join-Path $PSScriptRoot $_})+@($pin)
 $compiler=Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
 $image=Join-Path $EvidenceDirectory 'PhaseA.M8.DisposableVerifier.exe'
 & $compiler /nologo /target:exe /optimize+ /platform:anycpu /main:ChildVerificationProcessTests "/out:$image" /reference:System.Core.dll @sources
 if($LASTEXITCODE -ne 0){throw 'CP05_CHILD_COMPILE_FAILED'}
 $sources+=$compiler
 $sources|ForEach-Object {Get-FileHash $_}|Export-Csv (Join-Path $EvidenceDirectory 'child-build-inputs.csv') -NoTypeInformation -Encoding UTF8
 Get-FileHash $image|Export-Csv (Join-Path $EvidenceDirectory 'child-artifact.csv') -NoTypeInformation -Encoding UTF8
 if($RedOnly){& $image;exit $LASTEXITCODE}
 $loader=Get-Content -Raw (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
 $files=@([regex]::Matches($loader,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})
 $files+=@('PhaseA.M8.ManagerPreparation.cs','PhaseA.M8.ProfileEnvelope.cs','PhaseA.M8.ProfileSchema.cs',
 'PhaseA.M8.WindowsAccess.cs','PhaseA.Job.cs','PhaseA.M8.LiveProvenance.cs','PhaseA.M8.OneShotAuthorization.cs',
 'PhaseA.M8.AuthorizationHandoff.cs','PhaseA.M8.AuthorizationHandoff.Tests.cs','PhaseA.M8.AuthorizationHandoffSignature.cs',
 'PhaseA.M8.RsaPss.cs','PhaseA.M8.ChildVerification.Manager.cs','PhaseA.M8.EndToEnd.Manager.cs','PhaseA.M8.BootstrapFrame.cs','PhaseA.M8.ChildVerification.Tests.cs')
 Add-Type -Path @($files|ForEach-Object {Join-Path $PSScriptRoot $_})
 $repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
 [ChildVerificationTests]::Run([IO.File]::ReadAllBytes((Join-Path $repo 'docs/t3/checkpoints/f5d-m8/review-vectors/machine-profile.payload.json')),$image,$signer.Key,$EvidenceDirectory)
}finally{$signer.Dispose()}
