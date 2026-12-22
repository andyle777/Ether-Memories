$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Stage3.ps1"
$parent=Join-Path ([IO.Path]::GetTempPath()) ('ether-r16a-rename-'+[Guid]::NewGuid().ToString('N'))
$root=Join-Path $parent ('ether-phase-a-store-'+[Guid]::NewGuid().ToString('N'))
$p=Join-Path $root 'protected';$c=Join-Path $root 'control'
[void][IO.Directory]::CreateDirectory($p);[void][IO.Directory]::CreateDirectory($c)
$f=@{root=$root;parent=$parent;protectedDir=$p;controlDir=$c;protectedFile=(Join-Path $p 'original.bin');newFile=(Join-Path $p 'committed.bin');deniedFile=(Join-Path $p 'rejected.bin');controlFile=(Join-Path $c 'original.bin');authorizedProbeFile=(Join-Path $p 'witness-authorized.bin');controlProbeFile=(Join-Path $c 'witness-permissive.bin')}
[IO.File]::WriteAllText($f.controlFile,'rename-control')
[IO.File]::Move($f.controlFile,($f.controlFile+'.renamed'))
"DISPOSABLE_FIXTURE=$root"
$observation=Get-PhaseAFixtureCleanupObservation $f 'BEFORE' 'INJECTED'
if($observation.status -cne 'OBSERVED' -or $observation.unexpected -ne 0 -or $observation.existing -cnotcontains 'control/original.bin.renamed'){throw 'FIXED_CONTROL_RENAME_NOT_OBSERVED'}
Remove-PhaseAFixture $f
if([IO.Directory]::Exists($root)){throw 'FIXED_CONTROL_RENAME_NOT_CLEANED'}
if((Get-PhaseAFixtureCleanupObservation $f 'AFTER' 'INJECTED').rootExists){throw 'CLEANED_ROOT_STILL_PRESENT'}
[IO.Directory]::Delete($parent,$false)
'PASS fixed control rename observation and bounded cleanup'
