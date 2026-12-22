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
$record.pid=123;$record.launchResult='CREATED';$record.inspectionResult='OBSERVED';$record.first=@{};$record.second=@{}
try {Complete-PhaseAActorProcessEvidence $owner $record $child;throw 'UNTRUSTED_OWNER_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
'PASS unregistered owner rejected before inspection'
