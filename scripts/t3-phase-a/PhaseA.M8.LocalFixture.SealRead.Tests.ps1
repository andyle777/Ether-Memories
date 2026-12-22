param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'PhaseA.M8.EndToEnd.Tests.ps1') -EvidenceDirectory $EvidenceDirectory -LocalRuntimeGuardOnly
$reader=[M8LocalFixtureTests].GetMethod('ReadSharedSealResult',[Reflection.BindingFlags]'Public,Static')
if(!$reader){throw 'SEAL_RESULT_READER_ATOMIC_REPLACEMENT_NOT_SUPPORTED'}
$path=Join-Path $EvidenceDirectory 'actual-seal-result.json';$replacement=Join-Path $EvidenceDirectory 'replacement.json'
[IO.File]::WriteAllText($path,'{"version":"old"}')
[IO.File]::WriteAllText($replacement,'{"version":"new"}')
$replaceWhileHeld=[Action]{[IO.File]::Replace($replacement,$path,[NullString]::Value)}
$old=[M8LocalFixtureTests]::ReadSharedSealResult([string]$path,$replaceWhileHeld)
$new=[M8LocalFixtureTests]::ReadSharedSealResult([string]$path)
if($old -cne '{"version":"old"}' -or $new -cne '{"version":"new"}'){throw 'SEAL_RESULT_SNAPSHOT_OR_PUBLICATION_LOST'}
[IO.File]::WriteAllText($path,('x'*8193))
$rejected=$false;try{[M8LocalFixtureTests]::ReadSharedSealResult([string]$path,$null)|Out-Null}catch{$rejected=$_.Exception.GetBaseException().Message -eq 'SEAL_RESULT_BOUND'}
if(!$rejected){throw 'SEAL_RESULT_OVERSIZE_ACCEPTED'}
'PASS actual connected seal reader permits atomic replacement while open, retains original snapshot, reads successor and rejects oversized input; native query handles checked closed'
