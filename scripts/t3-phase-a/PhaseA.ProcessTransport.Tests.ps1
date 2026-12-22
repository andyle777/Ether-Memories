param(
 [switch]$Probe,
 [ValidateSet('All','Provision','Campaign','Real','DelayedStartup','DelayedOpen','Blocked','LateAck','LateException','PendingRead','PendingWrite','CleanupFailed','JobPending','Oversize')][string]$Mode='All',
 [string]$Evidence,
 [string]$Image,
 [ValidateSet('Real','DelayedStartup','DelayedOpen','Blocked','LateAck','LateException','PendingRead','PendingWrite','CleanupFailed','JobPending','Oversize')]
 [string[]]$Cases=@('Real','DelayedStartup','DelayedOpen','Blocked','LateAck','LateException','PendingRead','PendingWrite','CleanupFailed','JobPending','Oversize'),
 [ValidateRange(0,1000)][int]$CampaignTrials=0,
 [ValidateRange(0,4)][int]$LoadWorkers=0
)
$ErrorActionPreference='Stop'
if($Probe){
 . "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
 $request=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=1000;role='SYNTHETIC';source='SYNTHETIC'})
 $clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
 try {
  $null=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_PROCESS_TRANSPORT';Request=$request;Worker=[PhaseASyntheticWorker]::new()} $clock
  throw 'WRONG_PROCESS_WORKER_ACCEPTED'
 } catch {
  if($_.Exception.Message -cne 'AGGREGATE_PROCESS_WORKER_REQUIRED'){throw}
 }
 'PASS process mode rejects the in-process worker'
 return
}

function Need($condition,[string]$message){if(!$condition){throw $message}}
$canonical=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs')
if($Mode -ceq 'All'){
 Need (![string]::IsNullOrWhiteSpace($Evidence)) 'DISPOSABLE_EVIDENCE_REQUIRED'
 $run=Join-Path (Resolve-Path -LiteralPath $Evidence).Path ('p'+[Guid]::NewGuid().ToString('N').Substring(0,7))
 $local=Join-Path $run 'local'
 [void][IO.Directory]::CreateDirectory($local)
 $copy=Join-Path $run 'src'
 Copy-Item -LiteralPath $PSScriptRoot -Destination $copy -Recurse
 $fixed=Join-Path $copy 'PhaseA.FixedTransport.cs'
 $body=[IO.File]::ReadAllText($fixed)
 $rootCall='System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),'
 $provisionCall='System.IO.Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))'
 foreach($anchor in @($rootCall,$provisionCall)){
  Need ($body.IndexOf($anchor) -ge 0 -and $body.IndexOf($anchor) -eq $body.LastIndexOf($anchor)) 'FIXTURE_PATH_ANCHOR_MISMATCH'
 }
 $body=$body.Replace($rootCall,('System.IO.Path.Combine(@"'+$local+'",')).Replace($provisionCall,('System.IO.Path.GetFullPath(@"'+$local+'")'))
 [IO.File]::WriteAllText($fixed,$body)
 $imagePath=Join-Path $run 'PhaseA.FixedWorker.exe'
 $csc=Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
 $files=@($canonical+'PhaseA.ProcessTransport.Worker.Tests.cs' | ForEach-Object {Join-Path $copy $_})
 & $csc /nologo /target:exe "/out:$imagePath" @files 2>&1 | Tee-Object -FilePath (Join-Path $run 'compile.log')
 Need ($LASTEXITCODE -eq 0) 'FIXED_CHILD_COMPILATION_FAILED'
 $test=Join-Path $copy 'PhaseA.ProcessTransport.Tests.ps1'
 $failed=@()
 $selected=if($CampaignTrials -gt 0){@('Campaign')}else{$Cases}
 foreach($case in (@('Provision')+$selected)){
  $log=Join-Path $run "$case.log"
  $ErrorActionPreference='Continue'
  & "$PSHOME\powershell.exe" -NoProfile -NonInteractive -File $test -Mode $case -Image $imagePath -CampaignTrials $CampaignTrials -LoadWorkers $LoadWorkers 2>&1 | Tee-Object -FilePath $log
  $exitCode=$LASTEXITCODE
  "EXIT $exitCode" | Tee-Object -FilePath $log -Append
  if($exitCode -ne 0){$failed+=$case}
 }
 Need ($failed.Count -eq 0) ("PROCESS_CASES_FAILED: "+($failed -join ', '))
 "PASS process integration matrix: $run"
 return
}

$runRoot=Split-Path -Parent $PSScriptRoot
$isolatedLocal=Join-Path $runRoot 'local'
$fixedSource=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'PhaseA.FixedTransport.cs'))
Need ((Split-Path -Leaf $PSScriptRoot) -ceq 'src' -and
      $Image -ceq (Join-Path $runRoot 'PhaseA.FixedWorker.exe') -and
      (Test-Path -LiteralPath $isolatedLocal -PathType Container) -and
      $fixedSource.Contains(('System.IO.Path.GetFullPath(@"'+$isolatedLocal+'")'))) 'NOT_DISPOSABLE_PROCESS_FIXTURE'
$types=@($canonical+'PhaseA.ProcessTransport.Tests.cs' | ForEach-Object {Join-Path $PSScriptRoot $_})
Add-Type -Path $types
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
. "$PSScriptRoot/PhaseA.ReleaseSupervision.ps1"
if($Mode -ceq 'Provision'){
 $status=[PhaseAProcessFixture]::Provision()
 Need ($status -ceq 'SYNTHETIC_STORE_PROVISIONED') "PROVISION_FAILED_$status"
 Need ([PhaseAProcessFixture]::NativeDenied()) 'NATIVE_AUTHORITY_OPENED'
 'PASS disposable synthetic provision and native denial'
 return
}
if($Mode -ceq 'Campaign'){
 . "$PSScriptRoot/PhaseA.TimingCampaign.Tests.ps1"
 Invoke-PhaseATimingCampaign $CampaignTrials $LoadWorkers (Join-Path $runRoot 'timing.jsonl')
 return
}
$budget=if($Mode -ceq 'Real'){5000}elseif($Mode -cin @('JobPending','Oversize')){2000}elseif($Mode -ceq 'LateAck'){1600}else{1000}
function New-Request([int]$budget){
 [PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=[Guid]::NewGuid().ToString('N');attempt=[Guid]::NewGuid().ToString('N');operation='CONTROLLED_WAIT';budgetMs=$budget;role='SYNTHETIC';source='SYNTHETIC'})
}
$clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
$request=New-Request $budget
$fixture=[PhaseAProcessFixture]::new($request,$Mode,$Image)
$configuration=@{schema='phasea.release.supervision.v1';executionMode='FIXED_PROCESS_TRANSPORT';environment='OFFLINE_SAME_USER';workerConfiguration=$fixture.Worker;processSupervisionConfiguration=@{aggregateBudgetMs=10000;cleanupMs=150}}
if($Mode -ceq 'Real'){
 . "$PSScriptRoot/PhaseA.ReleaseConfiguration.Tests.ps1"
 Test-PhaseAReleaseConfiguration $configuration $request $fixture
}
$release=New-PhaseAReleaseSession $configuration $request
Need ($release.reason -ceq 'OFFLINE_SESSION_READY') 'RELEASE_SESSION_NOT_READY'
$session=$release.session
$timer=[Diagnostics.Stopwatch]::StartNew()
$result=Invoke-PhaseAReleaseAttempt $release
$timer.Stop()
$adapter=$session.adapter
Need ($result.execution -ceq 'FIXED_PROCESS_TRANSPORT' -and $result.workerStarted -and $fixture.LaunchEntered) 'PROCESS_ADAPTER_DID_NOT_ENTER'
Need ($result.entryTimestamp -gt 0 -and $result.decisionTimestamp -gt $result.entryTimestamp) 'PROCESS_TIMELINE_INVALID'
Need ($fixture.Worker.AdmissionStatus -ceq 'CLAIM_RECORDED_SYNTHETIC_ONLY') 'PROCESS_ADMISSION_MISSING'
if($Mode -cin @('Real','JobPending')){
 Need ($result.reason -ceq 'WORKER_COMPLETE_CLEANUP_UNVERIFIED' -and $result.processOutcome -ceq 'SYNTHETIC_SUCCESS') "NORMAL_PROCESS_FAILED_$($result.reason)"
 Need ($result.processExited -and $result.streamsComplete -and $result.startupAcknowledgedAt -gt $result.entryTimestamp -and
       $result.operationEnteredAt -gt $result.startupAcknowledgedAt -and $result.operationEnteredAt -lt $result.decisionTimestamp) 'NORMAL_OBSERVATIONS_MISSING'
 if($Mode -ceq 'Real'){Need ($fixture.ProcessPid -gt 0 -and $fixture.ProcessPid -ne $PID) 'SEPARATE_PROCESS_MISSING'}
}elseif($Mode -ceq 'Oversize'){
 Need ($result.reason -ceq 'WORKER_FAILED_UNRESOLVED' -and $result.processOutcome -ceq 'PROCESS_NOT_COMPLETED') 'OVERSIZE_RESPONSE_ACCEPTED'
}else{
 Need ($result.reason -ceq 'TIMEOUT_UNRESOLVED' -and $result.classification -ceq 'UNVERIFIED' -and
       $result.processOutcome -ceq 'PROCESS_TIMED_OUT' -and $timer.ElapsedMilliseconds -lt 2500 -and !$fixture.Released) "INDEPENDENT_TIMEOUT_MISSING_$($result.reason)_$($timer.ElapsedMilliseconds)"
 if($Mode -ceq 'DelayedStartup'){
  Need (!$fixture.ChildEntered -and $result.startupAcknowledgedAt -eq 0) 'LATE_START_ACKNOWLEDGED'
 }else{
  Need ($fixture.ChildEntered) 'BLOCKED_CHILD_NEVER_ENTERED'
  Need ($result.startupAcknowledgedAt -gt $result.entryTimestamp -and $result.startupAcknowledgedAt -lt $result.decisionTimestamp) 'BLOCKED_CHILD_NOT_ACKNOWLEDGED'
  if($Mode -cnotin @('PendingWrite','DelayedOpen')){Need ($result.operationEnteredAt -gt $result.startupAcknowledgedAt) 'BLOCKED_OPERATION_NOT_ENTERED'}
 }
 if($Mode -ceq 'PendingRead'){Need ($fixture.ReadPending -and $result.processExited -and !$result.streamsComplete) 'PROCESS_EXIT_CONFUSED_WITH_STREAM_END'}
 if($Mode -ceq 'PendingWrite'){Need ($fixture.WriteEntered -and !$result.streamsComplete) 'BLOCKED_REQUEST_NOT_OBSERVED'}
 if($Mode -ceq 'DelayedOpen'){Need ($fixture.OpenEntered -and !$fixture.WriteEntered -and $result.operationEnteredAt -eq 0) 'BLOCKED_OPEN_NOT_OBSERVED'}
 if($Mode -ceq 'LateAck'){
  $frequency=[Diagnostics.Stopwatch]::Frequency
  $ackMs=($result.startupAcknowledgedAt-$result.entryTimestamp)*1000.0/$frequency
  $decisionMs=($result.decisionTimestamp-$result.reservationTimestamp)*1000.0/$frequency
  Need ($ackMs -ge 400 -and $decisionMs -lt ($budget+250)) "ACK_RESET_DEADLINE_$ackMs/$decisionMs"
 }
}
if($Mode -cnotin @('Real','Oversize')){
 $nextRequest=New-Request $budget
 $nextFixture=[PhaseAProcessFixture]::new($nextRequest,'JobPending',$Image)
 $next=New-PhaseAAggregateSession 10000 @{ExecutionMode='FIXED_PROCESS_TRANSPORT';Request=$nextRequest;Worker=$nextFixture.Worker} $clock
 $denied=Invoke-PhaseAAggregateAttempt $next $budget 150 NORMAL
 Need ($denied.reason -ceq 'RESOURCE_UNRESOLVED' -and $nextFixture.LaunchCount -eq 0 -and $fixture.CloseCount -eq 0) 'UNRESOLVED_RESOURCE_RELEASED'
 $fixture.Unblock()
}
$reconcile=[Diagnostics.Stopwatch]::StartNew()
while($adapter.CleanupStatus -cnotin @('CONFIRMED','FAILED') -and $reconcile.ElapsedMilliseconds -lt 4500){
 $null=Start-PhaseAAggregateReconciliation $session 250
 Start-Sleep -Milliseconds 15
}
$expected=if($Mode -ceq 'CleanupFailed'){'FAILED'}else{'CONFIRMED'}
Need ($adapter.CleanupStatus -ceq $expected -and $fixture.CloseCount -eq 1) "RECONCILIATION_$($adapter.CleanupStatus)"
if($Mode -cnotin @('Real','JobPending','Oversize')){
 Need ($adapter.State -ceq 'TIMEOUT_UNRESOLVED' -and $adapter.ProcessOutcome -ceq 'PROCESS_TIMED_OUT') 'LATE_OUTCOME_OVERWROTE_TIMEOUT'
 if($Mode -ceq 'DelayedStartup'){Need (!$fixture.ChildEntered -and $adapter.ProcessExited) 'LATE_START_NOT_RETAINED_AND_CLOSED'}
 if($Mode -ceq 'DelayedOpen'){Need (!$fixture.WriteEntered -and !$fixture.Worker.RequestStarted) 'WRITER_STARTED_AFTER_DEADLINE'}
}
if($Mode -ceq 'CleanupFailed'){
 $after=Invoke-PhaseAAggregateAttempt $next $budget 150 NORMAL
 Need ($after.reason -ceq 'RESOURCE_UNRESOLVED' -and $nextFixture.LaunchCount -eq 0) 'CLEANUP_FAILURE_ALLOWED_RETRY'
}elseif($Mode -ceq 'JobPending'){
 $nextFixture.Unblock()
 $after=Invoke-PhaseAAggregateAttempt $next $budget 150 NORMAL
 Need ($after.reason -ceq 'WORKER_COMPLETE_CLEANUP_UNVERIFIED' -and $nextFixture.LaunchCount -eq 1) 'RECONCILED_LANE_NOT_REUSABLE'
}
if($expected -ceq 'CONFIRMED'){
 $replay=Invoke-PhaseAAggregateAttempt $session $budget 150 NORMAL
 Need ($replay.reason -ceq 'ATTEMPT_REPLAY') 'RECONCILED_ATTEMPT_REUSED'
}
if($Mode -ceq 'Real'){
 $duplicateFixture=[PhaseAProcessFixture]::new($request,'Real',$Image)
 $duplicateSession=New-PhaseAAggregateSession 10000 @{ExecutionMode='FIXED_PROCESS_TRANSPORT';Request=$request;Worker=$duplicateFixture.Worker} $clock
 $duplicate=Invoke-PhaseAAggregateAttempt $duplicateSession $budget 150 NORMAL
 Need ($duplicate.reason -ceq 'WORKER_FAILED_UNRESOLVED' -and $duplicateFixture.Worker.AdmissionStatus -ceq 'ATTEMPT_CONSUMED' -and
       $duplicateFixture.LaunchCount -eq 0) 'DURABLE_DUPLICATE_REACHED_PROCESS_LAUNCH'
 . "$PSScriptRoot/PhaseA.StateOnlyAdmission.ps1"
 $never=Join-Path $runRoot 'state-only-must-not-create'
 $wrapper=Invoke-PhaseAStateOnlyAttempt $never ('a'*32) $budget $session.backend $clock
 Need ($wrapper.reason -ceq 'PROCESS_SESSION_REQUIRED' -and !(Test-Path -LiteralPath $never)) 'STATE_ONLY_LOST_PROCESS_SESSION'
}
$timing=[ordered]@{
 case=$Mode; frequency=[Diagnostics.Stopwatch]::Frequency
 aggregateBudgetMs=10000; attemptBudgetMs=$budget; cleanupBudgetMs=150
 reservation=$result.reservationTimestamp; startup=$result.entryTimestamp
 acknowledgement=$result.startupAcknowledgedAt; operationEntry=$result.operationEnteredAt
 deadline=$adapter.DeadlineTimestamp; decision=$result.decisionTimestamp
 deadlineUncertaintyTicks=$adapter.DeadlineUncertaintyTicks
 workerCompletion=$adapter.WorkerCompletionTimestamp; reconciliation=$adapter.ReconciliationTimestamp
 elapsedMs=$timer.ElapsedMilliseconds; reason=$result.reason; cleanup=$adapter.CleanupStatus
}
if($result.reason -ceq 'TIMEOUT_UNRESOLVED'){
 $latency=($timing.decision-$timing.deadline)*1000.0/$timing.frequency
 Need ($latency -ge -1) 'TIMEOUT_BEFORE_DEADLINE'
 $timing.decisionLatencyUpperMs=$latency
 $timing.decisionLatencyLowerMs=$latency-$timing.deadlineUncertaintyTicks*1000.0/$timing.frequency
}
"TIMING "+($timing | ConvertTo-Json -Compress)
"PASS $Mode reason=$($result.reason) cleanup=$($adapter.CleanupStatus)"
