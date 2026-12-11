param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'PhaseA.M7.DurableEvidence.Tests.ps1') -LoadOnly
$root=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($root)|Out-Null
[EtherMemories.PhaseA.M7.M7Tests]::SetEvidenceDirectory($root)
# Use only the existing data-formatting function; do not dot-source native Stage2.
$evidenceSource=Join-Path $PSScriptRoot 'PhaseA.Evidence.ps1';$stageSource=Join-Path $PSScriptRoot 'PhaseA.Stage2.ps1'
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($evidenceSource,[ref]$tokens,[ref]$errors)
$format=$ast.Find({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -ceq 'Get-PhaseAProcessTokenCanonical'},$true)
. ([scriptblock]::Create($format.Extent.Text))
# Copy only the existing partial-diagnostic data builder. No owner/native guards,
# coordinator publication, locator or producer status are executed by this fixture.
$source=[IO.File]::ReadAllText($stageSource);$start=$source.IndexOf("  `$copy=[ordered]@{classification='PARTIAL_PRE_DISPATCH_ACQUISITION_NOT_CORROBORATED'")
$end=$source.IndexOf('  if(-not $Coordinator.PublishOriginalEvidence',$start)
if($start -lt 0 -or $end -le $start){throw 'M7_STAGE2_DATA_BUILDER_ANCHOR'}
$builder=$source.Substring($start,$end-$start)
[IO.File]::WriteAllText((Join-Path $root 'untrusted-partial-data-builder.ps1'),$builder)
function New-UntrustedPartial([hashtable]$Record){. ([scriptblock]::Create($builder));return $snapshot}
$association=[EtherMemories.PhaseA.M7.M7Tests]::BeginUntrustedDiagnostic()
$token=@{pid=123;createdAt='2000-01-01T00:00:00Z';sid='S-1-5-21-1-2-3-1001';primary=$true;admin=$true;elevated=$false;standard=$false;tokenId='0000000000000001';authenticationId='0000000000000002';modifiedId='0000000000000003'}
$record=@{source='LIVE';experiment=$association[0];attempt=$association[1];role='standard';accountSid=$token.sid;launchAttempted=$true;launchResult='CREATED';launchError='WIN32_ACCESS_DENIED';inspectionAttempted=$true;inspectionResult='OBSERVED';contained=$true;pid=123;createdAt=$token.createdAt;launchTokenId=$token.tokenId;launchAuthenticationId=$token.authenticationId;launchModifiedId=$token.modifiedId;postTokenId=$token.tokenId;postAuthenticationId=$token.authenticationId;postModifiedId=$token.modifiedId;first=$token.Clone();second=$token.Clone();final=$token.Clone();lifecycle=@{executionWait='TIMEOUT';executionExitCode=17;operationFailure='STAGE2_TIMEOUT';child=@{firstWait='TIMEOUT';processClose='NOT_ATTEMPTED'}}}
$owner=@{launchFailure='PROCESS_OBSERVATION_FAILED'}
$complete=Get-PhaseAProcessTokenCanonical $record;$partial=New-UntrustedPartial $record
if([string]::IsNullOrEmpty($complete) -or [string]::IsNullOrEmpty($partial)){throw 'M7_EXISTING_DATA_FORMATTER_FAILED'}
$bad=$record.Clone();$bad.attempt='mismatched';$rejected=$false
try{[EtherMemories.PhaseA.M7.M7Tests]::AttachUntrustedDiagnostic($complete,$partial,$bad,$owner,$false)}catch{$rejected=$true}
if(!$rejected){throw 'M7_SUPPLIED_ASSOCIATION_ACCEPTED'}
[EtherMemories.PhaseA.M7.M7Tests]::AttachUntrustedDiagnosticWithFinal($complete,$partial,$record,$owner,$record.final.Clone())
# Mutations after attachment must not change the frozen pre-cleanup snapshot.
$record.first.admin=$false;$record.final.admin=$false
[EtherMemories.PhaseA.M7.M7Tests]::PublishUntrustedDiagnostic()
$record.cleanup='RESOURCE_FAILED';$record.lifecycle.child.processClose='FAILED';$record.lifecycle.child.processCloseError='WIN32_INVALID_HANDLE'
[EtherMemories.PhaseA.M7.M7Tests]::AttachUntrustedDiagnostic($null,$null,$record,$owner,$true)
$fixture=[EtherMemories.PhaseA.M7.M7Tests]::FinishUntrustedDiagnostic()
$info=New-Object Diagnostics.ProcessStartInfo;$info.FileName=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$info.Arguments='-NoProfile -ExecutionPolicy Bypass -File "'+(Join-Path $PSScriptRoot 'PhaseA.M7.RestartVerifier.ps1')+'" -ScopeRoot "'+$fixture[0]+'" -ExpectationName "'+$fixture[1]+'" -Pin "'+$fixture[2]+'"';$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$process=New-Object Diagnostics.Process;$process.StartInfo=$info;$watch=[Diagnostics.Stopwatch]::StartNew();$null=$process.Start();$childPid=$process.Id;$out=$process.StandardOutput.ReadToEndAsync();$err=$process.StandardError.ReadToEndAsync()
if(!$process.WaitForExit(30000)){throw 'M7_STAGE2_VERIFIER_PENDING_OWNERSHIP_UNRESOLVED'}
$code=$process.ExitCode;$stdout=$out.GetAwaiter().GetResult();$stderr=$err.GetAwaiter().GetResult();$watch.Stop();$process.Dispose()
[IO.File]::WriteAllText((Join-Path $root 'verifier.stdout.json'),$stdout);[IO.File]::WriteAllText((Join-Path $root 'verifier.stderr.txt'),$stderr)
$report=$stdout|ConvertFrom-Json
function Hash-Text([string]$Text){$hash=[Security.Cryptography.SHA256]::Create();try{return ([BitConverter]::ToString($hash.ComputeHash([Text.Encoding]::UTF8.GetBytes($Text)))).Replace('-','').ToLowerInvariant()}finally{$hash.Dispose()}}
if($code -ne 0 -or $childPid -eq $PID -or !$report.restartRecoveryVerified -or $report.productionSecurity -cne 'UNVERIFIED' -or $report.dispatchEligible -or $report.offlineAdverse -cne 'OFFLINE_TEST_FAIL'){throw ('M7_STAGE2_RESTART_FAILED: '+$stdout+' '+$stderr)}
if($report.stage2CanonicalSha256 -cne (Hash-Text $complete) -or $report.stage2PartialCanonicalSha256 -cne (Hash-Text $partial)){throw 'M7_OPAQUE_BYTES_CHANGED'}
if(!$report.originalStage2Snapshot.first.admin -or !$report.originalStage2FinalInspection.admin -or $report.originalStage2Snapshot.launchError -cne 'WIN32_ACCESS_DENIED' -or $report.originalStage2Snapshot.lifecycle.operationFailure -cne 'STAGE2_TIMEOUT' -or $report.originalStage2Snapshot.lifecycle.executionExitCode -cne '17' -or $report.originalStage2Snapshot.lifecycle.child.processClose -cne 'NOT_ATTEMPTED' -or $report.cleanupStage2Snapshot.lifecycle.child.processClose -cne 'FAILED' -or $report.cleanupStage2Snapshot.lifecycle.child.processCloseError -cne 'WIN32_INVALID_HANDLE'){throw 'M7_STAGE2_OBSERVATIONS_CHANGED'}
[IO.File]::WriteAllText((Join-Path $root 'STAGE2-RESULT.json'),(ConvertTo-Json -InputObject @{classification='COPIED_DATA_BUILDERS_AND_SUPPLIED_UNTRUSTED_RECORDS_NOT_NATIVE_OR_AUTHENTIC_PROVENANCE';parentPid=$PID;childPid=$childPid;elapsedMilliseconds=$watch.Elapsed.TotalMilliseconds;sourceHashes=@((Get-FileHash $evidenceSource).Hash,(Get-FileHash $stageSource).Hash);report=$report} -Depth 12))
Write-Output 'PASS existing Stage2 data builders -> owned untrusted attachment -> signed disk -> independent verifier; immutable adverse/partial/later facts; mismatched association rejected'
