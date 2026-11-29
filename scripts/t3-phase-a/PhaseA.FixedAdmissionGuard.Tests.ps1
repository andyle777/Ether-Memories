$ErrorActionPreference='Stop'
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.FixedTransport.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
Add-Type -Path $sources
. "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
$q=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=[Guid]::NewGuid().ToString('N');attempt=[Guid]::NewGuid().ToString('N');operation='CONTROLLED_WAIT';budgetMs=500;role='SYNTHETIC';source='SYNTHETIC'})
if([PhaseASyntheticAdmissionFixture]::Claim($q.Experiment,$q.Attempt) -cne 'CLAIM_RECORDED_SYNTHETIC_ONLY'){throw 'TEST_CLAIM_NOT_ESTABLISHED'}
$worker=[PhaseAFixedTransportFixture]::Create($false)
$control=[PhaseAIndependentControl]::new(5000)
$result=$control.RunFixedTransport($q,$worker)
if($result -cne 'WORKER_FAILED_UNRESOLVED' -or $worker.AdmissionStatus -cne 'ATTEMPT_CONSUMED' -or $worker.RequestStarted -or $worker.OwnerCreated){throw "DIRECT_DISPATCH_NOT_DENIED_$result"}
if(-not [PhaseAFixedTransportFixture]::DirectOwnerDenied($q)){throw 'DIRECT_OWNER_DISPATCH_NOT_DENIED'}
$directOwner=$null;$directCreateDenied=$false
try {$directOwner=[PhaseAEtlPipes]::CreateWithRequest(1024,1024)} catch [InvalidOperationException] {$directCreateDenied=($_.Exception.Message -match 'ADMISSION_AUTHORITY_UNAVAILABLE')}
finally {if($null -ne $directOwner){$directOwner.Dispose()}}
if(-not $directCreateDenied){throw 'DIRECT_CREATE_NOT_DENIED'}
$clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
$other=[PhaseAFixedTransportFixture]::Create($false)
$session=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$q;Worker=$other} $clock
$r=Invoke-PhaseAAggregateAttempt $session 500 100 NORMAL
if($r.reason -cne 'WORKER_FAILED_UNRESOLVED' -or $other.AdmissionStatus -cne 'ATTEMPT_CONSUMED' -or $r.classification -cne 'UNVERIFIED' -or $r.source -cne 'LOCAL_UNTRUSTED' -or $other.RequestStarted -or $other.OwnerCreated){throw "AGGREGATE_DISPATCH_NOT_DENIED_$($r.reason)"}
if((Invoke-PhaseAAggregateAttempt $session 500 100 NORMAL).reason -cne 'RESOURCE_UNRESOLVED'){throw 'RETRY_NOT_BLOCKED'}
'PASS consumed admission denies direct and aggregate request dispatch'
