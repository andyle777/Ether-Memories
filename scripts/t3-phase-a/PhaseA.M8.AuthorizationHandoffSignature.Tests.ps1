param([string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$names=@(
 'PhaseA.ReceiptCanonicalJson.cs','PhaseA.OperationProtocolV2.cs',
 'PhaseA.M8.AuthorizationHandoff.cs','PhaseA.M8.AuthorizationHandoff.Tests.cs',
 'PhaseA.M8.EvidenceFrame.cs','PhaseA.M8.RsaPss.cs','PhaseA.M8.EvidenceSignature.cs','PhaseA.M8.EvidenceSignature.Tests.cs',
 'PhaseA.M8.AuthorizationHandoffSignature.cs','PhaseA.M8.AuthorizationHandoffSignature.Tests.cs'
)
Add-Type -Path @($names | ForEach-Object {Join-Path $PSScriptRoot $_})
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$hex=[IO.File]::ReadAllText((Join-Path $repo 'docs/t3/checkpoints/f5d-m8/review-vectors/production-0.INVALID-artifact.hex')).Trim()
$frame=New-Object byte[] ($hex.Length/2)
for($i=0;$i -lt $frame.Length;$i++){$frame[$i]=[Convert]::ToByte($hex.Substring($i*2,2),16)}
$result=[EtherMemories.PhaseA.M8.AuthorizationHandoffSignatureTests]::Run($frame)
$result.environment=@{os=[Environment]::OSVersion.VersionString;clr=[Environment]::Version.ToString();powershell=$PSVersionTable.PSVersion.ToString()}
if($EvidenceDirectory){
 [void][IO.Directory]::CreateDirectory($EvidenceDirectory)
 $output=Join-Path $EvidenceDirectory 'cp02-provider.json'
 if(Test-Path -LiteralPath $output){throw 'CP02_EVIDENCE_EXISTS'}
 $result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $output -Encoding UTF8
}
"PASS CP-02 exact canonical bytes, public-only verification, signing-purpose separation, tampering and bounds"
"Provider=$($result.provider) bits=$($result.keyBits) signatureBytes=$($result.signatureBytes) salt20/32/48=$($result.saltAccepted -join '/')"
