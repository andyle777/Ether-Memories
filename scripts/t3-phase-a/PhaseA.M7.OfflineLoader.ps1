function Initialize-PhaseAM7OfflineTypes {
 $ErrorActionPreference='Stop'
 $names=@('EtherMemories.PhaseA.M7.M7OfflineSigningLease','EtherMemories.PhaseA.M7.M7OfflineSnapshot','EtherMemories.PhaseA.M7.M7OfflineRecoveryExpectation','EtherMemories.PhaseA.M7.M7HistoricalView','EtherMemories.PhaseA.M7.M7DurableEvidence','EtherMemories.PhaseA.M7.M7Stage2Capture','EtherMemories.PhaseA.M7.M7OfflinePublication','EtherMemories.PhaseA.M7.M7OfflineReader','EtherMemories.PhaseA.M7.M7IOView','EtherMemories.PhaseA.M7.M7IOState','EtherMemories.PhaseA.M7.M7OfflineFault','EtherMemories.PhaseA.M7.M7RecoveryFailure','EtherMemories.PhaseA.M3.M3EvidenceWork')
 $found=@{}
 foreach($name in $names){$types=@([AppDomain]::CurrentDomain.GetAssemblies()|ForEach-Object {$_.GetType($name,$false,$false)}|Where-Object {$null -ne $_});if($types.Count -gt 1){throw 'PHASEA_M7_TYPESET_INCOMPATIBLE'};if($types.Count -eq 1){$found[$name]=$types[0]}}
 if($found.Count -ne 0 -and $found.Count -ne $names.Count){throw 'PHASEA_M7_TYPESET_PARTIAL'}
 if($found.Count -eq 0){
  if($null -ne ('PhaseAIndependentControl' -as [type])){throw 'PHASEA_M7_TYPESET_PARTIAL'}
  $files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs','PhaseA.M3.ResourceComposition.cs','PhaseA.M4.CoreOrigin.cs','PhaseA.M4.FixtureAttachment.cs','PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M6.ContextLifecycle.cs','PhaseA.M7.DurableEvidence.cs','PhaseA.M7.OfflinePublication.cs')|ForEach-Object {Join-Path $PSScriptRoot $_}
  Add-Type -Path $files -ErrorAction Stop
  foreach($name in $names){$types=@([AppDomain]::CurrentDomain.GetAssemblies()|ForEach-Object {$_.GetType($name,$false,$false)}|Where-Object {$null -ne $_});if($types.Count -ne 1){throw 'PHASEA_M7_TYPESET_INCOMPATIBLE'};$found[$name]=$types[0]}
 }
 $assembly=$found[$names[0]].Assembly
 foreach($name in $names){$type=$found[$name];if($type.Assembly -ne $assembly -or $type.IsPublic -or (!$type.IsSealed -and !$type.IsEnum)){throw 'PHASEA_M7_TYPESET_INCOMPATIBLE'}}
 . (Join-Path $PSScriptRoot 'PhaseA.M6.OfflineLoader.ps1')
 if((Initialize-PhaseAM6OfflineTypes) -ne $assembly){throw 'PHASEA_M7_TYPESET_INCOMPATIBLE'}
 $static=[Reflection.BindingFlags]'NonPublic,Static';$instance=[Reflection.BindingFlags]'NonPublic,Instance'
 $format=$found['EtherMemories.PhaseA.M7.M7DurableEvidence']
 if($format.GetField('MaximumBytes',$static).GetRawConstantValue() -ne 1048576 -or $format.GetField('MaximumPayload',$static).GetRawConstantValue() -ne 1048167){throw 'PHASEA_M7_TYPESET_INCOMPATIBLE'}
 $reader=$found['EtherMemories.PhaseA.M7.M7OfflineReader'].GetMethod('Read',$static)
 if($null -eq $reader -or $reader.ReturnType -ne $found['EtherMemories.PhaseA.M7.M7HistoricalView'] -or $reader.GetParameters().Count -ne 3 -or @($reader.GetParameters()|Where-Object {$_.ParameterType -ne [string]}).Count -ne 0){throw 'PHASEA_M7_TYPESET_INCOMPATIBLE'}
 foreach($name in @('DispatchEligible','ProductionSecurity')){if($null -eq $found['EtherMemories.PhaseA.M7.M7HistoricalView'].GetField($name,$instance)){throw 'PHASEA_M7_TYPESET_INCOMPATIBLE'}}
 return $assembly
}
