$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.CanonicalLoader.ps1"
Initialize-PhaseACanonicalTypes
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
$req=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=('3'*32);attempt=('4'*32);operation='CONTROLLED_WAIT';budgetMs=200;role='SYNTHETIC';source='SYNTHETIC'})
$worker=New-Object PhaseASyntheticWorker
$clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
$s=New-PhaseAAggregateSession 5000 @{ExecutionMode='INDEPENDENT_SYNTHETIC';Request=$req;Worker=$worker} $clock
$script:called=$false
$fake=New-Object psobject -Property @{AttemptBudgetMs=200;WorkerStarted=$false}
$fake | Add-Member ScriptMethod Run { $script:called=$true; 'TIMEOUT_UNRESOLVED' }
$s.adapter=$fake
$r=Invoke-PhaseAAggregateAttempt $s 200 100 NORMAL
if($script:called){throw 'ARBITRARY_ADAPTER_INVOKED'}
if($r.reason -cne 'ADAPTER_UNVERIFIED'){throw 'TAMPER_NOT_REJECTED'}
Write-Host 'PASS substituted adapter rejected before invocation'
$native=New-PhaseAAggregateSession 5000 @{NativeGate=$true} $clock
$blocked=Invoke-PhaseAAggregateAttempt $native 200 100 NORMAL
if($blocked.reason -cne 'PROTOTYPE_INCIDENT_UNRESOLVED'){throw 'NATIVE_GATE_OPENED'}
$bad=@{ExecutionMode='UNKNOWN';Request=$req;Worker=$worker}
$rejected=$false
try { $null=New-PhaseAAggregateSession 5000 $bad $clock } catch { $rejected=$true }
if(-not $rejected){throw 'UNKNOWN_MODE_ACCEPTED'}
Write-Host 'PASS native gate closed and unknown execution mode rejected'
$s2=New-PhaseAAggregateSession 5000 @{ExecutionMode='INDEPENDENT_SYNTHETIC';Request=$req;Worker=$worker} $clock
$s2.adapter=$null
$s2.backend.Start={ $script:called=$true }
$script:called=$false
$r2=Invoke-PhaseAAggregateAttempt $s2 200 100 NORMAL
if($script:called){throw 'MISSING_ADAPTER_FELL_BACK_TO_CALLBACK'}
if($r2.reason -cne 'ADAPTER_UNVERIFIED'){throw 'MISSING_ADAPTER_NOT_REJECTED'}
Write-Host 'PASS missing adapter rejects synchronous fallback'
