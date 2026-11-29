$ErrorActionPreference='Stop'
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $sources
$r=[PhaseASyntheticAdmissionFixture]::PermitProbe()
if($r -cne 'PERMIT_PROBE_PASS'){throw "PERMIT_PROBE_FAILED_$r"}
'PASS admitted synthetic permit drives guarded factory and writer; substitution rejected'
