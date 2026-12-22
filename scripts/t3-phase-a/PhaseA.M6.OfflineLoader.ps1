function Initialize-PhaseAM6OfflineTypes {
 $names=@('EtherPhaseAAtomic','PhaseAIndependentControl','PhaseACanonicalBinding','EtherMemories.PhaseA.R16A.FixedOperationCore','EtherMemories.PhaseA.R16B.WireRequest','EtherMemories.PhaseA.R16B.WireResult','EtherMemories.PhaseA.R16B.RequestDecoder','EtherMemories.PhaseA.R16B.ResultDecoder','EtherMemories.PhaseA.R16C1.OfflineCoreResultAdapter','EtherMemories.PhaseA.R16C2.AuthorityRecordParser','EtherMemories.PhaseA.R16C3A.OfflineClaimBodyCodec','EtherMemories.PhaseA.R16C3B.OfflineReceiptFormats','EtherMemories.PhaseA.M1.M1Request','EtherMemories.PhaseA.M1.M1Preparation','EtherMemories.PhaseA.M1.M1PrelaunchBinding','EtherMemories.PhaseA.M1.M1AuthorityLease','EtherMemories.PhaseA.M2.M2WorkerDescriptor','EtherMemories.PhaseA.M2.M2OfflineConfiguration','EtherMemories.PhaseA.M2.M2OfflineData','EtherMemories.PhaseA.M2.M2OfflineInvocation','EtherMemories.PhaseA.M2.M2BoundObservation','EtherMemories.PhaseA.M2.M2FixedWorker','EtherMemories.PhaseA.M2.M2OfflineCompositionMarker','EtherMemories.PhaseA.M3.M3Composition','EtherMemories.PhaseA.M3.M3OfflineAccounting','EtherMemories.PhaseA.M3.M3ReceiptTicket','EtherMemories.PhaseA.M3.M3CopyLease','EtherMemories.PhaseA.M3.M3ParseLease','EtherMemories.PhaseA.M3.M3OfflineBackend','EtherMemories.PhaseA.M3.M3OfflineCompositionMarker','EtherMemories.PhaseA.M4.M4Attachment','EtherMemories.PhaseA.M4.M4AssociationView','EtherMemories.PhaseA.M4.M4Origin','EtherMemories.PhaseA.M4.M4Snapshot','EtherMemories.PhaseA.M4.M4DirectoryObservation','EtherMemories.PhaseA.M4.M4FileObservation','EtherMemories.PhaseA.M4.M4Filesystem','EtherMemories.PhaseA.M4.M4OfflineCompositionMarker','PhaseAEvidenceCoordinator','EtherMemories.PhaseA.M5.M5OriginalBinding','EtherMemories.PhaseA.M5.M5EvidenceView','EtherMemories.PhaseA.M6.M6OfflineContext','EtherMemories.PhaseA.M6.M6ConsumedResult','EtherMemories.PhaseA.M6.M6LifecycleView','EtherMemories.PhaseA.M6.M6OfflineCompositionMarker')
 $found=@{}
 foreach($name in $names){$matches=@([AppDomain]::CurrentDomain.GetAssemblies()|ForEach-Object {$_.GetType($name,$false,$false)}|Where-Object {$null -ne $_});if($matches.Count -gt 1){throw 'PHASEA_M6_TYPESET_INCOMPATIBLE'};if($matches.Count -eq 1){$found[$name]=$matches[0]}}
 if($found.Count -ne 0 -and $found.Count -ne $names.Count){throw 'PHASEA_M6_TYPESET_PARTIAL'}
 if($found.Count -eq 0){
  $files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs','PhaseA.M3.ResourceComposition.cs','PhaseA.M4.CoreOrigin.cs','PhaseA.M4.FixtureAttachment.cs','PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M6.ContextLifecycle.cs')|ForEach-Object {Join-Path $PSScriptRoot $_}
  Add-Type -Path $files -ErrorAction Stop
  foreach($name in $names){$matches=@([AppDomain]::CurrentDomain.GetAssemblies()|ForEach-Object {$_.GetType($name,$false,$false)}|Where-Object {$null -ne $_});if($matches.Count -ne 1){throw 'PHASEA_M6_TYPESET_INCOMPATIBLE'};$found[$name]=$matches[0]}
 }
 $assembly=$found['PhaseAIndependentControl'].Assembly
 foreach($name in $names){if($found[$name].Assembly -ne $assembly -or ($name.StartsWith('EtherMemories.PhaseA.M6.') -and $found[$name].IsPublic)){throw 'PHASEA_M6_TYPESET_INCOMPATIBLE'}}
 . (Join-Path $PSScriptRoot 'PhaseA.M4.OfflineLoader.ps1')
 if((Initialize-PhaseAM4OfflineTypes) -ne $assembly){throw 'PHASEA_M6_TYPESET_INCOMPATIBLE'}
 . (Join-Path $PSScriptRoot 'PhaseA.EvidenceCoordinatorLoader.ps1');Initialize-PhaseAEvidenceCoordinatorType
 try{
  $flags=[Reflection.BindingFlags]'Static,NonPublic';$marker=$found['EtherMemories.PhaseA.M6.M6OfflineCompositionMarker']
  if($marker.GetField('Version',$flags).GetRawConstantValue() -cne 'phasea-m6-offline-v1' -or $marker.GetProperty('ControllerType',$flags).GetValue($null,$null) -ne $found['PhaseAIndependentControl'] -or $marker.GetProperty('ContextType',$flags).GetValue($null,$null) -ne $found['EtherMemories.PhaseA.M6.M6OfflineContext']){throw 'marker'}
  $instance=[Reflection.BindingFlags]'Instance,NonPublic';$controller=$found['PhaseAIndependentControl']
  $contracts=@(
   @{name='OpenM6Offline';result='EtherMemories.PhaseA.M6.M6OfflineContext';args=@('EtherMemories.PhaseA.M5.M5OriginalBinding')},
   @{name='FeedM6Offline';result='System.Void';args=@('EtherMemories.PhaseA.M6.M6OfflineContext','System.Byte[]','System.Int32','System.Int32')},
   @{name='DispatchM6Offline';result='System.String';args=@('EtherMemories.PhaseA.M6.M6OfflineContext')},
   @{name='ConsumeM6Offline';result='EtherMemories.PhaseA.M6.M6ConsumedResult';args=@('EtherMemories.PhaseA.M6.M6OfflineContext','EtherMemories.PhaseA.M2.M2BoundObservation','System.Byte[]')},
   @{name='ReconcileM6Offline';result='System.Boolean';args=@('EtherMemories.PhaseA.M6.M6OfflineContext','System.Int32')},
   @{name='ReadM6Offline';result='EtherMemories.PhaseA.M6.M6LifecycleView';args=@('EtherMemories.PhaseA.M6.M6OfflineContext')})
  foreach($contract in $contracts){$method=$controller.GetMethod($contract.name,$instance);if($null -eq $method -or $method.ReturnType.FullName -cne $contract.result){throw 'method'};$parameters=$method.GetParameters();if($parameters.Count -ne $contract.args.Count){throw 'parameters'};for($i=0;$i -lt $parameters.Count;$i++){if($parameters[$i].ParameterType.FullName -cne $contract.args[$i]){throw 'parameter'}}}
 }catch{throw 'PHASEA_M6_TYPESET_INCOMPATIBLE'}
 return $assembly
}
