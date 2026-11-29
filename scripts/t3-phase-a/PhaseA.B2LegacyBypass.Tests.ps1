$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Evidence.ps1"
. "$PSScriptRoot/PhaseA.Stage2.ps1"
$owner=@{role='broker';accountSid='S-1-5-21-1';first=@{tokenId='0000000000000001';authenticationId='0000000000000010';modifiedId='0000000000000020'}}
$account=@{role='broker';sid=$owner.accountSid}
$record=New-PhaseAActorProcessRecord $owner $account ('a'*32) ('b'*32) 'LIVE'
$record.launchAttempted=$true;$record.launchResult='CREATED';$record.inspectionAttempted=$true;$record.inspectionResult='OBSERVED';$record.contained=$true;$record.pid=123;$record.createdAt='2026-01-01T00:00:00Z'
foreach($prefix in @('launch','post')){$record[($prefix+'TokenId')]=$owner.first.tokenId;$record[($prefix+'AuthenticationId')]=$owner.first.authenticationId;$record[($prefix+'ModifiedId')]=$owner.first.modifiedId}
$observation=@{pid=123;createdAt=$record.createdAt;sid=$owner.accountSid;primary=$true;admin=$false;elevated=$false;standard=$true;tokenId='0000000000000030';authenticationId=$owner.first.authenticationId;modifiedId='0000000000000040'}
$record.first=$observation.Clone();$record.second=$observation.Clone()
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.EvidenceCoordinator.cs')
$coordinator=New-Object PhaseAEvidenceCoordinator
$launcher=New-Object object
if(-not $coordinator.RegisterLaunch($record.experiment,$record.attempt,'broker',$record.accountSid,$owner,$launcher)){throw 'SYNTHETIC_REGISTER_FAILED'}
$lease=$coordinator.ReserveEvidence($record.experiment,$record.attempt,$owner,$launcher)
$canonical=Get-PhaseAProcessTokenCanonical $record
if([string]::IsNullOrEmpty($canonical) -or -not $coordinator.PublishEvidence($lease,$record.experiment,$record.attempt,$owner,$launcher,$canonical)){throw 'SYNTHETIC_PUBLISH_FAILED'}
$script:PhaseACompletedProcessTokenRecords.Add($record,$canonical)
$result=Get-PhaseAProcessTokenObservation $owner $record 'LIVE'
if($result -cne 'UNVERIFIED'){throw "SYNTHETIC_RECORD_ACCEPTED_AS_LIVE_$result"}
'PASS generic and legacy synthetic publication cannot establish LIVE provenance'

