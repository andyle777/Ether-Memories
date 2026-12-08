param([Parameter(Mandatory=$true)][string]$EvidenceDirectory,[ValidateSet('unknown-write','cleanup-expiry','cleanup-uncertain-expiry','caller-mutation')][string]$Mode)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($root)|Out-Null
$base=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M4.Tests.ps1')
$names=@([regex]::Matches($base,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})+@('PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M5.Integration.Tests.cs','PhaseA.M6.ContextLifecycle.cs','PhaseA.M6.Tests.cs')
$files=@();$originals=@()
foreach($name in $names){$source=Join-Path $PSScriptRoot $name;$body=[IO.File]::ReadAllText($source);$originals+=@{name=$name;sha256=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash}
 if($name -ceq 'PhaseA.FixedOperationCore.cs' -and $Mode -ceq 'unknown-write'){$anchor='stream=new FileStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);';$replacement='stream=new EtherMemories.PhaseA.M4.M4Tests.UnknownWriteStream(path,create);'}
 elseif($name -ceq 'PhaseA.M6.ContextLifecycle.cs' -and $Mode -ceq 'cleanup-expiry'){$anchor='ReconcileM1(context.Invocation.Preparation,remaining)';$replacement='EtherMemories.PhaseA.M6.M6Tests.DelayAfterM1Cleanup(ReconcileM1(context.Invocation.Preparation,remaining))'}
 elseif($name -ceq 'PhaseA.M6.ContextLifecycle.cs' -and $Mode -ceq 'cleanup-uncertain-expiry'){$anchor='ReconcileM1(context.Invocation.Preparation,remaining)';$replacement='EtherMemories.PhaseA.M6.M6Tests.DelayUncertainM1Cleanup(ReconcileM1(context.Invocation.Preparation,remaining))'}
 elseif($name -ceq 'PhaseA.M2.TypedTransport.cs' -and $Mode -ceq 'caller-mutation'){$anchor='WireResult result=decoder.CompleteInput();byte[] actual=observation.Mapped.Frame;';$replacement='WireResult result=decoder.CompleteInput();EtherMemories.PhaseA.M6.M6Tests.RestoreCallerFrame();byte[] actual=observation.Mapped.Frame;'}
 else{$anchor=$null}
 if($null -ne $anchor){if(([regex]::Matches($body,[regex]::Escape($anchor))).Count -ne 1){throw ('M6_FAULT_ANCHOR_INVALID_'+$name)};$body=$body.Replace($anchor,$replacement)}
 $copy=Join-Path $root $name;[IO.File]::WriteAllText($copy,$body,[Text.UTF8Encoding]::new($false));$files+=$copy
}
Add-Type -Path $files
[EtherMemories.PhaseA.M6.M6Tests]::SetEvidenceDirectory((Join-Path $root 'records'))
[EtherMemories.PhaseA.M6.M6Tests]::RunFault($Mode)
foreach($item in $originals){if((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $item.name) -Algorithm SHA256).Hash -cne $item.sha256){throw 'PRODUCT_SOURCE_CHANGED'}}
@{classification='COPIED_SOURCE_ACTUAL_DISPOSABLE_NOT_NATIVE';case=$Mode;passed=$true;originalsUnchanged=$true;sourceIdentities=$originals}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'FAULT-RESULT.json') -Encoding UTF8
