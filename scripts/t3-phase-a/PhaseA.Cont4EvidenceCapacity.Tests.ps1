$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Evidence.ps1"
. "$PSScriptRoot/PhaseA.Stage2.ps1"
$flags=[Reflection.BindingFlags]::NonPublic -bor [Reflection.BindingFlags]::Instance
$ctor=[EtherPhaseAAtomic].GetConstructors($flags)[0]
$infoType=[EtherPhaseAAtomic].GetNestedType('ProcessInfo',[Reflection.BindingFlags]::NonPublic)
$info=[Activator]::CreateInstance($infoType);$infoType.GetField('pid').SetValue($info,123)
$child=$ctor.Invoke([object[]]@([IntPtr]::Zero,$info))
$owner=@{role='broker';accountSid='S-1-5-21-1'};$account=@{role='broker';sid=$owner.accountSid}
$record=New-PhaseAActorProcessRecord $owner $account ('a'*32) ('b'*32) 'LIVE'
$record.pid=123;$record.launchResult='CREATED';$record.inspectionResult='OBSERVED';$record.first=@{};$record.second=@{}
$record.launchTokenId='1';$record.postTokenId='1';$record.launchAuthenticationId='2';$record.postAuthenticationId='2';$record.launchModifiedId='3';$record.postModifiedId='3'
$null=$script:PhaseATrustedTokenRecords.Add($owner);$token=@{};$script:PhaseATokenOwners.Add($token,$owner)
$script:PhaseAActiveLaunchBindings.Add($record,@{owner=$owner;child=$child;token=$token;role='broker';sid=$owner.accountSid;experiment=$record.experiment;attempt=$record.attempt;tokenId='1';authenticationId='2';modifiedId='3'})
# All registry entries here are injected and never passed off as LIVE evidence.
for($i=0;$i -lt 127;$i++){$script:PhaseACompletedProcessTokenRecords.Add(@{i=$i},'synthetic')}
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'EXPECTED_ZERO_HANDLE_FAILURE'} catch {if($_.Exception.GetBaseException().Message -cne 'PROCESS_HANDLE_INVALID'){throw}}
$script:PhaseACompletedProcessTokenRecords.Add(@{i=127},'synthetic')
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'CAPACITY_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
if($script:PhaseACompletedProcessTokenRecords.Count -ne 128){throw 'CAPACITY_CHANGED_EXISTING_EVIDENCE'}
$script:PhaseACompletedProcessTokenRecords.Add(@{i=128},'synthetic')
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'OVER_CAPACITY_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
if($script:PhaseACompletedProcessTokenRecords.Count -ne 129){throw 'OVER_CAPACITY_CORRUPTED_EVIDENCE'}
$script:PhaseACompletedProcessTokenRecords.Clear();$script:PhaseACompletedProcessTokenRecords.Add($record,'synthetic')
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'DUPLICATE_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
if($script:PhaseACompletedProcessTokenRecords[$record] -cne 'synthetic'){throw 'DUPLICATE_OVERWROTE_EVIDENCE'}
'PASS injected cap-minus-one, cap and duplicate rejection without native inspection'

$record.first['tokenId']='mutated'
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'CONFLICTING_DUPLICATE_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
if($script:PhaseACompletedProcessTokenRecords[$record] -cne 'synthetic'){throw 'CONFLICTING_DUPLICATE_OVERWROTE_EVIDENCE'}
'PASS injected conflicting duplicate rejected without overwriting prior entry'
