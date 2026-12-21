param([Parameter(Mandatory)][string]$EvidenceDirectory,[switch]$RedOnly,[switch]$Smoke,[switch]$AdmissionFaultOnly,[switch]$RequireProtectedExecution,[switch]$ResumeGateOnly,[string]$ProtectionTraceImage,[switch]$ProtectedAssertionsOnly,[string]$FixtureGateCase,[switch]$BuildOnly,[switch]$LocalQualification,[switch]$LocalRuntimeGuardOnly,[switch]$ControlsOnly,[switch]$StartupDiagnostic,[switch]$NoninteractiveDesktop)
$ErrorActionPreference='Stop'
[void][IO.Directory]::CreateDirectory($EvidenceDirectory)
$loader=Get-Content -Raw (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
$names=@([regex]::Matches($loader,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})
$names+=@('PhaseA.M8.ManagerPreparation.cs','PhaseA.M8.ProfileEnvelope.cs','PhaseA.M8.ProfileSchema.cs','PhaseA.M8.WindowsAccess.cs',
 'PhaseA.Job.cs','PhaseA.M8.LiveProvenance.cs','PhaseA.M8.OneShotAuthorization.cs','PhaseA.M8.AuthorizationHandoff.cs',
 'PhaseA.M8.AuthorizationHandoffSignature.cs','PhaseA.M8.RsaPss.cs','PhaseA.M8.ChildVerification.Manager.cs','PhaseA.M8.EndToEnd.Tests.cs','PhaseA.M1.Tests.cs')
foreach($optional in @('PhaseA.M8.EndToEnd.Manager.cs','PhaseA.M8.BootstrapFrame.cs','PhaseA.M8.ProtectedClosure.Tests.cs','PhaseA.M8.FixtureIntegration.Tests.cs','PhaseA.M8.LocalFixture.Tests.cs','PhaseA.M8.Startup.Tests.cs','PhaseA.M8.DesktopOwnership.Tests.cs')){
 if(Test-Path (Join-Path $PSScriptRoot $optional)){$names+=$optional}
}
Add-Type -Path @($names|ForEach-Object {Join-Path $PSScriptRoot $_})
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$profile=[IO.File]::ReadAllBytes((Join-Path $repo 'docs/t3/checkpoints/f5d-m8/review-vectors/machine-profile.payload.json'))
function ConvertFrom-PrivateRuntimeArray([string]$text,[int]$maximum){
 if($text.Length -gt 131072 -or $maximum -lt 1 -or $maximum -gt 512){throw 'PRIVATE_RUNTIME_ARRAY_BOUND'}
 $decoded=ConvertFrom-Json -InputObject $text
 if($decoded -isnot [Array] -or $decoded.Count -lt 1 -or $decoded.Count -gt $maximum){throw 'PRIVATE_RUNTIME_ARRAY_BOUND'}
 foreach($item in $decoded){if($item -is [Array] -or $item -isnot [Management.Automation.PSCustomObject]){throw 'PRIVATE_RUNTIME_ARRAY_OBJECT_REQUIRED'}}
 return $decoded
}
function Invoke-PrivateRuntimeCompiler([string]$compiler,[string]$image,[string[]]$sources,[string]$evidence,[string]$entry='M8DisposableFixedWorker'){
 $expected=Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
 if($compiler -ne $expected -or $sources.Count -lt 1 -or $sources.Count -gt 512 -or $entry -notin @('M8DisposableFixedWorker','CompilerProbe')){throw 'PRIVATE_COMPILER_INPUT_BOUND'}
 foreach($path in @($image)+$sources){if($path.Contains('"') -or $path.Contains("`r") -or $path.Contains("`n") -or ![IO.Path]::IsPathRooted($path)){throw 'PRIVATE_COMPILER_PATH_SUBSTITUTED'}}
 $info=New-Object Diagnostics.ProcessStartInfo
 $info.FileName=$compiler;$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.WindowStyle='Hidden'
 $info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
 $info.Arguments='/nologo /target:exe /optimize+ /platform:anycpu /main:'+$entry+' /out:"'+$image+'" /reference:System.Core.dll '+(($sources|ForEach-Object {'"'+$_+'"'}) -join ' ')
 $process=$null;$exitCode=$null;$closed=$false;$exited=$false
 try{
  $process=[Diagnostics.Process]::Start($info);$null=$process.Handle
  $stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
  if(!$process.WaitForExit(60000)){throw 'PRIVATE_COMPILER_WAIT_EXPIRED'}
  $exited=$true;$exitCode=$process.ExitCode
  $text=$stdout.GetAwaiter().GetResult();$errors=$stderr.GetAwaiter().GetResult()
  [IO.File]::WriteAllText((Join-Path $evidence 'compiler.stdout.txt'),$text);[IO.File]::WriteAllText((Join-Path $evidence 'compiler.stderr.txt'),$errors)
 }finally{
  if($process){if(!$process.WaitForExit(0)){$process.Kill();if(!$process.WaitForExit(15000)){throw 'PRIVATE_COMPILER_EXIT_UNCONFIRMED'}};$closed=[M8LocalFixtureTests]::CloseCompilerProcess($process)}
  [ordered]@{exitCode=$exitCode;exited=$exited;closeConfirmed=$closed}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $evidence 'compiler-exit.json') -Encoding UTF8
 }
 if(!$exited -or $exitCode -ne 0 -or !$closed -or !(Test-Path -LiteralPath $image)){throw ('PRIVATE_COMPILER_FAILED_EXIT_'+$exitCode)}
}
if($RedOnly){[M8EndToEndTests]::Red($profile);return}
if($AdmissionFaultOnly){[M8EndToEndTests]::AdmissionFault($profile);return}
if($ProtectionTraceImage){[M8ProtectedClosureTests]::Trace($profile,$ProtectionTraceImage,$EvidenceDirectory);return}
if($ProtectedAssertionsOnly){[M8EndToEndTests]::ProtectedAssertionBoundaries();return}
if($FixtureGateCase){foreach($case in $FixtureGateCase.Split(',')){[M8FixtureIntegrationTests]::Run($case,$profile);"FIXTURE_CASE_PASS=$case"};return}
if($LocalRuntimeGuardOnly){[M8LocalFixtureTests]::RuntimeGuardRegression();[M8LocalFixtureTests]::RuntimePrimaryGuardRegression();[M8LocalFixtureTests]::RuntimeCloseRegression();return}
if($LocalQualification){
 Add-Type -AssemblyName System.Security
 [IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'qualification-started.txt'),'TRUSTED_RUNTIME_ENTERED_BEFORE_ANY_ACTOR_AUTHENTICATION')
 $approvedRoot='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86'
 if([IO.Path]::GetFullPath($EvidenceDirectory).TrimEnd('\') -ne (Join-Path $approvedRoot 'RuntimeData')){throw 'RUNTIME_PRIMARY_DATA_LOCATION_REQUIRED'}
 $inputRoot=Join-Path $approvedRoot 'RuntimePrivate\Inputs'
 foreach($name in @('binding.json','workers.bin','source-manifest.json')){
  $item=Get-Item -LiteralPath (Join-Path $inputRoot $name);$acl=Get-Acl -LiteralPath $item.FullName
  if($item.Length -lt 1 -or $item.Length -gt 131072 -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or !$acl.AreAccessRulesProtected -or $acl.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne 'S-1-5-18'){throw 'PROTECTED_RUNTIME_INPUT_UNVERIFIED'}
 }
 $binding=Get-Content -LiteralPath (Join-Path $inputRoot 'binding.json') -Raw|ConvertFrom-Json
 if($binding.root -ne $approvedRoot -or $binding.custodianSid -ne $binding.runtimeSid -or $binding.runtimeSid -eq $binding.brokerSid -or $binding.runtimeSid -eq $binding.legacySid){throw 'ORIGINAL_RUNTIME_CUSTODY_ASSOCIATION_REQUIRED'}
 if($NoninteractiveDesktop -and (!$binding.desktopCreatorPid -or !$binding.desktopCreatorCreationUtc -or $binding.desktopCreatorSession -ne [M8StartupTests]::RuntimeSession())){throw 'ORIGINAL_DESKTOP_CREATOR_RUNTIME_SESSION_MISMATCH'}
 $primaryProof=[M8LocalFixtureTests]::RequireActualRuntimePrimary($binding.runtimeSid)
 [ordered]@{proof=$primaryProof;runtimeSid=$binding.runtimeSid;custodianSid=$binding.custodianSid}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'runtime-primary-proof.json') -Encoding UTF8
 $identity=[Security.Principal.WindowsIdentity]::GetCurrent()
 try{if($identity.User.Value -ne $binding.runtimeSid -or (New-Object Security.Principal.WindowsPrincipal($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'ACTUAL_STANDARD_RUNTIME_PRIMARY_REQUIRED'}}finally{$identity.Dispose()}
 foreach($file in @(ConvertFrom-PrivateRuntimeArray (Get-Content -LiteralPath (Join-Path $inputRoot 'source-manifest.json') -Raw) 512)){if((Get-FileHash -LiteralPath (Join-Path $approvedRoot $file.relative)).Hash.ToLowerInvariant() -ne $file.sha256){throw 'SEALED_TEST_HOST_SOURCE_SUBSTITUTED'}}
 $plain=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes((Join-Path $inputRoot 'workers.bin')),$null,[Security.Cryptography.DataProtectionScope]::LocalMachine)
 $credentials=@();try{$workers=@(ConvertFrom-PrivateRuntimeArray ([Text.Encoding]::UTF8.GetString($plain)) 2);foreach($worker in $workers){$password=ConvertTo-SecureString $worker.password -AsPlainText -Force;$credentials+=@(New-Object Management.Automation.PSCredential($worker.userName,$password))}}finally{[Array]::Clear($plain,0,$plain.Length);$workers=$null}
 if($credentials.Count -ne 2){throw 'STANDARD_WORKER_CREDENTIAL_BOUND'}
 $priorTemp=$env:TEMP;$priorTmp=$env:TMP
 $callerScope=[M8LocalFixtureTests]::BeginRuntimeCaller($binding.runtimeSid)
 $seal=[Action[string,string,string]]{
  param($path,$image,$coreRoot)
  $request=[ordered]@{path=$path;sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant();image=$image;imageSha256=$null;coreRoot=$coreRoot}
  if($image){$request.imageSha256=(Get-FileHash -LiteralPath $image).Hash.ToLowerInvariant()}
  $publication=Join-Path $EvidenceDirectory 'scope-publication.tmp';$published=Join-Path $EvidenceDirectory 'scope-to-seal.json'
  $request|ConvertTo-Json|Set-Content -LiteralPath $publication -Encoding UTF8
  if(Test-Path -LiteralPath $published){[IO.File]::Replace($publication,$published,[NullString]::Value)}else{[IO.File]::Move($publication,$published)}
  $waiting=[Diagnostics.Stopwatch]::StartNew();$resultPath=Join-Path $EvidenceDirectory 'scope-seal-result.json'
  while($waiting.ElapsedMilliseconds -lt 180000){if(Test-Path -LiteralPath $resultPath){$result=[M8LocalFixtureTests]::ReadSharedSealResult($resultPath)|ConvertFrom-Json;if($result.path -eq $path -and $result.sha256 -eq $request.sha256){return}};Start-Sleep -Milliseconds 100}
  throw 'ORIGINAL_NEW_PROFILE_SEAL_NOT_CONFIRMED'
 }
 try{
  $env:TEMP=Join-Path $approvedRoot 'Temp';$env:TMP=$env:TEMP
  if($StartupDiagnostic -or $NoninteractiveDesktop){
   $actor=@($credentials|Where-Object {$_.UserName -eq ($env:COMPUTERNAME+'\EM8CP06Broker')});if($actor.Count -ne 1){throw 'ORIGINAL_STARTUP_ACTOR_REQUIRED'}
   if(![M8StartupTests]::Run($profile,$PSScriptRoot,$actor[0].Password,$binding.brokerSid,$binding.runtimeSid,$EvidenceDirectory,$seal,$NoninteractiveDesktop.IsPresent)){throw 'STARTUP_DIAGNOSTIC_CLEANUP_UNCONFIRMED'}
   'STARTUP_DIAGNOSTIC_NATIVE_CLR_AND_WORKER_BOUNDARY_VERIFIED_NOT_PROTECTED_ACCEPTANCE'
   if($StartupDiagnostic){return}
  }
  if(!$NoninteractiveDesktop){foreach($name in @('EM8CP06Broker')){
   $credential=@($credentials | Where-Object {$_.UserName -eq ($env:COMPUTERNAME+'\'+$name)})
   if($credential.Count -ne 1){throw 'ORIGINAL_ACTOR_AUTHENTICATION_INPUT_MISSING'}
   if(![M8LocalFixtureTests]::Qualify($profile,$name,$credential[0].Password,$binding.brokerSid,$binding.runtimeSid,$EvidenceDirectory,$seal)){throw 'NATIVE_LOCAL_LAUNCH_QUALIFICATION_FAILED'}
  }}
  $signer=New-Object Security.Cryptography.RSACng(3072)
  try{
   $pin=Join-Path $EvidenceDirectory 'DisposableVerifierPin.cs'
   [IO.File]::WriteAllText($pin,('internal static class DisposableVerifierPin {internal const string Modulus="'+[Convert]::ToBase64String($signer.ExportParameters($false).Modulus)+'";}'))
   $sources=@($names|Where-Object {$_ -notlike '*.Tests.cs'})+@('PhaseA.M8.ChildAuthorization.cs','PhaseA.M8.DisposableFixedWorker.cs')
   $sources=@($sources|Select-Object -Unique|ForEach-Object {Join-Path $PSScriptRoot $_});$sources+=@($pin)
   $compiler=Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
   $image=Join-Path $EvidenceDirectory 'PhaseA.M8.DisposableFixedWorker.exe'
   Invoke-PrivateRuntimeCompiler $compiler $image $sources $EvidenceDirectory
   $manifest=@($sources+$compiler|ForEach-Object {[ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath $_).Hash.ToLowerInvariant()}})
   $manifest|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'disposable-build-inputs.json') -Encoding UTF8
   $artifact=[ordered]@{path=$image;bytes=(Get-Item -LiteralPath $image).Length;sha256=(Get-FileHash -LiteralPath $image).Hash.ToLowerInvariant();entry='M8DisposableFixedWorker';purpose='DISPOSABLE_CP06_ONLY'}
   $artifact|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'candidate-review-request.json') -Encoding UTF8
   $review=Join-Path $inputRoot 'artifact-review.json';$waiting=[Diagnostics.Stopwatch]::StartNew();$approved=$false
   while($waiting.ElapsedMilliseconds -lt 600000){if(Test-Path -LiteralPath $review){$record=Get-Content -LiteralPath $review -Raw|ConvertFrom-Json;$acl=Get-Acl -LiteralPath $review;if($record.sha256 -eq $artifact.sha256 -and $record.purpose -eq 'DISPOSABLE_CP06_ONLY' -and $acl.AreAccessRulesProtected -and $acl.GetOwner([Security.Principal.SecurityIdentifier]).Value -eq 'S-1-5-18'){$approved=$true;break}};Start-Sleep -Milliseconds 100}
   if(!$approved){throw 'DISPOSABLE_ARTIFACT_INDEPENDENT_REVIEW_REQUIRED'}
   $broker=@($credentials|Where-Object {$_.UserName -eq ($env:COMPUTERNAME+'\EM8CP06Broker')});$legacy=@($credentials|Where-Object {$_.UserName -eq ($env:COMPUTERNAME+'\EM8CP06Legacy')})
   [M8LocalFixtureTests]::RunProtectedMatrix($profile,$image,$signer.Key,$signer.ExportParameters($false),$binding.runtimeSid,$binding.brokerSid,$binding.legacySid,$broker[0].Password,$legacy[0].Password,$EvidenceDirectory,$seal,$NoninteractiveDesktop.IsPresent)
  }finally{$signer.Dispose()}
 }finally{
  $env:TEMP=$priorTemp;$env:TMP=$priorTmp;foreach($credential in $credentials){$credential.Password.Dispose()}
  try{$callerScope.Dispose();[IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'runtime-caller-cleanup.json'),'{"restoredAndClosed":true}')}catch{[IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'runtime-caller-cleanup.json'),'{"restoredAndClosed":false}');throw}
 }
 'RUNTIME_PRIMARY_QUALIFICATION_AND_COMPLETE_PROTECTED_MATRIX_PASSED';return
}
$signer=New-Object Security.Cryptography.RSACng(3072)
try{
 $pin=Join-Path $EvidenceDirectory 'DisposableVerifierPin.cs'
 [IO.File]::WriteAllText($pin,('internal static class DisposableVerifierPin {internal const string Modulus="'+[Convert]::ToBase64String($signer.ExportParameters($false).Modulus)+'";}'))
 # The disposable child uses the SAME M1 filesystem/M4 fixture foundations and
 # CP-06 held-object implementation as the manager, without copying native owners.
 $sources=@($names|Where-Object {$_ -notlike '*.Tests.cs'})+@('PhaseA.M8.ChildAuthorization.cs','PhaseA.M8.DisposableFixedWorker.cs')
 $sources=@($sources|Select-Object -Unique|ForEach-Object {Join-Path $PSScriptRoot $_})
 $sources+=@($pin)
 $compiler=Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
 $image=Join-Path $EvidenceDirectory 'PhaseA.M8.DisposableFixedWorker.exe'
 Invoke-PrivateRuntimeCompiler $compiler $image $sources $EvidenceDirectory
 $sources+=$compiler
 $sources|ForEach-Object {Get-FileHash $_}|Export-Csv (Join-Path $EvidenceDirectory 'build-input-hashes.csv') -NoTypeInformation -Encoding UTF8
 Get-FileHash $image|Export-Csv (Join-Path $EvidenceDirectory 'child-artifact.csv') -NoTypeInformation -Encoding UTF8
 if($BuildOnly){'COMPILED_DISPOSABLE_ARTIFACT_NOT_EXECUTED';return}
 if($ControlsOnly){
  $hash=(Get-FileHash -LiteralPath $image).Hash.ToLowerInvariant();$waiting=[Diagnostics.Stopwatch]::StartNew();$review=Join-Path $EvidenceDirectory 'controls-artifact-review.json';$approved=$false
  while($waiting.ElapsedMilliseconds -lt 600000){if(Test-Path -LiteralPath $review){$record=Get-Content -LiteralPath $review -Raw|ConvertFrom-Json;if($record.sha256 -eq $hash -and $record.purpose -eq 'DISPOSABLE_CP06_CONTROLS_ONLY'){$approved=$true;break}};Start-Sleep -Milliseconds 100}
  if(!$approved){throw 'DISPOSABLE_CONTROLS_ARTIFACT_REVIEW_REQUIRED'}
 }
 if($ResumeGateOnly){[M8EndToEndTests]::ResumeGate($profile,$image);return}
 [M8EndToEndTests]::Run($profile,$image,$signer.Key,$EvidenceDirectory,$Smoke.IsPresent,$RequireProtectedExecution.IsPresent,$ControlsOnly.IsPresent)
}finally{$signer.Dispose()}
