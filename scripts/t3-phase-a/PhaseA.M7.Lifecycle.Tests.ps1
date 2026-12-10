param([string]$EvidenceDirectory,[string]$Case)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'PhaseA.M7.DurableEvidence.Tests.ps1') -LoadOnly
if($EvidenceDirectory){[EtherMemories.PhaseA.M7.M7Tests]::SetEvidenceDirectory($EvidenceDirectory)}
if($Case){[EtherMemories.PhaseA.M7.M7Tests]::SetCase($Case)}
if([EtherMemories.PhaseA.M7.M7Tests]::RunPublication() -ne 0){throw 'M7_PUBLICATION_TEST_FAILURE'}
