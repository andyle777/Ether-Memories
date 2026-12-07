param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$evidence=[IO.Path]::GetFullPath($EvidenceDirectory)
New-Item -ItemType Directory -Path $evidence -ErrorAction Stop | Out-Null
& (Join-Path $PSScriptRoot 'PhaseA.M1.Tests.ps1') -LoadOnly
$fixtureId=[EtherMemories.PhaseA.M1.M1Tests]::NewProcessFixture()
$experiment='b'*32;$attempt='c'*32
$runner=Join-Path $PSScriptRoot 'PhaseA.M1.Tests.ps1'
$gate=Join-Path $evidence 'race-start.barrier'
$children=@()
for($i=0;$i -lt 8;$i++){
 $stdout=Join-Path $evidence "race-$i.stdout.txt";$stderr=Join-Path $evidence "race-$i.stderr.txt";$ready=Join-Path $evidence "race-$i.ready"
 $arguments=@('-NoProfile','-File',('"'+$runner+'"'),'-Child','-FixtureId',$fixtureId,'-Experiment',$experiment,'-Attempt',$attempt,'-GatePath',('"'+$gate+'"'),'-ReadyPath',('"'+$ready+'"'))
 $process=Start-Process -FilePath powershell.exe -ArgumentList $arguments -PassThru -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr
 $null=$process.Handle
 $children+=@{process=$process;stdout=$stdout;stderr=$stderr;ready=$ready}
}
$watch=[Diagnostics.Stopwatch]::StartNew()
while(@($children | Where-Object {!(Test-Path -LiteralPath $_.ready)}).Count -gt 0){if($watch.ElapsedMilliseconds -gt 60000){throw 'CROSS_PROCESS_COMPILATION_BARRIER_TIMEOUT'};Start-Sleep -Milliseconds 50}
[IO.File]::WriteAllText($gate,'START')
$statuses=@()
foreach($child in $children){if(!$child.process.WaitForExit(30000)){throw 'CROSS_PROCESS_CHILD_TIMEOUT'};$child.process.WaitForExit();if($null -eq $child.process.ExitCode -or $child.process.ExitCode -ne 0){throw "CROSS_PROCESS_CHILD_FAILED: exit=$($child.process.ExitCode) $($child.stderr)"};$output=Get-Content -LiteralPath $child.stdout -Raw;$status=[regex]::Match($output,'M1_CHILD_STATUS=([^\r\n]+)').Groups[1].Value;$statuses+=$status;$child.process.Dispose()}
if(@($statuses | Where-Object {$_ -eq 'CONSUMED_OFFLINE_PRELAUNCH_ONLY'}).Count -ne 1){throw 'RACE_DID_NOT_CONSUME_EXACTLY_ONCE'}
if(@($statuses | Where-Object {$_ -eq 'ATTEMPT_CONSUMED'}).Count -ne 7){throw ('RACE_LOSER_STATUS_UNEXPECTED: '+($statuses -join ','))}
$root=Join-Path ([IO.Path]::Combine([IO.Path]::GetTempPath(),'EtherM1-Offline',$fixtureId)) 'Admission'
$claim=Join-Path $root 'claim-314d9c53a6a2e913839ad854377630890941138b6805e7fd1ec452fb58e4d500.v1'
if(@(Get-ChildItem -LiteralPath $root -Filter 'claim-*.v1').Count -ne 1 -or !(Test-Path -LiteralPath $claim)){throw 'RACE_NAMESPACE_OR_COUNT_CHANGED'}
$original=[IO.File]::ReadAllBytes($claim)
$metadata=Join-Path $root 'installation.id'
function Invoke-RestartProbe([string]$name,[string]$expected){
 $stdout=Join-Path $evidence ($name+'.stdout.txt');$stderr=Join-Path $evidence ($name+'.stderr.txt')
 $process=Start-Process -FilePath powershell.exe -ArgumentList @('-NoProfile','-File',('"'+$runner+'"'),'-Child','-FixtureId',$fixtureId,'-Experiment',$experiment,'-Attempt',$attempt) -PassThru -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr
 $null=$process.Handle
 if(!$process.WaitForExit(30000)){throw 'RESTART_CHILD_TIMEOUT'};$process.WaitForExit();if($null -eq $process.ExitCode -or $process.ExitCode -ne 0){throw "RESTART_CHILD_FAILED: exit=$($process.ExitCode) $stderr"};$process.Dispose()
 if((Get-Content -LiteralPath $stdout -Raw) -notmatch ('M1_CHILD_STATUS='+[regex]::Escape($expected))){throw "RESTART_STATUS_UNEXPECTED: $name"}
}
Invoke-RestartProbe 'restart-replay' 'ATTEMPT_CONSUMED'
[IO.File]::WriteAllBytes($metadata,[Text.Encoding]::ASCII.GetBytes(('e'*32)+"`n"))
Invoke-RestartProbe 'substituted-B' 'INSTALLATION_IDENTITY_MISMATCH'
if(@(Get-ChildItem -LiteralPath $root -Filter 'claim-*.v1').Count -ne 1){throw 'SUBSTITUTION_CREATED_CLAIM'}
[IO.File]::WriteAllBytes($metadata,[Text.Encoding]::ASCII.GetBytes(('a'*32)+"`n"))
Invoke-RestartProbe 'restored-A' 'ATTEMPT_CONSUMED'
if([Convert]::ToBase64String($original) -ne [Convert]::ToBase64String([IO.File]::ReadAllBytes($claim))){throw 'CONSUMED_BYTES_CHANGED'}
$result=@{classification='OFFLINE_REAL_NTFS_CROSS_PROCESS_ONLY';fixtureId=$fixtureId;children=8;successfulConsumptions=1;raceStatuses=$statuses;restartReplay='ATTEMPT_CONSUMED';substitution='INSTALLATION_IDENTITY_MISMATCH_BEFORE_ANOTHER_CLAIM';restoration='ATTEMPT_CONSUMED';claimBytesUnchanged=$true;claims=1;workerOperationLaunches=0;productionAuthorization=$false}
$result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $evidence 'CROSS-PROCESS-RESULTS.json') -Encoding UTF8
'PASS 8-process create-once race; restart/replay; A/B/A; exact unchanged consumed bytes; zero operation launches'
