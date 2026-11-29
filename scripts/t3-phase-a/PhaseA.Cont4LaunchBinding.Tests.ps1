$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Evidence.ps1"
. "$PSScriptRoot/PhaseA.Stage2.ps1"
$flags=[Reflection.BindingFlags]::NonPublic -bor [Reflection.BindingFlags]::Instance
$ctor=[EtherPhaseAAtomic].GetConstructors($flags)[0]
$infoType=[EtherPhaseAAtomic].GetNestedType('ProcessInfo',[Reflection.BindingFlags]::NonPublic)
$info=[Activator]::CreateInstance($infoType)
$infoType.GetField('pid').SetValue($info,123)
$child=$ctor.Invoke([object[]]@([IntPtr]::Zero,$info))
$owner=@{role='broker';accountSid='S-1-5-21-1'};$account=@{role='broker';sid=$owner.accountSid}
$record=New-PhaseAActorProcessRecord $owner $account ('a'*32) ('b'*32) 'LIVE'
$null=$script:PhaseATrustedTokenRecords.Add($owner)
$record.pid=123;$record.launchResult='CREATED';$record.inspectionResult='OBSERVED';$record.first=@{};$record.second=@{}
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'UNTRUSTED_OWNER_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
'PASS trusted owner without launch context rejected before inspection'

$other=$ctor.Invoke([object[]]@([IntPtr]::Zero,$info));$token=@{name='synthetic'}
$script:PhaseATokenOwners.Add($token,$owner)
$binding=@{owner=$owner;child=$other;token=$token;role='broker';sid=$owner.accountSid;experiment=$record.experiment;attempt=$record.attempt;tokenId='a';authenticationId='b';modifiedId='c'}
$script:PhaseAActiveLaunchBindings.Add($record,$binding)
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'WRONG_LAUNCHER_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
$binding.child=$child;$binding.attempt=('f'*32)
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'WRONG_ATTEMPT_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
'PASS injected wrong launcher and attempt rejected before inspection'
