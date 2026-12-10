param([ValidateSet('all','fresh','repeat','coexist','legacy-first','partial-feature','duplicate-feature','duplicate-base')][string]$Mode='all',[Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
if($Mode -ceq 'all'){
 [IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($EvidenceDirectory))|Out-Null
 $results=@()
 foreach($case in @('fresh','repeat','coexist','legacy-first','partial-feature','duplicate-feature','duplicate-base')){
  $log=Join-Path $EvidenceDirectory ($case+'.log');$ErrorActionPreference='Continue'
  & powershell -NoProfile -File $PSCommandPath -Mode $case -EvidenceDirectory $EvidenceDirectory *> $log
  $code=$LASTEXITCODE;$ErrorActionPreference='Stop';$results+=@{case=$case;exitCode=$code};Get-Content $log -Tail 2
 }
 [IO.File]::WriteAllText((Join-Path $EvidenceDirectory 'LOADER-RESULTS.json'),(ConvertTo-Json -InputObject $results))
 if(@($results|Where-Object {$_.exitCode -ne 0}).Count){throw 'M7_LOADER_REGRESSION_FAILED'}
 Write-Output 'PASS all7 M7 strict loader cases';return
}
. (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1')
function Reject-Loader([string]$Reason){try{Initialize-PhaseAM7OfflineTypes|Out-Null;throw 'INVALID_TYPESET_ACCEPTED'}catch{if($_.Exception.Message -cne $Reason){throw}};Write-Output ('PASS '+$Mode+' rejected')}
if($Mode -ceq 'legacy-first'){. (Join-Path $PSScriptRoot 'PhaseA.CanonicalLoader.ps1');Initialize-PhaseACanonicalTypes;Reject-Loader 'PHASEA_M7_TYPESET_PARTIAL';return}
if($Mode -ceq 'partial-feature'){Add-Type -TypeDefinition 'namespace EtherMemories.PhaseA.M7 { internal sealed class M7OfflineSnapshot {} } public class M7PartialFixture {}';Reject-Loader 'PHASEA_M7_TYPESET_PARTIAL';return}
$assembly=Initialize-PhaseAM7OfflineTypes
if($Mode -cin @('duplicate-feature','duplicate-base')){
 $name=if($Mode -ceq 'duplicate-feature'){'EtherMemories.PhaseA.M7.M7OfflineSnapshot'}else{'PhaseAIndependentControl'}
 $builder=[AppDomain]::CurrentDomain.DefineDynamicAssembly([Reflection.AssemblyName]::new('M7Poison'+[Guid]::NewGuid().ToString('N')),[Reflection.Emit.AssemblyBuilderAccess]::Run)
 $module=$builder.DefineDynamicModule('fixture');$null=$module.DefineType($name,[Reflection.TypeAttributes]::NotPublic).CreateType()
 $reason=if($Mode -ceq 'duplicate-feature'){'PHASEA_M7_TYPESET_INCOMPATIBLE'}else{'PHASEA_M6_TYPESET_INCOMPATIBLE'}
 Reject-Loader $reason;return
}
if($Mode -ceq 'repeat' -and (Initialize-PhaseAM7OfflineTypes) -ne $assembly){throw 'M7_TYPE_IDENTITY_CHANGED'}
if($Mode -ceq 'coexist'){. (Join-Path $PSScriptRoot 'PhaseA.CanonicalLoader.ps1');Initialize-PhaseACanonicalTypes;if([PhaseACanonicalBinding]::ControllerType.Assembly -ne $assembly){throw 'M7_CANONICAL_ASSEMBLY_MISMATCH'}}
if(@($assembly.GetExportedTypes()|Where-Object {$_.FullName.StartsWith('EtherMemories.PhaseA.M7.')} ).Count){throw 'M7_PRODUCT_PUBLIC_EXPORT'}
Write-Output ('PASS '+$Mode+' same assembly / no public M7 product export')
