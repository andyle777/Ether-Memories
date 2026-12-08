param([switch]$LoadOnly,[switch]$MeasureResources,[string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs','PhaseA.M3.ResourceComposition.cs','PhaseA.M2.Tests.cs','PhaseA.M3.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
foreach($file in $files){if(!(Test-Path -LiteralPath $file)){throw ('M3_COMPONENT_MISSING: '+[IO.Path]::GetFileName($file))}}
if($MeasureResources){$files+=Join-Path $PSScriptRoot 'PhaseA.ReceiptFormats.Tests.cs'}
Add-Type -Path $files -ErrorAction Stop
if($LoadOnly){return}
if($MeasureResources){[EtherMemories.PhaseA.M3.M3Tests]::MeasureResources($EvidenceDirectory);return}
if($EvidenceDirectory){[EtherMemories.PhaseA.M3.M3Tests]::SetEvidenceDirectory($EvidenceDirectory)}
if([EtherMemories.PhaseA.M3.M3Tests]::Run() -ne 0){throw 'M3_TEST_FAILURE'}
