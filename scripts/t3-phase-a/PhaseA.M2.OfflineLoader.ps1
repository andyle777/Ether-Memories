function Initialize-PhaseAM2OfflineTypes {
 # Explicit disposable-only typeset. No caller path/image, runtime pin, release
 # configuration extension or authority bootstrap. Initialize in a fresh domain.
 $names=@('EtherPhaseAAtomic','PhaseAIndependentControl','PhaseACanonicalBinding','EtherMemories.PhaseA.R16A.FixedOperationCore','EtherMemories.PhaseA.R16B.WireRequest','EtherMemories.PhaseA.R16B.WireResult','EtherMemories.PhaseA.R16B.RequestDecoder','EtherMemories.PhaseA.R16B.ResultDecoder','EtherMemories.PhaseA.R16C1.OfflineCoreResultAdapter','EtherMemories.PhaseA.R16C2.AuthorityRecordParser','EtherMemories.PhaseA.R16C3A.OfflineClaimBodyCodec','EtherMemories.PhaseA.R16C3B.OfflineReceiptFormats','EtherMemories.PhaseA.M1.M1Request','EtherMemories.PhaseA.M1.M1Preparation','EtherMemories.PhaseA.M1.M1PrelaunchBinding','EtherMemories.PhaseA.M1.M1AuthorityLease','EtherMemories.PhaseA.M2.M2WorkerDescriptor','EtherMemories.PhaseA.M2.M2OfflineConfiguration','EtherMemories.PhaseA.M2.M2OfflineData','EtherMemories.PhaseA.M2.M2OfflineInvocation','EtherMemories.PhaseA.M2.M2BoundObservation','EtherMemories.PhaseA.M2.M2FixedWorker','EtherMemories.PhaseA.M2.M2OfflineCompositionMarker')
 $found=@{}
 foreach($name in $names){$matches=@([AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object {$_.GetType($name,$false,$false)} | Where-Object {$null -ne $_});if($matches.Count -gt 1){throw 'PHASEA_M2_TYPESET_INCOMPATIBLE'};if($matches.Count -eq 1){$found[$name]=$matches[0]}}
 if($found.Count -ne 0 -and $found.Count -ne $names.Count){throw 'PHASEA_M2_TYPESET_PARTIAL'}
 if($found.Count -eq 0){
  $files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
  try{Add-Type -Path $files -ErrorAction Stop}catch{throw "PHASEA_M2_COMPILATION_FAILED: $($_.Exception.Message)"}
  foreach($name in $names){$matches=@([AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object {$_.GetType($name,$false,$false)} | Where-Object {$null -ne $_});if($matches.Count -ne 1){throw 'PHASEA_M2_TYPESET_INCOMPATIBLE'};$found[$name]=$matches[0]}
 }
 $assembly=$found['PhaseAIndependentControl'].Assembly
 foreach($name in $names){if($found[$name].Assembly -ne $assembly){throw 'PHASEA_M2_TYPESET_INCOMPATIBLE'};if($name.StartsWith('EtherMemories.PhaseA.M2.') -and $found[$name].IsPublic){throw 'PHASEA_M2_TYPESET_INCOMPATIBLE'}}
 . (Join-Path $PSScriptRoot 'PhaseA.CanonicalLoader.ps1')
 Initialize-PhaseACanonicalTypes
 try{
  $flags=[Reflection.BindingFlags]'Static,NonPublic';$marker=$found['EtherMemories.PhaseA.M2.M2OfflineCompositionMarker']
  if($marker.GetField('Version',$flags).GetRawConstantValue() -cne 'phasea-m2-offline-v1'){throw 'marker'}
  $refs=@{ControllerType='PhaseAIndependentControl';WorkerType='EtherMemories.PhaseA.M2.M2FixedWorker';DescriptorType='EtherMemories.PhaseA.M2.M2WorkerDescriptor';InvocationType='EtherMemories.PhaseA.M2.M2OfflineInvocation';ObservationType='EtherMemories.PhaseA.M2.M2BoundObservation';M1BindingType='EtherMemories.PhaseA.M1.M1PrelaunchBinding'}
  foreach($property in $refs.Keys){if($marker.GetProperty($property,$flags).GetValue($null,$null) -ne $found[$refs[$property]]){throw 'reference'}}
  $controller=$found['PhaseAIndependentControl'];$instanceFlags=[Reflection.BindingFlags]'Instance,NonPublic'
  $contracts=@(
   @{name='OpenM2Offline';result='EtherMemories.PhaseA.M2.M2OfflineInvocation';args=@('EtherMemories.PhaseA.M1.M1PrelaunchBinding','EtherMemories.PhaseA.M1.M1Request','EtherMemories.PhaseA.M1.M1Preparation','System.String','EtherMemories.PhaseA.M2.M2OfflineConfiguration','EtherMemories.PhaseA.M2.M2OfflineData')},
   @{name='FeedM2Offline';result='System.Void';args=@('EtherMemories.PhaseA.M2.M2OfflineInvocation','System.Byte[]','System.Int32','System.Int32')},
   @{name='RunM2Offline';result='System.String';args=@('EtherMemories.PhaseA.M2.M2OfflineInvocation')},
   @{name='ReadM2Observation';result='EtherMemories.PhaseA.M2.M2BoundObservation';args=@('EtherMemories.PhaseA.M2.M2OfflineInvocation')},
   @{name='TakeM2ResultFrame';result='System.Byte[]';args=@('EtherMemories.PhaseA.M2.M2OfflineInvocation','EtherMemories.PhaseA.M2.M2BoundObservation')},
   @{name='VerifyM2OfflineResult';result='EtherMemories.PhaseA.R16B.WireResult';args=@('EtherMemories.PhaseA.M2.M2OfflineInvocation','EtherMemories.PhaseA.M2.M2BoundObservation','System.Byte[]')},
   @{name='ReconcileM2Offline';result='System.Boolean';args=@('EtherMemories.PhaseA.M2.M2OfflineInvocation','System.Int32')})
  foreach($contract in $contracts){$method=$controller.GetMethod($contract.name,$instanceFlags);if($null -eq $method -or $method.IsStatic -or $method.ReturnType.FullName -cne $contract.result){throw 'method'};$parameters=$method.GetParameters();if($parameters.Count -ne $contract.args.Count){throw 'parameters'};for($i=0;$i -lt $parameters.Count;$i++){if($parameters[$i].ParameterType.FullName -cne $contract.args[$i]){throw 'parameter'}}}
 }catch{throw 'PHASEA_M2_TYPESET_INCOMPATIBLE'}
 return $assembly
}
