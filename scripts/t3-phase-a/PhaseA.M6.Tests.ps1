param([switch]$LoadOnly,[string]$EvidenceDirectory,[string]$Case)
$ErrorActionPreference='Stop'
$base=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M4.Tests.ps1')
$names=@([regex]::Matches($base,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})+@('PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M5.Integration.Tests.cs')
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M6.ContextLifecycle.cs')){$names+='PhaseA.M6.ContextLifecycle.cs'}
$names+='PhaseA.M6.Tests.cs'
Add-Type -Path @($names|ForEach-Object {Join-Path $PSScriptRoot $_}) -ErrorAction Stop
if($LoadOnly){return}
if($EvidenceDirectory){[EtherMemories.PhaseA.M6.M6Tests]::SetEvidenceDirectory($EvidenceDirectory)}
if($Case){[EtherMemories.PhaseA.M6.M6Tests]::SetCase($Case)}
if([EtherMemories.PhaseA.M6.M6Tests]::Run() -ne 0){throw 'M6_TEST_FAILURE'}
