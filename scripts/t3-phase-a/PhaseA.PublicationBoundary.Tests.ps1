$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs')
if(-not ([PhaseAIndependentControl].GetMethod('EligibleAtPublication'))){throw 'PUBLICATION_BOUNDARY_MISSING'}
if(-not [PhaseAIndependentControl]::EligibleAtPublication(8,9,10)){throw 'ON_TIME_REJECTED'}
if([PhaseAIndependentControl]::EligibleAtPublication(8,10,10)){throw 'DEADLINE_EQUALITY_ACCEPTED'}
if([PhaseAIndependentControl]::EligibleAtPublication(8,11,10)){throw 'LATE_PUBLICATION_ACCEPTED'}
if([PhaseAIndependentControl]::EligibleAtPublication(9,8,10)){throw 'BACKWARDS_CLOCK_ACCEPTED'}
'PASS publication boundary, equality, late and backwards checks'
