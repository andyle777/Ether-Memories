$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs')
if(-not [PhaseAIndependentControl].GetMethod('BoundedAttemptDeadline')){throw 'STARTUP_BUDGET_BOUNDARY_MISSING'}
if([PhaseAIndependentControl]::BoundedAttemptDeadline(10,5,100) -ne 15){throw 'ATTEMPT_DEADLINE_RESET'}
if([PhaseAIndependentControl]::BoundedAttemptDeadline(10,100,50) -ne 50){throw 'AGGREGATE_DEADLINE_EXTENDED'}
if([PhaseAIndependentControl]::BoundedAttemptDeadline(50,1,50) -ne 50){throw 'EXPIRED_AGGREGATE_ACCEPTED'}
if([PhaseAIndependentControl]::BoundedAttemptDeadline(([long]::MaxValue-5),100,[long]::MaxValue) -ne [long]::MaxValue){throw 'OVERFLOW'}
'PASS deadline uses reservation time, aggregate cap and overflow-safe arithmetic'
