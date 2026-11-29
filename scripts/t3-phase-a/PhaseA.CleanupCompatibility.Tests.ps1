$ErrorActionPreference='Stop'
# Run the original cleanup/evidence controls without weakening any assertion.
. "$PSScriptRoot/PhaseA.FixtureCleanup.Tests.ps1"
function Need-R16A($value,$message){if(!$value){throw $message}}
$f=New-TestFixture
try {
 $e=Run-TestCleanup $f 'NOOP'
 Need-R16A ($e.fixtureCleanup.expected.Count -eq 11) 'EXTENDED_CLEANUP_LIST_MISSING'
 foreach($shape in @('EXTENDED','LEGACY')) {
  $copy=$e.Clone();$copy.fixtureCleanup=$e.fixtureCleanup.Clone()
  if($shape -ceq 'LEGACY'){$copy.fixtureCleanup.expected=@($copy.fixtureCleanup.expected | Where-Object {$_ -cne 'control/original.bin.renamed'})}
  $v=New-PhaseAManagerVerdictInput ('1'*40) '123'
  Add-PhaseAFixtureCleanupEvidence $v $copy 'SIMULATED_PASS' $journal.ToArray()
  Need-R16A ($v.cases.fixtureCleanup.state -ceq 'FAIL') ("COMPATIBILITY_RECHECK_FAILED_$shape")
  "PASS exact $shape cleanup record rechecks retained-resource failure"
 }
 foreach($bad in @('OUTSIDE','DUPLICATE','ORDER')) {
  $copy=$e.Clone();$copy.fixtureCleanup=$e.fixtureCleanup.Clone();$copy.fixtureCleanup.expected=@($e.fixtureCleanup.expected)
  switch($bad){'OUTSIDE' {$copy.fixtureCleanup.expected[10]='../outside'} 'DUPLICATE' {$copy.fixtureCleanup.expected[10]='control/original.bin'} 'ORDER' {$a=$copy.fixtureCleanup.expected[9];$copy.fixtureCleanup.expected[9]=$copy.fixtureCleanup.expected[10];$copy.fixtureCleanup.expected[10]=$a}}
  $v=New-PhaseAManagerVerdictInput ('1'*40) '123';Add-PhaseAFixtureCleanupEvidence $v $copy 'SIMULATED_PASS' $journal.ToArray()
  Need-R16A ($v.cases.fixtureCleanup.state -ceq 'NOT_RUN') ("NONEXACT_CLEANUP_LIST_ACCEPTED_$bad")
  "PASS nonexact cleanup list rejected $bad"
 }
 [IO.File]::Move($f.controlFile,($f.controlFile+'.renamed'))
 $renamed=Run-TestCleanup $f 'NOOP';$v=New-PhaseAManagerVerdictInput ('1'*40) '123';Add-PhaseAFixtureCleanupEvidence $v $renamed 'SIMULATED_PASS' $journal.ToArray()
 Need-R16A ($v.cases.fixtureCleanup.state -ceq 'FAIL') 'RENAMED_SURVIVOR_LOST'
 $renamed.fixtureCleanup.expected=@($renamed.fixtureCleanup.expected | Where-Object {$_ -cne 'control/original.bin.renamed'})
 $v=New-PhaseAManagerVerdictInput ('1'*40) '123';Add-PhaseAFixtureCleanupEvidence $v $renamed 'SIMULATED_PASS' $journal.ToArray()
 Need-R16A ($v.cases.fixtureCleanup.state -ceq 'NOT_RUN') 'LEGACY_RECORD_ACCEPTED_UNLISTED_RENAME'
 'PASS fixed renamed survivor retained; legacy list cannot claim new-path observations'
} finally {Remove-PhaseAFixture $f}
