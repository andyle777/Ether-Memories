param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
# Exercise the actual rollback body against real disposable directories and a
# modeled SAM. No administrator identity, account or permission is fabricated.
$source=Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Provision.ps1'
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($source,[ref]$tokens,[ref]$errors)
if($errors.Count){throw 'PROVISIONER_PARSE_FAILED'}
$dispatch=@($ast.EndBlock.Statements | Where-Object {$_ -is [Management.Automation.Language.IfStatementAst] -and $_.Clauses[0].Item1.Extent.Text -eq "`$Mode -eq 'Initial'"})
if($dispatch.Count -ne 1){throw 'PROVISIONER_ROLLBACK_BODY_NOT_FOUND'}
$body=$dispatch[0].ElseClause.Extent.Text
$body=$body.Substring(1,$body.Length-2)
$assertion=@($ast.EndBlock.Statements | Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'Assert-Path'})[0].Extent.Text
$literal='C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86'
function Get-LocalUser {
 [CmdletBinding()]param([string]$Name,[Security.Principal.SecurityIdentifier]$SID)
 $key=$Name;if(!$key){$key=@($script:accounts.Keys | Where-Object {$script:accounts[$_] -eq $SID.Value}) | Select-Object -First 1}
 if($key -and $script:accounts.ContainsKey($key)){return [pscustomobject]@{Name=$key;SID=(New-Object Security.Principal.SecurityIdentifier($script:accounts[$key]))}}
 $PSCmdlet.WriteError((New-Object Management.Automation.ErrorRecord((New-Object Exception('MODELED_ACCOUNT_ABSENT')),'UserNotFound',[Management.Automation.ErrorCategory]::ObjectNotFound,$Name)))
}
# Exercise the actual narrow rights transaction with modeled LSA/SAM calls.
# Baseline performs no rights transaction; that behavior must fail conservation.
$functions=@($ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'Set-RuntimePrivilegeAssignment'})
if($functions.Count){. ([scriptblock]::Create($functions[0].Extent.Text))}else{function Set-RuntimePrivilegeAssignment {param($state,[bool]$adding)}}
$operatorSid='S-1-5-21-1-2-3-1001'
$script:runtimeSid='S-1-5-21-1-2-3-1200'
$script:accounts=@{EM8CP06Runtime=$script:runtimeSid}
$script:policy=@{SeAssignPrimaryTokenPrivilege=@('S-1-5-19');SeIncreaseQuotaPrivilege=@('S-1-5-32-544')}
$script:policyCalls=@();$script:partial=$false
function Get-RuntimePrivilegeHolders {return $script:policy}
function Invoke-RuntimePrivilegeChange([string]$sid,[bool]$adding){
 if($sid -ne $script:runtimeSid){throw 'MODEL_FOREIGN_RIGHTS_TARGET'}
 $script:policyCalls+=@(($sid+':'+$adding))
 foreach($key in @('SeAssignPrimaryTokenPrivilege','SeIncreaseQuotaPrivilege')){
  if($adding){$script:policy[$key]=@($script:policy[$key]+$sid|Select-Object -Unique)}else{$script:policy[$key]=@($script:policy[$key]|Where-Object {$_ -ne $sid})}
  if($script:partial){$script:partial=$false;throw 'INJECTED_PARTIAL_RIGHTS_ASSIGNMENT'}
 }
}
$StatePath=Join-Path $EvidenceDirectory 'rights-model-state.json'
function New-RightsModelState {
 return [ordered]@{actors=@([ordered]@{name='EM8CP06Runtime';sid=$script:runtimeSid;removed=$false});rightsBefore=@{SeAssignPrimaryTokenPrivilege=@('S-1-5-19');SeIncreaseQuotaPrivilege=@('S-1-5-32-544')};rightsAssignmentAttempted=$false;rightsRemovalAttempted=$false;rightsRemoved=$false}
}
$state=New-RightsModelState
Set-RuntimePrivilegeAssignment $state $true
foreach($key in @('SeAssignPrimaryTokenPrivilege','SeIncreaseQuotaPrivilege')){if($script:runtimeSid -notin $script:policy[$key]){throw 'TEMPORARY_RUNTIME_PRIVILEGES_NOT_ASSIGNED'}}
Set-RuntimePrivilegeAssignment $state $false
Set-RuntimePrivilegeAssignment $state $false
if($script:policyCalls.Count -ne 2 -or $script:runtimeSid -in $script:policy.SeAssignPrimaryTokenPrivilege -or $script:runtimeSid -in $script:policy.SeIncreaseQuotaPrivilege){throw 'RUNTIME_RIGHTS_ROLLBACK_NOT_EXACTLY_ONCE'}
if($script:policy.SeAssignPrimaryTokenPrivilege.Count -ne 1 -or $script:policy.SeIncreaseQuotaPrivilege.Count -ne 1){throw 'EXISTING_ACCOUNT_RIGHTS_CHANGED'}
$state=New-RightsModelState;$script:partial=$true
$failed=$false;try{Set-RuntimePrivilegeAssignment $state $true}catch{if($_.Exception.Message -ne 'INJECTED_PARTIAL_RIGHTS_ASSIGNMENT'){throw};$failed=$true}
if(!$failed -or !$state.rightsAssignmentAttempted){throw 'PARTIAL_RIGHTS_ASSIGNMENT_UNJOURNALED'}
Set-RuntimePrivilegeAssignment $state $false
if($script:runtimeSid -in $script:policy.SeAssignPrimaryTokenPrivilege -or $script:runtimeSid -in $script:policy.SeIncreaseQuotaPrivilege){throw 'PARTIAL_RIGHTS_ASSIGNMENT_NOT_REMOVED'}
$state=New-RightsModelState;$state.actors[0].sid=$operatorSid;$count=$script:policyCalls.Count
$rejected=$false;try{Set-RuntimePrivilegeAssignment $state $true}catch{$rejected=$true}
if(!$rejected -or $script:policyCalls.Count -ne $count){throw 'FOREIGN_RUNTIME_RIGHTS_TARGET_ACCEPTED'}
'PASS modeled temporary runtime rights, partial assignment, foreign identity, original-holder conservation and idempotent rollback'
function Remove-LocalUser {
 [CmdletBinding()]param([Security.Principal.SecurityIdentifier]$SID)
 $script:removes++;if($script:failAccount -and $script:removes -eq 2){throw 'INJECTED_ACCOUNT_DELETE_FAILURE'}
 $key=@($script:accounts.Keys | Where-Object {$script:accounts[$_] -eq $SID.Value}) | Select-Object -First 1
 if(!$key){throw 'MODELED_DELETE_WRONG_ACCOUNT'};[void]$script:accounts.Remove($key)
}
function Get-Acl {param([string]$LiteralPath);if($LiteralPath -eq $retentionDirectory){$acl=[pscustomobject]@{AreAccessRulesProtected=$true};$acl|Add-Member ScriptMethod GetOwner {param($type);return New-Object Security.Principal.SecurityIdentifier($operatorSid)};return $acl};if($LiteralPath -ne 'C:\'){throw 'UNEXPECTED_MODEL_ACL_READ'};return [pscustomobject]@{Sddl='UNCHANGED_C_ROOT_MODEL'}}
function Remove-Item {
 [CmdletBinding()]param([string]$LiteralPath,[switch]$Recurse,[switch]$Force)
 $resolved=[IO.Path]::GetFullPath($LiteralPath)
 if($resolved -ne $script:modelRoot -or !$resolved.StartsWith([IO.Path]::GetFullPath($EvidenceDirectory).TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'MODEL_DELETE_OUTSIDE_OWNED_TEST_ROOT'}
 if($script:failTree){$script:failTree=$false;Microsoft.PowerShell.Management\Remove-Item -LiteralPath (Join-Path $resolved 'Secrets\actors.clixml') -Force;throw 'INJECTED_PARTIAL_TREE_DELETE'}
 Microsoft.PowerShell.Management\Remove-Item -LiteralPath $resolved -Recurse -Force
}
foreach($case in @('pre-runtime-partial','partial-account-removal','partial-tree-removal','substituted-account')){
 $caseEvidence=Join-Path $EvidenceDirectory ('rollback-model-'+$case);[void][IO.Directory]::CreateDirectory($caseEvidence)
 $retentionDirectory=$caseEvidence
 [IO.File]::WriteAllText((Join-Path $retentionDirectory 'original-evidence.txt'),$caseEvidence)
 $fixtureRoot=Join-Path $caseEvidence 'owned-new-namespace';$script:modelRoot=[IO.Path]::GetFullPath($fixtureRoot)
 [void][IO.Directory]::CreateDirectory((Join-Path $fixtureRoot 'Secrets'));[IO.File]::WriteAllText((Join-Path $fixtureRoot 'Secrets\actors.clixml'),'MODELED_PRIVATE_INPUT_NOT_A_CREDENTIAL')
 if($case -eq 'partial-tree-removal'){
  $relative='Temp\ether-r16a-core-11111111111111111111111111111111\ether-phase-a-store-22222222222222222222222222222222\protected\original.bin'
  $probe=Join-Path $fixtureRoot $relative;$archive=Join-Path $caseEvidence ('retained-temp-scopes\'+$relative.Substring(5))
  [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($probe));[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($archive))
  [IO.File]::WriteAllText($probe,'ACTUAL_DISPOSABLE_FIXTURE_EVIDENCE');Copy-Item -LiteralPath $probe -Destination $archive
 }
 $operatorSid='S-1-5-21-1-2-3-1001';$actorNames=@('EM8CP06Broker','EM8CP06Legacy')
 $script:accounts=@{EM8CP06Broker='S-1-5-21-1-2-3-1101';EM8CP06Legacy='S-1-5-21-1-2-3-1102'}
 $script:removes=0;$script:failAccount=$case -eq 'partial-account-removal';$script:failTree=$case -eq 'partial-tree-removal'
 $state=[ordered]@{root=$fixtureRoot;operatorSid=$operatorSid;actors=@($actorNames | ForEach-Object {[ordered]@{name=$_;sid=$script:accounts[$_];removalAttempted=$false;removed=$false}});initialComplete=$case -ne 'pre-runtime-partial';namespaceRemoved=$false;rollbackComplete=$false;rootAncestorBefore='UNCHANGED_C_ROOT_MODEL'}
 $statePath=Join-Path $caseEvidence 'provision-state.json';$state | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $statePath -Encoding UTF8
 if($case -ne 'pre-runtime-partial'){
  [IO.File]::WriteAllText((Join-Path $caseEvidence 'qualification-started.txt'),'MODELED_RUNTIME_MARKER')
  [IO.File]::WriteAllText((Join-Path $caseEvidence 'qualification-cleanup.json'),'{"nativeResourcesConfirmedClosed":true,"authenticationHandlesConfirmedClosed":true,"runtimeHandlesConfirmedClosed":true,"neverResumed":true}')
 }
 if($case -eq 'substituted-account'){$script:accounts.EM8CP06Broker='S-1-5-21-1-2-3-9999'}
 $activeEvidence=$EvidenceDirectory;$EvidenceDirectory=$caseEvidence
 try{
  . ([scriptblock]::Create($assertion))
  $run=[scriptblock]::Create($body.Replace($literal,$fixtureRoot.Replace("'","''")))
  $failed=$false;try{& $run | Out-Null}catch{$failed=$true;if($_.Exception.Message -notlike 'INJECTED_*' -and $_.Exception.Message -ne 'NEW_ACCOUNT_SUBSTITUTED'){throw}}
  if($case -eq 'substituted-account'){
   if(!$failed -or $script:removes -ne 0 -or !(Test-Path -LiteralPath $fixtureRoot)){throw 'MODEL_SUBSTITUTION_NOT_REJECTED'}
   # Only test-created files; the substituted SAM entry is entirely modeled.
   $script:failTree=$false;Remove-Item -LiteralPath $fixtureRoot -Recurse -Force
  }else{
   if($failed){& $run | Out-Null}
   if($script:accounts.Count -ne 0 -or (Test-Path -LiteralPath $fixtureRoot) -or !(Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json).rollbackComplete){throw 'MODELED_ROLLBACK_NOT_COMPLETE'}
   & $run | Out-Null
  }
  "PASS modeled SAM / actual disposable filesystem rollback: $case"
 }finally{$EvidenceDirectory=$activeEvidence}
}
