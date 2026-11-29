$ErrorActionPreference='Stop'
$src=Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs'
if(-not (Test-Path -LiteralPath $src)){throw 'INDEPENDENT_CONTROL_SOURCE_MISSING'}
$implementation=[IO.File]::ReadAllText($src)
$testSource=@'
public sealed class PhaseATestControlledWorker : IPhaseAControlledWorker {
 public readonly System.Threading.ManualResetEvent Entered=new System.Threading.ManualResetEvent(false);
 public readonly System.Threading.ManualResetEvent Release=new System.Threading.ManualResetEvent(false);
 public readonly System.Threading.ManualResetEvent Finished=new System.Threading.ManualResetEvent(false);
 public bool ThrowAfterRelease;
 public void Execute() { Entered.Set(); try { if(!Release.WaitOne(4000)) throw new System.Exception("release timeout"); if(ThrowAfterRelease) throw new System.Exception("injected"); } finally { Finished.Set(); } }
}
public static class PhaseAControlRaceHarness {
 public static string Run() {
  int timed=0, completed=0;
  for (int i=0;i<12;i++) {
   var c=new PhaseAIndependentControl(5000);var w=new PhaseASyntheticWorker();string outcome=null;string fault=null;bool reclaimed=false;
   var req=PhaseAWorkerRequest.Parse(new System.Collections.Hashtable { {"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",new string('b',32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",100},{"role","SYNTHETIC"},{"source","SYNTHETIC"} });
   var runner=new System.Threading.Thread(() => { try { outcome=c.RunRequest(req,w,true); } catch (System.Exception e) { fault=e.GetType().Name; } });runner.IsBackground=true;runner.Start();
   try {
    if (!w.Entered.WaitOne(2000)) throw new System.Exception("RACE_WORKER_NOT_ENTERED_state="+c.State+"_runnerAlive="+runner.IsAlive+"_outcome="+outcome+"_fault="+fault+"_started="+c.WorkerStarted+"_reservation="+c.ReservationTimestamp+"_creation="+c.CreationTimestamp+"_dispatch="+c.DispatchTimestamp+"_decision="+c.DecisionTimestamp);
    System.Threading.Thread.Sleep(90 + (i%3)*10);w.Release.Set();
    if (!runner.Join(3000) || !w.Finished.WaitOne(3000)) throw new System.Exception("RACE_WORKER_UNCONFIRMED");
    if (fault != null) throw new System.Exception("RACE_RUNNER_ERROR_"+fault);
    if (outcome != "TIMEOUT_UNRESOLVED" && outcome != "WORKER_COMPLETE_CLEANUP_UNVERIFIED") throw new System.Exception("RACE_OUTCOME_INVALID");
    if (outcome == "TIMEOUT_UNRESOLVED") timed++; else completed++;
    if (c.State != outcome) throw new System.Exception("RACE_TERMINAL_CHANGED");
    var timer=System.Diagnostics.Stopwatch.StartNew();
    while (!c.TryReleaseCompletedWorker()) { if (timer.ElapsedMilliseconds > 3000) throw new System.Exception("RACE_RELEASE_UNCONFIRMED"); System.Threading.Thread.Sleep(5); }
    reclaimed=true;
    if (c.TryReleaseCompletedWorker() || c.State != outcome) throw new System.Exception("RACE_DOUBLE_RELEASE");
   } finally {
    w.Release.Set();runner.Join(5000);
    if (reclaimed) { w.Entered.Dispose();w.Release.Dispose();w.Finished.Dispose(); }
   }
  }
  return "races=12 timeout="+timed+" completed="+completed;
 }
}
'@
Add-Type -TypeDefinition ($implementation+"
"+$testSource)
function New-TestRequest([int]$budget) {
 return [PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=[Guid]::NewGuid().ToString('N');operation='CONTROLLED_WAIT';budgetMs=$budget;role='SYNTHETIC';source='SYNTHETIC'})
}
$alien=New-Object PhaseATestControlledWorker;$guardControl=New-Object PhaseAIndependentControl(5000)
if($guardControl.RunRequest((New-TestRequest 100),$alien,$true) -cne 'WORKER_TYPE_REJECTED' -or $alien.Entered.WaitOne(0)){throw 'ARBITRARY_INTERFACE_WORKER_ACCEPTED'}
$alien.Entered.Dispose();$alien.Release.Dispose();$alien.Finished.Dispose()
$worker=New-Object PhaseASyntheticWorker
$control=New-Object PhaseAIndependentControl(5000)
try {
 $watch=[Diagnostics.Stopwatch]::StartNew();$result=$control.RunRequest((New-TestRequest 200),$worker,$true);$watch.Stop()
 if(-not $control.WorkerStarted -or -not $worker.Entered.WaitOne(0)){throw 'CALLBACK_NOT_STARTED'}
 if($worker.Finished.WaitOne(0)){throw 'WORKER_NOT_BLOCKED_AT_TIMEOUT'}
 if($watch.ElapsedMilliseconds -ge 1500 -or $result -cne 'TIMEOUT_UNRESOLVED'){throw ('TIMEOUT_DECISION_FAILED_'+$result)}
 if($control.RunRequest((New-TestRequest 200),$worker,$true) -cne 'RESOURCE_UNRESOLVED'){throw 'RETRY_ADMITTED'}
 if($control.TryReleaseCompletedWorker()){throw 'ACTIVE_WORKER_RELEASED'}
 $worker.Release.Set() | Out-Null
 if(-not $worker.Finished.WaitOne(3000)){throw 'TEST_WORKER_NOT_RELEASED'}
 if($control.State -cne 'TIMEOUT_UNRESOLVED'){throw 'LATE_COMPLETION_PROMOTED'}
 $releaseDeadline=[Diagnostics.Stopwatch]::StartNew();while(-not $control.TryReleaseCompletedWorker()){if($releaseDeadline.ElapsedMilliseconds -gt 3000){throw 'WORKER_RESOURCE_RELEASE_UNCONFIRMED'};Start-Sleep -Milliseconds 10}
 if($control.TryReleaseCompletedWorker() -or $control.State -cne 'TIMEOUT_UNRESOLVED'){throw 'DUPLICATE_RELEASE_OR_STATE_CHANGE'}
 "PASS independently observed timeout elapsedMs=$($watch.ElapsedMilliseconds) workerBlocked=True"
} finally {$worker.Release.Set() | Out-Null;[void]$worker.Finished.WaitOne(4500)}
$quick=New-Object PhaseASyntheticWorker;[void]$quick.Release.Set();$quickControl=New-Object PhaseAIndependentControl(5000)
if($quickControl.RunRequest((New-TestRequest 2000),$quick,$true) -cne 'WORKER_COMPLETE_CLEANUP_UNVERIFIED'){throw 'EARLY_COMPLETION_REJECTED'}
if($quickControl.RunRequest((New-TestRequest 100),$quick,$true) -cne 'RESOURCE_UNRESOLVED'){throw 'UNCLEAN_WORKER_RETRY_ADMITTED'}
'PASS early completion remains cleanup-unverified'
$denied=New-Object PhaseASyntheticWorker;$deniedControl=New-Object PhaseAIndependentControl(5000)
if($deniedControl.RunRequest((New-TestRequest 200),$denied,$false) -cne 'OWNERSHIP_UNCONFIRMED' -or $denied.Entered.WaitOne(0)){throw 'UNOWNED_WORKER_STARTED'}
'PASS missing ownership prevents launch'
$late=New-Object PhaseASyntheticWorker;$late.ThrowAfterRelease=$true;$lateControl=New-Object PhaseAIndependentControl(5000)
try {
 if($lateControl.RunRequest((New-TestRequest 200),$late,$true) -cne 'TIMEOUT_UNRESOLVED' -or -not $late.Entered.WaitOne(0)){throw 'LATE_FAULT_SETUP_FAILED'}
 [void]$late.Release.Set();if(-not $late.Finished.WaitOne(3000)){throw 'LATE_FAULT_NOT_FINISHED'}
 if($lateControl.State -cne 'TIMEOUT_UNRESOLVED'){throw 'LATE_FAULT_REPLACED_TIMEOUT'}
 'PASS late callback exception does not promote or replace timeout'
} finally {[void]$late.Release.Set();[void]$late.Finished.WaitOne(4500)}
$expired=New-Object PhaseASyntheticWorker;$expiredControl=New-Object PhaseAIndependentControl(50);Start-Sleep -Milliseconds 100
if($expiredControl.RunRequest((New-TestRequest 50),$expired,$true) -cne 'AGGREGATE_EXPIRED' -or $expired.Entered.WaitOne(0)){throw 'EXPIRED_AGGREGATE_STARTED_WORKER'}
'PASS aggregate expiry blocks worker admission'
[PhaseAControlRaceHarness]::Run()
function Release-TestWorker($controller,$worker) {
 [void]$worker.Release.Set()
 if(-not $worker.Finished.WaitOne(4500)){throw 'TEST_TEARDOWN_UNCONFIRMED'}
 $elapsed=[Diagnostics.Stopwatch]::StartNew()
 while(-not $controller.TryReleaseCompletedWorker()){if($elapsed.ElapsedMilliseconds -gt 3000){throw 'TEST_RELEASE_UNCONFIRMED'};Start-Sleep -Milliseconds 10}
 $worker.Entered.Dispose();$worker.Release.Dispose();$worker.Finished.Dispose()
}
Release-TestWorker $quickControl $quick
Release-TestWorker $lateControl $late
$worker.Entered.Dispose();$worker.Release.Dispose();$worker.Finished.Dispose()
$denied.Entered.Dispose();$denied.Release.Dispose();$denied.Finished.Dispose()
$expired.Entered.Dispose();$expired.Release.Dispose();$expired.Finished.Dispose()
