$ErrorActionPreference='Stop'
$adapter=Join-Path $PSScriptRoot 'PhaseA.CoreObservationAdapter.cs'
if(!(Test-Path -LiteralPath $adapter)) {
 Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.FixedOperationCore.cs') -ErrorAction Stop
 $core=[EtherMemories.PhaseA.R16A.FixedOperationCore]::CreateDisposable()
 try {
  $observed=$core.Execute('READ_PROTECTED_AUTHORIZED')
  if($observed.Observed -cne 'ALLOWED' -or $observed.BytesRead -le 0){throw 'BASELINE_DISPOSABLE_READ_FAILED'}
  if($null -eq $observed.GetType().GetProperty('Stages')){
   'FAIL CORE_STAGE_OBSERVATIONS_MISSING: actual disposable Read/count exists; individual returned-stage facts unavailable'
  }
  'FAIL OFFLINE_OBSERVATION_ADAPTER_NOT_IMPLEMENTED'
 } finally {$core.Dispose()}
 exit 1
}
$paths=@('PhaseA.FixedOperationCore.cs','PhaseA.OperationProtocolV2.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.CoreObservation.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $paths -ErrorAction Stop
[EtherMemories.PhaseA.R16C1.CoreObservationTests]::Run()
