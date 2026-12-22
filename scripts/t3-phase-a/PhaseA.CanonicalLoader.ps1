function Initialize-PhaseACanonicalTypes {
 $names=@('EtherPhaseAAtomic','PhaseAEtlPipes','PhaseAHandleCloseResult','PhaseAHandleCloseState','IPhaseAPipeOperations','PhaseARequestWriter','PhaseAIndependentControl','IPhaseAControlledWorker','IPhaseARetainedTransportWorker','IPhaseAControllerDecisionReceiver','IPhaseAControllerEntryReceiver','PhaseAWorkerRequest','PhaseASyntheticWorker','PhaseAAggregateSyntheticAdapter','PhaseATransportProtocol','PhaseAResponseDecoder','PhaseASyntheticOwnership','PhaseASyntheticProcessResource','PhaseAOwnedSyntheticWorker','PhaseAOwnedSyntheticAdapter','PhaseAFixedAdmission','PhaseASyntheticAdmissionStore','PhaseAAggregateBinding','PhaseAFixedWorkerInput','PhaseAFixedTransportWorker','PhaseAFixedTransportAdapter','PhaseACanonicalBinding')
 $found=@{}
 foreach($name in $names) {
  $matches=@([AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object { $_.GetType($name,$false,$false) } | Where-Object { $null -ne $_ })
  if($matches.Count -gt 1){throw 'PHASEA_TYPESET_INCOMPATIBLE'}
  if($matches.Count -eq 1){$found[$name]=$matches[0]}
 }
 if($found.Count -ne 0 -and $found.Count -ne $names.Count){throw 'PHASEA_TYPESET_PARTIAL'}
 if($found.Count -eq 0) {
  $paths=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
  try { Add-Type -Path $paths -ErrorAction Stop } catch { throw "PHASEA_COMPILATION_FAILED: $($_.Exception.Message)" }
  foreach($name in $names){$matches=@([AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object { $_.GetType($name,$false,$false) } | Where-Object { $null -ne $_ });if($matches.Count -ne 1){throw 'PHASEA_TYPESET_INCOMPATIBLE'};$found[$name]=$matches[0]}
 }
 $assembly=$found['EtherPhaseAAtomic'].Assembly
 foreach($name in $names){if($found[$name].Assembly -ne $assembly){throw 'PHASEA_TYPESET_INCOMPATIBLE'}}
 try {
  if([PhaseACanonicalBinding]::Version -cne 'phase-a-canonical-v3' -or [PhaseACanonicalBinding]::LauncherType -ne $found['EtherPhaseAAtomic'] -or [PhaseACanonicalBinding]::ControllerType -ne $found['PhaseAIndependentControl'] -or [PhaseACanonicalBinding]::RequestWriterType -ne $found['PhaseARequestWriter'] -or [PhaseACanonicalBinding]::FixedTransportType -ne $found['PhaseAFixedTransportAdapter']){throw 'invalid'}
  $status=$found['PhaseAFixedTransportAdapter'].GetProperty('AdmissionStatus')
  if($null -eq $status -or $status.PropertyType -ne [string] -or $null -eq $status.GetGetMethod() -or $status.GetGetMethod().IsStatic){throw 'invalid'}
  $process=$found['PhaseAFixedTransportAdapter'].GetProperty('IsProcessBacked')
  if($null -eq $process -or $process.PropertyType -ne [bool] -or $null -eq $process.GetGetMethod() -or $process.GetGetMethod().IsStatic){throw 'invalid'}
  foreach($property in @('DeadlineTimestamp','DeadlineUncertaintyTicks','WorkerCompletionTimestamp','ReconciliationTimestamp')){
   $observation=$found['PhaseAFixedTransportAdapter'].GetProperty($property)
   if($null -eq $observation -or $observation.PropertyType -ne [long] -or $null -eq $observation.GetGetMethod() -or $observation.GetGetMethod().IsStatic){throw 'invalid'}
  }
 } catch { throw 'PHASEA_TYPESET_INCOMPATIBLE' }
}
