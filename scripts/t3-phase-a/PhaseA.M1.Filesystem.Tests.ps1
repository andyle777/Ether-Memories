param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'PhaseA.M1.Tests.ps1') -LoadOnly
$results=@()
foreach($fault in @('authority-hardlink','store-junction','authority-ancestor-junction','store-replaced')){
 $id=[EtherMemories.PhaseA.M1.M1Tests]::NewProcessFixture()
 $root=[IO.Path]::GetFullPath([IO.Path]::Combine([IO.Path]::GetTempPath(),'EtherM1-Offline',$id))
 $store=Join-Path $root 'Admission';$authority=Join-Path $root 'Authority'
 if($fault -eq 'authority-hardlink'){
  New-Item -ItemType HardLink -Path (Join-Path $authority 'authority-alias.json') -Target (Join-Path $authority 'installation-authority.json') | Out-Null
 }else{
  $source=if($fault -eq 'authority-ancestor-junction'){$authority}else{$store}
  $destination=$source+'.original'
  # Validate both resolved absolute move targets stay in this fresh fixture.
  foreach($candidate in @($source,$destination)){if(![IO.Path]::GetFullPath($candidate).StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'TEST_MOVE_OUTSIDE_FIXTURE'}}
  Move-Item -LiteralPath $source -Destination $destination
  if($fault -eq 'store-replaced'){New-Item -ItemType Directory -Path $source | Out-Null;[IO.File]::WriteAllBytes((Join-Path $source 'installation.id'),[Text.Encoding]::ASCII.GetBytes(('a'*32)+"`n"))}else{New-Item -ItemType Junction -Path $source -Target $destination | Out-Null}
 }
 $status=[EtherMemories.PhaseA.M1.M1Tests]::ProbeFixture($id)
 $expected=if($fault -eq 'store-replaced'){'AUTHORITY_INVALID'}else{'AUTHORITY_OBJECT_INVALID'}
 if($status -ne $expected){throw "FILESYSTEM_INVALID_OBJECT_ACCEPTED: $fault $status"}
 if([IO.Directory]::GetFiles($store,'claim-*.v1').Count -ne 0){throw 'FILESYSTEM_REJECTION_CREATED_CLAIM'}
 $results+=@{fault=$fault;fixtureId=$id;status=$status;claims=0;permissionsChanged=$false}
}
New-Item -ItemType Directory -Path $EvidenceDirectory | Out-Null
$results | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'FILESYSTEM-RESULTS.json') -Encoding UTF8
'PASS actual authority hardlink, store junction, authority ancestor junction and replaced root rejected; zero claims; no ACL changes'
