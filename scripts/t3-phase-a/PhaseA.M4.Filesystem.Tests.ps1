param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$m4Evidence=[IO.Path]::GetFullPath($EvidenceDirectory)
& (Join-Path $PSScriptRoot 'PhaseA.M4.Tests.ps1') -LoadOnly
[EtherMemories.PhaseA.M4.M4Tests]::SetEvidenceDirectory($m4Evidence)
$fixture=[EtherMemories.PhaseA.M4.M4Tests]::BeginReparseCase()
# Exactly the fresh test-owned protected directory, to its same fixture's
# control directory. No privilege escalation or link to production resources.
New-Item -ItemType Junction -Path $fixture[0] -Target $fixture[1] -ErrorAction Stop | Out-Null
[EtherMemories.PhaseA.M4.M4Tests]::ValidateReparseCase()
[EtherMemories.PhaseA.M4.M4Tests]::RestoreReparseCase()
@{classification='ACTUAL_DISPOSABLE_JUNCTION_NOT_PRODUCTION_PROTECTION';targetBytesPreserved=$true;originalDirectoryRestoredBeforeCleanup=$true;permissionsChanged=$false} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $m4Evidence 'FILESYSTEM-RESULT.json')
