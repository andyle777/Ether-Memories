param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
[void][IO.Directory]::CreateDirectory($EvidenceDirectory)
$tokens=$null;$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'PhaseA.M8.LocalFixture.Run.Tests.ps1'),[ref]$tokens,[ref]$errors)
if($errors.Count){throw 'DESKTOP_SUPERVISOR_PARSE_FAILED'}
$definition=@($ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.FunctionDefinitionAst] -and $_.Name -eq 'Stop-OriginalDesktopProvisioner'})
if($definition.Count -ne 1){throw 'DESKTOP_SUPERVISION_NOT_CONNECTED'}
Add-Type -TypeDefinition 'public static class CP06OuterHostNativeClose {public static int Calls;public static bool Close(object handle){Calls++;return true;}}'
. ([scriptblock]::Create($definition[0].Extent.Text))
foreach($case in @('pending','confirmed','foreign-proof','malformed-proof')){
 $EvidenceDirectory=Join-Path $EvidenceDirectory $case;[void][IO.Directory]::CreateDirectory($EvidenceDirectory)
 $script:desktopCustodyRetained=$false
 $script:desktopHelperProcess=[pscustomobject]@{Id=424242;StartTime=[datetime]::UtcNow;SafeHandle='MODELED_QUERY_HANDLE';Settled=($case -ne 'pending')}
 $script:desktopHelperProcess|Add-Member ScriptMethod WaitForExit {param($milliseconds);return $this.Settled}
 $script:desktopHelperProcess|Add-Member ScriptMethod Kill {throw 'UNRESOLVED_ORIGINAL_OWNER_WAS_KILLED'}
 $script:desktopHelperProcess|Add-Member ScriptMethod Dispose {}
 if($case -eq 'malformed-proof'){'{'|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'desktop-close.json')}elseif($case -ne 'pending'){[ordered]@{closed=$true;pid=if($case -eq 'confirmed'){424242}else{424243};creationUtc=$script:desktopHelperProcess.StartTime.ToUniversalTime().ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'desktop-close.json')}
 $failed=$false;try{Stop-OriginalDesktopProvisioner}catch{$failed=$true}
 if($case -eq 'confirmed'){if($failed -or $script:desktopCustodyRetained){throw 'CONFIRMED_ORIGINAL_CLOSURE_REJECTED'}}else{if(!$failed -or !$script:desktopCustodyRetained){throw 'UNCERTAIN_OR_FOREIGN_CLOSURE_DROPPED_CUSTODY'}}
 "PASS actual supervisor with modeled helper: $case; no native creation or close fabricated"
 $EvidenceDirectory=Split-Path $EvidenceDirectory -Parent
}
if([CP06OuterHostNativeClose]::Calls -ne 4){throw 'QUERY_REFERENCE_NOT_RELEASED_EXACTLY_ONCE'}
