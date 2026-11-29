# Bounded same-identity verification only. Results are not LIVE security evidence.
. "$PSScriptRoot/PhaseA.ReadDeadline.ps1"
. "$PSScriptRoot/PhaseA.Native.ps1"
. "$PSScriptRoot/PhaseA.Atomic.ps1"
function New-PhaseAAggregateSession([int]$BudgetMs,[hashtable]$Backend,[scriptblock]$Clock,[switch]$RequireIndependentSupervision) {
 if($BudgetMs -lt 1 -or $BudgetMs -gt 60000 -or $null -eq $Backend -or $null -eq $Clock){throw 'AGGREGATE_INVALID'}
 if($RequireIndependentSupervision -and
    (!$Backend.ContainsKey('ExecutionMode') -or $Backend.ExecutionMode -cne 'FIXED_PROCESS_TRANSPORT')){
  throw 'PROCESS_EXECUTION_MODE_REQUIRED'
 }
 $d=New-PhaseAWitnessDeadline $Clock
 $adapter=$null
 if($Backend.ContainsKey('ExecutionMode')){
  if($Backend.Count -ne 3 -or $Backend.ExecutionMode -cnotin @('INDEPENDENT_SYNTHETIC','INDEPENDENT_OWNED_SYNTHETIC','FIXED_INJECTED_TRANSPORT','FIXED_PROCESS_TRANSPORT') -or -not $Backend.ContainsKey('Request') -or -not $Backend.ContainsKey('Worker')){throw 'AGGREGATE_ADAPTER_REJECTED'}
  if($null -eq $Backend.Request -or $Backend.Request.GetType() -ne ('PhaseAWorkerRequest' -as [type]) -or $null -eq $Backend.Worker){throw 'AGGREGATE_ADAPTER_REJECTED'}
  if($Backend.ExecutionMode -ceq 'INDEPENDENT_SYNTHETIC'){
   if($Backend.Worker.GetType() -ne ('PhaseASyntheticWorker' -as [type])){throw 'AGGREGATE_ADAPTER_REJECTED'}
   $adapter=[PhaseAAggregateSyntheticAdapter]::new($BudgetMs,$Backend.Request,$Backend.Worker)
  }elseif($Backend.ExecutionMode -ceq 'INDEPENDENT_OWNED_SYNTHETIC'){
   if($Backend.Worker.GetType() -ne ('PhaseAOwnedSyntheticWorker' -as [type])){throw 'AGGREGATE_ADAPTER_REJECTED'}
   $adapter=[PhaseAOwnedSyntheticAdapter]::new($BudgetMs,$Backend.Request,$Backend.Worker)
  }else{
   if($Backend.ExecutionMode -ceq 'FIXED_PROCESS_TRANSPORT'){
    if($Backend.Worker.GetType() -ne [PhaseAFixedTransportWorker] -or -not $Backend.Worker.IsProcessBacked){throw 'AGGREGATE_PROCESS_WORKER_REQUIRED'}
   }elseif($Backend.Worker.GetType() -eq [PhaseAFixedTransportWorker] -and $Backend.Worker.IsProcessBacked){throw 'AGGREGATE_PROCESS_MODE_REQUIRED'}
   if($Backend.Worker.GetType() -ne ('PhaseAFixedTransportWorker' -as [type])){throw 'AGGREGATE_ADAPTER_REJECTED'}
   $adapter=[PhaseAFixedTransportAdapter]::new($BudgetMs,$Backend.Request,$Backend.Worker)
  }
 }
 $session=@{budgetTicks=[long]$BudgetMs*10000;deadline=$d;backend=$Backend;halted=$false;retained=$null;active=$false;adapter=$adapter}
 if(-not [PhaseAAggregateBinding]::Bind($session,$adapter)){throw 'AGGREGATE_BINDING_FAILED'}
 return $session
}
function Invoke-PhaseAAggregateAttempt([hashtable]$Session,[int]$AttemptMs,[int]$CleanupMs,[string]$Mode) {
 $r=@{classification='UNVERIFIED';reason='NONE';operationReason='NOT_OBSERVED';source='LOCAL_UNTRUSTED';pid=$null;createdAt=$null;termination='NOT_REQUESTED';wait='NOT_OBSERVED';cleanup='NOT_CONFIRMED';descendants='UNVERIFIED';resourceEvidence='NOT_OBSERVED'}
 if($Session.halted -or $Session.active){
  $r.reason='RESOURCE_UNRESOLVED'
  $bound=$Session.adapter
  if(!$Session.active -and $null -ne $bound -and [PhaseAAggregateBinding]::Matches($Session,$bound) -and
     $bound.GetType() -eq [PhaseAFixedTransportAdapter] -and $bound.IsProcessBacked -and $bound.CleanupStatus -ceq 'CONFIRMED'){
   $r.reason='ATTEMPT_REPLAY'
  }
  return $r
 }
 if($AttemptMs -lt 1 -or $AttemptMs -gt 60000 -or $CleanupMs -lt 1 -or $CleanupMs -gt 5000 -or $Mode -cnotin @('NORMAL','STALL')){$r.reason='INVALID_LIMIT';return $r}
 try{$start=Get-PhaseAWitnessDeadlineElapsed $Session.deadline}catch{$Session.halted=$true;$r.reason='CLOCK_UNVERIFIED';return $r}
 if($start -ge $Session.budgetTicks){$r.reason='AGGREGATE_EXPIRED';return $r}
 $attemptEnd=[Math]::Min([long]$Session.budgetTicks,[long]($start+([long]$AttemptMs*10000)))
 $domain=[AppDomain]::CurrentDomain;$gateKey='EtherPhaseAAggregateNativeGate'
 $nativeGate=($Session.backend.ContainsKey('NativeGate') -and $Session.backend.NativeGate -ceq $true)
 if($nativeGate){$r.reason='PROTOTYPE_INCIDENT_UNRESOLVED';return $r}
 if(-not [PhaseAAggregateBinding]::Matches($Session,$Session.adapter)){$Session.halted=$true;$r.reason='ADAPTER_UNVERIFIED';return $r}
 if($null -eq $Session.adapter -and $Session.backend.ContainsKey('ExecutionMode')){$Session.halted=$true;$r.reason='ADAPTER_UNVERIFIED';return $r}
 if($null -ne $Session.adapter){
  if($Session.adapter.GetType() -ne ('PhaseAAggregateSyntheticAdapter' -as [type]) -and $Session.adapter.GetType() -ne ('PhaseAOwnedSyntheticAdapter' -as [type]) -and $Session.adapter.GetType() -ne ('PhaseAFixedTransportAdapter' -as [type])){$Session.halted=$true;$r.reason='ADAPTER_UNVERIFIED';return $r}
  $fixed=$Session.adapter.GetType() -eq [PhaseAFixedTransportAdapter]
  $process=$fixed -and $Session.adapter.IsProcessBacked
  $r.execution=if($process){'FIXED_PROCESS_TRANSPORT'}elseif($fixed){'FIXED_INJECTED_TRANSPORT'}elseif($Session.adapter.GetType() -eq ('PhaseAOwnedSyntheticAdapter' -as [type])){'INDEPENDENT_OWNED_SYNTHETIC'}else{'INDEPENDENT_SYNTHETIC'};$r.workerStarted=$false
  if($AttemptMs -ne $Session.adapter.AttemptBudgetMs){$r.reason='INVALID_REQUEST_BUDGET';return $r}
  $Session.active=$true
  try {
   $r.reason=if($process){$Session.adapter.RunProcess($CleanupMs)}else{$Session.adapter.Run()}
   $r.operationReason=$r.reason
   $r.workerStarted=$Session.adapter.WorkerStarted
   if($fixed){
    if($r.reason -ceq 'WORKER_FAILED_UNRESOLVED' -and $Session.adapter.AdmissionStatus -ceq 'INSTALLATION_IDENTITY_MISMATCH'){
     $r.operationReason=$Session.adapter.AdmissionStatus
    }
    $r.requestState=$Session.adapter.RequestDecision
    $r.reservationTimestamp=$Session.adapter.ReservationTimestamp
    $r.dispatchTimestamp=$Session.adapter.DispatchTimestamp
    $r.entryTimestamp=$Session.adapter.EntryTimestamp
    $r.decisionTimestamp=$Session.adapter.DecisionTimestamp
   }
   if($process){
    $ack=$Session.adapter.StartupAcknowledgedAt
    $operationAt=$Session.adapter.OperationEnteredAt
    $exitAt=$Session.adapter.ProcessExitedAt
    $streamsAt=$Session.adapter.StreamsCompleteAt
    $r.startupAcknowledgedAt=if($ack -gt 0 -and $ack -le $r.decisionTimestamp){$ack}else{0}
    $r.operationEnteredAt=if($operationAt -gt 0 -and $operationAt -le $r.decisionTimestamp){$operationAt}else{0}
    $r.processExited=$exitAt -gt 0 -and $exitAt -le $r.decisionTimestamp
    $r.streamsComplete=$streamsAt -gt 0 -and $streamsAt -le $r.decisionTimestamp
    $r.processOutcome=$Session.adapter.ProcessOutcome
   }
  } catch {$r.reason='INDEPENDENT_CONTROLLER_FAILURE'}
  finally {
   $Session.active=$false
   if($process){
    $r.cleanup=$Session.adapter.CleanupStatus
    if($Session.adapter.ProcessAttemptStarted){$Session.halted=$true;$Session.retained=$Session.adapter}
   }else{
    $Session.halted=$true;$Session.retained=$Session.adapter
    $r.cleanup='RESOURCE_RETAINED'
   }
  }
  return $r
 }
 $r.execution='SYNCHRONOUS_INJECTED_NON_WATCHDOG'
 if($nativeGate){
  [Threading.Monitor]::Enter($domain)
  try {if($null -ne $domain.GetData($gateKey)){$r.reason='RESOURCE_UNRESOLVED';return $r};$domain.SetData($gateKey,@{state='IN_FLIGHT'})}
  finally {[Threading.Monitor]::Exit($domain)}
 }
 $Session.active=$true;$a=@{job=$null;child=$null;created=$false;contained=$false;identity=$false;io='NOT_USED';cleanup='NOT_CONFIRMED'}
 try {
  $null=& $Session.backend.Start $a $Mode
  if($a.contained -isnot [bool] -or -not $a.contained -or $a.identity -isnot [bool] -or -not $a.identity -or $a.pid -isnot [int] -or $a.pid -le 0 -or [string]::IsNullOrWhiteSpace($a.createdAt)){throw 'START_UNVERIFIED'}
  $r.pid=$a.pid;$r.createdAt=$a.createdAt
  $elapsed=Get-PhaseAWitnessDeadlineElapsed $Session.deadline
  $ms=[int][Math]::Floor([Math]::Max([long]0,($attemptEnd-$elapsed))/10000.0)
  $signaled=& $Session.backend.Wait $a $ms
  if($signaled -isnot [bool]){throw 'WAIT_UNVERIFIED'}
  $after=Get-PhaseAWitnessDeadlineElapsed $Session.deadline
  if($signaled -and $after -lt $attemptEnd){$r.wait='SIGNALED';$r.classification='OBSERVED';$r.reason='NORMAL'}
  else {$r.classification='UNVERIFIED';$r.reason=if($after -ge $Session.budgetTicks){'AGGREGATE_EXPIRED'}else{'ATTEMPT_TIMEOUT'}}
  $r.operationReason=$r.reason
  if(-not $signaled){
   $r.termination='REQUESTED';$null=& $Session.backend.Terminate $a
   $confirm=& $Session.backend.Wait $a $CleanupMs
   if($confirm -isnot [bool] -or -not $confirm){throw 'TERMINATION_UNCONFIRMED'}
   $r.wait='SIGNALED'
  }
  if($a.io -cne 'NOT_USED'){throw 'IO_UNCONFIRMED'}
  # The backend is supervisor-owned. Its report is simulated until a native
  # job/process/I/O observation path is independently implemented.
  if(-not $Session.backend.ContainsKey('ObserveResources') -or $Session.backend.ObserveResources -isnot [scriptblock]){throw 'DESCENDANTS_UNVERIFIED'}
  $resources=& $Session.backend.ObserveResources $a
  if($resources -isnot [hashtable] -or -not $resources.ContainsKey('jobActive') -or $resources.jobActive -isnot [int] -or $resources.jobActive -ne 0 -or
     -not $resources.ContainsKey('processes') -or $resources.processes -cne 'RECONCILED' -or
     -not $resources.ContainsKey('notifications') -or $resources.notifications -cne 'COMPLETE' -or
     -not $resources.ContainsKey('handles') -or $resources.handles -cne 'ACCOUNTED' -or
     -not $resources.ContainsKey('io') -or $resources.io -cne 'COMPLETE'){throw 'DESCENDANTS_UNVERIFIED'}
  $r.resourceEvidence='SIMULATED_RECONCILED'
  $closed=& $Session.backend.Close $a
  if($closed -isnot [bool] -or -not $closed){throw 'CLEANUP_UNCONFIRMED'}
  $r.cleanup='CONFIRMED'
 } catch {
  $r.classification='UNVERIFIED'
  $r.reason=if($_.Exception.GetBaseException().Message -cin @('TERMINATION_UNCONFIRMED','IO_UNCONFIRMED','CLEANUP_UNCONFIRMED','START_UNVERIFIED','WAIT_UNVERIFIED','DESCENDANTS_UNVERIFIED')){$_.Exception.GetBaseException().Message}else{'SUPERVISOR_FAILURE'}
  $Session.halted=$true;$Session.retained=$a;$r.cleanup='RESOURCE_RETAINED'
 } finally {
  $Session.active=$false
  if($nativeGate){[Threading.Monitor]::Enter($domain);try{if($Session.halted){$domain.SetData($gateKey,@{state='UNRESOLVED';resources=$a})}else{$domain.SetData($gateKey,$null)}}finally{[Threading.Monitor]::Exit($domain)}}
 }
 return $r
}
function Start-PhaseAAggregateReconciliation([hashtable]$Session,[int]$CleanupMs) {
 $adapter=$Session.adapter
 if($null -eq $adapter -or -not [PhaseAAggregateBinding]::Matches($Session,$adapter) -or
    $adapter.GetType() -ne [PhaseAFixedTransportAdapter] -or -not $adapter.IsProcessBacked){return $false}
 return $adapter.StartReconciliation($CleanupMs)
}
function New-PhaseAAggregateNativeBackend {
 . "$PSScriptRoot/PhaseA.Native.ps1"
 . "$PSScriptRoot/PhaseA.Atomic.ps1"
 return @{
  NativeGate=$true
  Start={param($a,$mode)
   $a.job=[EtherPhaseAJob]::Create()
   $flags=[EtherPhaseAJob]::QueryLimitFlags($a.job)
   if(($flags -band 0x2000) -eq 0 -or ($flags -band 0x1800) -ne 0){throw 'job flags'}
   $exe=Join-Path $PSHOME 'powershell.exe'
   $command=if($mode -ceq 'NORMAL'){'"'+$exe+'" -NoProfile -NonInteractive -Command "exit 0"'}else{'"'+$exe+'" -NoProfile -NonInteractive -Command "Start-Sleep -Seconds 30"'}
   $a.child=[EtherPhaseAAtomic]::CreateSelfInDirectory($a.job,$exe,$command,[IO.Path]::GetTempPath());$a.created=$true
   if(-not $a.child.InJob() -or $a.child.Exited()){throw 'containment'}
   $a.contained=$true;$p=Get-Process -Id $a.child.Pid -ErrorAction Stop
   try{$i=Get-PhaseAProcessToken $p $true;if($i.pid -ne $a.child.Pid -or $i.sid -cne [Security.Principal.WindowsIdentity]::GetCurrent().User.Value){throw 'identity'};$a.pid=[int]$i.pid;$a.createdAt=$i.createdAt;$a.identity=$true}finally{$p.Dispose()}
   $a.child.Resume()
  }
  Wait={param($a,$ms) $a.child.Wait([uint32]$ms)}
  Terminate={param($a) $a.child.Terminate()}
  Close={param($a) $c=$a.child.CloseObserved();if($c.ProcessClose -cne 'CLOSED' -or $c.ThreadClose -cne 'CLOSED'){return $false};[EtherPhaseAJob]::Close($a.job);$a.job=$null;return $true}
 }
}
