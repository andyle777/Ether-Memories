param([string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'PhaseA.Evidence.ps1')
. (Join-Path $PSScriptRoot 'PhaseA.Stage2.ps1')
if(-not (Get-Command Read-PhaseAOriginalProcessEvidence -ErrorAction SilentlyContinue)){throw 'M5_RED_ORIGINAL_PROCESS_READER_MISSING'}
$c=New-Object PhaseAEvidenceCoordinator
$record=@{source='LIVE';role='broker';accountSid='S-1-5-21-1-2-3-1001'}
$owner=@{role='broker';accountSid=$record.accountSid;processObservation=$record}
$child=New-Object object
if(-not $c.RegisterLaunch('E','T','broker',$record.accountSid,$owner,$child)){throw 'REGISTER_FAILED'}
$r=$c.ReserveEvidence('E','T',$owner,$child)
if(-not $c.BindOriginalSource($r,$owner,$child,$record)){throw 'BIND_FAILED'}
if(-not $c.PublishOriginalEvidence($r,'E','T',$owner,$child,$record,'{"source":"LIVE"}')){throw 'PUBLISH_FAILED'}
if($null -ne (Read-PhaseAOriginalProcessEvidence $owner $record $c)){throw 'GENERIC_STATE_PROMOTED_TO_NATIVE'}
if((Get-PhaseAProcessTokenObservation $owner $record 'LIVE' $c) -cne 'UNVERIFIED'){throw 'COPIED_RECORD_PROMOTED'}
$null=$script:PhaseATrustedProcessTokenRecords.Add($record)
if($null -ne (Read-PhaseAOriginalProcessEvidence $owner $record $c)){throw 'LEGACY_REGISTRY_PROMOTED'}
$disabled=New-PhaseAStage2Backend
try{& $disabled.Run @{} @{} 'Read' 'untrusted-unused';throw 'MISSING_COORDINATOR_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_COORDINATOR_REJECTED'){throw}}
try{Start-PhaseAProcessEvidenceReservation $c $owner $record $child;throw 'SYNTHETIC_OWNER_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
try{[EtherPhaseANative]::InspectRetainedHandle([IntPtr]::Zero,123);throw 'ZERO_HANDLE_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'PROCESS_HANDLE_INVALID'){throw}}
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$info=[Activator]::CreateInstance([EtherPhaseAAtomic].GetNestedType('ProcessInfo',[Reflection.BindingFlags]'NonPublic'))
$empty=[EtherPhaseAAtomic].GetConstructors($flags)[0].Invoke([object[]]@([IntPtr]::Zero,$info))
try{$null=$empty.InspectRetainedProcessToken();throw 'ZERO_OWNED_HANDLE_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'PROCESS_HANDLE_INVALID'){throw}}
'PASS M5 native denial: generic/legacy/copied sources, missing manager, synthetic owner and zero retained handles; no native launch or token acquisition'
if($EvidenceDirectory){[IO.Directory]::CreateDirectory($EvidenceDirectory)|Out-Null;@{classification='OFFLINE_NEGATIVE_SOURCE_ONLY';nativeLaunches=0;privilegedAcquisitions=0;passed=$true}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'NATIVE-DENIAL-RESULT.json') -Encoding UTF8}
