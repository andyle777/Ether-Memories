$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
function Invoke-AccountingCase([string]$case) {
 $script:tick=[long]0;$counts=@{close=0}
 $clock={return $script:tick}
 $backend=@{
  Start={param($a,$mode) $a.created=$true;$a.pid=123;$a.createdAt='2026-01-01T00:00:00Z';$a.contained=$true;$a.identity=$true}
  Wait={param($a,$ms) return $true}
  Terminate={param($a)}
  Close={param($a) $counts.close++;if($case -ceq 'CLOSE_FAILURE'){return $false};return $true}.GetNewClosure()
 }
 if($case -cne 'MISSING') {
  $backend.ObserveResources={param($a)
   if($case -ceq 'OBSERVATION_FAILURE'){throw 'injected observation failure'}
   $active=if($case -ceq 'DESCENDANT'){1}else{0}
   $io=if($case -ceq 'IO_PENDING'){'PENDING'}else{'COMPLETE'}
   $report=@{jobActive=$active;processes='RECONCILED';notifications='COMPLETE';handles='ACCOUNTED';io=$io}
   if($case -ceq 'MISSING_NOTIFICATION'){$null=$report.Remove('notifications')}
   if($case -ceq 'CONTRADICTORY'){$report.jobActive=-1}
   if($case -ceq 'MALFORMED'){$report.jobActive='0'}
   if($case -ceq 'HANDLES'){$report.handles='UNKNOWN'}
   return $report
  }.GetNewClosure()
 }
 $session=New-PhaseAAggregateSession 1000 $backend $clock
 $result=Invoke-PhaseAAggregateAttempt $session 500 200 'NORMAL'
 if($case -ceq 'COMPLETE') {
  if($result.classification -cne 'OBSERVED' -or $result.cleanup -cne 'CONFIRMED'){throw 'COMPLETE_REJECTED'}
 } else {
  if($case -cne 'CLOSE_FAILURE' -and $counts.close -ne 0){throw "CLOSE_CALLED_WITH_UNRESOLVED_$case"}
  if($case -ceq 'CLOSE_FAILURE' -and $counts.close -ne 1){throw 'CLOSE_FAILURE_NOT_EXERCISED'}
  if($result.classification -cne 'UNVERIFIED' -or -not $session.halted -or $result.cleanup -cne 'RESOURCE_RETAINED'){throw "UNRECONCILED_ACCEPTED_$case"}
  $again=Invoke-PhaseAAggregateAttempt $session 100 100 'NORMAL'
  if($again.reason -cne 'RESOURCE_UNRESOLVED'){throw "RETRY_ADMITTED_$case"}
 }
 "PASS $case"
}
foreach($case in @('MISSING','DESCENDANT','IO_PENDING','MISSING_NOTIFICATION','CONTRADICTORY','MALFORMED','HANDLES','OBSERVATION_FAILURE','CLOSE_FAILURE','COMPLETE')){Invoke-AccountingCase $case}
$script:tick=[long]0;$script:waitCount=0
$clock={return $script:tick}
$backend=@{
 Start={param($a,$mode) $a.created=$true;$a.pid=123;$a.createdAt='2026-01-01T00:00:00Z';$a.contained=$true;$a.identity=$true}
 Wait={param($a,$ms) $script:waitCount++;if($script:waitCount -eq 1){$script:tick+=[long]$ms*10000;return $false};return $true}
 Terminate={param($a)}
 ObserveResources={param($a) return @{jobActive=[int]0;processes='RECONCILED';notifications='COMPLETE';handles='ACCOUNTED';io='COMPLETE'}}
 Close={param($a) return $false}
}
$session=New-PhaseAAggregateSession 1000 $backend $clock
$result=Invoke-PhaseAAggregateAttempt $session 100 100 'NORMAL'
if(-not $result.ContainsKey('operationReason') -or $result.operationReason -cne 'ATTEMPT_TIMEOUT' -or $result.reason -cne 'CLEANUP_UNCONFIRMED'){throw 'EARLIER_TIMEOUT_LOST_AFTER_CLEANUP_FAILURE'}
'PASS timeout retained after cleanup failure'