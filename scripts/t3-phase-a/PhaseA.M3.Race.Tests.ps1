param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
$source=Join-Path $PSScriptRoot 'PhaseA.M3.ResourceComposition.cs';$body=[IO.File]::ReadAllText($source)
$anchor='var watch=Stopwatch.StartNew();if(ran'
if(([regex]::Matches($body,[regex]::Escape($anchor))).Count -ne 1){throw 'M3_RACE_ANCHOR_INVALID'}
$copy=Join-Path ([IO.Path]::GetFullPath($EvidenceDirectory)) 'M3RaceComposition.cs'
[IO.File]::WriteAllText($copy,$body.Replace($anchor,'EtherMemories.PhaseA.M3.M3Tests.ReconcileBarrier();'+$anchor),[Text.UTF8Encoding]::new($false))
$files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs','PhaseA.M2.Tests.cs','PhaseA.M3.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path @($files+$copy)
[EtherMemories.PhaseA.M3.M3Tests]::ReconcileRaceCase()
@{classification='COPIED_SOURCE_DETERMINISTIC_SCHEDULING_WITH_ACTUAL_DISPOSABLE_M2_IO_NOT_NATIVE';originalSha256=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash;copySha256=(Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash;anchor=$anchor} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $EvidenceDirectory 'RACE-RESULT.json')
