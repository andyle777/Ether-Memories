$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.M8.Startup.Process.Tests.cs')
$probe=([AppDomain]::CurrentDomain.GetAssemblies()|ForEach-Object {$_.GetType('M8StartupProbe',$false)}|Where-Object {$_})
if(@($probe).Count -ne 1){throw 'ORIGINAL_STARTUP_PROBE_AMBIGUOUS'}
$priorOut=[Console]::Out;$priorError=[Console]::Error
$capturedOut=New-Object IO.StringWriter;$capturedError=New-Object IO.StringWriter
try{
 [Console]::SetOut($capturedOut);[Console]::SetError($capturedError)
 $code=$probe.GetMethod('Main',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@())
}finally{[Console]::SetOut($priorOut);[Console]::SetError($priorError)}
$stdoutBytes=[Text.Encoding]::UTF8.GetByteCount($capturedOut.ToString())
$stderrBytes=[Text.Encoding]::UTF8.GetByteCount($capturedError.ToString())
if($stdoutBytes -ne 0){throw ('PROBE_DIAGNOSTICS_USED_TYPED_RESPONSE_CHANNEL_'+$stdoutBytes)}
if($stderrBytes -gt 1024 -or $stderrBytes -eq 0){throw ('PROBE_DIAGNOSTIC_BOUND_VIOLATED_'+$stderrBytes)}
if($code -ne 37 -and $code -ne 38){throw 'PROBE_ENTRY_NOT_OBSERVED'}
"PASS actual probe entry in local control host: stdout=$stdoutBytes stderr=$stderrBytes exit=$code; output-bound evidence only, no protected-context qualification"
