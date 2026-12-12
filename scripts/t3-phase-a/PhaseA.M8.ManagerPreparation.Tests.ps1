$ErrorActionPreference='Stop'
$loader=Get-Content -Raw (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
$files=@([regex]::Matches($loader,"'([^']+\.cs)'")|ForEach-Object {Join-Path $PSScriptRoot $_.Groups[1].Value})
$files+=Join-Path $PSScriptRoot 'PhaseA.M8.ManagerPreparation.Tests.cs'
if(Test-Path (Join-Path $PSScriptRoot 'PhaseA.M8.ManagerPreparation.cs')){$files+=Join-Path $PSScriptRoot 'PhaseA.M8.ManagerPreparation.cs'}
Add-Type -Path $files
[M8ManagerPreparationTests]::Run()
