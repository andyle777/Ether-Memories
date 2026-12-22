param([Parameter(Mandatory)][string]$EvidenceDirectory,[switch]$NoninteractiveDesktop)
$ErrorActionPreference='Stop'
$native=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'startup-Native.log') -Raw
$managed=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'startup-Managed.log') -Raw
$worker=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'startup-Worker.log') -Raw
if($native -notmatch 'processExitObserved=True exit=00000000' -or $native -notmatch '\\em8cp06broker'){throw 'NATIVE_BROKER_STARTUP_NOT_ESTABLISHED'}
if($managed -notmatch 'exit=00000025' -or $managed -notmatch 'M8_MANAGED_ENTRY' -or $managed -notmatch 'M8_MANAGED_COMPLETE'){throw 'CLR_ENTRY_NOT_ESTABLISHED'}
$stationPattern=if($NoninteractiveDesktop){'windowStation=EM8CP06-e2609d77f8c14949b591fe4018951e86-Broker desktop=ProtectedWorker'}else{'windowStation=Service-'}
if($managed -notmatch $stationPattern -or $managed -notmatch 'windowStationFlags=00000000'){throw 'NONINTERACTIVE_STATION_NOT_ESTABLISHED'}
if($worker -notmatch 'exit=00000004' -or $worker -notmatch 'calls=0' -or $worker -notmatch 'FileNotFoundException'){throw 'UNCHANGED_WORKER_MANAGED_BOUNDARY_NOT_ESTABLISHED'}
$expectedBytes=if($NoninteractiveDesktop){20480}else{16384}
foreach($text in @($native,$managed,$worker)){
 if($text -notmatch ('reconciled=True logicalBytes='+$expectedBytes) -or $text -notmatch 'deadlineCurrent=True'){throw 'STARTUP_RECONCILIATION_OR_DEADLINE_UNVERIFIED'}
 if($NoninteractiveDesktop -and ($text -notmatch 'restored=True originalM3Owner=True' -or $text -notmatch 'closeDesktop=True closeStation=True queryTokensClosed=True')){throw 'ORIGINAL_USER_OBJECT_RESTORATION_OR_CLOSE_UNVERIFIED'}
}
'PASS genuine Broker native/CLR startup, noninteractive desktop, unchanged worker managed entry rejects missing context, and original accounting/reconciliation'
