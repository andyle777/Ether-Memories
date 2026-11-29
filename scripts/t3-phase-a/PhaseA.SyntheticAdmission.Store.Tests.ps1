$ErrorActionPreference='Stop'
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $sources
$experiment=[Guid]::NewGuid().ToString('N');$attempt=[Guid]::NewGuid().ToString('N')
$first=[PhaseASyntheticAdmissionFixture]::Claim($experiment,$attempt)
if($first -cne 'CLAIM_RECORDED_SYNTHETIC_ONLY'){throw "FIRST_CLAIM_FAILED_$first"}
$again=[PhaseASyntheticAdmissionFixture]::Claim($experiment,$attempt)
if($again -cne 'ATTEMPT_CONSUMED'){throw "DUPLICATE_NOT_REJECTED_$again"}
$other=[PhaseASyntheticAdmissionFixture]::Claim($experiment,[Guid]::NewGuid().ToString('N'))
if($other -cne 'CLAIM_RECORDED_SYNTHETIC_ONLY'){throw "DISTINCT_CLAIM_FAILED_$other"}
'PASS persisted synthetic claim rejects duplicate and distinguishes a new attempt'
