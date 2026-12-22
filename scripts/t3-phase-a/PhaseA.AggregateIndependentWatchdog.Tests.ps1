$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
$sw=[Diagnostics.Stopwatch]::StartNew();$clock={return [long]$sw.Elapsed.Ticks}.GetNewClosure()
$counts=@{starts=0}
$b=@{
 Start={param($a,$mode) $counts.starts++;Start-Sleep -Milliseconds 600;$a.created=$true;$a.pid=123;$a.createdAt='2026-01-01T00:00:00Z';$a.contained=$true;$a.identity=$true}
 Wait={param($a,$ms) return $true}
 Terminate={param($a)}
 ObserveResources={param($a) return @{jobActive=[int]0;processes='RECONCILED';notifications='COMPLETE';handles='ACCOUNTED';io='COMPLETE'}}
 Close={param($a) return $true}
}
$s=New-PhaseAAggregateSession 2000 $b $clock
$elapsed=[Diagnostics.Stopwatch]::StartNew()
$r=Invoke-PhaseAAggregateAttempt $s 50 100 'NORMAL'
$elapsed.Stop()
if($counts.starts -ne 1){throw 'STALLED_CALLBACK_NOT_EXECUTED'}
if($elapsed.ElapsedMilliseconds -ge 500){throw ('INDEPENDENT_WATCHDOG_DID_NOT_INTERRUPT_BLOCKED_START_MS_'+$elapsed.ElapsedMilliseconds)}
if($r.classification -cne 'UNVERIFIED'){throw 'STALLED_START_ACCEPTED'}
'PASS independent watchdog bounded stalled start'