$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs'),(Join-Path $PSScriptRoot 'PhaseA.TransportProtocol.cs'),(Join-Path $PSScriptRoot 'PhaseA.SyntheticOwnership.cs'))
if(-not [PhaseAIndependentControl].GetProperty('ReservationTimestamp')){throw 'TIMELINE_MISSING'}
$req=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=500;role='SYNTHETIC';source='SYNTHETIC'})
$w=New-Object PhaseAOwnedSyntheticWorker;$c=New-Object PhaseAIndependentControl(5000)
try{
 $r=$c.RunOwnedRequest($req,$w)
 if($r -cne 'TIMEOUT_UNRESOLVED' -or -not $w.Entered.WaitOne(0)){throw "WORKER_ENTRY_UNCONFIRMED_$r"}
 if(-not ($c.ReservationTimestamp -gt 0 -and $c.DispatchTimestamp -ge $c.ReservationTimestamp -and $w.EntryTimestamp -ge $c.DispatchTimestamp -and $w.AcknowledgedTimestamp -ge $w.EntryTimestamp -and $c.DecisionTimestamp -ge $w.AcknowledgedTimestamp)){throw 'TIMELINE_ORDER_INVALID'}
 "reservation=$($c.ReservationTimestamp) dispatch=$($c.DispatchTimestamp) workerEntry=$($w.EntryTimestamp) acknowledged=$($w.AcknowledgedTimestamp) decision=$($c.DecisionTimestamp) frequency=$([Diagnostics.Stopwatch]::Frequency)"
}finally{[void]$w.Release.Set();if($w.Entered.WaitOne(0) -and -not $w.Finished.WaitOne(4000)){throw 'TIMELINE_TEARDOWN_UNCONFIRMED'}}
if($w.ExitTimestamp -lt $c.DecisionTimestamp){throw 'WORKER_EXIT_BEFORE_TIMEOUT'}
"workerExit=$($w.ExitTimestamp)"
$releaseWatch=[Diagnostics.Stopwatch]::StartNew();while(-not $c.TryReleaseCompletedWorker()){if($releaseWatch.ElapsedMilliseconds -gt 3000){throw 'TIMELINE_RELEASE_UNCONFIRMED'};Start-Sleep -Milliseconds 5}
"teardown=$([Diagnostics.Stopwatch]::GetTimestamp())"
