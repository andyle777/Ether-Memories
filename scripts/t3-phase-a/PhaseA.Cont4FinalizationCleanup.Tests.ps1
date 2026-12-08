$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Stage2.ps1"
$record=@{cleanup='NOT_OBSERVED'};$owner=@{launchFailure='NONE'}
try { Invoke-PhaseAProcessEvidenceFinalization $owner $record $null {param($o,$r,$c) throw 'TOKEN_INSPECTION_CLOSE_FAILED'}; throw 'CLOSE_FAILURE_ACCEPTED' } catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_CLEANUP_FAILED'){throw}}
if($record.cleanup -cne 'RESOURCE_FAILED' -or $owner.launchFailure -cne 'PROCESS_TOKEN_CLOSE_FAILED'){throw 'FINALIZATION_CLEANUP_FAILURE_LOST'}
'PASS finalization token-close failure retains resource gate'
