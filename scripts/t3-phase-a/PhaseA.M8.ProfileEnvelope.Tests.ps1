$ErrorActionPreference='Stop'
$files=@('PhaseA.ReceiptCanonicalJson.cs','PhaseA.M8.ProfileEnvelope.cs','PhaseA.M8.ProfileEnvelope.Tests.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
Add-Type -Path $files
[M8ProfileEnvelopeTests]::Run()
$vector=Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'docs/t3/checkpoints/f5d-m8/review-vectors/machine-profile.payload.json'
[M8ProfileEnvelopeTests]::ReviewVector([IO.File]::ReadAllBytes($vector))
'PASS published fictional profile remains untrusted'
