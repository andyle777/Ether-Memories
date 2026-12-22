param([string]$Mode='all')
$ErrorActionPreference='Stop'
if($Mode -eq 'all') {
 foreach($item in @('fresh','repeat','aggregate','wrappers','reverse','partial','partial-support','partial-internal','partial-admission','incompatible','stale-admission')) {
  & "$PSHOME/powershell.exe" -NoProfile -NonInteractive -File $PSCommandPath -Mode $item
  if($LASTEXITCODE -ne 0){throw "LOADER_TEST_FAILED:$item"}
 }
 'PASS canonical loader cases'; return
}
$loader=Join-Path $PSScriptRoot 'PhaseA.CanonicalLoader.ps1'
switch($Mode) {
 'stale-admission' {
  $stale=Join-Path ([IO.Path]::GetTempPath()) ('phasea-stale-'+[guid]::NewGuid().ToString('N')+'.cs')
  $assemblySources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.CanonicalBinding.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
  $body=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'PhaseA.FixedTransport.cs'))
  $getter='public string AdmissionStatus{get{return worker.AdmissionStatus;}}'
  if(!$body.Contains($getter)){throw 'STALE_FIXTURE_ANCHOR_MISSING'}
  try {
   [IO.File]::WriteAllText($stale,$body.Replace($getter,''))
   Add-Type -Path @($assemblySources+$stale)
   . $loader
   try {Initialize-PhaseACanonicalTypes;throw 'ACCEPTED_STALE_ADMISSION_ASSEMBLY'}
   catch {if($_.Exception.Message -cne 'PHASEA_TYPESET_INCOMPATIBLE'){throw}}
   'PASS stale admission type set rejected'
  } finally {if([IO.File]::Exists($stale)){[IO.File]::Delete($stale)}}
  return
 }
 'partial' { Add-Type -TypeDefinition 'public class EtherPhaseAAtomic {}'; . $loader; try { Initialize-PhaseACanonicalTypes; throw 'ACCEPTED_PARTIAL' } catch { if($_.Exception.Message -notmatch 'PHASEA_TYPESET_PARTIAL'){throw} }; return }
 'partial-support' { Add-Type -TypeDefinition 'public class PhaseAWorkerRequest {}'; . $loader; try { Initialize-PhaseACanonicalTypes; throw 'ACCEPTED_PARTIAL' } catch { if($_.Exception.Message -notmatch 'PHASEA_TYPESET_PARTIAL'){throw} }; return }
 'partial-internal' { Add-Type -TypeDefinition 'internal class PhaseARequestWriter {} public class InternalFixtureMarker {}'; . $loader; try { Initialize-PhaseACanonicalTypes; throw 'ACCEPTED_PARTIAL' } catch { if($_.Exception.Message -notmatch 'PHASEA_TYPESET_PARTIAL'){throw} }; return }
 'partial-admission' { Add-Type -TypeDefinition 'internal class PhaseASyntheticAdmissionStore {} public class AdmissionFixtureMarker {}'; . $loader; try { Initialize-PhaseACanonicalTypes; throw 'ACCEPTED_PARTIAL' } catch { if($_.Exception.Message -notmatch 'PHASEA_TYPESET_PARTIAL'){throw} }; return }
 'incompatible' { Add-Type -TypeDefinition 'public class EtherPhaseAAtomic {} public class PhaseAEtlPipes {} public class PhaseAHandleCloseResult {} public class PhaseAHandleCloseState {} internal interface IPhaseAPipeOperations {} internal class PhaseARequestWriter {} internal interface IPhaseARetainedTransportWorker {} internal interface IPhaseAControllerDecisionReceiver {} internal interface IPhaseAControllerEntryReceiver {} internal class PhaseAFixedAdmission {} internal class PhaseASyntheticAdmissionStore {} public class PhaseAIndependentControl {} public interface IPhaseAControlledWorker {} public class PhaseAWorkerRequest {} public class PhaseASyntheticWorker {} public class PhaseAAggregateSyntheticAdapter {} public class PhaseATransportProtocol {} public class PhaseAResponseDecoder {} public class PhaseASyntheticOwnership {} public class PhaseASyntheticProcessResource {} public class PhaseAOwnedSyntheticWorker {} public class PhaseAOwnedSyntheticAdapter {} public class PhaseAAggregateBinding {} public class PhaseAFixedWorkerInput {} public class PhaseAFixedTransportWorker {} public class PhaseAFixedTransportAdapter {} public class PhaseACanonicalBinding {}'; . $loader; try { Initialize-PhaseACanonicalTypes; throw 'ACCEPTED_INCOMPATIBLE' } catch { if($_.Exception.Message -notmatch 'PHASEA_TYPESET_INCOMPATIBLE'){throw} }; return }
 'reverse' { . "$PSScriptRoot/PhaseA.EtlSupervisor.ps1"; . "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"; 'PASS reverse'; return }
}
. $loader
Initialize-PhaseACanonicalTypes
if([PhaseACanonicalBinding]::LauncherType -ne [EtherPhaseAAtomic] -or [PhaseACanonicalBinding]::ControllerType -ne [PhaseAIndependentControl]){throw 'REFERENCE_MISMATCH'}
if($Mode -eq 'repeat'){. $loader; Initialize-PhaseACanonicalTypes}
if($Mode -eq 'aggregate'){. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"}
if($Mode -eq 'wrappers'){. "$PSScriptRoot/PhaseA.Atomic.ps1"; . "$PSScriptRoot/PhaseA.EtlSupervisor.ps1"}
"PASS $Mode"
