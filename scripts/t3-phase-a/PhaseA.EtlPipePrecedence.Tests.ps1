$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.EtlSupervisor.ps1"
if(-not (Get-Command Set-PhaseAEtlPipeOutcome -ErrorAction SilentlyContinue)){throw 'PIPE_PRECEDENCE_PATH_MISSING'}
foreach($case in @(
 @{prior='TIMEOUT';overflow=$true;read=$false;expected='TIMEOUT';diagnostic='OUTPUT_TOO_LARGE'},
 @{prior='TIMEOUT';overflow=$false;read=$true;expected='TIMEOUT';diagnostic='PIPE_READ_FAILED'},
 @{prior='CANCELLED';overflow=$true;read=$false;expected='CANCELLED';diagnostic='OUTPUT_TOO_LARGE'},
 @{prior='UNVERIFIED';overflow=$true;read=$false;expected='OUTPUT_TOO_LARGE';diagnostic='OUTPUT_TOO_LARGE'},
 @{prior='UNVERIFIED';overflow=$false;read=$true;expected='PIPE_READ_FAILED';diagnostic='PIPE_READ_FAILED'},
 @{prior='UNVERIFIED';overflow=$false;read=$false;expected='UNVERIFIED';diagnostic='NONE'}
)){
 $r=@{classification=$case.prior;pipeDiagnostic='NONE'};$p=[pscustomobject]@{Overflow=$case.overflow;ReadFailed=$case.read}
 Set-PhaseAEtlPipeOutcome $r $p
 if($r.classification -cne $case.expected -or $r.pipeDiagnostic -cne $case.diagnostic){throw "PIPE_PRECEDENCE_WRONG_$($case.prior)_$($case.diagnostic)"}
 "PASS prior=$($case.prior) pipe=$($case.diagnostic) result=$($r.classification)"
}
$source=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'PhaseA.EtlSupervisor.ps1'))
if($source -notmatch [regex]::Escape('Set-PhaseAEtlPipeOutcome $r $pipes')){throw 'PIPE_PRECEDENCE_NOT_CONNECTED'}
if($source -match [regex]::Escape("if(`$pipes.Overflow){`$r.classification='OUTPUT_TOO_LARGE'}elseif(`$pipes.ReadFailed){`$r.classification='PIPE_READ_FAILED'}")){throw 'OLD_OVERWRITE_PATH_REMAINS'}
'PASS production pipe-observation path uses precedence guard'
