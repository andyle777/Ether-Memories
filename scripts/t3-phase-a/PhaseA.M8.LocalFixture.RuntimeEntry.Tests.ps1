param([Parameter(Mandatory)][string]$EvidenceDirectory,[switch]$LocalQualification,[switch]$StartupDiagnostic,[switch]$NoninteractiveDesktop)
$ErrorActionPreference='Stop'
if(!$LocalQualification){throw 'ONLY_DISPOSABLE_LOCAL_QUALIFICATION_ENTRY_ALLOWED'}
try{
 & (Join-Path $PSScriptRoot 'PhaseA.M8.EndToEnd.Tests.ps1') -EvidenceDirectory $EvidenceDirectory -LocalQualification -StartupDiagnostic:$StartupDiagnostic -NoninteractiveDesktop:$NoninteractiveDesktop *> (Join-Path $EvidenceDirectory 'native-qualification.log')
 exit 0
}catch{
 ($_|Out-String)+$_.Exception.ToString()|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'native-qualification.stderr.txt') -Encoding UTF8
 exit 1
}
