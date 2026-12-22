$ErrorActionPreference='Stop'
$loader=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
$names=@([regex]::Matches($loader,"'([^']+\.cs)'") | ForEach-Object {$_.Groups[1].Value} | Where-Object {$_ -notlike 'PhaseA.M7.*'})
$names+=@('PhaseA.FixedWorker.cs','PhaseA.M2.Tests.cs','PhaseA.M3.Tests.cs','PhaseA.M4.Tests.cs','PhaseA.M5.Integration.Tests.cs','PhaseA.M6.Tests.cs','PhaseA.FixedWorker.Tests.cs')
Add-Type -Path @($names | ForEach-Object {Join-Path $PSScriptRoot $_})
[EtherMemories.PhaseA.WA.FixedWorkerTests]::Run()
