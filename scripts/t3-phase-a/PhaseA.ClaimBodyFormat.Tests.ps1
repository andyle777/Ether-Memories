$ErrorActionPreference='Stop'
if(!(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.ClaimBodyFormat.cs'))){'FAIL CLAIM_BODY_FORMAT_COMPONENT_NOT_IMPLEMENTED';exit 1}
$paths=@('PhaseA.OperationProtocolV2.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ClaimBodyFormat.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $paths -ErrorAction Stop
[EtherMemories.PhaseA.R16C3A.ClaimBodyFormatTests]::Run()
