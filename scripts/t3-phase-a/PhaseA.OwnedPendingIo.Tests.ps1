$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.CanonicalLoader.ps1"
Initialize-PhaseACanonicalTypes
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
if(-not [PhaseAOwnedSyntheticWorker].GetConstructor(@([bool]))){throw 'INCOMPLETE_RESPONSE_CONTROL_MISSING'}
$req=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=500;role='SYNTHETIC';source='SYNTHETIC'})
$w=[PhaseAOwnedSyntheticWorker]::new($true)
$clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
$s=New-PhaseAAggregateSession 5000 @{ExecutionMode='INDEPENDENT_OWNED_SYNTHETIC';Request=$req;Worker=$w} $clock
try {
 $r=Invoke-PhaseAAggregateAttempt $s 500 100 NORMAL
 if($r.reason -cne 'TIMEOUT_UNRESOLVED' -or -not $w.Entered.WaitOne(0)){throw 'TIMEOUT_SETUP_FAILED'}
} finally {[void]$w.Release.Set();if(-not $w.Finished.WaitOne(4000)){throw 'TEST_WORKER_UNCONFIRMED'}}
if($s.adapter.TryReconcile()){throw 'INCOMPLETE_RESPONSE_RELEASED'}
if(-not $s.adapter.OwnershipRetained -or $s.adapter.State -cne 'TIMEOUT_UNRESOLVED'){throw 'INCOMPLETE_RESPONSE_NOT_RETAINED'}
if((Invoke-PhaseAAggregateAttempt $s 500 100 NORMAL).reason -cne 'RESOURCE_UNRESOLVED'){throw 'RETRY_AFTER_INCOMPLETE_RESPONSE'}
'PASS incomplete synthetic response retains ownership and timeout'
