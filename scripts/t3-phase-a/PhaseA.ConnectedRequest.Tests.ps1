$ErrorActionPreference='Stop'
$files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.CanonicalBinding.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.ConnectedRequest.Tests.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
Add-Type -Path $files
[PhaseAConnectedRequestTests]::Run()
