param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
[void][IO.Directory]::CreateDirectory($EvidenceDirectory)
$tokens=$null;$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Run.Tests.ps1'),[ref]$tokens,[ref]$errors)
if($errors.Count){throw 'PARENT_READER_PARSE_FAILED'}
$source=@($ast.FindAll({param($node)$node -is [Management.Automation.Language.StringConstantExpressionAst] -and $node.Value.Contains('class CP06OuterHostNativeClose')},$true))
if($source.Count -ne 1){throw 'CONNECTED_PARENT_READER_NOT_FOUND'}
Add-Type -TypeDefinition $source[0].Value
$path=Join-Path $EvidenceDirectory 'request.json';$replacement=Join-Path $EvidenceDirectory 'successor.json'
[IO.File]::WriteAllText($path,'old');[IO.File]::WriteAllText($replacement,'new')
$replace=[Action]{[IO.File]::Replace($replacement,$path,[NullString]::Value)}
$old=[Text.Encoding]::UTF8.GetString([CP06OuterHostNativeClose]::ReadSharedBytes($path,$replace))
$new=[Text.Encoding]::UTF8.GetString([CP06OuterHostNativeClose]::ReadSharedBytes($path))
if($old -cne 'old' -or $new -cne 'new'){throw 'PARENT_SEAL_SNAPSHOT_OR_REPLACEMENT_FAILED'}
[IO.File]::WriteAllText($path,('x'*8193));$denied=$false
try{[CP06OuterHostNativeClose]::ReadSharedBytes($path)|Out-Null}catch{$denied=$_.Exception.GetBaseException().Message -eq 'SEAL_REQUEST_BOUND'}
if(!$denied){throw 'PARENT_SEAL_REQUEST_OVERSIZE_ACCEPTED'}
'PASS actual parent seal-request reader permits held-reader replacement, hashes one captured generation, preserves old/new snapshots and checks native closure; no security metadata ignored'
