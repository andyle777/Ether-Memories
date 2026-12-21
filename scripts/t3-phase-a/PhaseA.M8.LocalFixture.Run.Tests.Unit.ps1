param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Run.Tests.ps1'
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($source,[ref]$tokens,[ref]$errors)
if($errors.Count){throw 'ORCHESTRATOR_PARSE_FAILED'}
$body=@($ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.TryStatementAst] -and $_.Body.Extent.Text.Contains("Invoke-ReviewedAdministrator 'Initial'")})
if($body.Count -ne 1){throw 'ORCHESTRATOR_TRANSACTION_NOT_FOUND'}
$replace=@($ast.FindAll({param($node) $node -is [Management.Automation.Language.InvokeMemberExpressionAst] -and $node.Member.Value -eq 'Replace'},$true)|Where-Object {$_.Extent.Text.Contains('$publish,$destination')})
if($replace.Count -ne 1){throw 'ORIGINAL_SEAL_PUBLICATION_NOT_FOUND'}
$replacementScope=Join-Path $EvidenceDirectory 'actual-seal-publication';[void][IO.Directory]::CreateDirectory($replacementScope)
$publish=Join-Path $replacementScope 'new.json';$destination=Join-Path $replacementScope 'held-result.json'
[IO.File]::WriteAllText($publish,'new');[IO.File]::WriteAllText($destination,'old')
. ([scriptblock]::Create($replace[0].Extent.Text))
if([IO.File]::ReadAllText($destination) -ne 'new' -or (Test-Path -LiteralPath $publish)){throw 'SEAL_PUBLICATION_NOT_REPLACED'}
'PASS actual Windows PowerShell replacement of prior seal result'
$copyDefinition=@($ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'Copy-OriginalRuntimeTree'})
$retentionDefinition=@($ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'Assert-OriginalRetention'})
$copyProbe=Join-Path ([IO.Path]::GetTempPath()) ('em8arc-'+[Guid]::NewGuid().ToString('N').Substring(0,6));$copySource=Join-Path $copyProbe 'source'
$retentionDirectory=Join-Path $copyProbe 'retained';$copyTarget=Join-Path $retentionDirectory 'runtime-data-archive'
$inputPath=Join-Path $copySource ('retained-offline-claims\READ_PROTECTED_AUTHORIZED\Admission\claim-'+('a'*64)+'.v1')
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($inputPath));[IO.File]::WriteAllText($inputPath,'ACTUAL_CLAIM_ARCHIVE_PATH_PROBE_NOT_AUTHORITY')
$identity=[Security.Principal.WindowsIdentity]::GetCurrent();try{$testSid=$identity.User.Value}finally{$identity.Dispose()}
. ([scriptblock]::Create($retentionDefinition[0].Extent.Text.Replace('S-1-5-21-3074537918-2014470270-1281219890-1001',$testSid)))
Assert-OriginalRetention -Create
. ([scriptblock]::Create($copyDefinition[0].Extent.Text.Replace('C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86\',$copyProbe+'\')))
Copy-OriginalRuntimeTree $copySource $copyTarget
$copied=Join-Path $copyTarget $inputPath.Substring($copySource.Length+1)
if((Get-FileHash -LiteralPath $copied).Hash -ne (Get-FileHash -LiteralPath $inputPath).Hash){throw 'CLAIM_ARCHIVE_BYTES_LOST'}
$rejected=$false;try{Copy-OriginalRuntimeTree $copySource (Join-Path $copyProbe 'foreign')}catch{$rejected=$_.Exception.Message -eq 'RUNTIME_ARCHIVE_SCOPE_SUBSTITUTED'}
if(!$rejected){throw 'FOREIGN_ARCHIVE_TARGET_ACCEPTED'}
[IO.File]::WriteAllText((Join-Path $retentionDirectory 'original-evidence.txt'),'foreign')
$rejected=$false;try{Assert-OriginalRetention}catch{$rejected=$_.Exception.Message -eq 'RETENTION_ASSOCIATION_SUBSTITUTED'}
if(!$rejected){throw 'FOREIGN_RETENTION_BINDING_ACCEPTED'}
$rejected=$false;try{Assert-OriginalRetention -Create}catch{$rejected=$_.Exception.Message -eq 'RETENTION_NAMESPACE_ALREADY_EXISTS'}
if(!$rejected){throw 'EXISTING_RETENTION_REPLACED'}
'PASS actual claim-path archival, original directory binding, foreign-target/binding rejection and no overwrite of existing namespace; source root and actor SID substituted only in this disposable test'
function Invoke-ReviewedAdministrator([string]$mode){
 $script:calls+=@($mode)
 if($mode -eq 'Initial' -and $script:case -eq 'initial-failure'){throw 'INJECTED_INITIAL_FAILURE_AFTER_RIGHTS_ASSIGNMENT'}
}
function Import-Clixml {param($LiteralPath);return New-Object Management.Automation.PSCredential(($env:COMPUTERNAME+'\EM8CP06Runtime'),(ConvertTo-SecureString 'MODELED_ONLY_NOT_A_LOGON_PASSWORD' -AsPlainText -Force))}
function New-RuntimePrimaryStartInfo($credential){return [pscustomobject]@{UserName='EM8CP06Runtime'}}
function Start-RuntimePrimaryHost($info){return Start-Process -FilePath 'MODELED_OUTER_RUNTIME_ONLY' -PassThru}
function Close-OriginalRuntimeHost($process){$process.Dispose();return $true}
function Start-Process {
 param($FilePath,$WindowStyle,$ArgumentList,$RedirectStandardOutput,$RedirectStandardError,$Verb,[switch]$PassThru)
 if($script:case -eq 'runtime-start-failure'){throw 'INJECTED_RUNTIME_START_FAILURE'}
 $p=[pscustomobject]@{Id=424242;StartTime=[DateTime]::UtcNow;HasExited=$false;ExitCode=1;Killed=$false;Disposed=$false}
 $p|Add-Member ScriptMethod WaitForExit {param($ms);if(!$this.HasExited){throw 'INJECTED_RUNTIME_WAIT_FAILURE'};return $true}
 if($script:case -eq 'admin-wait-interruption'){
  $p|Add-Member NoteProperty WaitCalls 0
  $p|Add-Member ScriptMethod WaitForExit {param($ms);$this.WaitCalls++;if($this.WaitCalls -eq 1){throw 'INJECTED_ADMIN_WAIT_INTERRUPTION'};return $this.HasExited} -Force
 }
 $p|Add-Member ScriptMethod Kill {$this.Killed=$true;$this.HasExited=$true}
 $p|Add-Member ScriptMethod Dispose {$this.Disposed=$true}
 $script:originalModeledProcess=$p;return $p
}
$originalEvidence=$EvidenceDirectory
$actualFunction=@($ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'Invoke-ReviewedAdministrator'})
. ([scriptblock]::Create($actualFunction[0].Extent.Text.Replace('Invoke-ReviewedAdministrator','Invoke-ActualReviewedAdministrator')))
$script:case='admin-wait-interruption';$EvidenceDirectory=Join-Path $originalEvidence 'orchestration-model-admin-wait';[void][IO.Directory]::CreateDirectory($EvidenceDirectory);$wrapper='MODELED_REVIEWED_ADMIN_SCRIPT'
$failed=$false;try{Invoke-ActualReviewedAdministrator 'Initial'}catch{if(!$_.Exception.ToString().Contains('INJECTED_')){throw};$failed=$true}
if(!$failed -or !$script:initialProcessSettled -or !$script:originalModeledProcess.Killed -or !$script:originalModeledProcess.Disposed -or $script:originalModeledProcess.WaitCalls -ne 3){throw 'INITIAL_ADMIN_HELPER_NOT_SETTLED_BEFORE_ROLLBACK'}
'PASS actual administrator-helper wait interrupted; original helper terminated and checked exited before rollback eligibility'
$transactionText=$body[0].Extent.Text.Replace('$PSScriptRoot',("'"+$PSScriptRoot.Replace("'","''")+"'"))
$transactionText=$transactionText.Replace('C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86',(Join-Path $originalEvidence 'modeled-namespace'))
$transaction=[scriptblock]::Create($transactionText)
foreach($script:case in @('initial-failure','runtime-start-failure','runtime-wait-failure')){
 $EvidenceDirectory=Join-Path $originalEvidence ('orchestration-model-'+$script:case)
 $retentionDirectory=Join-Path $EvidenceDirectory 'modeled-retention'
 [void][IO.Directory]::CreateDirectory($EvidenceDirectory)
 [IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'provision-state.json'),'MODELED_NEW_OBJECT_RECORD')
 $script:calls=@();$script:originalModeledProcess=$null;$hostProcess=$null;$qualExit=1;$rollbackExit=1
 $failed=$false;try{. $transaction}catch{if(!$_.Exception.ToString().Contains('INJECTED_')){throw};$failed=$true}
 if(!$failed -or ($script:calls -join ',') -ne 'Initial,Rollback' -or $rollbackExit -ne 0){throw ('ORCHESTRATED_ROLLBACK_DID_NOT_COVER_'+$script:case)}
 if($script:case -eq 'runtime-wait-failure' -and (!$script:originalModeledProcess.Killed -or !$script:originalModeledProcess.Disposed)){throw 'ORIGINAL_TEST_HOST_NOT_TERMINATED_AND_RELEASED'}
 "PASS actual orchestrator finally with modeled native launch: $script:case"
}
