function Initialize-PhaseAEvidenceCoordinatorType {
 $matches=@([AppDomain]::CurrentDomain.GetAssemblies()|ForEach-Object {$_.GetType('PhaseAEvidenceCoordinator',$false,$false)}|Where-Object {$null -ne $_})
 if($matches.Count -gt 1){throw 'PHASEA_EVIDENCE_COORDINATOR_TYPE_INCOMPATIBLE'}
 if($matches.Count -eq 0){Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.EvidenceCoordinator.cs') -ErrorAction Stop;$matches=@('PhaseAEvidenceCoordinator' -as [type])}
 $type=$matches[0]
 if($null -eq $type -or -not $type.IsSealed -or $type.GetField('MaximumSnapshotBytes').GetRawConstantValue() -ne 1048576){throw 'PHASEA_EVIDENCE_COORDINATOR_TYPE_INCOMPATIBLE'}
 foreach($name in @('BindOriginalSource','PublishOriginalEvidence','ReadOriginalEvidence','IsPending')){if($null -eq $type.GetMethod($name)){throw 'PHASEA_EVIDENCE_COORDINATOR_TYPE_INCOMPATIBLE'}}
}
