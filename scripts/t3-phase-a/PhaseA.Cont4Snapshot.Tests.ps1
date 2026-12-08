$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Evidence.ps1"
$r=@{source='INJECTED';experiment=('a'*32);attempt=('b'*32);role='broker';accountSid='S-1-5-21-1';launchAttempted=$true;launchResult='CREATED';inspectionAttempted=$true;inspectionResult='OBSERVED';contained=$true;pid=123;createdAt='2026-01-01T00:00:00Z';launchTokenId='0000000000000001';launchAuthenticationId='0000000000000002';launchModifiedId='0000000000000003';postTokenId='0000000000000001';postAuthenticationId='0000000000000002';postModifiedId='0000000000000003';cleanup='NOT_OBSERVED'}
$obs=@{pid=123;createdAt=$r.createdAt;sid=$r.accountSid;primary=$true;admin=$false;elevated=$false;standard=$true;tokenId='0000000000000004';authenticationId='0000000000000002';modifiedId='0000000000000005'}
$r.first=$obs.Clone();$r.second=$obs.Clone()
$snapshot=Get-PhaseAProcessTokenCanonical $r
if([string]::IsNullOrWhiteSpace($snapshot)){throw 'SYNTHETIC_CANONICAL_MISSING'}
# This registry entry is injected solely to test structural integrity, not LIVE provenance.
$script:PhaseACompletedProcessTokenRecords.Add($r,$snapshot)
if(-not (Test-PhaseACompletedProcessTokenRecord $r)){throw 'SYNTHETIC_SNAPSHOT_REJECTED'}
$copy=$r.Clone();if(Test-PhaseACompletedProcessTokenRecord $copy){throw 'CLONE_INHERITED_IDENTITY'}
$r.cleanup='RESOURCE_FAILED';if(-not (Test-PhaseACompletedProcessTokenRecord $r)){throw 'CLEANUP_MUTATION_DESTROYED_SNAPSHOT'}
$r.first.sid='S-1-5-21-9';if(Test-PhaseACompletedProcessTokenRecord $r){throw 'NESTED_MUTATION_ACCEPTED'}
'PASS synthetic snapshot rejects clone and nested mutation; cleanup excluded'
