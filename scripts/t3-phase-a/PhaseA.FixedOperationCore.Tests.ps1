$ErrorActionPreference='Stop'
$core=Join-Path $PSScriptRoot 'PhaseA.FixedOperationCore.cs'
if(!(Test-Path -LiteralPath $core)) { 'FAIL CORE_NOT_IMPLEMENTED: fixed ordinary-operation assertions require the missing core';exit 1 }
Add-Type -Path @($core,(Join-Path $PSScriptRoot 'PhaseA.FixedOperationCore.Tests.cs'))
[EtherMemories.PhaseA.R16A.CoreTests]::Run()
