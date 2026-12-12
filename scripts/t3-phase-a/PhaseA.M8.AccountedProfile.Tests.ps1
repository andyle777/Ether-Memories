$ErrorActionPreference='Stop'
$loader=Get-Content -Raw (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
$files=@([regex]::Matches($loader,"'([^']+\.cs)'")|ForEach-Object {Join-Path $PSScriptRoot $_.Groups[1].Value})
$files+=@('PhaseA.M8.ProfileEnvelope.cs','PhaseA.M8.ProfileSchema.cs','PhaseA.M8.AccountedProfile.Tests.cs')|ForEach-Object {Join-Path $PSScriptRoot $_}
if(Test-Path (Join-Path $PSScriptRoot 'PhaseA.M8.AccountedProfile.cs')){$files+=Join-Path $PSScriptRoot 'PhaseA.M8.AccountedProfile.cs'}
Add-Type -Path $files
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
[M8AccountedProfileTests]::Run([IO.File]::ReadAllBytes((Join-Path $root 'docs/t3/checkpoints/f5d-m8/review-vectors/machine-profile.payload.json')))
