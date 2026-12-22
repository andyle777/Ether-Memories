param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'PhaseA.M8.EndToEnd.Tests.ps1') -EvidenceDirectory $EvidenceDirectory -LocalRuntimeGuardOnly
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Provision.ps1'),[ref]$tokens,[ref]$errors)
if($errors.Count){throw 'SEALING_POLICY_PARSE_FAILED'}
$function=@($ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Set-NewFilePolicy'},$true))
if($function.Count -ne 1){throw 'ACTUAL_SEALING_FILE_POLICY_NOT_FOUND'}
. ([scriptblock]::Create($function[0].Extent.Text))
function Assert-Path {param($path);return $path}
function Set-Acl {param($LiteralPath,$AclObject);$AclObject.SetGroup((New-Object Security.Principal.SecurityIdentifier('S-1-5-18')));$script:actualDescriptor=$AclObject.GetSecurityDescriptorBinaryForm()}
$runtimeSid='S-1-5-21-1-2-3-1200';$brokerSid='S-1-5-21-1-2-3-1100';$operatorSid='S-1-5-21-1-2-3-1001'
$identity=[Security.Principal.WindowsIdentity]::GetCurrent();try{$legacySid=$identity.User.Value}finally{$identity.Dispose()}
Set-NewFilePolicy 'MODELED_PATH_NO_FILESYSTEM_ACL_CHANGE' $true $false
[M8LocalFixtureTests]::VerifyLegacyFilePolicy($script:actualDescriptor,$false)
Set-NewFilePolicy 'MODELED_PATH_NO_FILESYSTEM_ACL_CHANGE' $true $true
[M8LocalFixtureTests]::VerifyLegacyFilePolicy($script:actualDescriptor,$true)
'PASS native effective access against the actual sealing-policy descriptors: legacy protected data denied, metadata granted, control operations allowed; no filesystem ACL changed'
