$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Verdict.ps1"
$v=New-PhaseAManagerVerdictInput ('1'*40) '123'
# Synthetic inputs and injected verifier exercise verdict control flow only.
foreach($id in Get-PhaseAVerdictPolicy){$v.cases[$id]=@{state='PASS';evidence='LIVE_OBSERVED';reason='NONE';proof=('a'*64)}}
$v.cases.processCleanup=@{state='FAIL';evidence='LIVE_OBSERVED';reason='CLEANUP_UNCONFIRMED';proof=('b'*64)}
$result=Get-PhaseAVerdict $v {param($kind,$entry,$record) return $true}
if($result.status -cne 'UNVERIFIED'){throw 'CLEANUP_FAILURE_PROMOTED'}
$result=Get-PhaseAVerdict $v {param($kind,$entry,$record) if($kind -ceq 'authorization'){return $false};return $true}
if($result.status -cne 'UNVERIFIED'){throw 'UNAUTHORIZED_PROMOTED'}
'PASS injected verdict logic blocks unconfirmed cleanup and authorization failure'
