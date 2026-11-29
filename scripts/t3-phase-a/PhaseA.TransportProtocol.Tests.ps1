$ErrorActionPreference='Stop'
$protocol=Join-Path $PSScriptRoot 'PhaseA.TransportProtocol.cs'
if(-not (Test-Path -LiteralPath $protocol)){throw 'TRANSPORT_PROTOCOL_MISSING'}
Add-Type -Path @((Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs'),$protocol,(Join-Path $PSScriptRoot 'PhaseA.TransportProtocol.Tests.cs'))
[PhaseATransportProtocolTests]::Run()
