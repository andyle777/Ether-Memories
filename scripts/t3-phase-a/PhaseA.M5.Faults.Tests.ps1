param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$destination=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($destination)|Out-Null
$base=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M4.Tests.ps1')
$names=@([regex]::Matches($base,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})+@('PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M5.Integration.Tests.cs')
$files=@();$originals=@()
foreach($name in $names){$source=Join-Path $PSScriptRoot $name;$body=[IO.File]::ReadAllText($source);$hash=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash;$originals+=@{name=$name;sha256=$hash}
 if($name -ceq 'PhaseA.FixedOperationCore.cs'){$anchor='stream=new FileStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);';if(([regex]::Matches($body,[regex]::Escape($anchor))).Count -ne 1){throw 'M5_WRITE_ANCHOR_INVALID'};$body=$body.Replace($anchor,'stream=new EtherMemories.PhaseA.M4.M4Tests.UnknownWriteStream(path,create);')}
 $copy=Join-Path $destination $name;[IO.File]::WriteAllText($copy,$body,[Text.UTF8Encoding]::new($false));$files+=$copy
}
Add-Type -Path $files
$records=Join-Path $destination 'records';[IO.Directory]::CreateDirectory($records)|Out-Null
[EtherMemories.PhaseA.M5.M5IntegrationTests]::SetEvidenceDirectory($records)
[EtherMemories.PhaseA.M5.M5IntegrationTests]::RunUnknownWriteFault()
foreach($item in $originals){if((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $item.name) -Algorithm SHA256).Hash -cne $item.sha256){throw 'PRODUCT_SOURCE_CHANGED'}}
@{classification='TEST_ONLY_COPIED_SOURCE_ACTUAL_DISPOSABLE_PARTIAL_WRITE_NOT_NATIVE';assertions=8;failures=0;originalsUnchanged=$true;sourceIdentities=$originals}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $destination 'FAULT-RESULT.json') -Encoding UTF8
