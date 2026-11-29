function Test-PhaseAReleaseConfiguration($Configuration,$Request,$Fixture){
 $cases=@(
  @{config=$null;reason='CONFIGURATION_MISSING'},
  @{config=@{};reason='PROCESS_EXECUTION_MODE_REQUIRED'},
  @{config=@{executionMode='UNKNOWN'};reason='UNSUPPORTED_EXECUTION_MODE'},
  @{config=@{executionMode=@('FIXED_PROCESS_TRANSPORT')};reason='CONFIGURATION_INVALID'},
  @{config=@{executionMode='INDEPENDENT_SYNTHETIC'};reason='UNSUPPORTED_EXECUTION_MODE'},
  @{config=@{executionMode='FIXED_PROCESS_TRANSPORT'};reason='WORKER_CONFIGURATION_UNAVAILABLE'},
  @{config=@{executionMode='FIXED_PROCESS_TRANSPORT';workerConfiguration=$Fixture.Worker};reason='PROCESS_SUPERVISION_CONFIGURATION_UNAVAILABLE'}
 )
 foreach($case in $cases){
  $result=New-PhaseAReleaseSession $case.config $Request
  if($result.reason -cne $case.reason -or $null -ne $result.session){throw "CONFIGURATION_REASON_$($result.reason)"}
 }
 $bad=$Configuration.Clone();$bad.processSupervisionConfiguration=@{aggregateBudgetMs=0;cleanupMs=150}
 if((New-PhaseAReleaseSession $bad $Request).reason -cne 'CONFIGURATION_INVALID'){throw 'INVALID_LIMIT_ACCEPTED'}
 $bad=$Configuration.Clone();$bad.extra='UNEXPECTED'
 if((New-PhaseAReleaseSession $bad $Request).reason -cne 'CONFIGURATION_INVALID'){throw 'EXTRA_CONFIGURATION_ACCEPTED'}
 $production=$Configuration.Clone();$production.environment='PRODUCTION'
 if((New-PhaseAReleaseSession $production $Request).reason -cne 'CONFIGURATION_INVALID'){throw 'PRODUCTION_ACCEPTED_INJECTED_WORKER'}
 # Deliberately unapproved, synthetic descriptor verifies structural rejection
 # remains separate from provisioning. No image is opened by this call.
 $production.workerConfiguration=@{imageName='PhaseA.FixedWorker.exe';version='fixture-unapproved';sha256=('a'*64)}
 $denied=New-PhaseAReleaseSession $production $Request
 if($denied.reason -cne 'AUTHORITY_NOT_PROVISIONED' -or $null -ne $denied.session){throw 'UNAPPROVED_PRODUCTION_CONFIGURATION_ACCEPTED'}
 $production.workerConfiguration.sha256=('a'*64)+"`n"
 if((New-PhaseAReleaseSession $production $Request).reason -cne 'CONFIGURATION_INVALID'){throw 'INVALID_HASH_ACCEPTED'}
 $legacy=New-PhaseAAggregateSession 1000 @{Start={throw 'LEGACY_INVOKED'}} {0L}
 try{
  $null=Invoke-PhaseAReleaseAttempt @{reason='OFFLINE_SESSION_READY';session=$legacy;attemptMs=100;cleanupMs=100}
  throw 'LEGACY_SESSION_ACCEPTED'
 }catch{if($_.Exception.Message -cne 'RELEASE_SESSION_UNAVAILABLE'){throw}}
 if($Fixture.LaunchCount -ne 0){throw 'CONFIGURATION_STARTED_WORKER'}
 'PASS release configuration distinctions and production denial before startup'
}
