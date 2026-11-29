$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs')
$helper=Join-Path $PSScriptRoot 'PhaseA.FixedTransportAttemptIds.ps1'
if(-not (Test-Path -LiteralPath $helper)){throw 'TEST_IDENTITY_HELPER_MISSING'}
. $helper
$set=New-PhaseAFixedTransportTestRequests
if($set.Count -ne 4){throw 'TEST_ATTEMPT_COUNT_INVALID'}
$keys=@($set | ForEach-Object { $_.Experiment+':'+$_.Attempt })
if(@($keys | Select-Object -Unique).Count -ne 4){throw 'TEST_ATTEMPT_IDENTITIES_COLLIDE'}
if(@($set.Experiment | Select-Object -Unique).Count -ne 1){throw 'TEST_EXPERIMENT_MISMATCH'}
if(@($set | Where-Object { $_.BudgetMs -ne 500 }).Count -ne 0){throw 'TEST_BUDGET_MISMATCH'}
'PASS independent synthetic test attempts have distinct identities'
