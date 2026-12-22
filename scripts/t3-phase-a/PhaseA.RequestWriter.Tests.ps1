$ErrorActionPreference='Stop'
$files=@('PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.RequestChannel.cs','PhaseA.RequestWriter.Tests.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
Add-Type -Path $files
[PhaseARequestWriterTests]::Run()
