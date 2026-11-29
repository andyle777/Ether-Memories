$ErrorActionPreference='Stop'
$id=[Guid]::NewGuid().ToString('N');$exp=[Guid]::NewGuid().ToString('N');$attempt=[Guid]::NewGuid().ToString('N')
$startName='Local\phasea-start-'+$id;$readyNames=@(('Local\phasea-ready-a-'+$id),('Local\phasea-ready-b-'+$id))
$start=[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,$startName)
$ready=@($readyNames | ForEach-Object {[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,$_)});$children=@()
try {
 foreach($name in $readyNames){
  $p=[Diagnostics.Process]::new();$p.StartInfo.FileName='powershell.exe';$p.StartInfo.UseShellExecute=$false;$p.StartInfo.RedirectStandardOutput=$true;$p.StartInfo.RedirectStandardError=$true
  $child=Join-Path $PSScriptRoot 'PhaseA.SyntheticAdmission.RaceChild.Tests.ps1'
  $p.StartInfo.Arguments='-NoProfile -NonInteractive -File "'+$child+'" -Experiment '+$exp+' -Attempt '+$attempt+' -Ready '+$name+' -Start '+$startName
  if(-not $p.Start()){throw 'RACE_PROCESS_START_FAILED'};$children+=,$p
 }
 $clock=[Diagnostics.Stopwatch]::StartNew()
 foreach($event in $ready){$left=30000-[int]$clock.ElapsedMilliseconds;if($left -le 0 -or -not $event.WaitOne($left)){throw 'RACE_READINESS_TIMEOUT'}}
 $null=$start.Set();$out=@()
 foreach($p in $children){if(-not $p.WaitForExit(30000)){throw 'RACE_CHILD_TIMEOUT'};$text=$p.StandardOutput.ReadToEnd().Trim();$err=$p.StandardError.ReadToEnd();if($p.ExitCode -ne 0){throw "RACE_CHILD_FAILED_$err"};$out+=,$text}
 if(@($out | Where-Object {$_ -ceq 'CLAIM_RECORDED_SYNTHETIC_ONLY'}).Count -ne 1 -or @($out | Where-Object {$_ -ceq 'ATTEMPT_CONSUMED'}).Count -ne 1){throw "RACE_RESULT_INVALID_$($out -join ',')"}
 'PASS two separate processes produced one claim winner'
} finally {
 $null=$start.Set()
 foreach($p in $children){if(-not $p.HasExited){$p.Kill();if(-not $p.WaitForExit(5000)){Write-Error 'RACE_CHILD_TERMINATION_UNCONFIRMED'}};$p.Dispose()}
 foreach($e in $ready){$e.Dispose()};$start.Dispose()
}
