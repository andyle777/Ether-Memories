$ErrorActionPreference='Stop'
$names=@('PhaseA.ReceiptCanonicalJson.cs','PhaseA.OperationProtocolV2.cs','PhaseA.M8.AuthorizationHandoff.cs','PhaseA.M8.AuthorizationHandoff.Tests.cs')
Add-Type -Path @($names | ForEach-Object {Join-Path $PSScriptRoot $_})
[EtherMemories.PhaseA.M8.AuthorizationHandoffTests]::Run()
