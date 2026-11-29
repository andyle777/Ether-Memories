$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.StateOnlyAdmission.ps1"
$script:t=[long]0;$clock={return $script:t}
$backend=@{
 Start={param($a,$mode) $a.pid=[int]123;$a.createdAt='2026-01-01T00:00:00Z';$a.contained=$true;$a.identity=$true}
 Wait={param($a,$ms) return $true};Terminate={param($a)};Close={param($a) return $true}
 ObserveResources={param($a) return @{jobActive=[int]0;processes='RECONCILED';notifications='COMPLETE';handles='ACCOUNTED';io='COMPLETE'}}
}
$d=Join-Path $env:TEMP ('orion-fix005d-admission-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($d)
$r=Invoke-PhaseAStateOnlyAttempt $d ('a'*32) 1000 $backend $clock
if($r.status -cne 'SIMULATED_COMPLETE' -or $r.source -cne 'LOCAL_UNTRUSTED'){throw ('STATE_ONLY_CONTRACT_BROKEN_'+$r.reason)}
'PASS state-only synthetic admission contract remains intact'