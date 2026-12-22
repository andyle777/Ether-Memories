param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
[void][IO.Directory]::CreateDirectory($EvidenceDirectory)
$runner=Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Run.Tests.ps1'
$original='C:\Users\lilan\AppData\Local\Temp\ether-m8-cp06-runtime-primary-e44aab9d218149be8fb463df7f8e975e\attempt-7'
$names=@('PhaseA.M8.Startup.Native.exe','PhaseA.M8.Startup.Managed.exe','PhaseA.M8.Startup.Worker.exe')
# Presence-only fixtures are never executed or classified as native evidence.
# Intercept the actual script's administrator boundary before any elevation.
function global:Start-Process {
 param($FilePath,$Verb,$WindowStyle,$ArgumentList,[switch]$PassThru)
 $global:M8PreflightAdministratorCalls++;throw 'MODELED_ADMIN_BOUNDARY_NO_EXECUTION'
}
foreach($missing in @($names)+@('NONE')){
 $case=Join-Path $EvidenceDirectory ('p'+[Guid]::NewGuid().ToString('N').Substring(0,6))
 $scripts=Join-Path $case 'source\scripts\t3-phase-a';[void][IO.Directory]::CreateDirectory($scripts)
 $evidence=Join-Path $case ('e'+[Guid]::NewGuid().ToString('N').Substring(0,6));[void][IO.Directory]::CreateDirectory($evidence)
 foreach($file in @('PhaseA.M8.LocalFixture.Run.Tests.ps1','PhaseA.M8.LocalFixture.Provision.ps1','PhaseA.M8.LocalFixture.Privileges.Tests.cs')){
  $text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot $file));[IO.File]::WriteAllText((Join-Path $scripts $file),$text.Replace($original,$evidence))
 }
 $vectors=Join-Path $case 'source\docs\t3\checkpoints\f5d-m8\review-vectors';[void][IO.Directory]::CreateDirectory($vectors)
 [IO.File]::WriteAllText((Join-Path $vectors 'machine-profile.payload.json'),'UNTRUSTED_PRESENCE_FIXTURE_NEVER_PARSED')
 foreach($name in $names){if($name -ne $missing){[IO.File]::WriteAllText((Join-Path $scripts $name),'MODELED_INPUT_ONLY_NEVER_EXECUTED')}}
 $global:M8PreflightAdministratorCalls=0;$failure=$null
 try{& (Join-Path $scripts 'PhaseA.M8.LocalFixture.Run.Tests.ps1') -EvidenceDirectory $evidence -NoninteractiveDesktop}catch{$failure=$_}
 if($missing -eq 'NONE'){
  if($global:M8PreflightAdministratorCalls -ne 1 -or !$failure -or !$failure.Exception.Message.Contains('MODELED_ADMIN_BOUNDARY_NO_EXECUTION')){throw 'COMPLETE_PACKAGE_DID_NOT_REACH_MODELED_BOUNDARY'}
 }else{
  if($global:M8PreflightAdministratorCalls -ne 0){throw ('MISSING_STARTUP_INPUT_REACHED_ADMIN_BOUNDARY:'+ $missing)}
  if(!$failure -or !$failure.Exception.Message.Contains('STARTUP_INPUT_NOT_STAGED:'+ $missing)){throw ('MISSING_INPUT_NOT_IDENTIFIED:'+$(if($failure){$failure.Exception.Message}else{'NO_ERROR'}))}
  if(Test-Path -LiteralPath (Join-Path $evidence 'source-package')){throw 'MISSING_INPUT_CREATED_STAGED_PACKAGE'}
 }
 "PASS startup preflight missing=$missing administratorCalls=$global:M8PreflightAdministratorCalls actualElevations=0"
}
