$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
$clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
$calls=0
foreach($backend in @(
 @{Start={$script:calls++}},
 @{ExecutionMode='UNKNOWN';Request=$null;Worker=$null},
 @{ExecutionMode='INDEPENDENT_SYNTHETIC';Request=$null;Worker=$null},
 @{ExecutionMode='FIXED_PROCESS_TRANSPORT';Worker=$null}
)){
 $rejected=$false
 try{$null=New-PhaseAAggregateSession 1000 $backend $clock -RequireIndependentSupervision}
 catch{$rejected=$true}
 if(!$rejected){throw 'INDEPENDENT_CONFIGURATION_ACCEPTED'}
}
if($calls -ne 0){throw 'LEGACY_CALLBACK_INVOKED'}
try{
 $null=New-PhaseAAggregateSession 1000 @{ExecutionMode='UNKNOWN';Request=$null;Worker=$null} $clock
 throw 'UNKNOWN_MODE_ACCEPTED'
}catch{if($_.Exception.Message -cne 'AGGREGATE_ADAPTER_REJECTED'){throw}}
'PASS R02-R04 missing, unsupported and incompatible independent configuration rejected'
'R01 BLOCKED no checked-in authoritative release caller'
