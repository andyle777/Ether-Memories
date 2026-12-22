$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs'),(Join-Path $PSScriptRoot 'PhaseA.TransportProtocol.cs'),(Join-Path $PSScriptRoot 'PhaseA.SyntheticOwnership.cs'))
function Req($letter){return [PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=($letter*32);operation='CONTROLLED_WAIT';budgetMs=1000;role='SYNTHETIC';source='SYNTHETIC'})}
$w=New-Object PhaseAOwnedSyntheticWorker;[void]$w.Release.Set();$first=New-Object PhaseAIndependentControl(5000)
if($first.RunOwnedRequest((Req 'b'),$w) -cne 'WORKER_COMPLETE_CLEANUP_UNVERIFIED'){throw 'SETUP_FAILED'}
$second=New-Object PhaseAIndependentControl(5000)
if($second.RunOwnedRequest((Req 'c'),$w) -cne 'OWNERSHIP_UNCONFIRMED'){throw 'REUSED_OWNER_NOT_REJECTED'}
$other=New-Object PhaseAOwnedSyntheticWorker;[void]$other.Release.Set()
$r=$second.RunOwnedRequest((Req 'd'),$other)
if($r -cne 'RESOURCE_UNRESOLVED'){throw "RETRY_AFTER_UNCONFIRMED_OWNER_$r"}
'PASS unconfirmed owner blocks subsequent dispatch'
