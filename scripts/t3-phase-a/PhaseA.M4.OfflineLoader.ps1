function Initialize-PhaseAM4OfflineTypes {
 $names=@('EtherPhaseAAtomic','PhaseAIndependentControl','PhaseACanonicalBinding','EtherMemories.PhaseA.R16A.FixedOperationCore','EtherMemories.PhaseA.R16B.WireRequest','EtherMemories.PhaseA.R16B.WireResult','EtherMemories.PhaseA.R16B.RequestDecoder','EtherMemories.PhaseA.R16B.ResultDecoder','EtherMemories.PhaseA.R16C1.OfflineCoreResultAdapter','EtherMemories.PhaseA.R16C2.AuthorityRecordParser','EtherMemories.PhaseA.R16C3A.OfflineClaimBodyCodec','EtherMemories.PhaseA.R16C3B.OfflineReceiptFormats','EtherMemories.PhaseA.M1.M1Request','EtherMemories.PhaseA.M1.M1Preparation','EtherMemories.PhaseA.M1.M1PrelaunchBinding','EtherMemories.PhaseA.M1.M1AuthorityLease','EtherMemories.PhaseA.M2.M2WorkerDescriptor','EtherMemories.PhaseA.M2.M2OfflineConfiguration','EtherMemories.PhaseA.M2.M2OfflineData','EtherMemories.PhaseA.M2.M2OfflineInvocation','EtherMemories.PhaseA.M2.M2BoundObservation','EtherMemories.PhaseA.M2.M2FixedWorker','EtherMemories.PhaseA.M2.M2OfflineCompositionMarker','EtherMemories.PhaseA.M3.M3Composition','EtherMemories.PhaseA.M3.M3OfflineAccounting','EtherMemories.PhaseA.M3.M3ReceiptTicket','EtherMemories.PhaseA.M3.M3CopyLease','EtherMemories.PhaseA.M3.M3ParseLease','EtherMemories.PhaseA.M3.M3OfflineBackend','EtherMemories.PhaseA.M3.M3OfflineCompositionMarker','EtherMemories.PhaseA.M4.M4Attachment','EtherMemories.PhaseA.M4.M4AssociationView','EtherMemories.PhaseA.M4.M4Origin','EtherMemories.PhaseA.M4.M4Snapshot','EtherMemories.PhaseA.M4.M4DirectoryObservation','EtherMemories.PhaseA.M4.M4FileObservation','EtherMemories.PhaseA.M4.M4Filesystem','EtherMemories.PhaseA.M4.M4OfflineCompositionMarker')
 $found=@{}
 foreach($name in $names){$matches=@([AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object {$_.GetType($name,$false,$false)} | Where-Object {$null -ne $_});if($matches.Count -gt 1){throw 'PHASEA_M4_TYPESET_INCOMPATIBLE'};if($matches.Count -eq 1){$found[$name]=$matches[0]}}
 if($found.Count -ne 0 -and $found.Count -ne $names.Count){throw 'PHASEA_M4_TYPESET_PARTIAL'}
 if($found.Count -eq 0){
  $files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs','PhaseA.M3.ResourceComposition.cs','PhaseA.M4.CoreOrigin.cs','PhaseA.M4.FixtureAttachment.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
  try{Add-Type -Path $files -ErrorAction Stop}catch{throw "PHASEA_M4_COMPILATION_FAILED: $($_.Exception.Message)"}
  foreach($name in $names){$matches=@([AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object {$_.GetType($name,$false,$false)} | Where-Object {$null -ne $_});if($matches.Count -ne 1){throw 'PHASEA_M4_TYPESET_INCOMPATIBLE'};$found[$name]=$matches[0]}
 }
 $assembly=$found['PhaseAIndependentControl'].Assembly
 foreach($name in $names){if($found[$name].Assembly -ne $assembly){throw 'PHASEA_M4_TYPESET_INCOMPATIBLE'};if($name.StartsWith('EtherMemories.PhaseA.M4.') -and $found[$name].IsPublic){throw 'PHASEA_M4_TYPESET_INCOMPATIBLE'}}
 . (Join-Path $PSScriptRoot 'PhaseA.M3.OfflineLoader.ps1')
 $canonical=Initialize-PhaseAM3OfflineTypes
 if($canonical -ne $assembly){throw 'PHASEA_M4_TYPESET_INCOMPATIBLE'}
 try{
  $flags=[Reflection.BindingFlags]'Static,NonPublic';$marker=$found['EtherMemories.PhaseA.M4.M4OfflineCompositionMarker']
  if($marker.GetField('Version',$flags).GetRawConstantValue() -cne 'phasea-m4-offline-v1'){throw 'marker'}
  $refs=@{ControllerType='PhaseAIndependentControl';AttachmentType='EtherMemories.PhaseA.M4.M4Attachment';M3CompositionType='EtherMemories.PhaseA.M3.M3Composition'}
  foreach($property in $refs.Keys){if($marker.GetProperty($property,$flags).GetValue($null,$null) -ne $found[$refs[$property]]){throw 'reference'}}
  $instance=[Reflection.BindingFlags]'Instance,NonPublic';$controller=$found['PhaseAIndependentControl']
  $contracts=@(
   @{name='AttachM4Offline';result='EtherMemories.PhaseA.M4.M4Attachment';args=@('EtherMemories.PhaseA.M3.M3Composition','EtherMemories.PhaseA.R16C3B.OfflineReceipt')},
   @{name='ReadM4Offline';result='EtherMemories.PhaseA.M4.M4AssociationView';args=@('EtherMemories.PhaseA.M4.M4Attachment')},
   @{name='VerifyM4Offline';result='EtherMemories.PhaseA.M4.M4Snapshot';args=@('EtherMemories.PhaseA.M4.M4Attachment')})
  foreach($contract in $contracts){$method=$controller.GetMethod($contract.name,$instance);if($null -eq $method -or $method.IsStatic -or $method.ReturnType.FullName -cne $contract.result){throw 'method'};$parameters=$method.GetParameters();if($parameters.Count -ne $contract.args.Count){throw 'parameters'};for($i=0;$i -lt $parameters.Count;$i++){if($parameters[$i].ParameterType.FullName -cne $contract.args[$i]){throw 'parameter'}}}
 }catch{throw 'PHASEA_M4_TYPESET_INCOMPATIBLE'}
 return $assembly
}
