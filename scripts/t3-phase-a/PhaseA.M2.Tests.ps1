param([switch]$LoadOnly,[string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$missing=@('PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs') | Where-Object {!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $_))}
if($missing){foreach($name in $missing){"FAIL M2_COMPONENT_NOT_IMPLEMENTED: $name"};exit 1}
$names=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M2.Tests.cs')
Add-Type -Path ($names | ForEach-Object {Join-Path $PSScriptRoot $_})
if($EvidenceDirectory){[EtherMemories.PhaseA.M2.M2Tests]::SetEvidenceDirectory($EvidenceDirectory)}
if(!$LoadOnly){[EtherMemories.PhaseA.M2.M2Tests]::Run()}
