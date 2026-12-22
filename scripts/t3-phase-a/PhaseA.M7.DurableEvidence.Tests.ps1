param([string]$EvidenceDirectory,[string]$Case,[switch]$LoadOnly)
$ErrorActionPreference='Stop'
$base=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M4.Tests.ps1')
$names=@([regex]::Matches($base,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})+@('PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M5.Integration.Tests.cs','PhaseA.M6.ContextLifecycle.cs','PhaseA.M6.Tests.cs')
$names+=@('PhaseA.M7.DurableEvidence.cs','PhaseA.M7.OfflinePublication.cs')|Where-Object {Test-Path -LiteralPath (Join-Path $PSScriptRoot $_)}
$names+='PhaseA.M7.DurableEvidence.Tests.cs'
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.Publication.Tests.cs')){$names+='PhaseA.M7.Publication.Tests.cs'}
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.Restart.Tests.cs')){$names+='PhaseA.M7.Restart.Tests.cs'}
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.Faults.Tests.cs')){$names+='PhaseA.M7.Faults.Tests.cs'}
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.Resources.Tests.cs')){$names+='PhaseA.M7.Resources.Tests.cs'}
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.Review.Tests.cs')){$names+='PhaseA.M7.Review.Tests.cs'}
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.Stage2.Tests.cs')){$names+='PhaseA.M7.Stage2.Tests.cs'}
Add-Type -Path @($names|ForEach-Object {Join-Path $PSScriptRoot $_}) -ErrorAction Stop
if($LoadOnly){return}
if($EvidenceDirectory){[EtherMemories.PhaseA.M7.M7Tests]::SetEvidenceDirectory($EvidenceDirectory)}
if($Case){[EtherMemories.PhaseA.M7.M7Tests]::SetCase($Case)}
if([EtherMemories.PhaseA.M7.M7Tests]::RunFormat() -ne 0){throw 'M7_FORMAT_TEST_FAILURE'}
