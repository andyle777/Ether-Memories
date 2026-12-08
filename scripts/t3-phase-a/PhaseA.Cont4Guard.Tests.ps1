$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Stage3.ps1"
foreach($spec in @(@('Read','protectedFile'),@('Overwrite','protectedFile'),@('Create','deniedFile'))) {
 $result=Invoke-PhaseATrustedAccess @{} @{} $null 'S-1-5-21-1' $spec[0] $spec[1] 'LIVE'
 if($result.status -cne 'UNVERIFIED' -or $result.reason -cne 'ORIGINAL_OPERATION_UNCORROBORATED'){throw "LIVE_GUARD_FAILED_$($spec[0])"}
}
$r=Get-PhaseAOriginalReadCorrelation @{} @{source='LIVE'} @()
if($r.status -cne 'UNVERIFIED' -or $r.reason -cne 'TRUSTED_COLLECTOR_NOT_CONNECTED'){throw 'LIVE_ORIGINAL_OPERATION_GUARD_FAILED'}
'PASS 4 synthetic LIVE guard calls remain UNVERIFIED'
