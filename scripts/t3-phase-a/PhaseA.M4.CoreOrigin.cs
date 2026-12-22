using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.R16A;

namespace EtherMemories.PhaseA.M4 {
 internal sealed class M4DirectoryObservation {
  internal readonly string Name,Error;internal readonly M1Stamp Identity;
  internal bool Complete{get{return Identity!=null&&Error==null;}}
  internal M4DirectoryObservation(string name,M1Stamp identity,string error){Name=name;Identity=identity;Error=error;}
 }
 internal sealed class M4FileObservation {
  internal readonly string Relative,Digest,Error;internal readonly bool? Present;internal readonly M1Stamp Identity;internal readonly long? Length,ReturnedReadBytes;internal readonly bool ReadComplete;
  internal bool Complete{get{return Error==null&&Present.HasValue&&(!Present.Value||(Identity!=null&&Length.HasValue&&ReadComplete&&Digest!=null));}}
  internal M4FileObservation(string relative,bool? present,M1Stamp identity,long? length,long? count,string digest,bool readComplete,string error){Relative=relative;Present=present;Identity=identity;Length=length;ReturnedReadBytes=count;Digest=digest;ReadComplete=readComplete;Error=error;}
 }
 internal sealed class M4Snapshot {
  internal readonly string EvidenceClass="ACTUAL_DISPOSABLE_FILESYSTEM_OBSERVATIONS_NOT_AUTHENTIC_PRODUCTION",Stage,Error,FixtureId;
  internal readonly ReadOnlyCollection<M4DirectoryObservation> Directories;internal readonly ReadOnlyCollection<M4FileObservation> Files;internal readonly bool Complete;
  internal M4Snapshot(string stage,string id,IEnumerable<M4DirectoryObservation> dirs,IEnumerable<M4FileObservation> files,string error){Stage=stage;FixtureId=id;Directories=new List<M4DirectoryObservation>(dirs).AsReadOnly();Files=new List<M4FileObservation>(files).AsReadOnly();Error=error;Complete=error==null&&Directories.Count==3&&Files.Count==8&&Directories.All(x=>x.Complete)&&Files.All(x=>x.Complete);}
  internal M4Snapshot Failed(string error){return new M4Snapshot(Stage,FixtureId,Directories,Files,error);}
  public override string ToString(){var text=new StringBuilder();text.AppendLine("STAGE="+Stage+" COMPLETE="+Complete+" ERROR="+(Error??"NONE"));foreach(var d in Directories)text.AppendLine("DIRECTORY="+d.Name+" ID="+(d.Identity==null?"UNKNOWN":d.Identity.Volume+":"+d.Identity.Index)+" ERROR="+(d.Error??"NONE"));foreach(var f in Files)text.AppendLine("FILE="+f.Relative+" PRESENT="+(f.Present.HasValue?f.Present.Value.ToString():"UNKNOWN")+" ID="+(f.Identity==null?"UNKNOWN":f.Identity.Volume+":"+f.Identity.Index)+" LENGTH="+(f.Length.HasValue?f.Length.ToString():"UNKNOWN")+" RETURNED_READ_BYTES="+(f.ReturnedReadBytes.HasValue?f.ReturnedReadBytes.ToString():"UNKNOWN")+" READ_COMPLETE="+f.ReadComplete+" VERIFICATION_DIGEST="+(f.Digest??"UNKNOWN")+" ERROR="+(f.Error??"NONE"));return text.ToString();}
 }
 internal static class M4Filesystem {
  static readonly string[] Directories={"","protected","control"};
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
  internal static M4FileObservation ReadFixed(FixedOperationCore core,int index){
   string[] inventory=FixedOperationCore.FixedInventoryForAttachment;if(core==null||index<0||index>=inventory.Length)throw new ArgumentException("M4_FIXED_ENTRY_INVALID");string relative=inventory[index],path=Path.Combine(core.Root,relative.Replace('/',Path.DirectorySeparatorChar));M1Stamp stamp=null;long? length=null,count=null;string digest=null;bool completed=false;
   var handle=CreateFileW(path,0x80020080U,1,IntPtr.Zero,3,0x00200000U,IntPtr.Zero);
   if(handle==null||handle.IsInvalid){int error=Marshal.GetLastWin32Error();if(handle!=null)handle.Dispose();return new M4FileObservation(relative,error==2||error==3?(bool?)false:null,null,null,null,null,false,error==2||error==3?null:"FILE_OPEN_UNVERIFIED");}
   try{using(var opened=new M1Opened(handle,path,false)){
    stamp=opened.Original;using(var stream=new FileStream(opened.Handle,FileAccess.Read)){length=stream.Length;if(length>FixedOperationCore.MaxFixtureBytes)throw new IOException("M4_FILE_SIZE_BOUND");byte[] buffer=new byte[FixedOperationCore.MaxFixtureBytes+1];using(var bytes=new MemoryStream()){
     while(true){int n=stream.Read(buffer,0,buffer.Length);if(!count.HasValue)count=0;if(n==0)break;count+=n;if(count>FixedOperationCore.MaxFixtureBytes)throw new IOException("M4_FILE_SIZE_BOUND");bytes.Write(buffer,0,n);}completed=true;using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(bytes.ToArray())).Replace("-","").ToLowerInvariant();opened.Revalidate();
    }}
   }return new M4FileObservation(relative,true,stamp,length,count,digest,completed,null);}
   catch(Exception e){handle.Dispose();return new M4FileObservation(relative,stamp==null?(bool?)null:true,stamp,length,count,digest,completed,e is M1Failure?e.Message:"FILE_READ_UNVERIFIED");}
  }
  internal static M4Snapshot Capture(FixedOperationCore core,List<M1Opened> held,M4Origin origin,string stage){
   var dirs=new List<M4DirectoryObservation>();var files=new List<M4FileObservation>();string error=null;
   try{
    if(held.Count==0){var volume=new DriveInfo(Path.GetPathRoot(core.Root));if(volume.DriveType!=DriveType.Fixed||volume.DriveFormat!="NTFS")throw new InvalidOperationException("M4_LOCAL_NTFS_REQUIRED");held.AddRange(M1Native.Chain(core.Root));if(origin!=null&&!origin.Factory.Directories[0].Identity.Same(held[held.Count-1].Original)){dirs.Add(new M4DirectoryObservation("",held[held.Count-1].Original,null));throw new InvalidOperationException("M4_ORIGINAL_DIRECTORY_CHANGED");}foreach(string name in Directories.Skip(1)){try{held.Add(M1Native.Open(Path.Combine(core.Root,name),true));}catch(Exception){/* Record missing/failed directory below without erasing acquired root facts. */}}}
    foreach(string name in Directories){string path=name==""?core.Root:Path.Combine(core.Root,name);var opened=held.FirstOrDefault(x=>String.Equals(x.Path,path,StringComparison.OrdinalIgnoreCase));if(opened==null){dirs.Add(new M4DirectoryObservation(name,null,"DIRECTORY_UNOBSERVED"));continue;}try{opened.Revalidate();dirs.Add(new M4DirectoryObservation(name,opened.Original,null));}catch(Exception e){dirs.Add(new M4DirectoryObservation(name,null,e is M1Failure?e.Message:"DIRECTORY_UNVERIFIED"));}}
    if(dirs.Count!=3||dirs.Any(x=>!x.Complete))throw new InvalidOperationException("M4_DIRECTORY_UNVERIFIED");
    if(origin!=null)origin.RequireDirectories(dirs);
    for(int i=0;i<FixedOperationCore.FixedInventoryForAttachment.Length;i++)files.Add(ReadFixed(core,i));
    foreach(string name in Directories){string directory=name==""?core.Root:Path.Combine(core.Root,name);foreach(string path in Directory.EnumerateFileSystemEntries(directory)){string relative=name==""?Path.GetFileName(path):name+"/"+Path.GetFileName(path);if(name==""&&(relative=="protected"||relative=="control"))continue;if(!FixedOperationCore.FixedInventoryForAttachment.Contains(relative))throw new InvalidOperationException("UNEXPECTED_FIXED_INVENTORY_ENTRY");}}
   }catch(Exception e){error=e is M1Failure||e is InvalidOperationException?e.Message:"FILESYSTEM_OBSERVATION_UNVERIFIED";}
   while(dirs.Count<3)dirs.Add(new M4DirectoryObservation(Directories[dirs.Count],null,"DIRECTORY_UNOBSERVED"));while(files.Count<8)files.Add(new M4FileObservation(FixedOperationCore.FixedInventoryForAttachment[files.Count],null,null,null,null,null,false,"FILE_UNOBSERVED"));return new M4Snapshot(stage,core.FixtureId,dirs,files,error);
  }
 }
 internal sealed class M4Origin {
  internal readonly FixedOperationCore Core;internal readonly M4Snapshot Factory;
  private M4Origin(FixedOperationCore core,M4Snapshot factory){Core=core;Factory=factory;}
  internal static M4Origin CaptureFactory(FixedOperationCore core){var held=new List<M1Opened>();try{var result=M4Filesystem.Capture(core,held,null,"FACTORY_PREOP_VERIFICATION_READ");if(!result.Complete)throw new InvalidOperationException("M4_FACTORY_ORIGIN_UNVERIFIED");return new M4Origin(core,result);}finally{M1Native.Close(held);}}
  internal void RequireDirectories(IEnumerable<M4DirectoryObservation> values){var dirs=values.ToArray();for(int i=0;i<3;i++)if(!dirs[i].Complete||!Factory.Directories[i].Identity.Same(dirs[i].Identity))throw new InvalidOperationException("M4_ORIGINAL_DIRECTORY_CHANGED");}
  internal void RequireSeeds(M4Snapshot snapshot){foreach(int i in new[]{0,4}){var expected=Factory.Files[i];var actual=snapshot.Files[i];if(!actual.Complete||actual.Present!=true||!expected.Identity.Same(actual.Identity)||actual.Length!=expected.Length||actual.Digest!=expected.Digest)throw new InvalidOperationException("M4_ORIGINAL_SEED_CHANGED");}}
  internal void RequireCleanupOrigin(){foreach(var d in Factory.Directories){string path=d.Name==""?Core.Root:Path.Combine(Core.Root,d.Name);if(!d.Identity.Same(M1Native.Inspect(path,true)))throw new InvalidOperationException("M4_CLEANUP_DIRECTORY_CHANGED");}foreach(int seed in new[]{0,4})foreach(int i in new[]{seed,seed==0?3:7}){string path=Path.Combine(Core.Root,FixedOperationCore.FixedInventoryForAttachment[i].Replace('/',Path.DirectorySeparatorChar));if(!File.Exists(path))continue;var current=M1Native.Inspect(path,false);var original=Factory.Files[seed].Identity;if(current.Volume!=original.Volume||current.Index!=original.Index)throw new InvalidOperationException("M4_CLEANUP_SEED_CHANGED");}}
 }
}
namespace EtherMemories.PhaseA.R16A {
 public sealed partial class FixedOperationCore {
  EtherMemories.PhaseA.M4.M4Origin m4Origin;
  internal EtherMemories.PhaseA.M4.M4Origin OriginalForM4{get{return m4Origin;}}
  partial void OnDisposableCreatedForAttachment(){if(m4Origin!=null)throw new InvalidOperationException("M4_ORIGIN_ALREADY_ISSUED");m4Origin=EtherMemories.PhaseA.M4.M4Origin.CaptureFactory(this);}
  partial void BeforeDisposableCleanupForAttachment(){if(m4Origin==null)throw new InvalidOperationException("M4_ORIGIN_UNAVAILABLE");m4Origin.RequireCleanupOrigin();}
 }
}
