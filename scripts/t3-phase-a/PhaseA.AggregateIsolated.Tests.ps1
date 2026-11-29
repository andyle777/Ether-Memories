$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.CanonicalLoader.ps1"
Initialize-PhaseACanonicalTypes
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
$req=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('1'*32);attempt=('2'*32);operation='CONTROLLED_WAIT';budgetMs=200;role='SYNTHETIC';source='SYNTHETIC'})
$worker=New-Object PhaseASyntheticWorker
$clock=[Diagnostics.Stopwatch]::StartNew()
$backend=@{ExecutionMode='INDEPENDENT_SYNTHETIC';Request=$req;Worker=$worker}
$session=New-PhaseAAggregateSession 5000 $backend { [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
try {
 $sw=[Diagnostics.Stopwatch]::StartNew(); $result=Invoke-PhaseAAggregateAttempt $session 200 100 'NORMAL'; $sw.Stop()
 if($result.reason -cne 'TIMEOUT_UNRESOLVED'){throw "INTEGRATED_TIMEOUT_MISSING_$($result.reason)"}
 if($result.classification -cne 'UNVERIFIED' -or $result.cleanup -cne 'RESOURCE_RETAINED'){throw 'INTEGRATED_FALSE_SUCCESS'}
 if($result.execution -cne 'INDEPENDENT_SYNTHETIC' -or -not $result.workerStarted){throw 'INTEGRATED_CONTROLLER_NOT_CONFIRMED'}
 if(-not $worker.Entered.WaitOne(0) -or $worker.Finished.WaitOne(0)){throw 'WORKER_NOT_BLOCKED_AT_RETURN'}
 if($sw.ElapsedMilliseconds -gt 1500){throw "DEADLINE_EXCEEDED_$($sw.ElapsedMilliseconds)"}
 $retry=Invoke-PhaseAAggregateAttempt $session 200 100 'NORMAL'
 if($retry.reason -cne 'RESOURCE_UNRESOLVED'){throw 'UNRESOLVED_RETRY_ALLOWED'}
 Write-Host "PASS aggregate timeout=$($sw.ElapsedMilliseconds)ms blocked=True retry=rejected"
} finally {
 $worker.Release.Set() | Out-Null
 if($worker.Entered.WaitOne(0) -and -not $worker.Finished.WaitOne(3000)){throw 'TEARDOWN_FAILED'}
 if($session.adapter){for($i=0;$i -lt 100 -and -not $session.adapter.TryReleaseCompletedWorker();$i++){Start-Sleep -Milliseconds 10}}
}
if($result.reason -cne 'TIMEOUT_UNRESOLVED' -or $session.adapter.State -cne 'TIMEOUT_UNRESOLVED'){throw 'LATE_RESULT_CHANGED_DECISION'}
