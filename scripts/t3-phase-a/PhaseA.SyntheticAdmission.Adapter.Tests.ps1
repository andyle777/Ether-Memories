$ErrorActionPreference='Stop'
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.FixedTransport.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $sources
$experiment=[Guid]::NewGuid().ToString('N');$attempt=[Guid]::NewGuid().ToString('N')
$q=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=$experiment;attempt=$attempt;operation='CONTROLLED_WAIT';budgetMs=1000;role='SYNTHETIC';source='SYNTHETIC'})
$first=[PhaseAFixedTransportFixture]::Create($true);$control=[PhaseAIndependentControl]::new(5000)
try {
 $result=$control.RunFixedTransport($q,$first)
 if($result -cne 'TIMEOUT_UNRESOLVED' -or -not $first.RequestStarted -or -not $first.OwnershipRetained){throw "FIRST_NOT_ESTABLISHED_$result"}
 $same=[PhaseASyntheticAdmissionFixture]::FastWorker()
 if($control.RunFixedTransport($q,$same) -cne 'ATTEMPT_REPLAY' -or $same.RequestStarted){throw 'SAME_CONTROLLER_REPLAY'}
 $otherControl=[PhaseAIndependentControl]::new(5000);$other=[PhaseASyntheticAdmissionFixture]::FastWorker()
 if($otherControl.RunFixedTransport($q,$other) -cne 'WORKER_FAILED_UNRESOLVED' -or $other.AdmissionStatus -cne 'ATTEMPT_CONSUMED' -or $other.RequestStarted){throw "NEW_CONTROLLER_REPLAY_$($other.AdmissionStatus)"}
} finally {[PhaseAFixedTransportFixture]::Release()}
if(-not $first.WaitWriter(3000) -or $first.RequestDecision -cne 'REQUEST_TIMED_OUT'){throw 'LATE_COMPLETION_PROMOTED'}
'PASS same and new controllers reject retained attempt; late completion remains timed out'
