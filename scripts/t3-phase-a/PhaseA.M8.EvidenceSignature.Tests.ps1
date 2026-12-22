$ErrorActionPreference='Stop'
$files=@('PhaseA.M8.EvidenceFrame.cs','PhaseA.M8.RsaPss.cs','PhaseA.M8.EvidenceSignature.Tests.cs')
if(Test-Path (Join-Path $PSScriptRoot 'PhaseA.M8.EvidenceSignature.cs')){$files+='PhaseA.M8.EvidenceSignature.cs'}
Add-Type -Path @($files | ForEach-Object {Join-Path $PSScriptRoot $_})
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$hex=[IO.File]::ReadAllText((Join-Path $root 'docs/t3/checkpoints/f5d-m8/review-vectors/production-0.INVALID-artifact.hex')).Trim()
$bytes=New-Object byte[] ($hex.Length/2)
for($i=0;$i -lt $bytes.Length;$i++){$bytes[$i]=[Convert]::ToByte($hex.Substring($i*2,2),16)}
[M8EvidenceSignatureTests]::Run($bytes)
