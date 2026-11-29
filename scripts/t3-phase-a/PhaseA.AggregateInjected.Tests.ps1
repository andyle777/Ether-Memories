$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
function Need($v,$m){if(-not $v){throw $m}}
function Run([string]$mode){
 $script:t=[long]0;$script:mode=$mode;$script:waits=New-Object 'System.Collections.Generic.List[int]';$script:starts=0;$script:terms=0
 $clock={if($script:mode -ceq 'BAD_CLOCK'){return 'bad'};if($script:mode -ceq 'BACKWARD' -and $script:waits.Count -gt 0){return [long]-1};return $script:t}
 $b=@{
  Start={param($a,$m) $script:starts++;$a.created=$true;$a.pid=[int]123;$a.createdAt='2026-01-01T00:00:00Z';$a.contained=$true;$a.identity=$true;if($script:mode -ceq 'CONTAIN'){$a.contained=$false};if($script:mode -ceq 'EXCEPTION'){throw 'failure'}}
  Wait={param($a,$ms) $script:waits.Add([int]$ms);if($script:waits.Count -eq 1){if($script:mode -cin @('TIMEOUT','AGGREGATE','UNCONFIRMED','TERM_FAIL','CLEANUP_LIMIT')){$script:t+=([long]$ms*10000);return $false};if($script:mode -ceq 'LATE'){$script:t+=100000000};if($script:mode -ceq 'IO'){$a.io='UNCONFIRMED'};return $true};if($script:mode -cin @('UNCONFIRMED','CLEANUP_LIMIT')){return $false};return $true}
  Terminate={param($a) $script:terms++;if($script:mode -ceq 'TERM_FAIL'){throw 'failure'}}
  ObserveResources={param($a) return @{jobActive=[int]0;processes='RECONCILED';notifications='COMPLETE';handles='ACCOUNTED';io='COMPLETE'}}
  Close={param($a) return ($script:mode -cne 'CLOSE_FAIL')}
 }
 $s=New-PhaseAAggregateSession 10000 $b $clock
 if($mode -ceq 'BETWEEN'){$script:t=[long]100000000}
 $out=Invoke-PhaseAAggregateAttempt $s $(if($mode -ceq 'TIMEOUT'){500}else{20000}) 1000 'NORMAL'
 switch($mode){
  'NORMAL' {Need ($out.classification -ceq 'OBSERVED' -and $out.cleanup -ceq 'CONFIRMED' -and $script:waits[0] -eq 10000) 'NORMAL'}
  'TIMEOUT' {Need ($out.reason -ceq 'ATTEMPT_TIMEOUT' -and $script:terms -eq 1 -and $out.cleanup -ceq 'CONFIRMED' -and $script:waits[0] -eq 500) 'TIMEOUT'}
  'BETWEEN' {Need ($out.reason -ceq 'AGGREGATE_EXPIRED' -and $script:starts -eq 0) 'BETWEEN'}
  'AGGREGATE' {Need ($out.reason -ceq 'AGGREGATE_EXPIRED' -and $script:terms -eq 1 -and $out.cleanup -ceq 'CONFIRMED') 'AGGREGATE'}
  'LATE' {Need ($out.classification -ceq 'UNVERIFIED' -and $out.reason -ceq 'AGGREGATE_EXPIRED') 'LATE'}
  {$_ -cin @('UNCONFIRMED','TERM_FAIL','CONTAIN','IO','CLOSE_FAIL','EXCEPTION','BACKWARD','CLEANUP_LIMIT')} {
   Need ($out.classification -ceq 'UNVERIFIED' -and $s.halted -and $out.cleanup -ceq 'RESOURCE_RETAINED') ('RETAIN_'+$mode)
   $later=Invoke-PhaseAAggregateAttempt $s 100 100 'NORMAL';Need ($later.reason -ceq 'RESOURCE_UNRESOLVED' -and $script:starts -eq 1) ('STICKY_'+$mode)
  }
 }
 "PASS $mode"
}
foreach($mode in @('NORMAL','TIMEOUT','BETWEEN','AGGREGATE','LATE','UNCONFIRMED','TERM_FAIL','CONTAIN','IO','CLOSE_FAIL','EXCEPTION','BACKWARD','CLEANUP_LIMIT')){Run $mode}
