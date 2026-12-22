param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$evidence=[IO.Path]::GetFullPath($EvidenceDirectory);New-Item -ItemType Directory -Path $evidence | Out-Null
$sourcePath=Join-Path $PSScriptRoot 'PhaseA.FixedOperationCore.cs';$original=[IO.File]::ReadAllBytes($sourcePath);$source=[IO.File]::ReadAllText($sourcePath).Replace("`r`n","`n")
$names=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M2.Tests.cs')
$results=@()
foreach($mode in @('partial-read','write-return','flush-return','read-derived','post-snapshot','late-read')){
 $folder=Join-Path $evidence $mode;New-Item -ItemType Directory -Path $folder | Out-Null
 $copy=$source
 if($mode -in @('partial-read','late-read')){$old='input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);';$new='input=observation==null?new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite):new EtherMemories.PhaseA.M2.M2FaultStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);'}
 elseif($mode -in @('write-return','flush-return')){$old='stream=new FileStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);';$new='stream=new EtherMemories.PhaseA.M2.M2FaultStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);'}
 elseif($mode -eq 'read-derived'){$old='r.Digest=Hash(data);';$new='r.Digest=EtherMemories.PhaseA.M2.M2Faults.ThrowDigest();'}
 else{$old='r.After=Capture();';$new='r.After=EtherMemories.PhaseA.M2.M2Faults.ThrowSnapshot();'}
 if(([regex]::Matches($copy,[regex]::Escape($old))).Count -ne 1){throw 'M2_FAULT_ANCHOR_INVALID'}
 foreach($name in $names){if($name -eq 'PhaseA.FixedOperationCore.cs'){[IO.File]::WriteAllText((Join-Path $folder $name),$copy.Replace($old,$new),[Text.UTF8Encoding]::new($false))}else{Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $folder $name)}}
 $runner=@'
$ErrorActionPreference='Stop'
Add-Type -Path (Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File | ForEach-Object {$_.FullName})
[EtherMemories.PhaseA.M2.M2Tests]::SetEvidenceDirectory((Join-Path $PSScriptRoot 'observations'))
[EtherMemories.PhaseA.M2.M2Tests]::RunFaultCase('MODE')
'@
 [IO.File]::WriteAllText((Join-Path $folder 'Run-Fault.ps1'),$runner.Replace('MODE',$mode),[Text.UTF8Encoding]::new($false))
 $log=Join-Path $folder 'result.log';$previous=$ErrorActionPreference;$ErrorActionPreference='Continue'
 & powershell.exe -NoProfile -File (Join-Path $folder 'Run-Fault.ps1') *> $log
 $code=$LASTEXITCODE;$ErrorActionPreference=$previous;$results+=@{case=$mode;exitCode=$code;copiedSourceSha256=(Get-FileHash -LiteralPath (Join-Path $folder 'PhaseA.FixedOperationCore.cs') -Algorithm SHA256).Hash;log=$log;originalAnchor=$old;testReplacement=$new};Get-Content -LiteralPath $log | Select-Object -Last 3
}
$same=[Convert]::ToBase64String($original) -ceq [Convert]::ToBase64String([IO.File]::ReadAllBytes($sourcePath))
@{classification='CONTROLLED_COPIED_SOURCE_WITH_REAL_DISPOSABLE_IO_NOT_NATIVE_AUTHORIZATION';cases=$results;workingCoreUnchanged=$same;failed=@($results | Where-Object {$_.exitCode -ne 0}).Count} | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $evidence 'FAULT-RESULTS.json')
if(!$same -or @($results | Where-Object {$_.exitCode -ne 0}).Count -ne 0){throw 'M2_FAULT_TEST_FAILURE'}
'PASS all6 M2 original-invocation partial/error/late cases; unknown-write no frame; source core unchanged'
