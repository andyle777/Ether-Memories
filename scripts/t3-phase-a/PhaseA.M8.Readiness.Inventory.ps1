param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
# Read-only designated proposed locations. This is no authority/bootstrap loader,
# store mutator, provisioning utility, principal approval or production issuer.
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($root)|Out-Null
$output=Join-Path $root 'READ-ONLY-DEPLOYMENT-INVENTORY.json';if(Test-Path -LiteralPath $output){throw 'PRESERVE_READINESS_INVENTORY'}
$programData=[Environment]::GetFolderPath([Environment+SpecialFolder]::CommonApplicationData)
if([string]::IsNullOrEmpty($programData)){throw 'OS_PROGRAMDATA_UNAVAILABLE'}
$installation=Join-Path $programData 'EtherMemories/T3/FIX_005'
$locations=@{proposedAuthority=(Join-Path $installation 'Authority/installation-authority.json');proposedAdmission=(Join-Path $installation 'Admission')}
$records=@{}
foreach($name in $locations.Keys){
 $path=$locations[$name];$observation=@{path=$path;exists=$null;classification='UNKNOWN';isReparsePoint=$null;entries=@();owner=$null;sddl=$null;error=$null}
 try{
  $item=Get-Item -LiteralPath $path -Force -ErrorAction Stop
  $observation.exists=$true;$observation.isReparsePoint=(($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0);$observation.classification='OBSERVED_READ_ONLY_NOT_APPROVED_PRODUCTION'
  if(!$observation.isReparsePoint){$acl=Get-Acl -LiteralPath $path;$observation.owner=$acl.Owner;$observation.sddl=$acl.Sddl;if($item.PSIsContainer){$observation.entries=@(Get-ChildItem -LiteralPath $path -Force|Select-Object Name,Length,Attributes)}else{$observation.bytes=$item.Length;$observation.sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}}
 }catch [Management.Automation.ItemNotFoundException]{$observation.exists=$false;$observation.classification='NOT_PRESENT_ON_INSPECTED_DEVELOPMENT_HOST'}catch{$observation.error=$_.Exception.GetBaseException().Message;$observation.classification='UNKNOWN_OR_INACCESSIBLE'}
 $records[$name]=$observation
}
$identity=[Security.Principal.WindowsIdentity]::GetCurrent()
try{$hostData=@{computerName=[Environment]::MachineName;currentPrincipal=$identity.Name;currentSid=$identity.User.Value;os=[Environment]::OSVersion.VersionString;powershell=$PSVersionTable.PSVersion.ToString();clr=[Environment]::Version.ToString();frameworkRelease=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full').Release;is64Bit=[Environment]::Is64BitProcess}}finally{$identity.Dispose()}
[IO.File]::WriteAllText($output,(ConvertTo-Json -InputObject @{scope='READ_ONLY_DEVELOPMENT_HOST_NOT_APPROVED_PRODUCTION_INSTALLATION';productionHost='NOT_PROVISIONED';productionPrincipal='NOT_PROVISIONED';productionExpectedInstallationId='NOT_PROVISIONED';productionAuthority='NOT_PROVISIONED';productionExistingStoreStatus='UNKNOWN_NOT_PROVISIONED';host=$hostData;proposedLocations=$records;limitations='Development absence or presence is not designated production store inventory. No claim was opened for mutation, created, migrated, deleted or replaced. No production identity or account was assigned.'} -Depth 8))
Write-Output 'PASS read-only inventory of the two existing proposed locations; production identities/approval remain NOT_PROVISIONED'
