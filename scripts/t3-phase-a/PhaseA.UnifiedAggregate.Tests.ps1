$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.CanonicalLoader.ps1"
Initialize-PhaseACanonicalTypes
if(-not ('PhaseAOwnedSyntheticWorker' -as [type])){throw 'OWNED_WORKER_MISSING'}
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
$req=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=500;role='SYNTHETIC';source='SYNTHETIC'})
$w=New-Object PhaseAOwnedSyntheticWorker
$clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
$s=New-PhaseAAggregateSession 5000 @{ExecutionMode='INDEPENDENT_OWNED_SYNTHETIC';Request=$req;Worker=$w} $clock
try {
 $sw=[Diagnostics.Stopwatch]::StartNew();$r=Invoke-PhaseAAggregateAttempt $s 500 100 NORMAL;$sw.Stop()
 if($r.reason -cne 'TIMEOUT_UNRESOLVED' -or $r.classification -cne 'UNVERIFIED'){throw "UNIFIED_WRONG_DECISION_$($r.reason)"}
 if(-not $w.Entered.WaitOne(0) -or $w.Finished.WaitOne(0)){throw 'UNIFIED_NOT_BLOCKED_AT_RETURN'}
 if(-not $s.adapter.OwnershipRetained -or -not $s.adapter.RequestEncoded -or -not $s.adapter.PartialResponseFed){throw 'UNIFIED_COMPONENT_NOT_REACHED'}
 if((Invoke-PhaseAAggregateAttempt $s 500 100 NORMAL).reason -cne 'RESOURCE_UNRESOLVED'){throw 'UNIFIED_RETRY_ADMITTED'}
 if($s.adapter.TryReconcile()){throw 'UNIFIED_PENDING_IO_RELEASED'}
 Write-Host "PASS actual aggregate traversed controller, owner and codec; timeout=$($sw.ElapsedMilliseconds)ms"
} finally { $w.Release.Set()|Out-Null;if($w.Entered.WaitOne(0) -and -not $w.Finished.WaitOne(4000)){throw 'UNIFIED_TEARDOWN_UNCONFIRMED'} }
if(-not $w.LateRejected -or $s.adapter.State -cne 'TIMEOUT_UNRESOLVED'){throw 'UNIFIED_LATE_RESULT_ACCEPTED'}
$sw=[Diagnostics.Stopwatch]::StartNew();while(-not $s.adapter.TryReconcile()){if($sw.ElapsedMilliseconds -gt 3000){throw 'UNIFIED_RECONCILIATION_UNCONFIRMED'};Start-Sleep -Milliseconds 10}
if($s.adapter.State -cne 'TIMEOUT_UNRESOLVED' -or $s.adapter.TryReconcile()){throw 'UNIFIED_RECONCILIATION_CHANGED_DECISION'}
Write-Host 'PASS late response rejected; teardown and synthetic reconciliation completed'
$fastReq=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('c'*32);attempt=('d'*32);operation='CONTROLLED_WAIT';budgetMs=2000;role='SYNTHETIC';source='SYNTHETIC'})
$fast=New-Object PhaseAOwnedSyntheticWorker
[void]$fast.Release.Set()
$fastSession=New-PhaseAAggregateSession 5000 @{ExecutionMode='INDEPENDENT_OWNED_SYNTHETIC';Request=$fastReq;Worker=$fast} $clock
$fastResult=Invoke-PhaseAAggregateAttempt $fastSession 2000 100 NORMAL
if($fastResult.reason -cne 'WORKER_COMPLETE_CLEANUP_UNVERIFIED' -or $fastResult.classification -cne 'UNVERIFIED' -or $fastResult.source -cne 'LOCAL_UNTRUSTED'){throw 'FAST_SYNTHETIC_PROMOTED'}
$timer=[Diagnostics.Stopwatch]::StartNew();while(-not $fastSession.adapter.TryReconcile()){if($timer.ElapsedMilliseconds -gt 3000){throw 'FAST_TEARDOWN_UNCONFIRMED'};Start-Sleep -Milliseconds 10}
'PASS on-time synthetic completion remains cleanup and LIVE unverified'
