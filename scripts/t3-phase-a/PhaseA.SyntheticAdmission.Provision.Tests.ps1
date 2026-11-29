$ErrorActionPreference='Stop'
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $sources
$result=[PhaseASyntheticAdmissionFixture]::Provision()
if($result -cne 'SYNTHETIC_STORE_PROVISIONED'){throw "SYNTHETIC_PROVISION_FAILED_$result"}
$result
