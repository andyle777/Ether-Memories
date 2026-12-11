param([Parameter(Mandatory=$true)][ValidateSet('final','cache','disappearance')][string]$Mode,[Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$source=$PSScriptRoot
$root=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($root)|Out-Null
$base=Get-Content -Raw -LiteralPath (Join-Path $source 'PhaseA.M4.Tests.ps1')
$names=@([regex]::Matches($base,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})+@('PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M5.Integration.Tests.cs','PhaseA.M6.ContextLifecycle.cs','PhaseA.M6.Tests.cs','PhaseA.M7.DurableEvidence.cs','PhaseA.M7.OfflinePublication.cs','PhaseA.M7.DurableEvidence.Tests.cs','PhaseA.M7.Publication.Tests.cs','PhaseA.M7.Restart.Tests.cs','PhaseA.M7.Faults.Tests.cs')
$files=@();$originals=@()
foreach($name in $names){$path=Join-Path $source $name;$originals+=@{name=$name;sha256=(Get-FileHash $path).Hash}
 if($Mode -ceq 'disappearance' -and $name -ceq 'PhaseA.M7.OfflinePublication.cs'){
  $text=[IO.File]::ReadAllText($path);$anchor='var expectedNames=new HashSet<string>';if(([regex]::Matches($text,[regex]::Escape($anchor))).Count -ne 1){throw 'M8A_DISAPPEARANCE_ANCHOR'}
  $copy=Join-Path $root $name;[IO.File]::WriteAllText($copy,$text.Replace($anchor,'EtherMemories.PhaseA.M7.M7Tests.DropAfterVerifiedRead(scope);'+$anchor),[Text.UTF8Encoding]::new($false));$files+=$copy
 }else{$files+=$path}
}
Add-Type -Path @($files+(Join-Path $PSScriptRoot 'PhaseA.M8.M7Delta.Tests.cs'))
[EtherMemories.PhaseA.M7.M7Tests]::SetEvidenceDirectory($root)
$failures=[EtherMemories.PhaseA.M7.M7Tests]::RunDelta($Mode)
foreach($item in $originals){if((Get-FileHash (Join-Path $source $item.name)).Hash -cne $item.sha256){throw 'M8A_SOURCE_MUTATED_DURING_PROBE'}}
[IO.File]::WriteAllText((Join-Path $root 'RESULT.json'),(ConvertTo-Json -InputObject @{mode=$Mode;failures=$failures;sourceUnchanged=$true;classification='FOCUSED_DISPOSABLE_OFFLINE_M7_CORRECTIVE_DELTA_NOT_PRODUCTION';originals=$originals} -Depth 6))
if($failures){throw 'M8A_CORRECTIVE_DELTA_REGRESSION_FAILED'}
