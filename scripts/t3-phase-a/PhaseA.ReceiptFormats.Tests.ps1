param([switch]$Resource,[string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$missing=@('PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs') | Where-Object {!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $_))}
if($missing){foreach($name in $missing){"FAIL RECEIPT_FORMAT_COMPONENT_NOT_IMPLEMENTED: $name"};exit 1}
$paths=@('PhaseA.OperationProtocolV2.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.ReceiptFormats.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $paths -ErrorAction Stop
if($Resource){if([string]::IsNullOrWhiteSpace($EvidenceDirectory)){throw 'RESOURCE_EVIDENCE_DIRECTORY_REQUIRED'};[EtherMemories.PhaseA.R16C3B.ReceiptFormatsTests]::MeasureResources($EvidenceDirectory)}else{[EtherMemories.PhaseA.R16C3B.ReceiptFormatsTests]::Run()}
