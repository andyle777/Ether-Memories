$ErrorActionPreference='Stop'
$components=@('PhaseA.InstallationAuthorityRecord.cs','PhaseA.OfflineContextState.cs')
$missing=@($components | Where-Object {!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $_))})
if($missing.Count -gt 0){foreach($name in $missing){"FAIL APPROVED_OFFLINE_COMPONENT_NOT_IMPLEMENTED: $name"};exit 1}
$paths=@('PhaseA.OperationProtocolV2.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.OfflineContextState.cs','PhaseA.AuthorityContext.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $paths -ErrorAction Stop
[EtherMemories.PhaseA.R16C2.AuthorityContextTests]::Run()
