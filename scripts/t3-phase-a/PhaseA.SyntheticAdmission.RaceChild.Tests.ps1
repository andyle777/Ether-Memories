param([string]$Experiment,[string]$Attempt,[string]$Ready,[string]$Start)
$ErrorActionPreference='Stop'
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $sources
$readyEvent=[Threading.EventWaitHandle]::OpenExisting($Ready)
$startEvent=[Threading.EventWaitHandle]::OpenExisting($Start)
try { $null=$readyEvent.Set(); if(-not $startEvent.WaitOne(30000)){throw 'RACE_START_TIMEOUT'}; [PhaseASyntheticAdmissionFixture]::Claim($Experiment,$Attempt) }
finally {$readyEvent.Dispose();$startEvent.Dispose()}
