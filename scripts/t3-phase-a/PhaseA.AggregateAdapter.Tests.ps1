$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/PhaseA.IndependentControl.cs"
if(-not ('PhaseAAggregateSyntheticAdapter' -as [type])) { throw 'R4A_ADAPTER_MISSING' }
$req=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=200;role='SYNTHETIC';source='SYNTHETIC'})
$worker=New-Object PhaseASyntheticWorker
$adapter=[PhaseAAggregateSyntheticAdapter]::new(5000,$req,$worker)
try {
 $sw=[Diagnostics.Stopwatch]::StartNew(); $outcome=$adapter.Run(); $sw.Stop()
 if($outcome -cne 'TIMEOUT_UNRESOLVED') {throw "WRONG_DECISION_$outcome"}
 if(-not $worker.Entered.WaitOne(0) -or $worker.Finished.WaitOne(0)){throw 'WORKER_NOT_BLOCKED_AT_TIMEOUT'}
 if($sw.ElapsedMilliseconds -gt 1500){throw "TIMEOUT_TOO_SLOW_$($sw.ElapsedMilliseconds)"}
 if(-not $adapter.WorkerStarted){throw 'START_NOT_ACKNOWLEDGED'}
 if($adapter.Run() -cne 'ATTEMPT_REPLAY'){throw 'REPLAY_NOT_REJECTED'}
 Write-Host "PASS typed adapter timeout=$($sw.ElapsedMilliseconds)ms blocked=True replay=rejected"
} finally {
 $worker.Release.Set() | Out-Null
 if(-not $worker.Finished.WaitOne(3000)){throw 'WORKER_TEARDOWN_FAILED'}
 for($i=0;$i -lt 100 -and -not $adapter.TryReleaseCompletedWorker();$i++){Start-Sleep -Milliseconds 10}
}
if($adapter.State -cne 'TIMEOUT_UNRESOLVED'){throw 'LATE_RESULT_CHANGED_DECISION'}
