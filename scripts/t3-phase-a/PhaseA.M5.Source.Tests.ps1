param([string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot 'PhaseA.EvidenceCoordinator.cs'
if(-not (Test-Path -LiteralPath $source)){throw 'M5_RED_ORIGINAL_COORDINATOR_COMPONENT_MISSING'}
Add-Type -Path @($source,(Join-Path $PSScriptRoot 'PhaseA.M5.Source.Tests.cs'))
$count=[M5SourceTests]::Run()
if($EvidenceDirectory){[IO.Directory]::CreateDirectory($EvidenceDirectory)|Out-Null;@{assertions=$count;failures=0;evidence='UNTRUSTED_OFFLINE_STATE_NOT_NATIVE'}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'SOURCE-RESULT.json') -Encoding UTF8}
