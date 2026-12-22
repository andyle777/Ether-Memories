$ErrorActionPreference='Stop'
$files=@('PhaseA.M8.WindowsAccess.Tests.cs')
if(Test-Path (Join-Path $PSScriptRoot 'PhaseA.M8.WindowsAccess.cs')){$files+='PhaseA.M8.WindowsAccess.cs'}
Add-Type -Path @($files | ForEach-Object {Join-Path $PSScriptRoot $_})
[M8WindowsAccessTests]::Run()
