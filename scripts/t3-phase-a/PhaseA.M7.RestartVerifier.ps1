param([Parameter(Mandatory=$true)][string]$ScopeRoot,[Parameter(Mandatory=$true)][string]$ExpectationName,[Parameter(Mandatory=$true)][string]$Pin)
# Fixed public-only historical test entry. No producer, private-key input,
# command/executable selection, context construction or admission/dispatch API.
$ErrorActionPreference='Stop'
$report=[ordered]@{classification='OFFLINE_INDEPENDENT_VERIFIER_PROCESS_NOT_PRODUCTION';processId=$PID;restartRecoveryVerified=$false;signatureVerified=$false;productionSecurity='UNVERIFIED';dispatchEligible=$false;offlineAdverse='UNVERIFIED';modeledCleanupObserved=$null;cleanupExceptionObserved=$null;originalWriteCountKnown=$null;observedReturnedWriteBytes=$null;originalReadDigestObserved=$null;originalMappedFramePresent=$null;error=$null}
try {
 . (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
 $assembly=Initialize-PhaseAM7OfflineTypes
 $static=[Reflection.BindingFlags]'NonPublic,Static';$instance=[Reflection.BindingFlags]'NonPublic,Instance'
 $reader=$assembly.GetType('EtherMemories.PhaseA.M7.M7OfflineReader',$true,$false)
 $view=$reader.GetMethod('Read',$static).Invoke($null,@($ScopeRoot,$ExpectationName,$Pin))
 $type=$view.GetType()
 foreach($pair in @(@('signatureVerified','SignatureVerified'),@('dispatchEligible','DispatchEligible'),@('productionSecurity','ProductionSecurity'),@('offlineAdverse','OfflineAdverse'),@('modeledCleanupObserved','CleanupVerified'))){$report[$pair[0]]=$type.GetField($pair[1],$instance).GetValue($view)}
 $value=$type.GetField('Payload',$instance).GetValue($view)
 $get=@($value.GetType().GetMethods($instance)|Where-Object {$_.Name -ceq 'Get' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType -eq [string]})[0]
 $cleanup=$get.Invoke($value,@('cleanup'));$exception=$get.Invoke($cleanup,@('exceptionObserved'))
 if($exception.GetType().GetField('Kind',$instance).GetValue($exception).ToString() -ceq 'Bool'){$report.cleanupExceptionObserved=$exception.GetType().GetMethod('AsBool',$instance).Invoke($exception,@())}
 $original=$type.GetField('OriginalPayload',$instance).GetValue($view)
 if($null -ne $original){
  # Diagnostic projections only: a supplied LIVE label is never provenance.
  $originalObservations=$get.Invoke($original,@('observations'))
  foreach($name in @('stage2Canonical','stage2PartialCanonical')){
   $blob=$get.Invoke($originalObservations,@($name))
   if($blob.GetType().GetField('Kind',$instance).GetValue($blob).ToString() -cne 'Null'){
    $bytes=[Convert]::FromBase64String($blob.GetType().GetMethod('AsString',$instance).Invoke($blob,@()))
    $hash=[Security.Cryptography.SHA256]::Create();try{$report[$name+'Sha256']=([BitConverter]::ToString($hash.ComputeHash($bytes))).Replace('-','').ToLowerInvariant()}finally{$hash.Dispose()}
   }
  }
  foreach($pair in @(@('originalStage2Snapshot',$originalObservations,'stage2Snapshot'),@('originalStage2FinalInspection',$originalObservations,'stage2FinalInspection'),@('cleanupStage2Snapshot',$cleanup,'stage2Snapshot'))){
   $projection=$get.Invoke($pair[1],@($pair[2]));$canonical=$assembly.GetType('EtherMemories.PhaseA.R16C3B.ReceiptCanonicalJson',$true,$false)
   $encoded=$canonical.GetMethod('Encode',$static).Invoke($null,@($projection));$report[$pair[0]]=[Text.Encoding]::UTF8.GetString($encoded)|ConvertFrom-Json
  }
  $observations=$get.Invoke($original,@('observations'));$operation=$get.Invoke($observations,@('originalOperation'))
  if($operation.GetType().GetField('Kind',$instance).GetValue($operation).ToString() -ceq 'Object'){
   $stages=$get.Invoke($operation,@('stages'));$bool=$stages.GetType().GetMethod('AsBool',$instance)
   $invoked=$bool.Invoke($get.Invoke($stages,@('writeInvoked')),@());$returned=$bool.Invoke($get.Invoke($stages,@('writeReturned')),@())
   if($invoked){$report.originalWriteCountKnown=$returned;if($returned){$report.observedReturnedWriteBytes=$get.Invoke($stages,@('bytesWritten')).GetType().GetMethod('AsString',$instance).Invoke($get.Invoke($stages,@('bytesWritten')),@())}}
   $report.originalReadDigestObserved=$bool.Invoke($get.Invoke($stages,@('readDigestReturned')),@())
   $mapped=$get.Invoke($operation,@('mappedFrame'));$report.originalMappedFramePresent=($mapped.GetType().GetField('Kind',$instance).GetValue($mapped).ToString() -cne 'Null')
  }
 }
 if(!$report.signatureVerified -or $report.dispatchEligible -or $report.productionSecurity -cne 'UNVERIFIED'){throw 'M7_RESTART_SCOPE_INVALID'}
 $report.restartRecoveryVerified=$true
 [Console]::Out.WriteLine((ConvertTo-Json -InputObject $report -Compress -Depth 5));exit 0
} catch {
 $current=$_.Exception
 while($null -ne $current){if($current.GetType().FullName -ceq 'EtherMemories.PhaseA.M7.M7RecoveryFailure'){$report.offlineAdverse=$current.GetType().GetField('OfflineAdverse',[Reflection.BindingFlags]'NonPublic,Instance').GetValue($current)};$current=$current.InnerException}
 $report.error=$_.Exception.GetBaseException().Message
 [Console]::Out.WriteLine((ConvertTo-Json -InputObject $report -Compress -Depth 5));exit 2
}
