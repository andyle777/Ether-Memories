param([string]$Mode='all',[string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
if($Mode -eq 'all'){
 if(!$EvidenceDirectory){throw 'LOADER_EVIDENCE_DIRECTORY_REQUIRED'}
 New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
 $results=@()
 foreach($name in @('fresh','repeat','coexist','legacy-first','partial-feature','partial-core','duplicate-feature','duplicate-base','incompatible-marker')){
  $log=Join-Path $EvidenceDirectory ($name+'.log');$previous=$ErrorActionPreference;$ErrorActionPreference='Continue'
  & powershell.exe -NoProfile -NonInteractive -File $PSCommandPath -Mode $name -EvidenceDirectory ([IO.Path]::GetFullPath($EvidenceDirectory)) *> $log
  $code=$LASTEXITCODE;$ErrorActionPreference=$previous;$results+=@{case=$name;exitCode=$code;log=$log};Get-Content -LiteralPath $log | Select-Object -Last 2
 }
 $results | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 (Join-Path $EvidenceDirectory 'LOADER-RESULTS.json')
 if(@($results | Where-Object {$_.exitCode -ne 0}).Count -ne 0){throw 'M4_LOADER_TEST_FAILURE'}
 'PASS all9 strict M4/canonical typeset cases; no configuration or production entry widened';return
}
$loader=Join-Path $PSScriptRoot 'PhaseA.M4.OfflineLoader.ps1'
if(!(Test-Path -LiteralPath $loader)){throw 'M4_OFFLINE_LOADER_NOT_IMPLEMENTED'}
. $loader
function Expect-Rejection([string]$reason){try{Initialize-PhaseAM4OfflineTypes | Out-Null;throw 'INVALID_TYPESET_ACCEPTED'}catch{if($_.Exception.Message -cne $reason){throw}};"PASS $Mode rejected"}
switch($Mode){
 'legacy-first'{. (Join-Path $PSScriptRoot 'PhaseA.CanonicalLoader.ps1');Initialize-PhaseACanonicalTypes;Expect-Rejection 'PHASEA_M4_TYPESET_PARTIAL';return}
 'partial-feature'{Add-Type -TypeDefinition 'namespace EtherMemories.PhaseA.M4 { internal sealed class M4Attachment {} } public class M4PartialFixture {}';Expect-Rejection 'PHASEA_M4_TYPESET_PARTIAL';return}
 'partial-core'{Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.FixedOperationCore.cs');Expect-Rejection 'PHASEA_M4_TYPESET_PARTIAL';return}
 'incompatible-marker'{
  $files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs','PhaseA.M3.ResourceComposition.cs','PhaseA.M4.CoreOrigin.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
  $sourcePath=Join-Path $PSScriptRoot 'PhaseA.M4.FixtureAttachment.cs';$source=[IO.File]::ReadAllText($sourcePath);$anchor='ControllerType{get{return typeof(PhaseAIndependentControl);}}'
  if(([regex]::Matches($source,[regex]::Escape($anchor))).Count -ne 1){throw 'MARKER_ANCHOR_INVALID'}
  $copy=Join-Path $EvidenceDirectory 'M4WrongMarker.cs';[IO.File]::WriteAllText($copy,$source.Replace($anchor,'ControllerType{get{return typeof(object);}}'),[Text.UTF8Encoding]::new($false))
  Add-Type -Path @($files+$copy);Expect-Rejection 'PHASEA_M4_TYPESET_INCOMPATIBLE';return
 }
}
$assembly=Initialize-PhaseAM4OfflineTypes
if($Mode -in @('duplicate-feature','duplicate-base')){
 $name=if($Mode -eq 'duplicate-feature'){'EtherMemories.PhaseA.M4.M4Attachment'}else{'PhaseAIndependentControl'}
 $builder=[AppDomain]::CurrentDomain.DefineDynamicAssembly([Reflection.AssemblyName]::new('M4Poison'+[Guid]::NewGuid().ToString('N')),[Reflection.Emit.AssemblyBuilderAccess]::Run)
 $module=$builder.DefineDynamicModule('fixture');$type=$module.DefineType($name,[Reflection.TypeAttributes]::NotPublic);$null=$type.CreateType();Expect-Rejection 'PHASEA_M4_TYPESET_INCOMPATIBLE';return
}
if($Mode -eq 'repeat'){if((Initialize-PhaseAM4OfflineTypes) -ne $assembly){throw 'TYPE_IDENTITY_CHANGED'}}
if($Mode -eq 'coexist'){. (Join-Path $PSScriptRoot 'PhaseA.CanonicalLoader.ps1');Initialize-PhaseACanonicalTypes;if([PhaseACanonicalBinding]::ControllerType.Assembly -ne $assembly){throw 'CANONICAL_TYPE_IDENTITY_CHANGED'}}
if(@($assembly.GetExportedTypes() | Where-Object {$_.FullName.StartsWith('EtherMemories.PhaseA.M4.')} ).Count -ne 0){throw 'M4_PUBLIC_PRODUCT_EXPORT'}
"PASS $Mode strict same-assembly M4 typed loader; no operation/production activation"
