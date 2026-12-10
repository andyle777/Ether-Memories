param([Parameter(Mandatory=$true)][string]$EvidenceDirectory,[ValidateSet('UnknownWrite','CancelFreeze')][string]$Mode='UnknownWrite')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($root)|Out-Null
$copy=Join-Path $root 'source-copy';[IO.Directory]::CreateDirectory($copy)|Out-Null
$base=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M4.Tests.ps1')
$names=@([regex]::Matches($base,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})+@('PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M5.Integration.Tests.cs','PhaseA.M6.ContextLifecycle.cs','PhaseA.M6.Tests.cs','PhaseA.M7.DurableEvidence.cs','PhaseA.M7.OfflinePublication.cs','PhaseA.M7.DurableEvidence.Tests.cs','PhaseA.M7.Publication.Tests.cs','PhaseA.M7.Restart.Tests.cs','PhaseA.M7.Faults.Tests.cs','PhaseA.M7.Review.Tests.cs')
$files=@();$originals=@()
foreach($name in $names){
 $source=Join-Path $PSScriptRoot $name;$body=[IO.File]::ReadAllText($source);$originals+=@{name=$name;sha256=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash}
 if($name -ceq 'PhaseA.FixedOperationCore.cs' -and $Mode -ceq 'UnknownWrite'){$anchor='stream=new FileStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);';if(([regex]::Matches($body,[regex]::Escape($anchor))).Count -ne 1){throw 'M7_UNKNOWN_WRITE_ANCHOR_INVALID'};$body=$body.Replace($anchor,'stream=new EtherMemories.PhaseA.M4.M4Tests.UnknownWriteStream(path,create);')}
 if($name -ceq 'PhaseA.M7.DurableEvidence.cs' -and $Mode -ceq 'CancelFreeze'){$anchor='var view=original.Manager.ReadM6Offline(original);';if(([regex]::Matches($body,[regex]::Escape($anchor))).Count -ne 1){throw 'M7_FREEZE_ANCHOR_INVALID'};$body=$body.Replace($anchor,$anchor+'EtherMemories.PhaseA.M7.M7Tests.CancelDuringCapture();')}
 $target=Join-Path $copy $name;[IO.File]::WriteAllText($target,$body,[Text.UTF8Encoding]::new($false));$files+=$target
}
Add-Type -Path $files -ErrorAction Stop
[EtherMemories.PhaseA.M7.M7Tests]::SetEvidenceDirectory($root)
if($Mode -ceq 'CancelFreeze'){
 [EtherMemories.PhaseA.M7.M7Tests]::RunFreezeRace()
 foreach($item in $originals){if((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $item.name) -Algorithm SHA256).Hash -cne $item.sha256){throw 'M7_SOURCE_CHANGED'}}
 [IO.File]::WriteAllText((Join-Path $root 'FREEZE-RACE-RESULT.json'),(ConvertTo-Json -InputObject @{classification='COPIED_SOURCE_ACTUAL_CONTROLLER_CANCELLATION_NOT_NATIVE';sourceUnchanged=$true;sourceIdentities=$originals} -Depth 6));return
}
$fixture=[EtherMemories.PhaseA.M7.M7Tests]::RunUnknownWrite()
$verifier=Join-Path $PSScriptRoot 'PhaseA.M7.RestartVerifier.ps1'
$stdout=Join-Path $root 'verifier.stdout.json';$stderr=Join-Path $root 'verifier.stderr.txt'
$info=New-Object Diagnostics.ProcessStartInfo;$info.FileName=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe';$info.Arguments='-NoProfile -ExecutionPolicy Bypass -File "'+$verifier+'" -ScopeRoot "'+$fixture[0]+'" -ExpectationName "'+$fixture[1]+'" -Pin "'+$fixture[2]+'"';$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$process=New-Object Diagnostics.Process;$process.StartInfo=$info;$null=$process.Start();$childPid=$process.Id;$out=$process.StandardOutput.ReadToEndAsync();$err=$process.StandardError.ReadToEndAsync();if(!$process.WaitForExit(30000)){throw 'M7_UNKNOWN_WRITE_RESTART_PENDING'};$code=$process.ExitCode;$text=$out.GetAwaiter().GetResult();[IO.File]::WriteAllText($stdout,$text);[IO.File]::WriteAllText($stderr,$err.GetAwaiter().GetResult());$process.Dispose();$report=$text|ConvertFrom-Json
if($code -ne 0 -or $childPid -eq $PID -or !$report.restartRecoveryVerified -or $report.originalWriteCountKnown -ne $false -or $null -ne $report.observedReturnedWriteBytes -or $report.originalReadDigestObserved -ne $false -or $report.originalMappedFramePresent -ne $false -or $report.productionSecurity -cne 'UNVERIFIED'){throw 'M7_UNKNOWN_WRITE_RESTART_INTEGRITY_FAILED'}
foreach($item in $originals){if((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $item.name) -Algorithm SHA256).Hash -cne $item.sha256){throw 'M7_PRODUCT_SOURCE_CHANGED'}}
[IO.File]::WriteAllText((Join-Path $root 'UNKNOWN-WRITE-RESULT.json'),(ConvertTo-Json -InputObject @{classification='COPIED_SOURCE_ACTUAL_DISPOSABLE_WRITE_NOT_NATIVE';originalsUnchanged=$true;actualIndependentProcess=$true;parentPid=$PID;verifierPid=$childPid;report=$report;sourceIdentities=$originals} -Depth 7))
Write-Output 'PASS independent restart preserves unknown write count / no frame / no fabricated Read digest; original source unchanged'
