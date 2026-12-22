$ErrorActionPreference='Stop'
$source=Get-Content -Raw "$PSScriptRoot/PhaseA.Stage2.ps1"
$start=$source.IndexOf('function Complete-PhaseAActorProcessEvidence(')
$end=$source.IndexOf('function Invoke-PhaseAProcessEvidenceFinalization(', $start)
if($start -lt 0 -or $end -le $start){throw 'FINALIZER_SOURCE_MISSING'}
$body=$source.Substring($start,$end-$start)
$inspect=$body.IndexOf('$Child.InspectRetainedProcessToken()')
$duplicate=$body.IndexOf('$script:PhaseACompletedProcessTokenRecords.ContainsKey($Record)')
$capacity=$body.IndexOf('$script:PhaseACompletedProcessTokenRecords.Count -ge 128')
if($inspect -lt 0 -or $duplicate -lt 0 -or $duplicate -gt $inspect){throw 'DUPLICATE_CHECK_AFTER_INSPECTION'}
if($capacity -lt 0 -or $capacity -gt $inspect){throw 'CAPACITY_CHECK_AFTER_INSPECTION'}
'PASS duplicate and capacity guards precede inspection (source-order check)'
