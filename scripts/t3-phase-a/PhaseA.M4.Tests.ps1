param([switch]$LoadOnly,[string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs','PhaseA.M3.ResourceComposition.cs','PhaseA.M4.CoreOrigin.cs','PhaseA.M4.FixtureAttachment.cs','PhaseA.M2.Tests.cs','PhaseA.M3.Tests.cs','PhaseA.M4.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
foreach($file in $files){if(!(Test-Path -LiteralPath $file)){throw ('M4_COMPONENT_MISSING: '+[IO.Path]::GetFileName($file))}}
Add-Type -Path $files -ErrorAction Stop
if($LoadOnly){return}
if($EvidenceDirectory){[EtherMemories.PhaseA.M4.M4Tests]::SetEvidenceDirectory($EvidenceDirectory)}
if([EtherMemories.PhaseA.M4.M4Tests]::Run() -ne 0){throw 'M4_TEST_FAILURE'}
