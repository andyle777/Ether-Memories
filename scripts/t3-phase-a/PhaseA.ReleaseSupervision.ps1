. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"

function Test-PhaseAReleaseFields($Value,[string[]]$Names) {
 if($null -eq $Value -or $Value.GetType() -ne [hashtable] -or $Value.Count -ne $Names.Count){return $false}
 foreach($name in $Names){if(!$Value.ContainsKey($name)){return $false}}
 return $true
}

function New-PhaseAReleaseSession($Configuration,$Request) {
 $result=@{status='UNVERIFIED';reason='CONFIGURATION_MISSING';source='LOCAL_UNTRUSTED';session=$null;attemptMs=0;cleanupMs=0}
 if($null -eq $Configuration){return $result}
 $result.reason='CONFIGURATION_INVALID'
 if($Configuration.GetType() -ne [hashtable]){return $result}
 if(!$Configuration.ContainsKey('executionMode')){$result.reason='PROCESS_EXECUTION_MODE_REQUIRED';return $result}
 if($Configuration.executionMode -isnot [string]){return $result}
 if($Configuration.executionMode -cne 'FIXED_PROCESS_TRANSPORT'){$result.reason='UNSUPPORTED_EXECUTION_MODE';return $result}
 if(!$Configuration.ContainsKey('workerConfiguration') -or $null -eq $Configuration.workerConfiguration){
  $result.reason='WORKER_CONFIGURATION_UNAVAILABLE';return $result
 }
 if(!$Configuration.ContainsKey('processSupervisionConfiguration') -or $null -eq $Configuration.processSupervisionConfiguration){
  $result.reason='PROCESS_SUPERVISION_CONFIGURATION_UNAVAILABLE';return $result
 }
 if(!(Test-PhaseAReleaseFields $Configuration @('schema','executionMode','environment','workerConfiguration','processSupervisionConfiguration')) -or
    $Configuration.schema -isnot [string] -or $Configuration.schema -cne 'phasea.release.supervision.v1' -or
    $Configuration.environment -isnot [string] -or $Configuration.environment -cnotin @('OFFLINE_SAME_USER','PRODUCTION')){return $result}
 $limits=$Configuration.processSupervisionConfiguration
 if(!(Test-PhaseAReleaseFields $limits @('aggregateBudgetMs','cleanupMs')) -or
    $limits.aggregateBudgetMs -isnot [int] -or $limits.aggregateBudgetMs -lt 1 -or $limits.aggregateBudgetMs -gt 60000 -or
    $limits.cleanupMs -isnot [int] -or $limits.cleanupMs -lt 1 -or $limits.cleanupMs -gt 5000 -or
    $null -eq $Request -or $Request.GetType() -ne [PhaseAWorkerRequest]){return $result}
 if($Configuration.environment -ceq 'PRODUCTION'){
  $worker=$Configuration.workerConfiguration
  if(!(Test-PhaseAReleaseFields $worker @('imageName','version','sha256')) -or
     $worker.imageName -isnot [string] -or $worker.imageName -cne 'PhaseA.FixedWorker.exe' -or $worker.version -isnot [string] -or
     [string]::IsNullOrWhiteSpace($worker.version) -or $worker.sha256 -isnot [string] -or
     $worker.sha256 -cnotmatch '\A[a-f0-9]{64}\z'){return $result}
  # A caller-supplied descriptor cannot provision production authority.
  $result.reason='AUTHORITY_NOT_PROVISIONED'
  return $result
 }
 $worker=$Configuration.workerConfiguration
 if($worker.GetType() -ne [PhaseAFixedTransportWorker] -or !$worker.IsProcessBacked){return $result}
 $clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
 $result.session=New-PhaseAAggregateSession $limits.aggregateBudgetMs @{
  ExecutionMode='FIXED_PROCESS_TRANSPORT';Request=$Request;Worker=$worker
 } $clock -RequireIndependentSupervision
 $result.attemptMs=$Request.BudgetMs
 $result.cleanupMs=$limits.cleanupMs
 $result.reason='OFFLINE_SESSION_READY'
 return $result
}

function Invoke-PhaseAReleaseAttempt([hashtable]$ReleaseSession) {
 if($null -eq $ReleaseSession -or $ReleaseSession.reason -cne 'OFFLINE_SESSION_READY' -or
    $null -eq $ReleaseSession.session){throw 'RELEASE_SESSION_UNAVAILABLE'}
 $session=$ReleaseSession.session
 if($session -isnot [hashtable] -or $null -eq $session.adapter -or
    $session.adapter.GetType() -ne [PhaseAFixedTransportAdapter] -or !$session.adapter.IsProcessBacked -or
    ![PhaseAAggregateBinding]::Matches($session,$session.adapter)){throw 'RELEASE_SESSION_UNAVAILABLE'}
 return Invoke-PhaseAAggregateAttempt $session $ReleaseSession.attemptMs $ReleaseSession.cleanupMs NORMAL
}
