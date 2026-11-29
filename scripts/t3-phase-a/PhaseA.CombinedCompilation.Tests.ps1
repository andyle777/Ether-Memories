$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.CanonicalLoader.ps1"
Initialize-PhaseACanonicalTypes
if([PhaseACanonicalBinding]::LauncherType -ne [EtherPhaseAAtomic] -or [PhaseACanonicalBinding]::ControllerType -ne [PhaseAIndependentControl]){throw 'COMBINED_TYPES_MISSING'}
'PASS canonical atomic and controller sources compile together in a fresh PowerShell process'
