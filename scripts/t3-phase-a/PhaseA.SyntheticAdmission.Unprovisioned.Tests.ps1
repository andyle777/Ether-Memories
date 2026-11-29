$ErrorActionPreference='Stop'
$root=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'EtherMemories\T3\FIX_005\Admission-Test'
if(Test-Path -LiteralPath $root){throw 'TEST_REQUIRES_UNPROVISIONED_STORE'}
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $sources
if([PhaseASyntheticAdmissionFixture]::ProbeUnprovisioned() -cne 'STORE_NOT_PROVISIONED'){throw 'MISSING_STORE_NOT_REJECTED'}
if([PhaseASyntheticAdmissionFixture]::ProductionStatus() -cne 'AUTHORITY_NOT_PROVISIONED'){throw 'PRODUCTION_AUTHORITY_NOT_REJECTED'}
'PASS missing synthetic store and production authority fail closed'
