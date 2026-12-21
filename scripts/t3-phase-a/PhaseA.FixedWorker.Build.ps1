param(
 [Parameter(Mandatory)][string]$OutputDirectory,
 [Parameter(Mandatory)][string]$CompilerPath
)
$ErrorActionPreference='Stop'

function Get-FileIdentity([string]$Path) {
 $file=Get-Item -LiteralPath $Path
 [ordered]@{
  name=$file.Name
  path=$file.FullName
  bytes=$file.Length
  sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
  fileVersion=$file.VersionInfo.FileVersion
 }
}

$compiler=(Resolve-Path -LiteralPath $CompilerPath).Path
$dotnet=(Get-Command dotnet.exe -CommandType Application).Source
$compilerDirectory=Split-Path -Parent $compiler
$compilerDependencies=@('csc.deps.json','csc.runtimeconfig.json','Microsoft.CodeAnalysis.dll','Microsoft.CodeAnalysis.CSharp.dll')
$compilerConfig=Get-Content -Raw -LiteralPath (Join-Path $compilerDirectory 'csc.runtimeconfig.json') | ConvertFrom-Json
$compilerRuntime=$compilerConfig.runtimeOptions.framework
$compilerRuntimeDirectory=Join-Path (Split-Path -Parent $dotnet) ("shared\"+$compilerRuntime.name+"\"+$compilerRuntime.version)
$dotnetArgs=@('exec','--fx-version',$compilerRuntime.version,$compiler)
$framework=[Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()
$referencePaths=@('mscorlib.dll','System.dll','System.Core.dll') | ForEach-Object {Join-Path $framework $_}
$sources=@(
 'PhaseA.FixedWorker.cs','PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs',
 'PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs',
 'PhaseA.InstallationAuthorityRecord.cs','PhaseA.ClaimBodyFormat.cs','PhaseA.ReceiptCanonicalJson.cs',
 'PhaseA.ReceiptFormats.cs','PhaseA.OperationProtocolV2.cs','PhaseA.FixedOperationCore.cs','PhaseA.CoreObservationAdapter.cs',
 'PhaseA.M1Authority.cs','PhaseA.M1Prelaunch.cs','PhaseA.M2.FixedWorker.cs','PhaseA.M2.TypedTransport.cs',
 'PhaseA.M3.OfflineAccounting.cs','PhaseA.M3.ResourceComposition.cs','PhaseA.M4.CoreOrigin.cs','PhaseA.M4.FixtureAttachment.cs',
 'PhaseA.EvidenceCoordinator.cs','PhaseA.M5.OriginalEvidence.cs','PhaseA.M6.ContextLifecycle.cs'
)
$sourcePaths=@($sources | ForEach-Object {Join-Path $PSScriptRoot $_})
$inputs=@($sourcePaths | ForEach-Object {Get-FileIdentity $_})
$referenceIdentities=@($referencePaths | ForEach-Object {Get-FileIdentity $_})
$compilerIdentities=@(Get-FileIdentity $compiler)
$compilerIdentities+=@($compilerDependencies | ForEach-Object {Get-FileIdentity (Join-Path $compilerDirectory $_)})
$runtimeIdentities=@('coreclr.dll','hostpolicy.dll','System.Private.CoreLib.dll' | ForEach-Object {Get-FileIdentity (Join-Path $compilerRuntimeDirectory $_)})
$compilerVersion=@(& $dotnet @dotnetArgs /version) -join ' '
if($LASTEXITCODE -ne 0){throw 'FIXED_WORKER_COMPILER_VERSION_FAILED'}
$output=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$image=Join-Path $output 'PhaseA.FixedWorker.exe'
$manifest=Join-Path $output 'PhaseA.FixedWorker.build.json'
if((Test-Path -LiteralPath $image) -or (Test-Path -LiteralPath $manifest)){throw 'FIXED_WORKER_BUILD_OUTPUT_EXISTS'}
[void][IO.Directory]::CreateDirectory($output)
$compilerArgs=@(
 '/nologo','/noconfig','/nostdlib+','/deterministic+','/debug-','/optimize+','/platform:anycpu',
 '/target:exe','/main:EtherMemories.PhaseA.WA.FixedWorker','/langversion:5','/warnaserror+','/utf8output',
 "/pathmap:$PSScriptRoot=/_/phasea","/out:$image"
)
$compilerArgs+=@($referencePaths | ForEach-Object {"/reference:$_"})
$compilerArgs+=$sourcePaths
& $dotnet @dotnetArgs @compilerArgs
if($LASTEXITCODE -ne 0){throw "FIXED_WORKER_BUILD_FAILED_$LASTEXITCODE"}
foreach($inputFile in ($inputs+$referenceIdentities+$compilerIdentities+$runtimeIdentities)){
 if((Get-FileIdentity $inputFile.path).sha256 -cne $inputFile.sha256){throw "FIXED_WORKER_BUILD_INPUT_CHANGED_$($inputFile.name)"}
}

$assembly=[Reflection.Assembly]::ReflectionOnlyLoadFrom($image)
$peKind=[Reflection.PortableExecutableKinds]::ILOnly
$machine=[Reflection.ImageFileMachine]::I386
$assembly.ManifestModule.GetPEKind([ref]$peKind,[ref]$machine)
$record=[ordered]@{
 classification='WA_SOURCE_CANDIDATE_NOT_APPROVED'
 builder=(Get-FileIdentity $PSCommandPath)
 compilerVersion=$compilerVersion
 compilerFiles=$compilerIdentities
 command=@($dotnet)+$dotnetArgs+$compilerArgs
 dotnetHost=(Get-FileIdentity $dotnet)
 compilerRuntime=$compilerRuntime.version
 compilerRuntimeFiles=$runtimeIdentities
 buildPowerShell=$PSVersionTable.PSVersion.ToString()
 buildFramework=[Environment]::Version.ToString()
 osVersion=[Environment]::OSVersion.VersionString
 frameworkReferenceInputs=$referenceIdentities
 sources=$inputs
 image=(Get-FileIdentity $image)
 assemblyName=$assembly.FullName
 moduleVersionId=$assembly.ManifestModule.ModuleVersionId.ToString()
 imageRuntimeVersion=$assembly.ImageRuntimeVersion
 peKind=$peKind.ToString()
 peMachine=$machine.ToString()
 managedDependencies=@($assembly.GetReferencedAssemblies() | ForEach-Object {$_.FullName})
}
$record | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $manifest -Encoding UTF8
Write-Output "$image SHA256=$($record.image.sha256) bytes=$($record.image.bytes)"
