$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Atomic.ps1"
$method=[EtherPhaseAAtomic].GetMethod('InspectRetainedProcessToken',[Type[]]@())
if($null -eq $method){throw 'RETAINED_HANDLE_INSPECTION_NOT_IMPLEMENTED'}
if($method.ReturnType -eq [IntPtr]){throw 'RAW_PROCESS_HANDLE_EXPOSED'}
'PASS retained handle inspection interface exists without raw-handle return'
