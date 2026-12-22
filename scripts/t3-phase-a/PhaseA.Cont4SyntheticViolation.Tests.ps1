$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Core.ps1"
. "$PSScriptRoot/PhaseA.Verdict.ps1"
. "$PSScriptRoot/PhaseA.Evidence.ps1"
foreach($role in @('broker','legacy')) {
 $sid='S-1-5-21-1';$base=@{sid=$sid;primary=$true;admin=$false;elevated=$false;standard=$true;tokenId='0000000000000001';authenticationId='0000000000000010';modifiedId='0000000000000020';statisticsPrimary=$true}
 $second=$base.Clone();$second.handleOpen=$true
 $entry=@{role=$role;accountSid=$sid;source='INJECTED';first=$base;second=$second;closed=$false;inspection='OBSERVED';closeResult='FAILED'}
 $a=@{pid=123;createdAt='2026-01-01T00:00:00Z';sid='S-1-5-21-9';primary=$true;admin=$false;elevated=$false;standard=$true;tokenId='0000000000000030';authenticationId=$base.authenticationId;modifiedId='0000000000000040'}
 $rec=@{source='INJECTED';role=$role;accountSid=$sid;launchTokenId=$base.tokenId;launchAuthenticationId=$base.authenticationId;launchModifiedId=$base.modifiedId;postTokenId=$base.tokenId;postAuthenticationId=$base.authenticationId;postModifiedId=$base.modifiedId;pid=123;createdAt=$a.createdAt;contained=$true;first=$a.Clone();second=$a.Clone();launchAttempted=$true;launchResult='CREATED';inspectionAttempted=$true;inspectionResult='OBSERVED';cleanup='RESOURCE_FAILED'}
 $entry.processObservations=@($rec)
 $v=New-PhaseAManagerVerdictInput ('1'*40) '123';Add-PhaseAPrimaryTokenEvidence $v @($entry) @() 'SIMULATED_PASS'
 if($v.cases[$role+'PrimaryToken'].state -cne 'FAIL'){throw "SYNTHETIC_VIOLATION_LOST_$role"}
 $rec.second.sid=$sid
 $fresh=New-PhaseAManagerVerdictInput ('1'*40) '123';Add-PhaseAPrimaryTokenEvidence $fresh @($entry) @() 'SIMULATED_PASS'
 if($fresh.cases[$role+'PrimaryToken'].state -cne 'NOT_RUN'){throw "CONTRADICTION_ACCEPTED_$role"}
}
'PASS synthetic violations survive cleanup failure; contradictions remain NOT_RUN for both roles'
