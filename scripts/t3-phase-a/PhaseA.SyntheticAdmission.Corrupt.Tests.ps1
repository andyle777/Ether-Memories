$ErrorActionPreference='Stop'
$sources=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
Add-Type -Path $sources
$root=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'EtherMemories\T3\FIX_005\Admission-Test'
$installation=[IO.File]::ReadAllText((Join-Path $root 'installation.id')).TrimEnd("`n")
if($installation -cnotmatch '^[0-9a-f]{32}$'){throw 'INSTALLATION_INVALID'}
foreach($bytes in @([byte[]]@(),[Text.Encoding]::ASCII.GetBytes('partial-corrupt-record'))){
 $exp=[Guid]::NewGuid().ToString('N');$att=[Guid]::NewGuid().ToString('N');$key="phasea-admission-v1|$installation|$exp|$att"
 $sha=[Security.Cryptography.SHA256]::Create();try{$digest=([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($key)))).Replace('-','').ToLowerInvariant()}finally{$sha.Dispose()}
 $path=Join-Path $root ('claim-'+$digest+'.v1')
 $file=[IO.FileStream]::new($path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
 try{$file.Write($bytes,0,$bytes.Length);$file.Flush($true)}finally{$file.Dispose()}
 if([PhaseASyntheticAdmissionFixture]::Claim($exp,$att) -cne 'ATTEMPT_CONSUMED'){throw 'CORRUPT_CLAIM_REOPENED'}
}
'PASS incomplete and corrupt claims remain consumed'
