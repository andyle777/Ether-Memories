param([switch]$LoadOnly,[string]$EvidenceDirectory,[string]$Case)
$ErrorActionPreference='Stop'
$base=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M4.Tests.ps1')
$files=@([regex]::Matches($base,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})
$files+=@('PhaseA.EvidenceCoordinator.cs')
foreach($name in @('PhaseA.M5.OriginalEvidence.cs')){if(Test-Path -LiteralPath (Join-Path $PSScriptRoot $name)){$files+=$name}}
$files+='PhaseA.M5.Integration.Tests.cs'
Add-Type -Path @($files|ForEach-Object {Join-Path $PSScriptRoot $_}) -ErrorAction Stop
if($LoadOnly){return}
if($EvidenceDirectory){[EtherMemories.PhaseA.M5.M5IntegrationTests]::SetEvidenceDirectory($EvidenceDirectory)}
if($Case){[EtherMemories.PhaseA.M5.M5IntegrationTests]::SetCase($Case)}
if([EtherMemories.PhaseA.M5.M5IntegrationTests]::Run() -ne 0){throw 'M5_INTEGRATION_TEST_FAILURE'}
