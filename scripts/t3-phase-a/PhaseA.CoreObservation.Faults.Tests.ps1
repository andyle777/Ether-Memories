param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
# Closed source-copy experiments only; no product IO/provider/test switches are added.
$root=[IO.Path]::GetFullPath($EvidenceDirectory)
$null=New-Item -ItemType Directory -Path $root -Force
$corePath=Join-Path $PSScriptRoot 'PhaseA.FixedOperationCore.cs'
$original=[IO.File]::ReadAllBytes($corePath)
$source=[IO.File]::ReadAllText($corePath).Replace("`r`n","`n")
$cases=@('partial-read','growing-read','read-close','combined-close','post-open-denial','write-return','flush-return','write-close','write-derived','read-derived','post-snapshot','pre-snapshot')
$results=@()
foreach($mode in $cases) {
 $copy=$source
 if($mode -in @('partial-read','growing-read','read-close','combined-close','post-open-denial')) {
  $old='input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);'
  $new='input=observation==null?new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite):new EtherMemories.PhaseA.R16C1.CoreObservationFaultStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);'
 } elseif($mode -in @('write-return','flush-return','write-close')) {
  $old='stream=new FileStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);'
  $new='stream=new EtherMemories.PhaseA.R16C1.CoreObservationFaultStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);'
 } elseif($mode -eq 'write-derived') {
  $old='r.Digest=Hash(new byte[]{65});';$new='r.Digest=EtherMemories.PhaseA.R16C1.CoreObservationFaults.ThrowDigest();'
 } elseif($mode -eq 'read-derived') {
  $old='r.Digest=Hash(data);';$new='r.Digest=EtherMemories.PhaseA.R16C1.CoreObservationFaults.ThrowDigest();'
 } elseif($mode -eq 'post-snapshot') {
  $old='r.After=Capture();';$new='r.After=EtherMemories.PhaseA.R16C1.CoreObservationFaults.ThrowSnapshot();'
 } else {
  $old='r.Before=Capture();';$new='r.Before=EtherMemories.PhaseA.R16C1.CoreObservationFaults.ThrowSnapshot();'
 }
 if(([regex]::Matches($copy,[regex]::Escape($old))).Count -ne 1){throw 'FAULT_ANCHOR_NOT_UNIQUE'}
 $copy=$copy.Replace($old,$new)
 $folder=Join-Path $root ($mode+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
 $null=New-Item -ItemType Directory -Path $folder
 [IO.File]::WriteAllText((Join-Path $folder 'PhaseA.FixedOperationCore.cs'),$copy,[Text.UTF8Encoding]::new($false))
 foreach($file in @('PhaseA.OperationProtocolV2.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.CoreObservation.Tests.cs')) {
  Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination (Join-Path $folder $file)
 }
 $runner=@'
$ErrorActionPreference='Stop'
$paths=@('PhaseA.FixedOperationCore.cs','PhaseA.OperationProtocolV2.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.CoreObservation.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $paths -ErrorAction Stop
[EtherMemories.PhaseA.R16C1.CoreObservationTests]::RunFaultCase('MODE')
'@
 $runner=$runner.Replace('MODE',$mode)
 [IO.File]::WriteAllText((Join-Path $folder 'Run-Fault.ps1'),$runner,[Text.UTF8Encoding]::new($false))
 $log=Join-Path $folder 'result.log'
 $previous=$ErrorActionPreference;$ErrorActionPreference='Continue'
 & powershell.exe -NoProfile -File (Join-Path $folder 'Run-Fault.ps1') *> $log
 $code=$LASTEXITCODE;$ErrorActionPreference=$previous
 $results+=@{case=$mode;exitCode=$code;sourceSha256=(Get-FileHash -LiteralPath (Join-Path $folder 'PhaseA.FixedOperationCore.cs') -Algorithm SHA256).Hash;log=$log;old=$old;replacement=$new}
 Get-Content -LiteralPath $log | Select-Object -Last 2
}
$same=[Convert]::ToBase64String($original) -ceq [Convert]::ToBase64String([IO.File]::ReadAllBytes($corePath))
$record=@{scope='Controlled copied-source faults and real ordinary disposable IO; not native authorization evidence';cases=$results;workingCoreUnchanged=$same;failed=@($results | Where-Object {$_.exitCode -ne 0}).Count}
[IO.File]::WriteAllText((Join-Path $root 'FAULT-RESULTS.json'),($record | ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
if(!$same -or $record.failed -ne 0){throw 'CORE_OBSERVATION_FAULT_REGRESSIONS_FAILED'}
"PASS all $($cases.Count) controlled observation faults; working source unchanged"
