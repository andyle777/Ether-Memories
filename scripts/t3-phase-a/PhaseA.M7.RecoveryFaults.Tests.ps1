param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($root)|Out-Null
& (Join-Path $PSScriptRoot 'PhaseA.M7.DurableEvidence.Tests.ps1') -LoadOnly
[EtherMemories.PhaseA.M7.M7Tests]::SetEvidenceDirectory($root)
$fixture=[EtherMemories.PhaseA.M7.M7Tests]::PrepareRestart('adverse')
$copy=Join-Path $root 'reader-copy';[IO.Directory]::CreateDirectory($copy)|Out-Null
$loader=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
$names=@([regex]::Matches($loader,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})+@('PhaseA.M7.OfflineLoader.ps1','PhaseA.M6.OfflineLoader.ps1','PhaseA.M4.OfflineLoader.ps1','PhaseA.M3.OfflineLoader.ps1','PhaseA.M2.OfflineLoader.ps1','PhaseA.CanonicalLoader.ps1','PhaseA.EvidenceCoordinatorLoader.ps1','PhaseA.M7.RestartVerifier.ps1')
$originals=@()
foreach($name in $names){$source=Join-Path $PSScriptRoot $name;$text=[IO.File]::ReadAllText($source);$originals+=@{name=$name;sha256=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash}
 if($name -ceq 'PhaseA.M7.OfflinePublication.cs'){$anchor='M1Native.Close(roots);';$matches=[regex]::Matches($text,[regex]::Escape($anchor));if($matches.Count -ne 2){throw 'M7_RECOVERY_CLOSE_ANCHOR_INVALID'};$last=$matches[$matches.Count-1].Index;$text=$text.Substring(0,$last)+$anchor+'throw new InvalidOperationException("M7_INJECTED_AFTER_MANAGED_RECOVERY_CLOSE");'+$text.Substring($last+$anchor.Length)}
 [IO.File]::WriteAllText((Join-Path $copy $name),$text,[Text.UTF8Encoding]::new($false))
}
$info=New-Object Diagnostics.ProcessStartInfo;$info.FileName=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe';$info.Arguments='-NoProfile -ExecutionPolicy Bypass -File "'+(Join-Path $copy 'PhaseA.M7.RestartVerifier.ps1')+'" -ScopeRoot "'+$fixture[0]+'" -ExpectationName "'+$fixture[1]+'" -Pin "'+$fixture[2]+'"';$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$p=New-Object Diagnostics.Process;$p.StartInfo=$info;$null=$p.Start();$childPid=$p.Id;$out=$p.StandardOutput.ReadToEndAsync();$err=$p.StandardError.ReadToEndAsync();if(!$p.WaitForExit(30000)){throw 'M7_RECOVERY_FAULT_PROCESS_PENDING'};$code=$p.ExitCode;$stdout=$out.GetAwaiter().GetResult();[IO.File]::WriteAllText((Join-Path $root 'reader.stdout.json'),$stdout);[IO.File]::WriteAllText((Join-Path $root 'reader.stderr.txt'),$err.GetAwaiter().GetResult());$p.Dispose();$report=$stdout|ConvertFrom-Json
if($code -ne 2 -or $childPid -eq $PID -or $report.restartRecoveryVerified -or $report.productionSecurity -cne 'UNVERIFIED' -or $report.offlineAdverse -cne 'OFFLINE_TEST_FAIL'){throw 'M7_VERIFIED_ADVERSE_FLOOR_MASKED_BY_RECOVERY_CLOSE_EXCEPTION'}
foreach($item in $originals){if((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $item.name) -Algorithm SHA256).Hash -cne $item.sha256){throw 'M7_SOURCE_CHANGED_DURING_COPIED_FAULT'}}
[IO.File]::WriteAllText((Join-Path $root 'RECOVERY-CLOSE-FAULT-RESULT.json'),(ConvertTo-Json -InputObject @{classification='COPIED_SOURCE_INJECTED_AFTER_ACTUAL_MANAGED_ROOT_CLOSE_NOT_NATIVE';sourceUnchanged=$true;report=$report;sourceIdentities=$originals} -Depth 7))
Write-Output 'PASS verified offline adverse floor survives independent reader cleanup exception; source unchanged'
