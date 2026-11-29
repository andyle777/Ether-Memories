$ErrorActionPreference='Stop'
$base='42f9b5bdf94e47c4c69c0f87127eb545dff13ed1'
$env:GITHUB_REPOSITORY='andyle777/Ether-Memories';$env:GITHUB_EVENT_NAME='push';$env:GITHUB_REF='refs/heads/test/t3-windows-enforcement-run';$env:RUNNER_ENVIRONMENT='github-hosted';$env:GITHUB_SHA=('a'*40)
$checkout={param($repo,$sha,$base,$journal)
 for($i=0;$i -lt 3;$i++){$pidValue=100+$i;$timestamp='2026-01-01T00:00:00Z';$journal.Add(@{role='CHECKOUT_PREFLIGHT';experiment=('a'*32);operation=@('HEAD','ANCESTOR','CLEAN')[$i];sequence=$i;attempt=('{0:x32}' -f ($i+1));launch='CREATED';pid=$pidValue;identity='MATCHED';observedPid=$pidValue;createdAt=$timestamp;observedCreatedAt=$timestamp;waitAttempted=$true;firstWait='SIGNALED';wait='SIGNALED';termination='NOT_REQUESTED';exitObserved=$true;exitCode=0;managedDispose='DISPOSE_RETURNED';nativeClose='NOT_OBSERVED';error='NONE'})};return $true
}
$global:CoordinatorWiringResults=New-Object 'System.Collections.Generic.List[object]'
$after={param($coord)
 $backend=New-PhaseAStage2Backend $coord
 $runCoord=$backend.Run.Module.SessionState.PSVariable.GetValue('boundCoordinator')
 foreach($variableName in @('innerRun','boundCoordinator')) {
  $rejected=$false
  try { $backend.Run.Module.SessionState.PSVariable.Set($variableName, (New-Object PhaseAEvidenceCoordinator)) } catch { $rejected=$true }
  if(-not $rejected){throw "MUTABLE_BACKEND_CLOSURE_$variableName"}
 }
 $verdict=New-PhaseAManagerVerdictInput ('1'*40) '123'
 $verify=New-PhaseAEvidenceVerifier @() $verdict '1' $false $false 'LIVE_OBSERVED' @() @{} @{} $coord
 $verifyCoord=$verify.Module.SessionState.PSVariable.GetValue('Coordinator')
 if(-not [object]::ReferenceEquals($coord,$runCoord) -or -not [object]::ReferenceEquals($coord,$verifyCoord)){throw 'COORDINATOR_IDENTITY_MISMATCH'}
 if(& $verify 'authorization' $null $verdict){throw 'SYNTHETIC_AUTHORIZATION_ACCEPTED'}
 $disabled=New-PhaseAStage2Backend $null
 try {& $disabled.Run @{} @{} 'Read' 'synthetic';throw 'MISSING_COORDINATOR_ACCEPTED'}catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_COORDINATOR_REJECTED'){throw}}
 $wrapped=New-PhaseAActorJournalBackend $disabled (New-Object 'System.Collections.Generic.List[object]') 'LIVE'
 try {& $wrapped.Run @{} @{} 'Read' 'synthetic';throw 'DISABLED_WRAPPER_EXECUTED'}catch {if($_.Exception.GetBaseException().Message -cne 'STAGE2_COORDINATOR_REJECTED'){throw}}
 $missing=New-PhaseAEvidenceVerifier @() $verdict '1' $true $true 'LIVE_OBSERVED'
 if(& $missing 'authorization' $null $verdict){throw 'MISSING_COORDINATOR_AUTHORIZED'}
 $global:CoordinatorWiringResults.Add($coord);return 'PROBE_COMPLETE'
}
for($i=0;$i -lt 2;$i++){$out=& "$PSScriptRoot/Invoke-PhaseA.ps1" -RequiredBase $base -OutputFile 'unused' -TestHooks @{Checkout=$checkout;AfterCheckout=$after};if($out.reason -cne 'PROBE_COMPLETE'){throw ('MANAGER_HOOK_FAILED_'+$out.reason)}}
if($global:CoordinatorWiringResults.Count -ne 2 -or [object]::ReferenceEquals($global:CoordinatorWiringResults[0],$global:CoordinatorWiringResults[1])){throw 'MANAGER_INSTANCE_REUSED'}
'PASS manager coordinator identity through Stage 2 and verifier; fresh per invocation'

