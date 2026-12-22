$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.CanonicalLoader.ps1"
Initialize-PhaseACanonicalTypes
$flags=[Reflection.BindingFlags]'NonPublic,Static'
$method=[EtherPhaseAAtomic].GetMethod('CreateSelfWithRequestPipes',$flags)
if($null -eq $method){throw 'REQUEST_LAUNCH_METHOD_MISSING'}
$args=@([IntPtr]::Zero,'fixed.exe','fixed.exe','C:\temp',[IntPtr]::Zero,[IntPtr]::Zero,[IntPtr]::Zero)
$rejected=$false
try { $null=$method.Invoke($null,$args) }
catch { $e=$_.Exception; while($e){if($e -is [ArgumentException]){$rejected=$true;break};$e=$e.InnerException} }
if(-not $rejected){throw 'INVALID_HANDLES_ACCEPTED_OR_UNEXPECTED_ERROR'}
'PASS invalid request handles rejected before native invocation'
