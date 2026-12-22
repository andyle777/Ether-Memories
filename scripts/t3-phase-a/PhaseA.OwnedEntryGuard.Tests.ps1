$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs'),(Join-Path $PSScriptRoot 'PhaseA.TransportProtocol.cs'),(Join-Path $PSScriptRoot 'PhaseA.SyntheticOwnership.cs'))
$w=New-Object PhaseAOwnedSyntheticWorker
try {$w.Execute()}catch{}
if($w.Finished.WaitOne(0) -or $w.Entered.WaitOne(0)){throw 'UNAUTHORIZED_ENTRY_MUTATED_WORKER'}
'PASS direct unauthorized worker entry rejected without lifecycle mutation'
