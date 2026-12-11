param([Parameter(Mandatory=$true)][string]$EvidenceDirectory)
# Execute a copied CreateCore with its four OS creation/attribute boundaries
# replaced by managed capture functions. No token, Job or process is acquired.
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($EvidenceDirectory);[IO.Directory]::CreateDirectory($root)|Out-Null
$source=Join-Path $PSScriptRoot 'PhaseA.Atomic.cs';$original=[IO.File]::ReadAllText($source);$originalHash=(Get-FileHash $source).Hash;$text=$original
$replacements=@(
 @('[DllImport("kernel32.dll", SetLastError=true)] static extern bool InitializeProcThreadAttributeList(IntPtr list, int count, int flags, ref IntPtr size);','static bool InitializeProcThreadAttributeList(IntPtr list, int count, int flags, ref IntPtr size){size=new IntPtr(128);return true;}'),
 @('[DllImport("kernel32.dll", SetLastError=true)] static extern bool UpdateProcThreadAttribute(IntPtr list, uint flags, IntPtr attribute, IntPtr value, IntPtr size, IntPtr previous, IntPtr returned);','static bool UpdateProcThreadAttribute(IntPtr list,uint flags,IntPtr attribute,IntPtr value,IntPtr size,IntPtr previous,IntPtr returned){PhaseAM8FactoryCapture.Attribute(attribute,value,size);return true;}'),
 @('[DllImport("kernel32.dll")] static extern void DeleteProcThreadAttributeList(IntPtr list);','static void DeleteProcThreadAttributeList(IntPtr list){}'),
 @(('[DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true)]'+[Environment]::NewLine+'  static extern bool CreateProcessAsUserW(IntPtr token, string app, StringBuilder command, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref StartupInfoEx startup, out ProcessInfo info);'),'static bool CreateProcessAsUserW(IntPtr token,string app,StringBuilder command,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr env,string dir,ref StartupInfoEx startup,out ProcessInfo info){PhaseAM8FactoryCapture.Create(inherit,flags);throw new InvalidOperationException("M8_CAPTURED_NO_NATIVE_CREATE");}')
)
# Normalize only the private copy so test anchors are independent of checkout EOL.
$text=$text.Replace("`r`n","`n")
foreach($pair in $replacements){$anchor=$pair[0].Replace("`r`n","`n");if(([regex]::Matches($text,[regex]::Escape($anchor))).Count -ne 1){throw 'M8_FACTORY_CAPTURE_ANCHOR'};$text=$text.Replace($anchor,$pair[1])}
$copy=Join-Path $root 'PhaseA.Atomic.Capture.cs';[IO.File]::WriteAllText($copy,$text,[Text.UTF8Encoding]::new($false));[IO.File]::WriteAllText((Join-Path $root 'PhaseA.Atomic.Original.cs'),$original,[Text.UTF8Encoding]::new($false))
$loader=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PhaseA.M7.OfflineLoader.ps1');$names=@([regex]::Matches($loader,"'([^']+\.cs)'")|ForEach-Object {$_.Groups[1].Value})
$helper=Join-Path $root 'Capture.Helper.cs'
[IO.File]::WriteAllText($helper,@'
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
public static class PhaseAM8FactoryCapture {
 public static bool Inherit;public static uint Flags;public static int Creates;public static long[] Handles;public static long[] Jobs;
 public static void Attribute(IntPtr attribute,IntPtr data,IntPtr size){int count=(int)size/IntPtr.Size;var values=new long[count];for(int i=0;i<count;i++)values[i]=Marshal.ReadIntPtr(data,i*IntPtr.Size).ToInt64();if(attribute.ToInt64()==0x20002)Handles=values;if(attribute.ToInt64()==0x2000d)Jobs=values;}
 public static void Create(bool inherit,uint flags){Creates++;Inherit=inherit;Flags=flags;}
 public static Dictionary<string,object> Run(bool pipes,bool request){Creates=0;Handles=null;Jobs=null;try{typeof(EtherPhaseAAtomic).GetMethod("CreateCore",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{new IntPtr(10),new IntPtr(20),@"C:\M8-UNTRUSTED-COPY-TEST\PhaseA.FixedWorker.exe",@"""C:\M8-UNTRUSTED-COPY-TEST\PhaseA.FixedWorker.exe""",System.IO.Path.GetTempPath(),false,request?new IntPtr(30):IntPtr.Zero,pipes?new IntPtr(40):IntPtr.Zero,pipes?new IntPtr(50):IntPtr.Zero});throw new Exception("CAPTURE_NOT_REACHED");}catch(TargetInvocationException error){if(error.InnerException.Message!="M8_CAPTURED_NO_NATIVE_CREATE")throw;}
  bool selected=pipes?Handles!=null&&Handles.Length==(request?3:2)&&Handles[0]==40&&Handles[1]==50&&(!request||Handles[2]==30):Handles==null;
  return new Dictionary<string,object>{{"pipes",pipes},{"request",request},{"inherit",Inherit},{"createBoundaryCalls",Creates},{"flags",Flags},{"selectedHandlesExact",selected},{"singleOriginalJobSelected",Jobs!=null&&Jobs.Length==1&&Jobs[0]==20},{"matches",Creates==1&&Inherit==pipes&&selected&&Jobs!=null&&Jobs.Length==1&&Jobs[0]==20&&Flags==0x00080404}};
 }
}
'@,[Text.UTF8Encoding]::new($false))
$files=@($names|ForEach-Object {if($_ -ceq 'PhaseA.Atomic.cs'){$copy}else{Join-Path $PSScriptRoot $_}})+@($helper)
Add-Type -Path $files
$records=@([PhaseAM8FactoryCapture]::Run($true,$true),[PhaseAM8FactoryCapture]::Run($true,$false),[PhaseAM8FactoryCapture]::Run($false,$false))
if((Get-FileHash $source).Hash -cne $originalHash){throw 'M8_ATOMIC_SOURCE_CHANGED_BY_CAPTURE_TEST'}
[IO.File]::WriteAllText((Join-Path $root 'FACTORY-ARGUMENT-RESULTS.json'),(ConvertTo-Json -InputObject @{classification='COPIED_SOURCE_MANAGED_CREATION_BOUNDARY_NOT_NATIVE_LAUNCH';originalSourceSha256=$originalHash;originalSourceUnchanged=$true;actualNativeProcessesCreated=0;actualTokensAcquired=0;actualJobsCreated=0;cases=$records} -Depth 6))
foreach($record in $records){Write-Output ('CASE pipes='+$record.pipes+' request='+$record.request+' inherit='+$record.inherit+' MATCH='+$record.matches)}
if(@($records|Where-Object {!$_.matches}).Count){throw 'M8_SELECTED_PIPE_INHERITANCE_REGRESSION_FAILED'}
Write-Output 'PASS selected inheritance arguments; no-pipe inheritance disabled; original Job and selected2/3 handles exact; zero native creation'
