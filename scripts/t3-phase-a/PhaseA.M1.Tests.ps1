param([string]$FixtureId,[string]$Experiment,[string]$Attempt,[switch]$Child,[string]$GatePath,[string]$ReadyPath,[switch]$LoadOnly)
$ErrorActionPreference='Stop'
$required=@('PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs')
$missing=$required | Where-Object {!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $_))}
if($missing){foreach($n in $missing){"FAIL M1_COMPONENT_NOT_IMPLEMENTED: $n"};exit 1}
$files=@('PhaseA.IndependentControl.cs','PhaseA.SyntheticOwnership.cs','PhaseA.TransportProtocol.cs','PhaseA.OperationProtocolV2.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M1.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $files
if($LoadOnly){return}
if($Child){
 if($GatePath){[IO.File]::WriteAllText($ReadyPath,'READY');$watch=[Diagnostics.Stopwatch]::StartNew();while(!(Test-Path -LiteralPath $GatePath)){if($watch.ElapsedMilliseconds -gt 60000){throw 'TEST_BARRIER_TIMEOUT'};Start-Sleep -Milliseconds 20}}
 [EtherMemories.PhaseA.M1.M1Tests]::Child($FixtureId,$Experiment,$Attempt)
}else{[EtherMemories.PhaseA.M1.M1Tests]::Run()}
