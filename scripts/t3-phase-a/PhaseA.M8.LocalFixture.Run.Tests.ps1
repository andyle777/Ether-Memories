param([Parameter(Mandatory)][string]$EvidenceDirectory,[switch]$NoninteractiveDesktop)
$ErrorActionPreference='Stop'
# One explicit test invocation; finally covers Initial as well as runtime.
# No persistent service, task, arbitrary command or alternate M8 process factory.
if($NoninteractiveDesktop){
 # These same fixed inputs are copied by M8StartupTests.Run. Reject an
 # incomplete package before staging, elevation or disposable provisioning.
 # Presence is not artifact approval; existing identity/review checks remain.
 foreach($startupName in @('PhaseA.M8.Startup.Native.exe','PhaseA.M8.Startup.Managed.exe','PhaseA.M8.Startup.Worker.exe')){
  if(!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $startupName) -PathType Leaf)){throw ('STARTUP_INPUT_NOT_STAGED:'+$startupName)}
 }
}
$approvedEvidence='C:\Users\lilan\AppData\Local\Temp\ether-m8-cp06-runtime-primary-e44aab9d218149be8fb463df7f8e975e\attempt-7'
if([IO.Path]::GetFullPath($EvidenceDirectory).TrimEnd('\') -ne $approvedEvidence){throw 'ORIGINAL_RUNTIME_EVIDENCE_REQUIRED'}
$retentionDirectory=Join-Path 'C:\Users\lilan\AppData\Local\Temp' ('em8-e44aab9d218149be8fb463df7f8e975e-'+[IO.Path]::GetFileName($approvedEvidence))
if(Test-Path -LiteralPath (Join-Path $EvidenceDirectory 'provision-state.json')){throw 'ONE_SHOT_QUALIFICATION_EVIDENCE_ALREADY_USED'}
$identity=[Security.Principal.WindowsIdentity]::GetCurrent()
try{if($identity.User.Value -ne 'S-1-5-21-3074537918-2014470270-1281219890-1001' -or (New-Object Security.Principal.WindowsPrincipal($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'NON_ELEVATED_PRIVATE_HOST_REQUIRED'}}finally{$identity.Dispose()}
foreach($file in @('PhaseA.M8.LocalFixture.Provision.ps1','PhaseA.M8.LocalFixture.Privileges.Tests.cs')){Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination (Join-Path $EvidenceDirectory $file)}
$package=Join-Path $EvidenceDirectory 'source-package';$packageScripts=Join-Path $package 'scripts\t3-phase-a';[void][IO.Directory]::CreateDirectory($packageScripts)
Get-ChildItem -LiteralPath $PSScriptRoot -File|ForEach-Object {Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $packageScripts $_.Name)}
$vectors=Join-Path $package 'docs\t3\checkpoints\f5d-m8\review-vectors';[void][IO.Directory]::CreateDirectory($vectors)
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Copy-Item -LiteralPath (Join-Path $repo 'docs\t3\checkpoints\f5d-m8\review-vectors\machine-profile.payload.json') -Destination (Join-Path $vectors 'machine-profile.payload.json')
$wrapper=Join-Path $EvidenceDirectory 'Reviewed-Admin.ps1'
function New-RuntimePrimaryStartInfo([Management.Automation.PSCredential]$credential){
 if($credential.UserName -ne ($env:COMPUTERNAME+'\EM8CP06Runtime')){throw 'ONLY_ORIGINAL_RUNTIME_BOOTSTRAP_IDENTITY_ALLOWED'}
 $root='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86'
 $source=Join-Path $root 'RuntimePrivate\Source'
 $data=Join-Path $root 'RuntimeData'
 $info=New-Object Diagnostics.ProcessStartInfo
 $info.FileName=Join-Path ([Environment]::SystemDirectory) 'WindowsPowerShell\v1.0\powershell.exe'
 $info.Arguments='-NoProfile -NonInteractive -File "'+(Join-Path $source 'scripts\t3-phase-a\PhaseA.M8.LocalFixture.RuntimeEntry.Tests.ps1')+'" -EvidenceDirectory "'+$data+'" -LocalQualification'
 if($NoninteractiveDesktop){$info.Arguments+=' -NoninteractiveDesktop'}
 $info.UseShellExecute=$false;$info.LoadUserProfile=$false;$info.CreateNoWindow=$true;$info.WindowStyle='Hidden'
 $info.UserName='EM8CP06Runtime';$info.Domain=$env:COMPUTERNAME;$info.Password=$credential.Password
 $info.WorkingDirectory=$source
 $info.EnvironmentVariables.Clear()
 foreach($name in @('SystemRoot','WINDIR')){$info.EnvironmentVariables[$name]=[Environment]::GetFolderPath([Environment+SpecialFolder]::Windows)}
 $info.EnvironmentVariables['PATH']=[Environment]::SystemDirectory
 $info.EnvironmentVariables['COMPUTERNAME']=[Environment]::MachineName;$info.EnvironmentVariables['USERNAME']='EM8CP06Runtime';$info.EnvironmentVariables['USERDOMAIN']=[Environment]::MachineName
 foreach($name in @('TEMP','TMP')){$info.EnvironmentVariables[$name]=Join-Path $root 'Temp'}
 $scratch=Join-Path $root 'RuntimePrivate\Scratch'
 $info.EnvironmentVariables['USERPROFILE']=$scratch;$info.EnvironmentVariables['LOCALAPPDATA']=Join-Path $scratch 'Local';$info.EnvironmentVariables['APPDATA']=Join-Path $scratch 'Roaming'
 return $info
}
function Start-RuntimePrimaryHost($info){return [Diagnostics.Process]::Start($info)}
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class CP06OuterHostNativeClose {
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool CloseHandle(IntPtr handle);
 public static bool Close(SafeHandle handle){bool held=false;try{handle.DangerousAddRef(ref held);if(handle.IsInvalid||handle.IsClosed)return false;return CloseHandle(handle.DangerousGetHandle());}finally{handle.SetHandleAsInvalid();if(held)handle.DangerousRelease();}}
 public static byte[] ReadSharedBytes(string path,Action whileOpen=null){
  var input=new System.IO.FileStream(path,System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.ReadWrite|System.IO.FileShare.Delete);
  try{long length=input.Length;if(length<1||length>8192)throw new InvalidOperationException("SEAL_REQUEST_BOUND");if(whileOpen!=null)whileOpen();var bytes=new byte[(int)length];int offset=0;while(offset<bytes.Length){int read=input.Read(bytes,offset,bytes.Length-offset);if(read<1)throw new InvalidOperationException("SEAL_REQUEST_INCOMPLETE");offset+=read;}if(input.ReadByte()!=-1)throw new InvalidOperationException("SEAL_REQUEST_BOUND");return bytes;}
  finally{bool closed=false;try{closed=Close(input.SafeFileHandle);}finally{input.Dispose();}if(!closed)throw new InvalidOperationException("SEAL_REQUEST_READER_CLOSE_UNCONFIRMED");}
 }
}
'@
function Close-OriginalRuntimeHost($process){
 if($script:hostCloseAttempted){return $script:hostCloseConfirmed}
 $script:hostCloseAttempted=$true
 if(!$process.WaitForExit(0)){throw 'ORIGINAL_RUNTIME_HOST_STILL_ACTIVE'}
 $script:hostCloseConfirmed=[CP06OuterHostNativeClose]::Close($process.SafeHandle)
 [ordered]@{attempted=$true;confirmed=$script:hostCloseConfirmed}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'outer-runtime-handle-close.json') -Encoding UTF8
 $process.Dispose();return $script:hostCloseConfirmed
}
function Copy-OriginalRuntimeTree([string]$root,[string]$target){
 Assert-OriginalRetention
 $scope='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86\'
 $root=[IO.Path]::GetFullPath($root).TrimEnd('\');$target=[IO.Path]::GetFullPath($target).TrimEnd('\')
 if(!$root.StartsWith($scope,[StringComparison]::OrdinalIgnoreCase) -or $target -notin @((Join-Path $retentionDirectory 'runtime-data-archive'),(Join-Path $retentionDirectory 'retained-temp-scopes'))){throw 'RUNTIME_ARCHIVE_SCOPE_SUBSTITUTED'}
 if(([IO.File]::GetAttributes($root)-band [IO.FileAttributes]::ReparsePoint)-ne 0){throw 'RUNTIME_ARCHIVE_REPARSE_REJECTED'}
 $pending=New-Object 'Collections.Generic.Stack[string]';$pending.Push($root);$count=0;$bytes=0L
 while($pending.Count){$directory=$pending.Pop();foreach($entry in [IO.Directory]::EnumerateFileSystemEntries($directory)){
  $attributes=[IO.File]::GetAttributes($entry);if(($attributes-band [IO.FileAttributes]::ReparsePoint)-ne 0){throw 'RUNTIME_ARCHIVE_REPARSE_REJECTED'}
  if(($attributes-band [IO.FileAttributes]::Directory)-ne 0){$pending.Push($entry);continue}
  $count++;$bytes+=([IO.FileInfo]$entry).Length;if($count -gt 4096 -or $bytes -gt 67108864){throw 'RUNTIME_ARCHIVE_CAPACITY_EXCEEDED'}
  $destination=Join-Path $target $entry.Substring($root.Length+1);[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination));Copy-Item -LiteralPath $entry -Destination $destination
 }}
}
function Assert-OriginalRetention([switch]$Create){
 if($Create){
  if(Test-Path -LiteralPath $retentionDirectory){throw 'RETENTION_NAMESPACE_ALREADY_EXISTS'}
  [void][IO.Directory]::CreateDirectory($retentionDirectory)
  $acl=New-Object Security.AccessControl.DirectorySecurity;$acl.SetAccessRuleProtection($true,$false)
  $sid=New-Object Security.Principal.SecurityIdentifier('S-1-5-21-3074537918-2014470270-1281219890-1001');$acl.SetOwner($sid)
  foreach($principal in @($sid.Value,'S-1-5-18','S-1-5-32-544')){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($principal)),'FullControl','ContainerInherit,ObjectInherit','None','Allow')))}
  Set-Acl -LiteralPath $retentionDirectory -AclObject $acl
  [IO.File]::WriteAllText((Join-Path $retentionDirectory 'original-evidence.txt'),$EvidenceDirectory)
 }
 for($cursor=New-Object IO.DirectoryInfo($retentionDirectory);$cursor;$cursor=$cursor.Parent){if(($cursor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'RETENTION_REPARSE_REJECTED'}}
 $acl=Get-Acl -LiteralPath $retentionDirectory
 if(!$acl.AreAccessRulesProtected -or $acl.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne 'S-1-5-21-3074537918-2014470270-1281219890-1001'){throw 'RETENTION_OWNER_UNVERIFIED'}
 $marker=Get-Item -LiteralPath (Join-Path $retentionDirectory 'original-evidence.txt')
 if(($marker.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or $marker.Length -gt 1024 -or [IO.File]::ReadAllText($marker.FullName) -ne $EvidenceDirectory){throw 'RETENTION_ASSOCIATION_SUBSTITUTED'}
}
Assert-OriginalRetention -Create
@'
param([ValidateSet('Initial','Seal','Review','Desktops','Rollback')][string]$Mode)
$ErrorActionPreference='Stop'
try{& (Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Provision.ps1') -Mode $Mode -EvidenceDirectory $PSScriptRoot *> (Join-Path $PSScriptRoot ('admin-'+$Mode+'.log'));Set-Content -LiteralPath (Join-Path $PSScriptRoot ('admin-'+$Mode+'-exit.txt')) -Value 0;exit 0}
catch{$_|Out-String|Set-Content -LiteralPath (Join-Path $PSScriptRoot ('admin-'+$Mode+'-error.txt'));Set-Content -LiteralPath (Join-Path $PSScriptRoot ('admin-'+$Mode+'-exit.txt')) -Value 1;exit 1}
'@|Set-Content -LiteralPath $wrapper -Encoding UTF8
function Invoke-ReviewedAdministrator([string]$mode){
 $process=Start-Process -FilePath 'powershell.exe' -Verb RunAs -WindowStyle Hidden -ArgumentList @('-NoProfile','-NonInteractive','-File',('"'+$wrapper+'"'),'-Mode',$mode) -PassThru
 if($mode -eq 'Initial'){$script:initialProcessStarted=$true;$script:initialProcessSettled=$false}
 try{
  [pscustomobject]@{mode=$mode;pid=$process.Id;creationUtc=$process.StartTime.ToUniversalTime().ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory ('admin-'+$mode+'-process.json')) -Encoding UTF8
  $null=$process.Handle
  while(!$process.WaitForExit(1000)){};if($process.ExitCode -ne 0){throw ('REVIEWED_'+$mode+'_FAILED_EXIT_'+$process.ExitCode)}
 }finally{
  # An interrupted wait must settle this original helper before Rollback can
  # revoke/delete. Disposing a Process object alone does not stop its process.
  if(!$process.HasExited -and !$process.WaitForExit(15000)){$process.Kill();if(!$process.WaitForExit(15000)){throw 'ORIGINAL_ADMINISTRATOR_HELPER_EXIT_UNCONFIRMED'}}
  if($mode -eq 'Initial'){$script:initialProcessSettled=$true}
  $process.Dispose()
 }
}
$desktopHelperProcess=$null
function Start-OriginalDesktopProvisioner {
 $script:desktopHelperProcess=Start-Process -FilePath 'powershell.exe' -Verb RunAs -WindowStyle Hidden -ArgumentList @('-NoProfile','-NonInteractive','-File',('"'+$wrapper+'"'),'-Mode','Desktops') -PassThru
 $null=$script:desktopHelperProcess.Handle
 $record=[ordered]@{pid=$script:desktopHelperProcess.Id;creationUtc=$script:desktopHelperProcess.StartTime.ToUniversalTime().ToString('o');session=$script:desktopHelperProcess.SessionId}
 $record|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'original-desktop-helper.json') -Encoding UTF8
 $watch=[Diagnostics.Stopwatch]::StartNew();$ready=Join-Path $EvidenceDirectory 'desktop-ready.json'
 while(!(Test-Path -LiteralPath $ready)){if($script:desktopHelperProcess.WaitForExit(100)){throw 'ORIGINAL_DESKTOP_CREATOR_FAILED'};if($watch.ElapsedMilliseconds -ge 180000){throw 'ORIGINAL_DESKTOP_READY_NOT_CONFIRMED'}}
 $proof=Get-Content -LiteralPath $ready -Raw|ConvertFrom-Json
 if(!$proof.ready -or $proof.pid -ne $record.pid -or $proof.creationUtc -ne $record.creationUtc -or $proof.session -ne $record.session -or $proof.ownerSid -ne 'S-1-5-21-3074537918-2014470270-1281219890-1001'){throw 'ORIGINAL_DESKTOP_PROVISIONER_ASSOCIATION_INVALID'}
}
function Stop-OriginalDesktopProvisioner {
 if(!$script:desktopHelperProcess){return}
 $script:desktopCustodyRetained=$true
 $process=$script:desktopHelperProcess;$settled=$false
 $originalPid=$process.Id;$originalCreation=$process.StartTime.ToUniversalTime().ToString('o')
 try{
  [IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'desktop-release.txt'),'ORIGINAL_RUNTIME_EXIT_CONFIRMED')
  $settled=$process.WaitForExit(15000)
  $closeRecord=Join-Path $EvidenceDirectory 'desktop-close.json'
  $proof=$null;if(Test-Path -LiteralPath $closeRecord){$proof=Get-Content -LiteralPath $closeRecord -Raw|ConvertFrom-Json}
  $confirmed=$proof -and $proof.closed -and $proof.pid -eq $originalPid -and $proof.creationUtc -eq $originalCreation
  if(!$settled -or !$confirmed){$script:desktopCustodyRetained=$true;throw 'ORIGINAL_DESKTOP_CUSTODY_RETAINED_NO_BLIND_CLOSE_OR_ROLLBACK'}
  $script:desktopCustodyRetained=$false
 }finally{
  if(!$settled){$script:desktopCustodyRetained=$true}
  $closed=[CP06OuterHostNativeClose]::Close($process.SafeHandle)
  [ordered]@{exitObserved=$settled;retainedOriginalUserCustody=([bool]$script:desktopCustodyRetained);pid=$originalPid;creationUtc=$originalCreation;nativeCloseConfirmed=$closed}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'desktop-helper-handle-close.json') -Encoding UTF8
  $process.Dispose();if(!$closed){throw 'ORIGINAL_DESKTOP_HELPER_HANDLE_CLOSE_UNCONFIRMED'}
 }
}
$hostProcess=$null;$originalHostStartUtc=$null;$qualExit=1;$rollbackExit=1
try{
 Invoke-ReviewedAdministrator 'Initial'
 if($NoninteractiveDesktop){Start-OriginalDesktopProvisioner}
 $credentials=@(Import-Clixml -LiteralPath 'C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86\Secrets\actors.clixml')
 try{$runtime=@($credentials|Where-Object {$_.UserName -eq ($env:COMPUTERNAME+'\EM8CP06Runtime')});if($runtime.Count -ne 1){throw 'ORIGINAL_RUNTIME_BOOTSTRAP_CREDENTIAL_REQUIRED'};$hostProcess=Start-RuntimePrimaryHost (New-RuntimePrimaryStartInfo $runtime[0])}finally{foreach($credential in $credentials){$credential.Password.Dispose()}}
 $null=$hostProcess.Handle
 $originalHostStartUtc=$hostProcess.StartTime.ToUniversalTime().ToString('o')
 [pscustomobject]@{pid=$hostProcess.Id;creationUtc=$originalHostStartUtc;invocation='LocalQualification';qualificationChildNeverResumed=$true;matrixRequiresReviewedArtifact=$true}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'original-test-host.json') -Encoding UTF8
 $wait=[Diagnostics.Stopwatch]::StartNew()
 $runtimeData='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86\RuntimeData';$sealedRequest=$null;$artifactReviewed=$false;$candidatePublished=$false
 while(!$hostProcess.WaitForExit(250)){
  $requestPath=Join-Path $runtimeData 'scope-to-seal.json'
  if(Test-Path -LiteralPath $requestPath){$bytes=[CP06OuterHostNativeClose]::ReadSharedBytes($requestPath);$digest=[Security.Cryptography.SHA256]::Create();try{$hash=[BitConverter]::ToString($digest.ComputeHash($bytes)).Replace('-','')}finally{$digest.Dispose()};if($hash -ne $sealedRequest){[IO.File]::WriteAllBytes((Join-Path $EvidenceDirectory 'scope-to-seal.json'),$bytes);Invoke-ReviewedAdministrator 'Seal';$publish=Join-Path $runtimeData 'scope-result-publication.tmp';Copy-Item -LiteralPath (Join-Path $EvidenceDirectory 'scope-seal-result.json') -Destination $publish;$destination=Join-Path $runtimeData 'scope-seal-result.json';if(Test-Path -LiteralPath $destination){[IO.File]::Replace($publish,$destination,[NullString]::Value)}else{[IO.File]::Move($publish,$destination)};$sealedRequest=$hash}}
  if(!$candidatePublished -and (Test-Path -LiteralPath (Join-Path $runtimeData 'candidate-review-request.json'))){
   foreach($name in @('candidate-review-request.json','disposable-build-inputs.json','DisposableVerifierPin.cs','PhaseA.M8.DisposableFixedWorker.exe','compiler-exit.json','compiler.stdout.txt','compiler.stderr.txt')){
    $source=Join-Path $runtimeData $name;$item=Get-Item -LiteralPath $source
    if(($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or $item.Length -gt 2097152){throw 'DISPOSABLE_ARTIFACT_REVIEW_BOUND'}
    $before=(Get-FileHash -LiteralPath $source).Hash;$destination=Join-Path $EvidenceDirectory $name;Copy-Item -LiteralPath $source -Destination $destination
    if((Get-FileHash -LiteralPath $source).Hash -ne $before -or (Get-FileHash -LiteralPath $destination).Hash -ne $before){throw 'DISPOSABLE_ARTIFACT_REVIEW_SUBSTITUTED'}
   }
   $candidatePublished=$true
  }
  if(!$artifactReviewed -and $candidatePublished -and (Test-Path -LiteralPath (Join-Path $EvidenceDirectory 'artifact-review-approved.json'))){Invoke-ReviewedAdministrator 'Review';$artifactReviewed=$true}
  if($wait.ElapsedMilliseconds -ge 1800000){throw 'DISPOSABLE_QUALIFICATION_HOST_WAIT_EXPIRED'}
 }
 $qualExit=$hostProcess.ExitCode
 Add-Content -LiteralPath (Join-Path $EvidenceDirectory 'exits.txt') -Value ('NATIVE_QUALIFICATION_EXIT='+$qualExit)
}catch{
 $_|Out-String|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'original-orchestration-error.txt') -Encoding UTF8
 throw
}finally{
 try{
  if($hostProcess -and !$hostProcess.HasExited){$hostProcess.Kill();if(!$hostProcess.WaitForExit(15000)){throw 'ORIGINAL_TEST_HOST_EXIT_UNCONFIRMED'}}
  if($NoninteractiveDesktop){try{Stop-OriginalDesktopProvisioner}catch{$_|Out-String|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'desktop-close-error.txt') -Encoding UTF8;$script:desktopCloseUnconfirmed=$true}}
  if($hostProcess){if(!$hostProcess.WaitForExit(0)){throw 'ORIGINAL_TEST_HOST_EXIT_UNCONFIRMED'};[ordered]@{operatorSid='S-1-5-21-3074537918-2014470270-1281219890-1001';root='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86';pid=$hostProcess.Id;creationUtc=$originalHostStartUtc;invocation='LocalQualification';exitObserved=$true;exitCode=$hostProcess.ExitCode}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'original-test-host-exit.json') -Encoding UTF8}
  $runtimeData='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86\RuntimeData'
  if(Test-Path -LiteralPath $runtimeData){
   $target=Join-Path $retentionDirectory 'runtime-data-archive';[void][IO.Directory]::CreateDirectory($target)
   [ordered]@{evidence=$EvidenceDirectory;archive=$retentionDirectory}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'retention-location.json') -Encoding UTF8
   Copy-OriginalRuntimeTree $runtimeData $target
   # Runtime outputs remain separate from the original supervisor's journal
   # and trusted sealing records, including when reconciliation is partial.
   foreach($name in @('qualification-started.txt','qualification-cleanup.json','runtime-caller-cleanup.json','runtime-primary-proof.json','cross-identity-EM8CP06Broker.log','cross-identity-EM8CP06Legacy.log','protected-matrix.log','native-qualification.log','native-qualification.stderr.txt','startup-Native.log','startup-Managed.log','startup-Worker.log','startup-authentication.log','startup-cleanup.txt')){
    $entry=Join-Path $target $name;if(Test-Path -LiteralPath $entry){Copy-Item -LiteralPath $entry -Destination (Join-Path $EvidenceDirectory $name)}
   }
  }
  $temp='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86\Temp';$target=Join-Path $retentionDirectory 'retained-temp-scopes'
  if(Test-Path -LiteralPath $temp){Copy-OriginalRuntimeTree $temp $target}
  if(!(Test-Path -LiteralPath (Join-Path $EvidenceDirectory 'qualification-started.txt'))){[ordered]@{operatorSid='S-1-5-21-3074537918-2014470270-1281219890-1001';root='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86';noRuntimeEntered=$true}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'pre-runtime-abort.json') -Encoding UTF8}
 }catch{
  $_|Out-String|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'original-archive-error.txt') -Encoding UTF8
  throw
 }finally{
  try{try{if($hostProcess){[void](Close-OriginalRuntimeHost $hostProcess)}}finally{if($script:initialProcessStarted -and !$script:initialProcessSettled){throw 'INITIAL_HELPER_NOT_SETTLED_NO_CONCURRENT_ROLLBACK'};if($script:desktopCustodyRetained -or $script:desktopCloseUnconfirmed){[IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'rollback-deferred.txt'),'ORIGINAL_USER_CUSTODY_UNRESOLVED_NO_ACCOUNT_RIGHT_OR_FIXTURE_DELETION')}elseif(Test-Path -LiteralPath (Join-Path $EvidenceDirectory 'provision-state.json')){Invoke-ReviewedAdministrator 'Rollback';$rollbackExit=0}}}finally{Add-Content -LiteralPath (Join-Path $EvidenceDirectory 'exits.txt') -Value ('ADMIN_ROLLBACK_EXIT='+$rollbackExit)}
 }
}
if($qualExit -ne 0 -or $rollbackExit -ne 0 -or $script:desktopCloseUnconfirmed){throw 'NATIVE_QUALIFICATION_OR_ROLLBACK_FAILED'}
'QUALIFICATION_PASSED_AND_CHECKED_ROLLBACK_COMPLETED'
