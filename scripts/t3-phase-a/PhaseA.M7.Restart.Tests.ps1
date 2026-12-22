param([string]$EvidenceDirectory,[string]$Case)
$ErrorActionPreference='Stop'
$verifier=Join-Path $PSScriptRoot 'PhaseA.M7.RestartVerifier.ps1'
if(!(Test-Path -LiteralPath $verifier)){throw 'M7_RED_FIXED_INDEPENDENT_RESTART_READER_MISSING'}
& (Join-Path $PSScriptRoot 'PhaseA.M7.DurableEvidence.Tests.ps1') -LoadOnly
if(!$EvidenceDirectory){throw 'M7_PRIVATE_EVIDENCE_DIRECTORY_REQUIRED'}
[EtherMemories.PhaseA.M7.M7Tests]::SetEvidenceDirectory($EvidenceDirectory)
$variants=@('success','adverse','partial','cleanup-partial','cleanup-exception','historical-reread','missing-inventory','stale-generation','substitution','tamper','truncated','oversize','missing-record','wrong-pin')
if($Case){if($Case -cnotin $variants){throw 'M7_UNKNOWN_RESTART_CASE'};$variants=@($Case)}
$records=New-Object 'Collections.Generic.List[object]'
foreach($variant in $variants){
 $fixture=[EtherMemories.PhaseA.M7.M7Tests]::PrepareRestart($variant)
 $info=New-Object Diagnostics.ProcessStartInfo
 $info.FileName=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
 $info.Arguments='-NoProfile -ExecutionPolicy Bypass -File "'+$verifier+'" -ScopeRoot "'+$fixture[0]+'" -ExpectationName "'+$fixture[1]+'" -Pin "'+$fixture[2]+'"'
 $info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
 $process=New-Object Diagnostics.Process;$process.StartInfo=$info;$watch=[Diagnostics.Stopwatch]::StartNew()
 if(!$process.Start()){throw 'M7_VERIFIER_PROCESS_START_FAILED'}
 $childPid=$process.Id;$output=$process.StandardOutput.ReadToEndAsync();$errors=$process.StandardError.ReadToEndAsync()
 if(!$process.WaitForExit(30000)){throw 'M7_VERIFIER_TIMEOUT_OWNERSHIP_UNRESOLVED'}
 $stdout=$output.GetAwaiter().GetResult();$stderr=$errors.GetAwaiter().GetResult();$watch.Stop();$code=$process.ExitCode;$process.Dispose()
 [IO.File]::WriteAllText((Join-Path $EvidenceDirectory ($variant+'.stdout.json')),$stdout)
 [IO.File]::WriteAllText((Join-Path $EvidenceDirectory ($variant+'.stderr.txt')),$stderr)
 $report=$stdout|ConvertFrom-Json -ErrorAction Stop
 $success=$variant -cin @('success','adverse','cleanup-exception','historical-reread')
 if($childPid -eq $PID -or $report.processId -ne $childPid -or $report.productionSecurity -cne 'UNVERIFIED' -or $report.dispatchEligible -ne $false){throw ('M7_RESTART_SCOPE_ERROR: '+$variant)}
 if($success){if($code -ne 0 -or !$report.restartRecoveryVerified){throw ('M7_RESTART_POSITIVE_FAILED: '+$variant+' '+$stderr)}}
 else{if($code -ne 2 -or $report.restartRecoveryVerified){throw ('M7_RESTART_NEGATIVE_ACCEPTED: '+$variant)}}
 if($variant -cin @('adverse','partial','cleanup-partial','cleanup-exception','historical-reread','tamper','truncated','oversize','missing-record') -and $report.offlineAdverse -cne 'OFFLINE_TEST_FAIL'){throw ('M7_RESTART_ADVERSE_FLOOR_LOST: '+$variant)}
 if($success -and $variant -cne 'historical-reread' -and !$report.modeledCleanupObserved){throw ('M7_RESTART_CLEANUP_OBSERVATION_MISSING: '+$variant)}
 if($variant -ceq 'cleanup-exception' -and !$report.cleanupExceptionObserved){throw 'M7_RESTART_CLEANUP_EXCEPTION_LOST'}
 [EtherMemories.PhaseA.M7.M7Tests]::VerifyRestartOriginals()
 $records.Add(@{case=$variant;exitCode=$code;parentProcessId=$PID;verifierProcessId=$childPid;elapsedMilliseconds=$watch.Elapsed.TotalMilliseconds;report=$report})
 Write-Output ('PASS independent-process '+$variant+' EXIT='+$code)
}
[IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'restart-results.json'),(ConvertTo-Json -InputObject $records.ToArray() -Depth 8))
Write-Output ('M7_RESTART_CASES='+$records.Count+' FAILURES=0')
