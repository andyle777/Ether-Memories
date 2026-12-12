$ErrorActionPreference='Stop'
$names=@('PhaseA.ReceiptCanonicalJson.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.M8.ProfileEnvelope.cs','PhaseA.M8.ProfileSchema.Tests.cs')
$schema=Join-Path $PSScriptRoot 'PhaseA.M8.ProfileSchema.cs'
if(Test-Path -LiteralPath $schema){$names+= 'PhaseA.M8.ProfileSchema.cs'}
Add-Type -Path @($names | ForEach-Object {Join-Path $PSScriptRoot $_})
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$vector=Join-Path $root 'docs/t3/checkpoints/f5d-m8/review-vectors/machine-profile.payload.json'
[M8ProfileSchemaTests]::Run([IO.File]::ReadAllText($vector))
