param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'PhaseA.M8.EndToEnd.Tests.ps1') -EvidenceDirectory $EvidenceDirectory -LocalRuntimeGuardOnly
[M8DesktopOwnershipTests]::Run($profile)
