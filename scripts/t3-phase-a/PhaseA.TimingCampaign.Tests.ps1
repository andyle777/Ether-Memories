function Invoke-PhaseATimingCampaign([int]$Trials,[int]$LoadWorkers,[string]$Log){
 if($Trials -lt 1){throw 'NO_TIMING_TRIALS'}
 $failed=0
 $counter=$null
 $environment=[ordered]@{os=[Environment]::OSVersion.VersionString;runtime=[Environment]::Version.ToString();powershell=$PSVersionTable.PSVersion.ToString();logicalProcessors=[Environment]::ProcessorCount;loadWorkers=$LoadWorkers;startedUtc=[DateTime]::UtcNow.ToString('o');operations='existing injected Blocked process fixture'}
 try{$counter=[Diagnostics.PerformanceCounter]::new('Processor','% Processor Time','_Total');$null=$counter.NextValue()}
 catch{$environment.loadCounterError=$_.Exception.GetBaseException().Message}
 $environment | ConvertTo-Json | Set-Content -LiteralPath ($Log+'.environment.json') -Encoding UTF8
 $load=[PhaseATimingLoadFixture]::new($LoadWorkers)
 try{
  foreach($trial in 1..$Trials){
   $fixture=$null;$release=$null
   $errors=[Collections.Generic.List[string]]::new()
   $row=[ordered]@{trial=$trial;loadWorkers=$LoadWorkers;attemptBudgetMs=1000;aggregateBudgetMs=10000;frequency=[Diagnostics.Stopwatch]::Frequency;failure=$null;lateSuccessCount=0}
   try{
   $request=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=[Guid]::NewGuid().ToString('N');attempt=[Guid]::NewGuid().ToString('N');operation='CONTROLLED_WAIT';budgetMs=1000;role='SYNTHETIC';source='SYNTHETIC'})
   $fixture=[PhaseAProcessFixture]::new($request,'Blocked','')
   $release=New-PhaseAReleaseSession @{
    schema='phasea.release.supervision.v1';executionMode='FIXED_PROCESS_TRANSPORT';environment='OFFLINE_SAME_USER'
    workerConfiguration=$fixture.Worker
    processSupervisionConfiguration=@{aggregateBudgetMs=10000;cleanupMs=150}
   } $request
    if($release.reason -cne 'OFFLINE_SESSION_READY'){throw 'RELEASE_CONFIGURATION_DENIED'}
    $decision=Invoke-PhaseAReleaseAttempt $release
    $adapter=$release.session.adapter
    $row.reason=$decision.reason
    $row.reservation=$adapter.ReservationTimestamp
    $row.startup=$decision.entryTimestamp
    $row.acknowledgement=$decision.startupAcknowledgedAt
    $row.operationEntry=$decision.operationEnteredAt
    $row.deadline=$adapter.DeadlineTimestamp
    $row.projectionUncertaintyTicks=$adapter.DeadlineUncertaintyTicks
    $row.decision=$adapter.DecisionTimestamp
    $row.latenessUpperMs=($row.decision-$row.deadline)*1000.0/$row.frequency
    $row.latenessLowerMs=$row.latenessUpperMs-$row.projectionUncertaintyTicks*1000.0/$row.frequency
    if($decision.reason -cne 'TIMEOUT_UNRESOLVED' -or $decision.classification -cne 'UNVERIFIED' -or
       !$fixture.ChildEntered -or $row.operationEntry -le 0 -or $fixture.Released -or $row.latenessUpperMs -lt -1){throw 'BLOCKED_TIMEOUT_NOT_ESTABLISHED'}
   }catch{$errors.Add($_.Exception.GetBaseException().Message)}
   finally{
    try{
    if($null -ne $fixture){$fixture.Unblock()}
    if($null -ne $release -and $null -ne $release.session){
     $adapter=$release.session.adapter
     $wait=[Diagnostics.Stopwatch]::StartNew()
     while($adapter.CleanupStatus -cnotin @('CONFIRMED','FAILED') -and $wait.ElapsedMilliseconds -lt 5000){
      $null=Start-PhaseAAggregateReconciliation $release.session 250
      Start-Sleep -Milliseconds 5
     }
     $row.cleanup=$adapter.CleanupStatus
     $row.workerCompletion=$adapter.WorkerCompletionTimestamp
     $row.reconciliation=$adapter.ReconciliationTimestamp
     if($row.cleanup -cne 'CONFIRMED'){$errors.Add("CLEANUP_$($row.cleanup)")}
     if($adapter.State -cne 'TIMEOUT_UNRESOLVED'){$errors.Add("UNEXPECTED_STATE_$($adapter.State)")}
     if($adapter.State -ceq 'WORKER_COMPLETE_CLEANUP_UNVERIFIED' -and $adapter.DecisionTimestamp -ge $adapter.DeadlineTimestamp){$row.lateSuccessCount=1}
    }
    if($null -ne $counter){$row.cpuLoadPercent=$counter.NextValue()}
    }catch{$errors.Add($_.Exception.GetBaseException().Message)}
    if($errors.Count){$row.failure=$errors -join ' | '}
    if($row.failure){$failed++}
    $row | ConvertTo-Json -Compress | Add-Content -LiteralPath $Log -Encoding UTF8
   }
  }
 }finally{$load.Dispose();if($null -ne $counter){$counter.Dispose()}}
 "CAMPAIGN trials=$Trials failed=$failed loadWorkers=$LoadWorkers log=$Log"
 if($failed){throw "TIMING_TRIAL_FAILURES_$failed"}
}
