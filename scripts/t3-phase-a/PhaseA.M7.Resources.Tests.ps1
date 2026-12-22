param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'PhaseA.M7.DurableEvidence.Tests.ps1') -LoadOnly
$root=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($root)|Out-Null
[EtherMemories.PhaseA.M7.M7Tests]::SetEvidenceDirectory($root)
$environment=@{classification='DEVELOPMENT_HOST_READ_ONLY_NOT_APPROVED_PRODUCTION_HOST';utc=[DateTime]::UtcNow.ToString('o');clientTimezone='Australia/Sydney';os=[Environment]::OSVersion.VersionString;powershell=$PSVersionTable.PSVersion.ToString();clr=[Environment]::Version.ToString();logicalProcessors=[Environment]::ProcessorCount;frameworkRelease=(Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction SilentlyContinue).Release}
try{$environment.approximateProcessorLoadPercent=@(Get-CimInstance Win32_Processor -ErrorAction Stop|Select-Object -ExpandProperty LoadPercentage)}catch{$environment.approximateProcessorLoadPercent='UNAVAILABLE'}
$records=[EtherMemories.PhaseA.M7.M7Tests]::MeasureResources()
[IO.File]::WriteAllText((Join-Path $root 'RESOURCE-OBSERVATIONS.json'),(ConvertTo-Json -InputObject @{environment=$environment;trials=@($records);scope='Three observed trials; repeat encoding/signing are separately measured operations, not subtraction estimates; logical accounting is not a CLR heap limit; no R8 campaign or production performance certification'} -Depth 8))
Write-Output ('PASS M7 resource observations; trials='+$records.Count+'; production PS remains pending')
