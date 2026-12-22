param([ValidateSet('parent','first','replay')][string]$Mode='parent',[string]$Experiment,[string]$Attempt)
$ErrorActionPreference='Stop'
if($Mode -ne 'parent'){
 $sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.FixedTransport.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
 Add-Type -Path $sources
 . "$PSScriptRoot/PhaseA.AggregateSupervisor.ps1"
 $q=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=$Experiment;attempt=$Attempt;operation='CONTROLLED_WAIT';budgetMs=1000;role='SYNTHETIC';source='SYNTHETIC'})
 $worker=[PhaseAFixedTransportFixture]::Create(($Mode -ceq 'first'))
 $clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
 $session=New-PhaseAAggregateSession 5000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$q;Worker=$worker} $clock
 $result=Invoke-PhaseAAggregateAttempt $session 1000 100 NORMAL
 if($Mode -ceq 'first'){
  if($result.reason -cne 'TIMEOUT_UNRESOLVED' -or -not $worker.RequestStarted -or -not $worker.OwnershipRetained){throw 'FIRST_NOT_UNRESOLVED'}
  'FIRST_UNRESOLVED'
 } else {
  if($result.reason -cne 'WORKER_FAILED_UNRESOLVED' -or $worker.AdmissionStatus -cne 'ATTEMPT_CONSUMED' -or $worker.RequestStarted -or $worker.OwnerCreated){throw "REPLAY_NOT_REJECTED_$($worker.AdmissionStatus)"}
  'REPLAY_CONSUMED'
 }
 return
}
$exp=[Guid]::NewGuid().ToString('N');$att=[Guid]::NewGuid().ToString('N')
foreach($childMode in @('first','replay')){
 $p=[Diagnostics.Process]::new();$p.StartInfo.FileName='powershell.exe';$p.StartInfo.UseShellExecute=$false;$p.StartInfo.RedirectStandardOutput=$true;$p.StartInfo.RedirectStandardError=$true
 $p.StartInfo.Arguments='-NoProfile -NonInteractive -File "'+$PSCommandPath+'" -Mode '+$childMode+' -Experiment '+$exp+' -Attempt '+$att
 try {if(-not $p.Start()){throw 'CHILD_START_FAILED'};if(-not $p.WaitForExit(30000)){$p.Kill();if(-not $p.WaitForExit(5000)){throw 'CHILD_TERMINATION_UNCONFIRMED'};throw 'CHILD_TIMEOUT'};$out=$p.StandardOutput.ReadToEnd().Trim();$err=$p.StandardError.ReadToEnd();if($p.ExitCode -ne 0){throw "CHILD_FAILED_$childMode $err"};if(($childMode -ceq 'first' -and $out -cne 'FIRST_UNRESOLVED') -or ($childMode -ceq 'replay' -and $out -cne 'REPLAY_CONSUMED')){throw "CHILD_RESULT_INVALID_$out"};Write-Output $out}finally{$p.Dispose()}
}
'PASS fresh process rejects attempt after synthetic controller process exit'
