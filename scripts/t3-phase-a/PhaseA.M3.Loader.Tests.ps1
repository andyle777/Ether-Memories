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
 if(@($results | Where-Object {$_.exitCode -ne 0}).Count -ne 0){throw 'M3_LOADER_TEST_FAILURE'}
 'PASS all9 strict M3/canonical typeset cases; no configuration or production entry widened';return
}
$loader=Join-Path $PSScriptRoot 'PhaseA.M3.OfflineLoader.ps1'
if(!(Test-Path -LiteralPath $loader)){throw 'M3_OFFLINE_LOADER_NOT_IMPLEMENTED'}
. $loader
function Expect-Rejection([string]$reason){try{Initialize-PhaseAM3OfflineTypes | Out-Null;throw 'INVALID_TYPESET_ACCEPTED'}catch{if($_.Exception.Message -cne $reason){throw}};"PASS $Mode rejected"}
switch($Mode){
 'legacy-first'{. (Join-Path $PSScriptRoot 'PhaseA.CanonicalLoader.ps1');Initialize-PhaseACanonicalTypes;Expect-Rejection 'PHASEA_M3_TYPESET_PARTIAL';return}
 'partial-feature'{Add-Type -TypeDefinition 'namespace EtherMemories.PhaseA.M3 { internal sealed class M3Composition {} } public class M3PartialFixture {}';Expect-Rejection 'PHASEA_M3_TYPESET_PARTIAL';return}
 'partial-core'{Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.FixedOperationCore.cs');Expect-Rejection 'PHASEA_M3_TYPESET_PARTIAL';return}
 'incompatible-marker'{
  $files=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs','PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs','PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs','PhaseA.M3.OfflineAccounting.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
  $sourcePath=Join-Path $PSScriptRoot 'PhaseA.M3.ResourceComposition.cs';$source=[IO.File]::ReadAllText($sourcePath);$anchor='ControllerType{get{return typeof(PhaseAIndependentControl);}}'
  if(([regex]::Matches($source,[regex]::Escape($anchor))).Count -ne 1){throw 'MARKER_ANCHOR_INVALID'}
  $copy=Join-Path $EvidenceDirectory 'M3WrongMarker.cs';[IO.File]::WriteAllText($copy,$source.Replace($anchor,'ControllerType{get{return typeof(object);}}'),[Text.UTF8Encoding]::new($false))
  Add-Type -Path @($files+$copy);Expect-Rejection 'PHASEA_M3_TYPESET_INCOMPATIBLE';return
 }
}
$assembly=Initialize-PhaseAM3OfflineTypes
if($Mode -in @('duplicate-feature','duplicate-base')){
 $name=if($Mode -eq 'duplicate-feature'){'EtherMemories.PhaseA.M3.M3Composition'}else{'PhaseAIndependentControl'}
 $builder=[AppDomain]::CurrentDomain.DefineDynamicAssembly([Reflection.AssemblyName]::new('M3Poison'+[Guid]::NewGuid().ToString('N')),[Reflection.Emit.AssemblyBuilderAccess]::Run)
 $module=$builder.DefineDynamicModule('fixture');$type=$module.DefineType($name,[Reflection.TypeAttributes]::NotPublic);$null=$type.CreateType();Expect-Rejection 'PHASEA_M3_TYPESET_INCOMPATIBLE';return
}
if($Mode -eq 'repeat'){if((Initialize-PhaseAM3OfflineTypes) -ne $assembly){throw 'TYPE_IDENTITY_CHANGED'}}
if($Mode -eq 'coexist'){. (Join-Path $PSScriptRoot 'PhaseA.CanonicalLoader.ps1');Initialize-PhaseACanonicalTypes;if([PhaseACanonicalBinding]::ControllerType.Assembly -ne $assembly){throw 'CANONICAL_TYPE_IDENTITY_CHANGED'}}
if(@($assembly.GetExportedTypes() | Where-Object {$_.FullName.StartsWith('EtherMemories.PhaseA.M3.')} ).Count -ne 0){throw 'M3_PUBLIC_PRODUCT_EXPORT'}
"PASS $Mode strict same-assembly M3 typed loader; no operation/production activation"
