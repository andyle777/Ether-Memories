param([Parameter(Mandatory=$true)][string]$EvidenceDirectory,[ValidateSet('all','partial-preflight','partial-verification','close-failure','unknown-write','verification-pending')][string]$Mode='all')
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
if($Mode -eq 'all'){
 $results=@()
 foreach($case in @('partial-preflight','partial-verification','close-failure','unknown-write','verification-pending')){$log=Join-Path $EvidenceDirectory ($case+'.log');$previous=$ErrorActionPreference;$ErrorActionPreference='Continue'; & powershell.exe -NoProfile -NonInteractive -File $PSCommandPath -EvidenceDirectory ([IO.Path]::GetFullPath((Join-Path $EvidenceDirectory $case))) -Mode $case *> $log;$code=$LASTEXITCODE;$ErrorActionPreference=$previous;$results+=@{case=$case;exitCode=$code;log=$log};Get-Content -LiteralPath $log | Select-Object -Last 2}
 $results | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $EvidenceDirectory 'FAULT-RESULTS.json')
 if(@($results | Where-Object {$_.exitCode -ne 0}).Count -ne 0){throw 'M4_FAULT_TEST_FAILURE'}
 'PASS all5 copied-source M4 validation/verification/cleanup/unknown-write cases; actual disposable IO, no native production evidence';return
}
$names=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs','PhaseA.M3.ResourceComposition.cs','PhaseA.M4.CoreOrigin.cs','PhaseA.M4.FixtureAttachment.cs','PhaseA.M2.Tests.cs','PhaseA.M3.Tests.cs','PhaseA.M4.Tests.cs')
$files=@();$originals=@()
foreach($name in $names){$source=Join-Path $PSScriptRoot $name;$body=[IO.File]::ReadAllText($source);$originals+=@{path=$source;sha256=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash}
 if($name -eq 'PhaseA.M4.CoreOrigin.cs' -and $Mode -in @('partial-preflight','partial-verification','verification-pending')){$anchor='int n=stream.Read(buffer,0,buffer.Length);';if(([regex]::Matches($body,[regex]::Escape($anchor))).Count -ne 1){throw 'M4_READ_ANCHOR_INVALID'};$body=$body.Replace($anchor,'int n=EtherMemories.PhaseA.M4.M4Tests.ReadFault(stream,buffer);')}
 if($name -eq 'PhaseA.M4.FixtureAttachment.cs' -and $Mode -eq 'close-failure'){$anchor='held[i].Dispose();';if(([regex]::Matches($body,[regex]::Escape($anchor))).Count -ne 1){throw 'M4_CLOSE_ANCHOR_INVALID'};$body=$body.Replace($anchor,'EtherMemories.PhaseA.M4.M4Tests.DisposeFault(held[i]);')}
 if($name -eq 'PhaseA.FixedOperationCore.cs' -and $Mode -eq 'unknown-write'){$anchor='stream=new FileStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);';if(([regex]::Matches($body,[regex]::Escape($anchor))).Count -ne 1){throw 'M4_WRITE_ANCHOR_INVALID'};$body=$body.Replace($anchor,'stream=new EtherMemories.PhaseA.M4.M4Tests.UnknownWriteStream(path,create);')}
 $copy=Join-Path ([IO.Path]::GetFullPath($EvidenceDirectory)) $name;[IO.File]::WriteAllText($copy,$body,[Text.UTF8Encoding]::new($false));$files+=$copy
}
Add-Type -Path $files
[EtherMemories.PhaseA.M4.M4Tests]::SetEvidenceDirectory((Join-Path ([IO.Path]::GetFullPath($EvidenceDirectory)) 'records'))
[EtherMemories.PhaseA.M4.M4Tests]::FaultCase($Mode)
foreach($item in $originals){if((Get-FileHash -LiteralPath $item.path -Algorithm SHA256).Hash -cne $item.sha256){throw 'ORIGINAL_SOURCE_CHANGED'}}
@{classification='COPIED_SOURCE_WITH_ACTUAL_DISPOSABLE_IO_NOT_AUTHENTIC_PRODUCTION';case=$Mode;originalsUnchanged=$true;copiedFiles=@($files | ForEach-Object {@{name=[IO.Path]::GetFileName($_);sha256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash}})} | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $EvidenceDirectory 'CASE-RESULT.json')
