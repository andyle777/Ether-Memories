param([switch]$FixedOwnershipOnly,[switch]$LaunchTokenOnly,[switch]$SuspendedProcessOnly,[switch]$ChildTokenOnly,[switch]$JobPipeOnly,[switch]$AccountingOnly,[switch]$IntegratedNative,[switch]$ChildQueryContextOnly)
$ErrorActionPreference='Stop'
$loader=Get-Content -Raw (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
$files=@([regex]::Matches($loader,"'([^']+\.cs)'")|ForEach-Object {Join-Path $PSScriptRoot $_.Groups[1].Value})
$files+=Join-Path $PSScriptRoot 'PhaseA.M8.ManagerPreparation.Tests.cs'
$files+=@('PhaseA.M8.ProfileEnvelope.cs','PhaseA.M8.ProfileSchema.cs','PhaseA.M8.WindowsAccess.cs','PhaseA.Job.cs',
 'PhaseA.M8.LiveProvenance.cs','PhaseA.M8.OneShotAuthorization.cs','PhaseA.M8.ChildVerification.Manager.cs','PhaseA.M8.EndToEnd.Manager.cs','PhaseA.M8.BootstrapFrame.cs','PhaseA.M8.AuthorizationHandoff.cs','PhaseA.M8.AuthorizationHandoffSignature.cs','PhaseA.M8.RsaPss.cs')|ForEach-Object {Join-Path $PSScriptRoot $_}
if(Test-Path (Join-Path $PSScriptRoot 'PhaseA.M8.ManagerPreparation.cs')){$files+=Join-Path $PSScriptRoot 'PhaseA.M8.ManagerPreparation.cs'}
Add-Type -Path $files
if($ChildQueryContextOnly){[M8ManagerPreparationTests]::ChildQueryContext();return}
if($FixedOwnershipOnly){[M8ManagerPreparationTests]::FixedOwnership();return}
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$profile=[IO.File]::ReadAllBytes((Join-Path $root 'docs/t3/checkpoints/f5d-m8/review-vectors/machine-profile.payload.json'))
if($IntegratedNative){[M8ManagerPreparationTests]::IntegratedNative($profile);return}
if($AccountingOnly){[M8ManagerPreparationTests]::NativeAccounting($profile);return}
if($JobPipeOnly){[M8ManagerPreparationTests]::JobPipeOwnership($profile);return}
if($SuspendedProcessOnly -or $ChildTokenOnly){
 . (Join-Path $PSScriptRoot 'PhaseA.Native.ps1')
 if($ChildTokenOnly){[M8ManagerPreparationTests]::ChildTokenOwnership($profile,[Func[IntPtr]]{[EtherPhaseAJob]::Create()});return}
 [M8ManagerPreparationTests]::SuspendedProcessOwnership($profile,[Func[IntPtr]]{[EtherPhaseAJob]::Create()})
 return
}
[M8ManagerPreparationTests]::LaunchTokenOwnership($profile)
if($LaunchTokenOnly){return}
[M8ManagerPreparationTests]::FixedOwnership()
[M8ManagerPreparationTests]::Run($profile)
