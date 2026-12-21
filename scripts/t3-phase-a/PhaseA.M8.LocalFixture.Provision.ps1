param([Parameter(Mandatory)][ValidateSet('Initial','Seal','Review','Desktops','Rollback')][string]$Mode,
 [Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
# Owner-approved, fresh objects only. This is a disposable test provisioner,
# not a production bootstrap loader, authority issuer or background service.
$fixtureRoot='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86'
$operatorSid='S-1-5-21-3074537918-2014470270-1281219890-1001'
$actorNames=@('EM8CP06Broker','EM8CP06Legacy','EM8CP06Runtime')
$identity=[Security.Principal.WindowsIdentity]::GetCurrent()
try{
 if($identity.User.Value -ne $operatorSid -or !(New-Object Security.Principal.WindowsPrincipal($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'ORIGINAL_APPROVED_ADMINISTRATOR_REQUIRED'}
}finally{$identity.Dispose()}
if(!(Test-Path -LiteralPath $EvidenceDirectory -PathType Container)){throw 'ORIGINAL_EVIDENCE_DIRECTORY_REQUIRED'}
if([IO.Path]::GetFullPath($EvidenceDirectory).TrimEnd('\') -ne 'C:\Users\lilan\AppData\Local\Temp\ether-m8-cp06-runtime-primary-e44aab9d218149be8fb463df7f8e975e\attempt-7'){throw 'ORIGINAL_EVIDENCE_DIRECTORY_SUBSTITUTED'}
$retentionDirectory=Join-Path 'C:\Users\lilan\AppData\Local\Temp' ('em8-e44aab9d218149be8fb463df7f8e975e-'+[IO.Path]::GetFileName($EvidenceDirectory))
$statePath=Join-Path $EvidenceDirectory 'provision-state.json'
function Assert-Path([string]$path){
 $full=[IO.Path]::GetFullPath($path).TrimEnd('\')
 if($full -ne $fixtureRoot -and !$full.StartsWith($fixtureRoot+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'OUTSIDE_APPROVED_NEW_NAMESPACE'}
 for($cursor=$full;$cursor;$cursor=[IO.Path]::GetDirectoryName($cursor)){
  if(Test-Path -LiteralPath $cursor){if(([IO.File]::GetAttributes($cursor) -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'REPARSE_ROUTE_REJECTED'}}
 }
 return $full
}
$native=@'
using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
public sealed class CP06NewObjectPrivileges : IDisposable {
 [StructLayout(LayoutKind.Sequential)]struct Privilege {public uint Count,Low;public int High;public uint Attributes;}
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out SafeFileHandle token);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool LookupPrivilegeValue(string system,string name,out long id);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool AdjustTokenPrivileges(SafeFileHandle token,bool disable,ref Privilege state,uint length,out Privilege previous,out uint needed);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool CloseHandle(IntPtr handle);
 [StructLayout(LayoutKind.Sequential)]struct Attributes {public int Length;public IntPtr Descriptor;public int Inherit;}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateDirectoryW(string path,ref Attributes attributes);
 public static void CreateDirectoryNew(string path,byte[] descriptor){IntPtr memory=Marshal.AllocHGlobal(descriptor.Length);try{Marshal.Copy(descriptor,0,memory,descriptor.Length);var attributes=new Attributes{Length=Marshal.SizeOf(typeof(Attributes)),Descriptor=memory};if(!CreateDirectoryW(path,ref attributes))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}finally{Marshal.FreeHGlobal(memory);}}
 SafeFileHandle token;Privilege previous;bool changed,closeAttempted,closeConfirmed;
 public CP06NewObjectPrivileges(){
  if(!OpenProcessToken(GetCurrentProcess(),0x28,out token))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
  try{long id;if(!LookupPrivilegeValue(null,"SeRestorePrivilege",out id))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   var enable=new Privilege{Count=1,Low=(uint)id,High=(int)(id>>32),Attributes=2};uint needed;
   bool ok=AdjustTokenPrivileges(token,false,ref enable,16,out previous,out needed);int error=Marshal.GetLastWin32Error();changed=ok&&error==0;
   if(!changed)throw new System.ComponentModel.Win32Exception(error);
  }catch{Dispose();throw;}
 }
 public void Dispose(){bool restored=true,closed=true;try{if(changed){Privilege ignored;uint needed;restored=AdjustTokenPrivileges(token,false,ref previous,16,out ignored,out needed)&&Marshal.GetLastWin32Error()==0;changed=false;}}
  finally{if(closeAttempted)closed=closeConfirmed;else if(token!=null&&!token.IsInvalid){closeAttempted=true;try{closeConfirmed=closed=CloseHandle(token.DangerousGetHandle());}finally{token.SetHandleAsInvalid();}}}
  if(!restored||!closed)throw new InvalidOperationException("PROVISIONER_PRIVILEGE_RESTORE_OR_CLOSE_UNVERIFIED");
 }
}
'@
Add-Type -TypeDefinition $native
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Privileges.Tests.cs')
Add-Type -AssemblyName System.Security
function Get-RuntimePrivilegeHolders {return [CP06FixtureLsa]::Holders()}
function Invoke-RuntimePrivilegeChange([string]$sid,[bool]$adding){[CP06FixtureLsa]::Change($sid,$adding)}
function Set-RuntimePrivilegeAssignment($state,[bool]$adding){
 $runtime=@($state.actors|Where-Object name -eq 'EM8CP06Runtime')
 if($runtime.Count -ne 1 -or $runtime[0].sid -eq $operatorSid -or @($state.actors|Where-Object {$_.name -ne 'EM8CP06Runtime' -and $_.sid -eq $runtime[0].sid}).Count){throw 'ORIGINAL_RUNTIME_RIGHTS_TARGET_REQUIRED'}
 try{$actual=Get-LocalUser -Name 'EM8CP06Runtime' -ErrorAction Stop;if($actual.SID.Value -ne $runtime[0].sid -or $runtime[0].removed){throw 'RUNTIME_ACCOUNT_SUBSTITUTED'}}catch{if($adding -or $_.FullyQualifiedErrorId -notlike 'UserNotFound*' -or !$runtime[0].removalAttempted){throw}}
 if($adding){
  if($state.rightsAssignmentAttempted){throw 'RUNTIME_RIGHTS_ASSIGNMENT_ALREADY_ATTEMPTED'}
  $state.rightsAssignmentAttempted=$true;$state|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $statePath -Encoding UTF8
  Invoke-RuntimePrivilegeChange $runtime[0].sid $true
 }elseif(!$state.rightsRemoved){
  $state.rightsRemovalAttempted=$true;$state|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $statePath -Encoding UTF8
  if($state.rightsAssignmentAttempted){Invoke-RuntimePrivilegeChange $runtime[0].sid $false}
 }
 $after=Get-RuntimePrivilegeHolders
 foreach($key in @('SeAssignPrimaryTokenPrivilege','SeIncreaseQuotaPrivilege')){
  $expected=@($state.rightsBefore.$key);if($adding){$expected+=@($runtime[0].sid)}
  if((@($expected|Sort-Object -Unique)-join ',') -ne (@($after.$key|Sort-Object -Unique)-join ',')){throw 'EXISTING_RIGHTS_OR_RUNTIME_ASSIGNMENT_MISMATCH'}
 }
 if(!$adding){$state.rightsRemoved=$true}
 $state|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $statePath -Encoding UTF8
}
function New-SealedDirectory([string]$path,[string[]]$readers=@(),[string]$writer=$null){
 $path=Assert-Path $path;if(Test-Path -LiteralPath $path){throw 'NEW_DIRECTORY_ALREADY_EXISTS'}
 $sd=New-Object Security.AccessControl.DirectorySecurity
 $sd.SetAccessRuleProtection($true,$false);$sd.SetOwner((New-Object Security.Principal.SecurityIdentifier('S-1-5-18')))
 foreach($sid in @('S-1-5-18','S-1-5-32-544',$operatorSid)){$sd.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','ContainerInherit,ObjectInherit','None','Allow')))}
 foreach($sid in $readers){$sd.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'ReadAndExecute','ContainerInherit,ObjectInherit','None','Allow')))}
 if($writer){$sd.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($writer)),'FullControl','ContainerInherit,ObjectInherit','None','Allow')))}
 [CP06NewObjectPrivileges]::CreateDirectoryNew($path,$sd.GetSecurityDescriptorBinaryForm())
 $actual=Get-Acl -LiteralPath $path
 if($actual.Owner -ne 'NT AUTHORITY\SYSTEM' -and $actual.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne 'S-1-5-18'){throw 'NEW_OBJECT_SYSTEM_OWNER_UNVERIFIED'}
 if(!$actual.AreAccessRulesProtected){throw 'NEW_OBJECT_DACL_NOT_PROTECTED'}
}
if($Mode -eq 'Desktops'){
 $state=Get-Content -LiteralPath $statePath -Raw|ConvertFrom-Json
 if(!$state.initialComplete -or $state.rightsRemoved){throw 'ORIGINAL_ACTIVE_FIXTURE_REQUIRED_FOR_DESKTOPS'}
 $sids=@{};foreach($actor in $state.actors){$actual=Get-LocalUser -Name $actor.name;if($actual.SID.Value -ne $actor.sid){throw 'ORIGINAL_DESKTOP_ACTOR_SUBSTITUTED'};$sids[$actor.name]=$actor.sid}
 Add-Type -Path (Join-Path $PSScriptRoot 'source-package\scripts\t3-phase-a\PhaseA.M8.Desktop.Provision.Tests.cs')
 $objects=New-Object CP06FixtureDesktopProvisioner
 $rights=$null
 try{
  $rights=New-Object CP06NewObjectPrivileges
  try{
   $objects.Acquire($sids.EM8CP06Runtime,$sids.EM8CP06Broker,$sids.EM8CP06Legacy)
   $bindingPath=Join-Path $fixtureRoot 'RuntimePrivate\Inputs\binding.json'
   $bindingAcl=Get-Acl -LiteralPath $bindingPath
   if(!$bindingAcl.AreAccessRulesProtected -or $bindingAcl.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne 'S-1-5-18'){throw 'ORIGINAL_DESKTOP_FIXTURE_BINDING_PROTECTION_REQUIRED'}
   $binding=Get-Content -LiteralPath $bindingPath -Raw|ConvertFrom-Json
   if($binding.runtimeSid -ne $sids.EM8CP06Runtime -or $binding.brokerSid -ne $sids.EM8CP06Broker -or $binding.legacySid -ne $sids.EM8CP06Legacy){throw 'ORIGINAL_DESKTOP_FIXTURE_IDENTITIES_REQUIRED'}
   $binding|Add-Member NoteProperty desktopCreatorPid $PID
   $binding|Add-Member NoteProperty desktopCreatorCreationUtc ([CP06FixtureDesktopProvisioner]::CreationUtc())
   $binding|Add-Member NoteProperty desktopCreatorSession ([CP06FixtureDesktopProvisioner]::Session())
   $binding|ConvertTo-Json|Set-Content -LiteralPath $bindingPath -Encoding UTF8
  }finally{$rights.Dispose();$rights=$null}
  [IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'desktop-native.log'),$objects.Evidence.ToString())
  [ordered]@{pid=$PID;creationUtc=[CP06FixtureDesktopProvisioner]::CreationUtc();session=[CP06FixtureDesktopProvisioner]::Session();ownerSid=$operatorSid;ready=$true}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'desktop-ready.tmp') -Encoding UTF8
  [IO.File]::Move((Join-Path $EvidenceDirectory 'desktop-ready.tmp'),(Join-Path $EvidenceDirectory 'desktop-ready.json'))
  $wait=[Diagnostics.Stopwatch]::StartNew()
  while(!(Test-Path -LiteralPath (Join-Path $EvidenceDirectory 'desktop-release.txt'))){if($wait.ElapsedMilliseconds -ge 2100000){throw 'ORIGINAL_DESKTOP_CUSTODY_WAIT_EXPIRED'};Start-Sleep -Milliseconds 100}
 }finally{
  $closed=$false;$closeError=$null
  try{$closed=$objects.TryClose()}catch{$closeError=$_.Exception.Message}
  try{if($rights){$rights.Dispose()}}catch{$closed=$false;$closeError=$_.Exception.Message}
  try{
   [IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'desktop-native.log'),$objects.Evidence.ToString())
   [ordered]@{closed=$closed;retainedOriginalCustody=(!$closed);pid=$PID;creationUtc=[CP06FixtureDesktopProvisioner]::CreationUtc();error=$closeError}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'desktop-close.tmp') -Encoding UTF8
   [IO.File]::Move((Join-Path $EvidenceDirectory 'desktop-close.tmp'),(Join-Path $EvidenceDirectory 'desktop-close.json'))
  }catch{$closed=$false}
  if(!$closed){
   # The original one-shot provisioner retains its references on uncertainty.
   # No retry, reaper, implicit process-exit cleanup or destructive rollback.
   # This unresolved invocation requires an explicit owner recovery decision.
   while($true){Start-Sleep -Milliseconds 1000}
  }
 }
 return
}
if($Mode -eq 'Review'){
 $state=Get-Content -LiteralPath $statePath -Raw|ConvertFrom-Json
 $review=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'artifact-review-approved.json') -Raw|ConvertFrom-Json
 $image=Join-Path $fixtureRoot 'RuntimeData\PhaseA.M8.DisposableFixedWorker.exe'
 if(!$state.initialComplete -or $state.rightsRemoved -or $review.purpose -ne 'DISPOSABLE_CP06_ONLY' -or (Get-FileHash -LiteralPath $image).Hash.ToLowerInvariant() -ne $review.sha256){throw 'INDEPENDENT_DISPOSABLE_ARTIFACT_REVIEW_REQUIRED'}
 $path=Join-Path $fixtureRoot 'RuntimePrivate\Inputs\artifact-review.json';$review|ConvertTo-Json|Set-Content -LiteralPath $path -Encoding UTF8
 $privileges=New-Object CP06NewObjectPrivileges
 try{$acl=New-Object Security.AccessControl.FileSecurity;$acl.SetAccessRuleProtection($true,$false);$acl.SetOwner((New-Object Security.Principal.SecurityIdentifier('S-1-5-18')));foreach($sid in @('S-1-5-18','S-1-5-32-544',$operatorSid)){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','Allow')))};$runtimeSid=@($state.actors|Where-Object name -eq 'EM8CP06Runtime')[0].sid;$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($runtimeSid)),'Read','Allow')));Set-Acl -LiteralPath $path -AclObject $acl}finally{$privileges.Dispose()}
 return
}
if($Mode -eq 'Seal'){
 $state=Get-Content -LiteralPath $statePath -Raw|ConvertFrom-Json
 if(!$state.initialComplete -or $state.root -ne $fixtureRoot -or $state.operatorSid -ne $operatorSid -or $state.rightsRemoved){throw 'ORIGINAL_SEALING_ASSOCIATION_REQUIRED'}
 $request=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'scope-to-seal.json') -Raw|ConvertFrom-Json
 $path=Assert-Path $request.path
 $relative=$path.Substring($fixtureRoot.Length+1)
 if($relative -notmatch '^Temp\\EtherM1-Offline\\[0-9a-f]{32}\\profile\.json$'){throw 'ONLY_ORIGINAL_NEW_BOOTSTRAP_PROFILE_MAY_BE_SEALED'}
 $file=Get-Item -LiteralPath $path
 if($file.Length -gt 65536 -or $file.Length -lt 1 -or (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() -ne $request.sha256){throw 'NEW_PROFILE_CONTENT_SUBSTITUTED'}
 $current=Get-Acl -LiteralPath $path
 $runtime=@($state.actors|Where-Object name -eq 'EM8CP06Runtime')
 if($runtime.Count -ne 1 -or $current.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne $runtime[0].sid){throw 'ORIGINAL_NEW_PROFILE_OWNER_REQUIRED'}
 foreach($actor in $state.actors){$actual=Get-LocalUser -Name $actor.name;if($actual.SID.Value -ne $actor.sid){throw 'NEW_ACTOR_SEALING_ASSOCIATION_SUBSTITUTED'}}
 $privileges=New-Object CP06NewObjectPrivileges
 try{
  $runtimeSid=$runtime[0].sid;$brokerSid=@($state.actors|Where-Object name -eq 'EM8CP06Broker')[0].sid;$legacySid=@($state.actors|Where-Object name -eq 'EM8CP06Legacy')[0].sid
  function Set-NewFilePolicy([string]$target,[bool]$fixtureData,[bool]$control){
   [void](Assert-Path $target);$acl=New-Object Security.AccessControl.FileSecurity;$acl.SetAccessRuleProtection($true,$false);$acl.SetOwner((New-Object Security.Principal.SecurityIdentifier('S-1-5-18')))
   foreach($sid in @('S-1-5-18','S-1-5-32-544',$operatorSid)){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','Allow')))}
   if($fixtureData){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($runtimeSid)),'FullControl','Allow')));$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($brokerSid)),'Read,Write','Allow')));$rights='ReadPermissions,ReadAttributes';if($control){$rights='Modify'};$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($legacySid)),$rights,'Allow')))}
   else{foreach($sid in @($runtimeSid,$brokerSid,$legacySid)){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'ReadAndExecute','Allow')))}}
   Set-Acl -LiteralPath $target -AclObject $acl
  }
  if($request.coreRoot){
   $core=Assert-Path $request.coreRoot;$relativeCore=$core.Substring($fixtureRoot.Length+1)
   if($relativeCore -notmatch '^Temp\\ether-r16a-core-[0-9a-f]{32}\\ether-phase-a-store-[0-9a-f]{32}$'){throw 'ORIGINAL_NEW_CORE_SCOPE_REQUIRED'}
   foreach($directory in @([IO.Path]::GetDirectoryName($core),$core,(Join-Path $core 'protected'),(Join-Path $core 'control'))){
    [void](Assert-Path $directory);if((Get-Acl -LiteralPath $directory).GetOwner([Security.Principal.SecurityIdentifier]).Value -ne $runtimeSid){throw 'ORIGINAL_RUNTIME_CORE_OWNER_REQUIRED'}
    $acl=New-Object Security.AccessControl.DirectorySecurity;$acl.SetAccessRuleProtection($true,$false);$acl.SetOwner((New-Object Security.Principal.SecurityIdentifier('S-1-5-18')))
    foreach($sid in @('S-1-5-18','S-1-5-32-544',$operatorSid,$runtimeSid)){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','ContainerInherit,ObjectInherit','None','Allow')))}
    if($directory -eq (Join-Path $core 'protected')){
     $acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($brokerSid)),'ReadAndExecute,CreateFiles','Allow')))
     $acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($brokerSid)),'Read,Write','ObjectInherit','InheritOnly','Allow')))
     $acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($legacySid)),'ReadAndExecute','Allow')))
     $acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($legacySid)),'ReadPermissions,ReadAttributes','ObjectInherit','InheritOnly','Allow')))
    }elseif($directory -eq (Join-Path $core 'control')){foreach($sid in @($brokerSid,$legacySid)){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'Modify','ContainerInherit,ObjectInherit','None','Allow')))}}
    else{foreach($sid in @($brokerSid,$legacySid)){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'ReadAndExecute','Allow')))}}
    Set-Acl -LiteralPath $directory -AclObject $acl
   }
   foreach($relativeFile in @('protected\original.bin','control\original.bin')){Set-NewFilePolicy (Join-Path $core $relativeFile) $true ($relativeFile.StartsWith('control\'))}
  }else{Set-NewFilePolicy $path $false $false}
  if($request.image){
   $image=Assert-Path $request.image;if($image -ne (Join-Path ([IO.Path]::GetDirectoryName($path)) 'PhaseA.M8.DisposableFixedWorker.exe') -or (Get-FileHash -LiteralPath $image).Hash.ToLowerInvariant() -ne $request.imageSha256){throw 'ORIGINAL_NEW_WORKER_IMAGE_REQUIRED'}
   $review=Get-Content -LiteralPath (Join-Path $fixtureRoot 'RuntimePrivate\Inputs\artifact-review.json') -Raw|ConvertFrom-Json
   if($review.sha256 -ne $request.imageSha256 -or $review.purpose -ne 'DISPOSABLE_CP06_ONLY'){throw 'UNREVIEWED_WORKER_IMAGE_BYTES'}
   $imageOwner=(Get-Acl -LiteralPath $image).GetOwner([Security.Principal.SecurityIdentifier]).Value
   if($imageOwner -eq $runtimeSid){Set-NewFilePolicy $image $false $false}elseif($imageOwner -ne 'S-1-5-18'){throw 'ORIGINAL_WORKER_IMAGE_OWNER_REQUIRED'}
  }
 }finally{$privileges.Dispose()}
 $actual=Get-Acl -LiteralPath $path
 if((!$request.coreRoot -and (!$actual.AreAccessRulesProtected -or $actual.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne 'S-1-5-18')) -or (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() -ne $request.sha256){throw 'NEW_BOOTSTRAP_SEAL_UNVERIFIED'}
 [ordered]@{path=$path;sha256=$request.sha256;ownerSid=$actual.GetOwner([Security.Principal.SecurityIdentifier]).Value;protectedDacl=$actual.AreAccessRulesProtected;sddl=$actual.Sddl;coreRoot=$request.coreRoot;privilegesRestoredAndClosed=$true}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'scope-seal-result.json') -Encoding UTF8
 return
}
if($Mode -eq 'Initial'){
 if(Test-Path -LiteralPath $statePath){throw 'ORIGINAL_PROVISIONING_JOURNAL_ALREADY_EXISTS'}
 if(Test-Path -LiteralPath $fixtureRoot){throw 'APPROVED_NAMESPACE_ALREADY_EXISTS'}
 foreach($name in $actorNames){try{$existing=Get-LocalUser -Name $name -ErrorAction Stop;throw 'APPROVED_ACCOUNT_NAME_ALREADY_EXISTS'}catch{if($_.FullyQualifiedErrorId -notlike 'UserNotFound*'){throw}}}
 $before=(Get-Acl -LiteralPath 'C:\').Sddl
 $state=[ordered]@{root=$fixtureRoot;operatorSid=$operatorSid;actors=@();createdDirectories=@();initialComplete=$false;privilegesRestoredAndClosed=$false;namespaceRemoved=$false;rollbackComplete=$false;rootAncestorBefore=$before;rightsBefore=[CP06FixtureLsa]::Holders();rightsAssignmentAttempted=$false;rightsRemovalAttempted=$false;rightsRemoved=$false}
 [CP06FixtureLsa]::Snapshot()|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'existing-policy-before.json') -Encoding UTF8
 if(@([CP06FixtureLsa]::Sessions(@())).Count){throw 'READ_ONLY_SESSION_QUERY_BOUND'}
 $state | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $statePath -Encoding UTF8
 $privileges=$null;$credentials=@()
 try{
  $privileges=New-Object CP06NewObjectPrivileges
  New-SealedDirectory $fixtureRoot;$state.createdDirectories+=@($fixtureRoot)
  foreach($name in $actorNames){
   $random=New-Object byte[] 32;$rng=[Security.Cryptography.RandomNumberGenerator]::Create();try{$rng.GetBytes($random)}finally{$rng.Dispose()}
   $plain='Aa1!'+[Convert]::ToBase64String($random);[Array]::Clear($random,0,$random.Length)
   $password=ConvertTo-SecureString -String $plain -AsPlainText -Force;$plain=$null
   $account=New-LocalUser -Name $name -Password $password -Description 'Disposable Ether Memories CP-06 actor'
   $state.actors+=@([ordered]@{name=$name;sid=$account.SID.Value;removalAttempted=$false;removed=$false})
   $state | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $statePath -Encoding UTF8
   $users=Get-LocalGroup -SID 'S-1-5-32-545';Add-LocalGroupMember -Group $users -Member $account
   if(@(Get-LocalGroupMember -Group (Get-LocalGroup -SID 'S-1-5-32-544') | Where-Object {$_.SID.Value -eq $account.SID.Value}).Count){throw 'ACTOR_ADMINISTRATOR_MEMBERSHIP_REJECTED'}
   $credentials+=@(New-Object Management.Automation.PSCredential(($env:COMPUTERNAME+'\'+$name),$password))
  }
  Set-RuntimePrivilegeAssignment $state $true
  $sids=@($state.actors | ForEach-Object {$_.sid})
  $rootAcl=Get-Acl -LiteralPath $fixtureRoot
  foreach($sid in $sids){$rootAcl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'ReadAndExecute','ContainerInherit,ObjectInherit','None','Allow')))}
  Set-Acl -LiteralPath $fixtureRoot -AclObject $rootAcl
  $runtimeSid=@($state.actors|Where-Object name -eq 'EM8CP06Runtime')[0].sid
  New-SealedDirectory (Join-Path $fixtureRoot 'Temp') $sids $runtimeSid
  New-SealedDirectory (Join-Path $fixtureRoot 'Evidence') $sids
  New-SealedDirectory (Join-Path $fixtureRoot 'RuntimePrivate') @($runtimeSid)
  New-SealedDirectory (Join-Path $fixtureRoot 'RuntimePrivate\Source') @($runtimeSid)
  New-SealedDirectory (Join-Path $fixtureRoot 'RuntimePrivate\Inputs') @($runtimeSid)
  New-SealedDirectory (Join-Path $fixtureRoot 'RuntimePrivate\Scratch') @() $runtimeSid
  foreach($directory in @('Local','Roaming')){New-SealedDirectory (Join-Path $fixtureRoot ('RuntimePrivate\Scratch\'+$directory)) @() $runtimeSid}
  New-SealedDirectory (Join-Path $fixtureRoot 'RuntimeData') @() $runtimeSid
  New-SealedDirectory (Join-Path $fixtureRoot 'Secrets');$state.createdDirectories+=@(Join-Path $fixtureRoot 'Secrets')
  $credentials | Export-Clixml -LiteralPath (Join-Path $fixtureRoot 'Secrets\actors.clixml')
  $secretPath=Join-Path $fixtureRoot 'Secrets\actors.clixml'
  $secretAcl=New-Object Security.AccessControl.FileSecurity
  $secretAcl.SetAccessRuleProtection($true,$false);$secretAcl.SetOwner((New-Object Security.Principal.SecurityIdentifier('S-1-5-18')))
  foreach($sid in @('S-1-5-18','S-1-5-32-544',$operatorSid)){$secretAcl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','Allow')))}
  Set-Acl -LiteralPath $secretPath -AclObject $secretAcl
  # Only the NEW standard-worker credentials are delegated to the trusted
  # Runtime host. No personal/admin password or provisioner token is exported.
  $workers=@();foreach($credential in $credentials){if($credential.UserName -eq ($env:COMPUTERNAME+'\EM8CP06Runtime')){continue};$memory=[Runtime.InteropServices.Marshal]::SecureStringToBSTR($credential.Password);try{$workers+=@([ordered]@{userName=$credential.UserName;password=[Runtime.InteropServices.Marshal]::PtrToStringBSTR($memory)})}finally{[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($memory)}}
  $plainBytes=[Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $workers -Compress))
  try{$encrypted=[Security.Cryptography.ProtectedData]::Protect($plainBytes,$null,[Security.Cryptography.DataProtectionScope]::LocalMachine);[IO.File]::WriteAllBytes((Join-Path $fixtureRoot 'RuntimePrivate\Inputs\workers.bin'),$encrypted)}finally{[Array]::Clear($plainBytes,0,$plainBytes.Length);$workers=$null}
  $binding=[ordered]@{root=$fixtureRoot;runtimeSid=$runtimeSid;brokerSid=@($state.actors|Where-Object name -eq 'EM8CP06Broker')[0].sid;legacySid=@($state.actors|Where-Object name -eq 'EM8CP06Legacy')[0].sid;custodianSid=$runtimeSid;administratorSid=$operatorSid}
  $binding|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $fixtureRoot 'RuntimePrivate\Inputs\binding.json') -Encoding UTF8
  $sourceRoot=Join-Path $fixtureRoot 'RuntimePrivate\Source'
  foreach($relative in @('scripts\t3-phase-a','docs\t3\checkpoints\f5d-m8\review-vectors')){[void][IO.Directory]::CreateDirectory((Join-Path $sourceRoot $relative))}
  $planned=@();foreach($source in (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'source-package\scripts\t3-phase-a') -File)){$planned+=@([ordered]@{relative=('RuntimePrivate\Source\scripts\t3-phase-a\'+$source.Name);sha256=(Get-FileHash -LiteralPath $source.FullName).Hash.ToLowerInvariant()})}
  $planned+=@([ordered]@{relative='RuntimePrivate\Source\docs\t3\checkpoints\f5d-m8\review-vectors\machine-profile.payload.json';sha256=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'source-package\docs\t3\checkpoints\f5d-m8\review-vectors\machine-profile.payload.json')).Hash.ToLowerInvariant()})
  $state.stagedFiles=$planned;$state|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $statePath -Encoding UTF8
  foreach($file in $planned){$relative=$file.relative.Substring('RuntimePrivate\Source\'.Length);Copy-Item -LiteralPath (Join-Path (Join-Path $PSScriptRoot 'source-package') $relative) -Destination (Join-Path $fixtureRoot $file.relative)}
  $planned|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $fixtureRoot 'RuntimePrivate\Inputs\source-manifest.json') -Encoding UTF8
  foreach($name in @('workers.bin','binding.json','source-manifest.json')){
   $acl=New-Object Security.AccessControl.FileSecurity;$acl.SetAccessRuleProtection($true,$false);$acl.SetOwner((New-Object Security.Principal.SecurityIdentifier('S-1-5-18')))
   foreach($sid in @('S-1-5-18','S-1-5-32-544',$operatorSid)){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','Allow')))}
   $acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($runtimeSid)),'Read','Allow')))
   Set-Acl -LiteralPath (Join-Path $fixtureRoot ('RuntimePrivate\Inputs\'+$name)) -AclObject $acl
  }
  # Windows Export-Clixml encrypts SecureString credentials for this user/machine.
  # This transient private input is never copied to the evidence or worker.
  $state.initialComplete=$true
 }catch{$state.error=$_.Exception.Message;throw}
 finally{
  if(!$state.initialComplete -and $state.rightsAssignmentAttempted -and !$state.rightsRemoved){try{Set-RuntimePrivilegeAssignment $state $false}catch{$state.rightsRollbackError=$_.Exception.Message}}
  try{if($privileges){$privileges.Dispose();$state.privilegesRestoredAndClosed=$true}}catch{$state.error=$_.Exception.Message;$state.initialComplete=$false;throw}finally{
   $state.rootAncestorAfter=(Get-Acl -LiteralPath 'C:\').Sddl
   if($state.rootAncestorAfter -ne $before){$state.error='EXISTING_ROOT_SECURITY_CHANGED';$state.initialComplete=$false}
   $state | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $statePath -Encoding UTF8
  }
 }
 if(!$state.initialComplete){throw 'INITIAL_PROVISIONING_UNVERIFIED'}
 'INITIAL_DISPOSABLE_OBJECTS_CREATED_NO_PRODUCTION_AUTHORITY'
}else{
 $state=Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
 if($state.root -ne $fixtureRoot -or $state.operatorSid -ne $operatorSid){throw 'ORIGINAL_NEW_OBJECT_RECORD_REQUIRED'}
 # Revoke the two future-logon rights even if later resource/session checks
 # must retain the namespace. Existing tokens still require checked closure.
 if(@($state.actors|Where-Object name -eq 'EM8CP06Runtime').Count){Set-RuntimePrivilegeAssignment $state $false}
 for($cursor=New-Object IO.DirectoryInfo($retentionDirectory);$cursor;$cursor=$cursor.Parent){if(($cursor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'RETENTION_REPARSE_REJECTED'}}
 $retentionAcl=Get-Acl -LiteralPath $retentionDirectory;$retentionMarker=Get-Item -LiteralPath (Join-Path $retentionDirectory 'original-evidence.txt')
 if(!$retentionAcl.AreAccessRulesProtected -or $retentionAcl.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne $operatorSid -or ($retentionMarker.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or $retentionMarker.Length -gt 1024 -or [IO.File]::ReadAllText($retentionMarker.FullName) -ne $EvidenceDirectory){throw 'RETENTION_ASSOCIATION_SUBSTITUTED'}
 $started=Join-Path $EvidenceDirectory 'qualification-started.txt'
 if(Test-Path -LiteralPath $started){
  $completionPath=Join-Path $EvidenceDirectory 'qualification-cleanup.json';$completion=$null
  if(Test-Path -LiteralPath $completionPath){$completion=Get-Content -LiteralPath $completionPath -Raw|ConvertFrom-Json}
  if(!$completion -or !$completion.nativeResourcesConfirmedClosed -or !$completion.authenticationHandlesConfirmedClosed -or !$completion.runtimeHandlesConfirmedClosed -or !$completion.neverResumed){
   $exit=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'original-test-host-exit.json') -Raw|ConvertFrom-Json
   $originalHost=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'original-test-host.json') -Raw|ConvertFrom-Json
   if($exit.operatorSid -ne $operatorSid -or $exit.root -ne $fixtureRoot -or !$exit.exitObserved -or $exit.invocation -ne 'LocalQualification' -or $exit.pid -ne $originalHost.pid -or $exit.creationUtc -ne $originalHost.creationUtc){throw 'ORIGINAL_RESOURCE_CLEANUP_NOT_CONFIRMED'}
   $existingHost=Get-Process -Id $exit.pid -ErrorAction SilentlyContinue
   if($existingHost -and $existingHost.StartTime.ToUniversalTime().ToString('o') -eq $exit.creationUtc){throw 'ORIGINAL_TEST_HOST_STILL_EXISTS'}
   # Preserve failed/missing CloseHandle evidence. Process-exit observation is
   # a different cleanup basis, followed below by actual session/process checks.
   $state|Add-Member NoteProperty cleanupBasis 'ORIGINAL_TEST_PROCESS_EXIT_WITH_ADVERSE_CLOSE_EVIDENCE' -Force
  }
 }elseif($state.initialComplete){
  $abort=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'pre-runtime-abort.json') -Raw|ConvertFrom-Json
  if($abort.operatorSid -ne $operatorSid -or $abort.root -ne $fixtureRoot -or !$abort.noRuntimeEntered){throw 'INITIAL_SUCCESS_REQUIRES_RUNTIME_OR_EXPLICIT_PRE_RUNTIME_ABORT_RECORD'}
 }
 $target=Assert-Path $fixtureRoot
 if($target -ne 'C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86'){throw 'ROLLBACK_TARGET_NOT_EXACT_NEW_NAMESPACE'}
 # Inspect the positively identified tree without following any link. Refuse
 # unknown files rather than deleting user-added data or a consumed claim.
 $pending=New-Object 'Collections.Generic.Stack[string]';if(Test-Path -LiteralPath $target){$pending.Push($target)}
 while($pending.Count){$directory=$pending.Pop();foreach($entry in [IO.Directory]::EnumerateFileSystemEntries($directory)){
  [void](Assert-Path $entry);$attributes=[IO.File]::GetAttributes($entry)
  if(($attributes -band [IO.FileAttributes]::Directory) -ne 0){$pending.Push($entry);continue}
  $relative=$entry.Substring($fixtureRoot.Length+1)
  $staged=@($state.stagedFiles|Where-Object relative -eq $relative)
  if($staged.Count -eq 1){if((Get-FileHash -LiteralPath $entry).Hash.ToLowerInvariant() -ne $staged[0].sha256){throw 'STAGED_SOURCE_SUBSTITUTED'};continue}
  if($relative -eq 'Secrets\actors.clixml' -or $relative -match '^RuntimePrivate\\Inputs\\(workers\.bin|binding\.json|source-manifest\.json|artifact-review\.json)$' -or $relative.StartsWith('RuntimePrivate\Scratch\',[StringComparison]::OrdinalIgnoreCase)){continue}
  if($relative.StartsWith('RuntimeData\',[StringComparison]::OrdinalIgnoreCase)){
   # Runtime-only test outputs have been copied by the original supervisor
   # after held-process exit; the administrator confirms byte identities.
   $archive=Join-Path $retentionDirectory ('runtime-data-archive\'+$relative.Substring('RuntimeData\'.Length))
   if(!(Test-Path -LiteralPath $archive) -or (Get-FileHash -LiteralPath $archive).Hash -ne (Get-FileHash -LiteralPath $entry).Hash){throw 'RUNTIME_EVIDENCE_NOT_INDEPENDENTLY_RETAINED'}
   continue
  }
  if($relative -match '^Temp\\EtherM1-Offline\\[0-9a-f]{32}\\' -or
     $relative -match '^Temp\\ether-r16a-core-[0-9a-f]{32}\\ether-phase-a-store-[0-9a-f]{32}\\(protected\\(original\.bin(\.renamed)?|committed\.bin|rejected\.bin|witness-authorized\.bin)|control\\(original\.bin(\.renamed)?|witness-permissive\.bin))$'){
   $archive=Join-Path $retentionDirectory ('retained-temp-scopes\'+$relative.Substring('Temp\'.Length))
   if(!(Test-Path -LiteralPath $archive) -or (Get-FileHash -LiteralPath $archive).Hash -ne (Get-FileHash -LiteralPath $entry).Hash){throw 'OFFLINE_SCOPE_EVIDENCE_NOT_RETAINED'}
   continue
  }
  if($relative -notmatch '^Temp\\EtherM1-Offline\\[0-9a-f]{32}\\profile\.json$' -and $relative -notmatch '^Temp\\[a-zA-Z0-9_]+(\.[0-9])?\.(dll|pdb|cs|tmp|out|err|cmdline)$'){throw ('UNKNOWN_OR_RETAINED_FILE_BLOCKS_ROLLBACK: '+$relative)}
 }}
 if($state.rightsBefore){
  [CP06FixtureLsa]::Snapshot()|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'existing-policy-after.json') -Encoding UTF8
  $originalPolicy=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'existing-policy-before.json') -Raw|ConvertFrom-Json
  $currentPolicy=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'existing-policy-after.json') -Raw|ConvertFrom-Json
  if((ConvertTo-Json $originalPolicy -Depth 6 -Compress) -ne (ConvertTo-Json $currentPolicy -Depth 6 -Compress)){throw 'EXISTING_ACCOUNT_POLICY_CHANGED'}
  $ownedSids=@($state.actors|ForEach-Object {$_.sid})
  $sessions=@();for($probe=0;$probe -lt 20;$probe++){$sessions=@([CP06FixtureLsa]::Sessions($ownedSids));if(!$sessions.Count){break};Start-Sleep -Milliseconds 250}
  $sessions|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'remaining-new-logon-sessions.json') -Encoding UTF8
  if($sessions.Count){throw 'NEW_RUNTIME_OR_ACTOR_LOGON_SESSION_REMAINS'}
  $ownedProcesses=@(foreach($process in (Get-CimInstance Win32_Process)){$owner=Invoke-CimMethod -InputObject $process -MethodName GetOwnerSid -ErrorAction SilentlyContinue;if($owner.Sid -in $ownedSids){[pscustomobject]@{pid=$process.ProcessId;sid=$owner.Sid}}})
  $ownedProcesses|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'remaining-new-account-processes.json') -Encoding UTF8
  if($ownedProcesses.Count){throw 'NEW_RUNTIME_OR_ACTOR_PROCESS_REMAINS'}
 }
 foreach($actor in $state.actors){
  if($actor.name -notin $actorNames){throw 'UNAPPROVED_ACCOUNT_IN_NEW_OBJECT_RECORD'}
  try{$actual=Get-LocalUser -Name $actor.name -ErrorAction Stop;if($actual.SID.Value -ne $actor.sid -or $actor.removed){throw 'NEW_ACCOUNT_SUBSTITUTED'}}catch{
   if($_.FullyQualifiedErrorId -notlike 'UserNotFound*' -or !$actor.removalAttempted){throw}
  }
 }
 foreach($actor in $state.actors){
  if(!$actor.removed){
   $actor.removalAttempted=$true;$state | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $statePath -Encoding UTF8
   $remaining=Get-LocalUser -SID (New-Object Security.Principal.SecurityIdentifier($actor.sid)) -ErrorAction SilentlyContinue
   if($remaining){Remove-LocalUser -SID (New-Object Security.Principal.SecurityIdentifier($actor.sid))}
   if(Get-LocalUser -SID (New-Object Security.Principal.SecurityIdentifier($actor.sid)) -ErrorAction SilentlyContinue){throw 'NEW_ACCOUNT_REMOVAL_UNVERIFIED'}
   $actor.removed=$true;$state | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $statePath -Encoding UTF8
  }
 }
 # Recursive removal is restricted to the resolved literal owner-approved new
 # namespace above. C:\ and all existing user/profile trees are excluded.
 if(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Recurse -Force}
 $state.namespaceRemoved=!(Test-Path -LiteralPath $target)
 $state.rollbackComplete=!(Test-Path -LiteralPath $target)
 foreach($actor in $state.actors){if(Get-LocalUser -SID (New-Object Security.Principal.SecurityIdentifier($actor.sid)) -ErrorAction SilentlyContinue){$state.rollbackComplete=$false}}
 if((Get-Acl -LiteralPath 'C:\').Sddl -ne $state.rootAncestorBefore){throw 'EXISTING_ROOT_SECURITY_CHANGED'}
 $state | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $statePath -Encoding UTF8
 if(!$state.rollbackComplete){throw 'NEW_OBJECT_ROLLBACK_UNVERIFIED'}
 'EXACT_NEW_FIXTURE_AND_ACCOUNT_RECORDS_REMOVED_EXISTING_SECURITY_UNCHANGED'
}
