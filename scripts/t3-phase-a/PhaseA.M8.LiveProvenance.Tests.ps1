param([switch]$DiagnosticsOnly,[switch]$BootstrapBoundaryOnly)
$ErrorActionPreference='Stop'
$loader=Get-Content -Raw (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
$names=@([regex]::Matches($loader,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})
$names+=@('PhaseA.M8.ManagerPreparation.cs','PhaseA.M8.ManagerPreparation.Tests.cs','PhaseA.M8.ProfileEnvelope.cs',
 'PhaseA.M8.ProfileSchema.cs','PhaseA.M8.WindowsAccess.cs','PhaseA.Job.cs','PhaseA.M8.AuthorizationHandoff.cs',
 'PhaseA.M8.AuthorizationHandoff.Tests.cs','PhaseA.M8.AuthorizationHandoffSignature.cs','PhaseA.M8.RsaPss.cs','PhaseA.M8.LiveProvenance.Tests.cs','PhaseA.M8.OneShotAuthorization.cs','PhaseA.M8.ChildVerification.Manager.cs','PhaseA.M8.EndToEnd.Manager.cs','PhaseA.M8.BootstrapFrame.cs')
if(Test-Path (Join-Path $PSScriptRoot 'PhaseA.M8.LiveProvenance.cs')){$names+='PhaseA.M8.LiveProvenance.cs'}
Add-Type -Path @($names|ForEach-Object {Join-Path $PSScriptRoot $_})
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$profile=[IO.File]::ReadAllBytes((Join-Path $repo 'docs/t3/checkpoints/f5d-m8/review-vectors/machine-profile.payload.json'))
if($DiagnosticsOnly){[LiveProvenanceTests]::Diagnostics($profile)}elseif($BootstrapBoundaryOnly){[LiveProvenanceTests]::BootstrapBoundary($profile)}else{[LiveProvenanceTests]::Run($profile)}
