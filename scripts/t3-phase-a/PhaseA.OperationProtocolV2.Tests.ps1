$ErrorActionPreference='Stop'
$codec=Join-Path $PSScriptRoot 'PhaseA.OperationProtocolV2.cs'
if(!(Test-Path -LiteralPath $codec)) {
 'FAIL V2_CODEC_NOT_IMPLEMENTED: approved wire round-trip and rejection assertions require the missing codec'
 exit 1
}
$paths=@('PhaseA.OperationProtocolV2.cs','PhaseA.OperationProtocolV2.Tests.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $paths -ErrorAction Stop
[EtherMemories.PhaseA.R16B.ProtocolV2Tests]::Run()
