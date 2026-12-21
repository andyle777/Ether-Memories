param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Run.Tests.ps1'
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($source,[ref]$tokens,[ref]$errors)
if($errors.Count){throw 'OUTER_HOST_SOURCE_PARSE_FAILED'}
$definition=@($ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'New-RuntimePrimaryStartInfo'})
if($definition.Count){. ([scriptblock]::Create($definition[0].Extent.Text))}else{
 # Existing behavior starts PowerShell without alternate-user credentials.
 function New-RuntimePrimaryStartInfo($credential){return New-Object Diagnostics.ProcessStartInfo('powershell.exe')}
}
$password=ConvertTo-SecureString 'MODELED_DISPOSABLE_PASSWORD_NOT_USED_FOR_LOGON' -AsPlainText -Force
try{
 $credential=New-Object Management.Automation.PSCredential(($env:COMPUTERNAME+'\EM8CP06Runtime'),$password)
 $info=New-RuntimePrimaryStartInfo $credential
 if($info.UserName -ne 'EM8CP06Runtime' -or $info.Domain -ne $env:COMPUTERNAME -or $info.UseShellExecute -or $info.LoadUserProfile){throw 'RUNTIME_PRIMARY_CREDENTIAL_BOOTSTRAP_NOT_CONFIGURED'}
 if(!$info.Password -or !$info.CreateNoWindow -or $info.Arguments.Contains('MODELED_DISPOSABLE_PASSWORD') -or !$info.Arguments.Contains('-LocalQualification')){throw 'OUTER_HOST_CREDENTIAL_OR_ENTRY_BOUNDARY_INVALID'}
 if($info.FileName -ne (Join-Path ([Environment]::SystemDirectory) 'WindowsPowerShell\v1.0\powershell.exe')){throw 'OUTER_HOST_EXECUTABLE_SUBSTITUTION'}
 foreach($name in @('EM8CP06Broker','EM8CP06Legacy','lilan')){
  $foreign=New-Object Management.Automation.PSCredential(($env:COMPUTERNAME+'\'+$name),$password)
  $rejected=$false;try{[void](New-RuntimePrimaryStartInfo $foreign)}catch{$rejected=$true}
  if(!$rejected){throw 'FOREIGN_OUTER_HOST_IDENTITY_ACCEPTED'}
 }
 'PASS actual outer host configuration selects Runtime credentials, no profile/NETONLY mode, fixed executable and entry; no process started'
}finally{$password.Dispose()}
$tokens=$null;$errors=$null;$entry=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'PhaseA.M8.EndToEnd.Tests.ps1'),[ref]$tokens,[ref]$errors)
$decoder=@($entry.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'ConvertFrom-PrivateRuntimeArray'})
if($decoder.Count){. ([scriptblock]::Create($decoder[0].Extent.Text))}else{function ConvertFrom-PrivateRuntimeArray($text,$maximum){return ,@($text|ConvertFrom-Json)}}
$items=@(ConvertFrom-PrivateRuntimeArray '[{"userName":"a","password":"MODELED_A"},{"userName":"b","password":"MODELED_B"}]' 2)
if($items.Count -ne 2 -or $items[0].userName -ne 'a' -or $items[1].userName -ne 'b'){throw 'WINDOWS_POWERSHELL_JSON_ARRAY_WRAPPED_AND_BOOTSTRAP_BROKEN'}
foreach($invalidJson in @('[{"a":1},{"a":2},{"a":3}]','{"a":1}','[[{"a":1}]]')){$rejected=$false;try{ConvertFrom-PrivateRuntimeArray $invalidJson 2|Out-Null}catch{$rejected=$true};if(!$rejected){throw 'PRIVATE_RUNTIME_ARRAY_BOUNDARY_NOT_ENFORCED'}}
'PASS actual private-input decoder returns flat object arrays and rejects oversized, scalar and nested arrays'
$build=@($entry.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'Invoke-PrivateRuntimeCompiler'})
if(!$build.Count){throw 'RUNTIME_COMPILER_EXIT_NOT_EXPLICITLY_OBSERVED'}
. ([scriptblock]::Create($build[0].Extent.Text))
[void][IO.Directory]::CreateDirectory($EvidenceDirectory)
Add-Type -TypeDefinition 'public static class M8LocalFixtureTests { public static bool CloseCompilerProcess(System.Diagnostics.Process p) { p.Dispose(); return true; } }'
$inputFile=Join-Path $EvidenceDirectory 'CompilerProbe.cs';$image=Join-Path $EvidenceDirectory 'CompilerProbe.exe'
[IO.File]::WriteAllText($inputFile,'public static class CompilerProbe {public static void Main(){}}')
$compiler=Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
Invoke-PrivateRuntimeCompiler $compiler $image @($inputFile) $EvidenceDirectory 'CompilerProbe'
$result=Get-Content -LiteralPath (Join-Path $EvidenceDirectory 'compiler-exit.json') -Raw|ConvertFrom-Json
if($result.exitCode -ne 0 -or !$result.exited -or !$result.closeConfirmed -or !(Test-Path -LiteralPath $image)){throw 'RUNTIME_COMPILER_RESULT_NOT_OBSERVED'}
'PASS actual disposable compiler process exited before output acceptance; fixture-only close modeled'
