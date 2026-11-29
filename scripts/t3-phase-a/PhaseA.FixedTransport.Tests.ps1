$ErrorActionPreference='Stop'
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.FixedTransport.Tests.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
Add-Type -Path $sources
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
. "$PSScriptRoot/PhaseA.FixedTransportAttemptIds.ps1"
$requests=@(New-PhaseAFixedTransportTestRequests)
$q=$requests[0]
$worker=[PhaseAFixedTransportFixture]::Create($true)
$clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
$session=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$q;Worker=$worker} $clock
try {
 $result=Invoke-PhaseAAggregateAttempt $session 500 100 NORMAL
 if($result.classification -cne 'UNVERIFIED' -or $result.source -cne 'LOCAL_UNTRUSTED' -or $result.reason -cne 'TIMEOUT_UNRESOLVED'){throw 'FIXED_TIMEOUT_OR_CLASSIFICATION'}
 if(-not [PhaseAFixedTransportFixture]::Entered() -or [PhaseAFixedTransportFixture]::PairCount() -ne 3 -or -not $worker.RequestStarted -or -not $worker.ProcessResourceRetained){throw 'PRODUCTION_OWNER_CALL_PATH_NOT_REACHED'}
 if($result.dispatchTimestamp -le 0 -or $result.entryTimestamp -le 0 -or $result.decisionTimestamp -lt $result.entryTimestamp){throw 'TIMESTAMPS_MISSING'}
 if($worker.TryCloseRequest()){throw 'PENDING_REQUEST_RELEASED'}
 if((Invoke-PhaseAAggregateAttempt $session 500 100 NORMAL).reason -cne 'RESOURCE_UNRESOLVED'){throw 'RETRY_NOT_BLOCKED'}
} finally { [PhaseAFixedTransportFixture]::Release() }
if(-not $worker.WaitWriter(3000)){throw 'TEST_WRITER_STUCK'}
if($worker.RequestDecision -cne 'REQUEST_TIMED_OUT'){throw 'LATE_WRITE_PROMOTED'}
if(-not $worker.TryCloseRequest() -or $worker.RequestDecision -cne 'REQUEST_TIMED_OUT' -or $worker.WriterExitTimestamp -le 0){throw 'LATE_REQUEST_CLEANUP_INCORRECT'}
$other=[PhaseAFixedTransportFixture]::Create($false)
$otherSession=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$q;Worker=$other} $clock
$otherSession.adapter=[PhaseAFixedTransportAdapter]::new(5000,$q,$other)
$otherSession.boundAdapter=$otherSession.adapter
if((Invoke-PhaseAAggregateAttempt $otherSession 500 100 NORMAL).reason -cne 'ADAPTER_UNVERIFIED'){throw 'SUBSTITUTED_ADAPTER_ACCEPTED'}
$missingSession=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$q;Worker=$other} $clock
$missingSession.adapter=$null
if((Invoke-PhaseAAggregateAttempt $missingSession 500 100 NORMAL).reason -cne 'ADAPTER_UNVERIFIED'){throw 'MISSING_ADAPTER_ACCEPTED'}
$nativeSession=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$q;Worker=$other} $clock
$nativeSession.backend.NativeGate=$true
if((Invoke-PhaseAAggregateAttempt $nativeSession 500 100 NORMAL).reason -cne 'PROTOTYPE_INCIDENT_UNRESOLVED'){throw 'NATIVE_GATE_OPENED'}
$bad=@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='UNREVIEWED';budgetMs=500;role='SYNTHETIC';source='SYNTHETIC'}
try{$null=[PhaseAWorkerRequest]::Parse($bad);throw 'INVALID_OPERATION_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'INVALID_REQUEST'){throw}}
$live=@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=500;role='SYNTHETIC';source='LIVE'}
try{$null=[PhaseAWorkerRequest]::Parse($live);throw 'LIVE_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'INVALID_REQUEST'){throw}}
$frame=[PhaseATransportProtocol]::EncodeRequest($q)
$decoded=[PhaseAFixedWorkerInput]::Read([IO.MemoryStream]::new($frame))
if($decoded.Attempt -cne $q.Attempt){throw 'WORKER_FRAME_MISMATCH'}
foreach($kind in @('TRUNCATED','TRAILING','VERSION','OPERATION','IDENTIFIER')){
 $inputFrame=[byte[]]$frame.Clone()
 switch($kind){
  'TRUNCATED' {$inputFrame=$inputFrame[0..72]}
  'TRAILING' {$inputFrame=[byte[]]($inputFrame+1)}
  'VERSION' {$inputFrame[4]=2}
  'OPERATION' {$inputFrame[5]=2}
  'IDENTIFIER' {$inputFrame[6]=255}
 }
 $rejected=$false;try{$null=[PhaseAFixedWorkerInput]::Read([IO.MemoryStream]::new([byte[]]$inputFrame))}catch{$rejected=$true}
 if(-not $rejected){throw "WORKER_ACCEPTED_$kind"}
}
$closeWorker=[PhaseAFixedTransportFixture]::Create($false)
$closeSession=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$requests[1];Worker=$closeWorker} $clock
$closeResult=Invoke-PhaseAAggregateAttempt $closeSession 500 100 NORMAL
if($closeResult.classification -cne 'UNVERIFIED' -or -not $closeWorker.WaitWriter(3000)){throw 'CLOSE_CONTROL_NOT_READY'}
[PhaseAFixedTransportFixture]::FailRequestClose()
if($closeWorker.TryCloseRequest() -or $closeWorker.TryCloseRequest() -or $closeWorker.RequestEndpointStatus -cne 'FAILED_UNKNOWN' -or [PhaseAFixedTransportFixture]::RequestCloseCount() -ne 1){throw 'FAILED_CLOSE_HIDDEN'}
$partialWorker=[PhaseAFixedTransportFixture]::CreatePartialFailure()
$partialSession=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$requests[2];Worker=$partialWorker} $clock
$partialResult=Invoke-PhaseAAggregateAttempt $partialSession 500 100 NORMAL
if($partialResult.classification -cne 'UNVERIFIED' -or $partialResult.requestState -cne 'REQUEST_FAILED' -or -not $partialWorker.WaitWriter(3000)){throw 'PARTIAL_WRITE_PROMOTED'}
if(-not $partialWorker.TryCloseRequest()){throw 'PARTIAL_WRITER_CLOSE_UNCONFIRMED'}
$setupWorker=[PhaseAFixedTransportFixture]::CreateBlockedSetup()
$setupSession=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$requests[3];Worker=$setupWorker} $clock
try {
 $setupResult=Invoke-PhaseAAggregateAttempt $setupSession 500 100 NORMAL
 if($setupResult.reason -cne 'TIMEOUT_UNRESOLVED' -or -not [PhaseAFixedTransportFixture]::SetupEntered() -or -not $setupWorker.ProcessResourceRetained){throw 'BLOCKED_SETUP_NOT_RETAINED'}
} finally { [PhaseAFixedTransportFixture]::ReleaseSetup() }
$timer=[Diagnostics.Stopwatch]::StartNew();while($setupWorker.WorkerExitTimestamp -eq 0){if($timer.ElapsedMilliseconds -gt 3000){throw 'SETUP_WORKER_STUCK'};Start-Sleep -Milliseconds 10}
if($setupWorker.RequestStarted -or $setupWorker.RequestDecision -cne 'REQUEST_TIMED_OUT'){throw 'POST_TIMEOUT_SETUP_STARTED_WRITE'}
'PASS guarded aggregate, controller and request-owner path remains synthetic and retained'
