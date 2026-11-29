$ErrorActionPreference='Stop'
$file=Join-Path $PSScriptRoot 'PhaseA.SyntheticOwnership.cs'
if(-not (Test-Path -LiteralPath $file)){throw 'SYNTHETIC_OWNERSHIP_MISSING'}
Add-Type -Path @((Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs'),(Join-Path $PSScriptRoot 'PhaseA.TransportProtocol.cs'),$file,(Join-Path $PSScriptRoot 'PhaseA.SyntheticOwnership.Tests.cs'))
[PhaseASyntheticOwnershipTests]::Run()
