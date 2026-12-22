$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Stage2.ps1"
try { [EtherPhaseANative]::InspectRetainedHandle([IntPtr]::Zero,123); throw 'ZERO_HANDLE_ACCEPTED' } catch { if ($_.Exception.GetBaseException().Message -cne 'PROCESS_HANDLE_INVALID') { throw } }
$fake=New-Object PSObject
$fake | Add-Member NoteProperty count 0
$fake | Add-Member ScriptMethod InspectRetainedProcessToken { $this.count++; return @{pid=123;createdAt='2026-01-01T00:00:00.0000000Z';sid='synthetic';primary=$true;admin=$false;elevated=$false;standard=$true;tokenId='1';authenticationId='2';modifiedId='3'} }
$record=@{};$owner=@{}
$result=Invoke-PhaseAProcessTokenPair $fake $record $owner {param($p) $p.InspectRetainedProcessToken()}
if($fake.count -ne 2 -or $record.inspectionResult -cne 'OBSERVED' -or $record.first.pid -ne 123 -or $record.second.createdAt -cne $result.createdAt){throw 'REPEATED_INSPECTION_FAILED'}
$fake | Add-Member -Force ScriptMethod InspectRetainedProcessToken {throw 'TOKEN_INSPECTION_CLOSE_FAILED'}
try {Invoke-PhaseAProcessTokenPair $fake @{} @{} {param($p) $p.InspectRetainedProcessToken()};throw 'CLOSE_FAILURE_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_CLEANUP_FAILED'){throw}}
'PASS zero handle rejected without native calls; injected repeated observations and token-close failure'
$flags=[Reflection.BindingFlags]::NonPublic -bor [Reflection.BindingFlags]::Instance
$ctor=[EtherPhaseAAtomic].GetConstructors($flags)[0]
$infoType=[EtherPhaseAAtomic].GetNestedType('ProcessInfo',[Reflection.BindingFlags]::NonPublic)
$info=[Activator]::CreateInstance($infoType)
$empty=$ctor.Invoke([object[]]@([IntPtr]::Zero,$info))
try {$null=$empty.InspectRetainedProcessToken();throw 'ZERO_OWNED_HANDLE_ACCEPTED'} catch {if($_.Exception.GetBaseException().Message -cne 'PROCESS_HANDLE_INVALID'){throw}}
'PASS owned zero handle rejected before native call'
