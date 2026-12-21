using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.R16C2;

// Actual IO in fixed disposable offline installations only. No production
// bootstrap/profile, protection certification, final context or dispatch route.
namespace EtherMemories.PhaseA.M1 {
 internal sealed class M1Failure:Exception {internal M1Failure(string reason):base(reason){} }
 internal sealed class M1Stamp {
  internal readonly string Volume,Index,Security;internal readonly uint Attributes,Links;
  internal M1Stamp(uint volume,uint high,uint low,uint attributes,uint links,string security){Volume=volume.ToString("x8");Index=((ulong)high<<32|low).ToString("x16");Attributes=attributes;Links=links;Security=security;}
  internal bool Same(M1Stamp other){return other!=null&&Volume==other.Volume&&Index==other.Index&&Attributes==other.Attributes&&Links==other.Links&&Security==other.Security;}
 }
 internal sealed partial class M1Opened:IDisposable {
  internal readonly SafeFileHandle Handle;internal readonly string Path;internal readonly bool Directory;internal readonly M1Stamp Original;
  internal M1Opened(SafeFileHandle h,string path,bool directory){Handle=h;Path=path;Directory=directory;try{Original=M1Native.Stamp(h,directory);M1Native.RequirePath(h,path);}catch{h.Dispose();throw;}}
  internal void Revalidate(){if(Handle.IsClosed||Handle.IsInvalid||!Original.Same(M1Native.Stamp(Handle,Directory)))throw new M1Failure("AUTHORITY_CHANGED");M1Native.RequirePath(Handle,Path);}
  public void Dispose(){Handle.Dispose();}
 }
 internal static class M1Native {
  [StructLayout(LayoutKind.Sequential)]struct Info{internal uint Attributes,CreationLow,CreationHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;}
  [StructLayout(LayoutKind.Sequential)]struct UnicodeString{internal ushort Length,MaximumLength;internal IntPtr Buffer;}
  [StructLayout(LayoutKind.Sequential)]struct ObjectAttributes{internal uint Length;internal IntPtr Root,Name;internal uint Attributes;internal IntPtr Security,Quality;}
  [StructLayout(LayoutKind.Sequential)]struct IoStatus{internal IntPtr Status,Information;}
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetFileInformationByHandle(SafeFileHandle handle,out Info info);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle,StringBuilder text,uint count,uint flags);
  [DllImport("advapi32.dll")]static extern uint GetSecurityInfo(SafeFileHandle handle,int kind,uint sections,out IntPtr owner,out IntPtr group,out IntPtr dacl,out IntPtr sacl,out IntPtr descriptor);
  [DllImport("advapi32.dll")]static extern uint GetSecurityDescriptorLength(IntPtr descriptor);
  [DllImport("kernel32.dll")]static extern IntPtr LocalFree(IntPtr memory);
  [DllImport("ntdll.dll")]static extern int NtCreateFile(out IntPtr handle,uint access,ref ObjectAttributes attributes,out IoStatus status,IntPtr allocation,uint flags,uint share,uint disposition,uint options,IntPtr ea,uint eaLength);
  [DllImport("ntdll.dll")]static extern uint RtlNtStatusToDosError(int status);
  internal static M1Stamp Stamp(SafeFileHandle handle,bool directory){
   Info info;if(!GetFileInformationByHandle(handle,out info)||(info.Attributes&0x400)!=0||(((info.Attributes&0x10)!=0)!=directory)||(!directory&&info.Links!=1))throw new M1Failure("AUTHORITY_OBJECT_INVALID");
   IntPtr owner,group,dacl,sacl,sd;uint error=GetSecurityInfo(handle,1,7,out owner,out group,out dacl,out sacl,out sd);
   if(error!=0||sd==IntPtr.Zero){if(sd!=IntPtr.Zero)LocalFree(sd);throw new M1Failure("AUTHORITY_PROTECTION_UNVERIFIED");}
   try{uint length=GetSecurityDescriptorLength(sd);if(length<20||length>65536)throw new M1Failure("AUTHORITY_PROTECTION_UNVERIFIED");byte[] bytes=new byte[length];Marshal.Copy(sd,bytes,0,(int)length);return new M1Stamp(info.Volume,info.IndexHigh,info.IndexLow,info.Attributes,info.Links,Convert.ToBase64String(bytes));}finally{LocalFree(sd);}
  }
  internal static void RequirePath(SafeFileHandle handle,string path){var text=new StringBuilder(4096);uint n=GetFinalPathNameByHandleW(handle,text,4096,0);if(n==0||n>=4096)throw new M1Failure("AUTHORITY_PATH_UNVERIFIED");string actual=text.ToString();if(actual.StartsWith("\\\\?\\",StringComparison.Ordinal))actual=actual.Substring(4);if(!String.Equals(actual,path,StringComparison.OrdinalIgnoreCase))throw new M1Failure("AUTHORITY_PATH_ALIAS");}
  internal static M1Opened Open(string path,bool directory){
   var handle=CreateFileW(path,directory?0x00020080U:0x80020080U,directory?3U:1U,IntPtr.Zero,3,0x00200000U|(directory?0x02000000U:0U),IntPtr.Zero);
   if(handle==null||handle.IsInvalid){int error=Marshal.GetLastWin32Error();if(handle!=null)handle.Dispose();throw new M1Failure(error==2||error==3?"AUTHORITY_NOT_PROVISIONED":"AUTHORITY_OPEN_UNVERIFIED");}
   return new M1Opened(handle,path,directory);
  }
  internal static M1Stamp Inspect(string path,bool directory){using(var file=Open(path,directory))return file.Original;}
  internal static List<M1Opened> Chain(string path){
   var result=new List<M1Opened>();try{var names=new Stack<string>();var cursor=new DirectoryInfo(path);while(cursor!=null){if(names.Count>=64)throw new M1Failure("AUTHORITY_CHAIN_BOUND");names.Push(cursor.FullName);cursor=cursor.Parent;}while(names.Count>0)result.Add(Open(names.Pop(),true));return result;}catch{Close(result);throw;}
  }
  internal static void Close(List<M1Opened> files){for(int i=files.Count-1;i>=0;i--)files[i].Dispose();files.Clear();}
  internal static SafeFileHandle CreateRelative(SafeFileHandle root,string name,bool directory){
   // Exactly one manager-selected child component. No path/ADS traversal.
   if(String.IsNullOrEmpty(name)||name.IndexOfAny(new[]{'\\','/',':','\0'})>=0||name=="."||name==".."||name.Length>100)throw new M1Failure("CLAIM_NAME_INVALID");
   IntPtr chars=IntPtr.Zero,unicode=IntPtr.Zero;bool retained=false;
   try{root.DangerousAddRef(ref retained);chars=Marshal.StringToHGlobalUni(name);var str=new UnicodeString{Length=(ushort)(name.Length*2),MaximumLength=(ushort)(name.Length*2+2),Buffer=chars};unicode=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(UnicodeString)));Marshal.StructureToPtr(str,unicode,false);
    var attrs=new ObjectAttributes{Length=(uint)Marshal.SizeOf(typeof(ObjectAttributes)),Root=root.DangerousGetHandle(),Name=unicode,Attributes=0x40};IoStatus io;IntPtr raw;int status=NtCreateFile(out raw,directory?0x00120089U:0x0012019fU,ref attrs,out io,IntPtr.Zero,0x80,directory?3U:0U,2,directory?0x00200021U:0x00200060U,IntPtr.Zero,0);
    var handle=new SafeFileHandle(raw,true);if(status<0||handle.IsInvalid){handle.Dispose();uint error=RtlNtStatusToDosError(status);throw new M1Failure(error==80||error==183?"ATTEMPT_CONSUMED":"CLAIM_CREATE_UNVERIFIED");}return handle;
   }finally{if(unicode!=IntPtr.Zero)Marshal.FreeHGlobal(unicode);if(chars!=IntPtr.Zero)Marshal.FreeHGlobal(chars);if(retained)root.DangerousRelease();}
  }
 }
 internal sealed class M1OfflineScope {
  static readonly object gate=new object();static readonly HashSet<M1OfflineScope> issued=new HashSet<M1OfflineScope>();
  internal readonly string Id,DirectoryPath,StorePath,AuthorityPath,ProfilePath,MetadataPath;
  static string BasePath{get{return Path.Combine(Path.GetTempPath(),"EtherM1-Offline").TrimEnd('\\');}}
  private M1OfflineScope(string id){Id=id;DirectoryPath=Path.Combine(BasePath,id);StorePath=Path.Combine(DirectoryPath,"Admission");AuthorityPath=Path.Combine(DirectoryPath,"Authority","installation-authority.json");ProfilePath=Path.Combine(DirectoryPath,"profile.json");MetadataPath=Path.Combine(StorePath,"installation.id");lock(gate)issued.Add(this);}
  internal bool Registered{get{lock(gate)return issued.Contains(this);}}
  internal static M1OfflineScope Create(){
   // Only fresh offline directories. Identity/authority provisioned once by test
   // manager/test utility, never by loader/startup or ordinary admission.
   string temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\');var chain=M1Native.Chain(temp);
   try{Directory.CreateDirectory(BasePath);using(var parent=M1Native.Open(BasePath,true)){string id=Guid.NewGuid().ToString("N");using(var root=M1Native.CreateRelative(parent.Handle,id,true)){using(var admission=M1Native.CreateRelative(root,"Admission",true)){}using(var authority=M1Native.CreateRelative(root,"Authority",true)){}return new M1OfflineScope(id);}}}finally{M1Native.Close(chain);}
  }
  internal static M1OfflineScope Reopen(string id){Guid value;if(id==null||id.Length!=32||!Guid.TryParseExact(id,"N",out value)||value==Guid.Empty||value.ToString("N")!=id)throw new M1Failure("OFFLINE_FIXTURE_ID_INVALID");return new M1OfflineScope(id);}
 }
 internal sealed partial class M1AuthorityLease:IDisposable {
  static readonly object registryGate=new object();static readonly HashSet<M1AuthorityLease> issued=new HashSet<M1AuthorityLease>();readonly object gate=new object();
  readonly List<M1Opened> held;readonly FileStream profile,authority,metadata;readonly byte[] profileBytes,authorityBytes,metadataBytes;
  readonly M1Opened root;bool disposed;
  internal readonly string Installation,HostBindingId,RootPath,AuthoritySha256;
  internal string ProfileSha256{get{using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(profileBytes)).Replace("-","").ToLowerInvariant();}}
  internal readonly bool ProductionAuthorityVerified=false,ProtectionVerified=false;
  private M1AuthorityLease(List<M1Opened> owned,M1Opened store,FileStream profileStream,FileStream authorityStream,FileStream metadataStream,byte[] p,byte[] a,byte[] m,OfflineValidatedAuthorityData data){held=owned;root=store;profile=profileStream;authority=authorityStream;metadata=metadataStream;profileBytes=p;authorityBytes=a;metadataBytes=m;Installation=data.ExpectedInstallationId;HostBindingId=data.HostBindingId;RootPath=data.CanonicalRoot;using(var sha=SHA256.Create())AuthoritySha256=BitConverter.ToString(sha.ComputeHash(a)).Replace("-","").ToLowerInvariant();lock(registryGate)issued.Add(this);}
  static byte[] Read(FileStream file,int max){file.Position=0;byte[] bytes=new byte[max+1];int count=0,n;while(count<bytes.Length&&(n=file.Read(bytes,count,bytes.Length-count))>0)count+=n;if(count==0||count>max)throw new M1Failure("AUTHORITY_RECORD_SIZE_INVALID");Array.Resize(ref bytes,count);return bytes;}
  static bool Equal(byte[] a,byte[] b){if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
  internal static M1AuthorityLease Load(M1OfflineScope scope,Action time){
   if(scope==null||!scope.Registered)throw new M1Failure("AUTHORITY_NOT_PROVISIONED");var files=new List<M1Opened>();FileStream p=null,a=null,m=null;bool transferred=false;
   try{time();string rootPath=AuthorityRecordValidator.NormalizeRoot(scope.StorePath);var drive=new DriveInfo(Path.GetPathRoot(rootPath));if(drive.DriveType!=DriveType.Fixed||drive.DriveFormat!="NTFS")throw new M1Failure("AUTHORITY_VOLUME_INVALID");files.AddRange(M1Native.Chain(scope.DirectoryPath));
    var profileFile=M1Native.Open(scope.ProfilePath,false);files.Add(profileFile);p=new FileStream(profileFile.Handle,FileAccess.Read);var authDir=M1Native.Open(Path.GetDirectoryName(scope.AuthorityPath),true);files.Add(authDir);var authorityFile=M1Native.Open(scope.AuthorityPath,false);files.Add(authorityFile);a=new FileStream(authorityFile.Handle,FileAccess.Read);
    byte[] pb=Read(p,32768),ab=Read(a,32768);var expected=AuthorityRecordParser.Parse(pb);var actual=AuthorityRecordParser.Parse(ab);time();
    var store=M1Native.Open(rootPath,true);files.Add(store);var association=new OfflineDeploymentAssociation(expected.HostBindingId,expected.ExpectedInstallationId,rootPath,store.Original.Volume,store.Original.Index,expected.ProvisionerSid);AuthorityRecordValidator.Validate(expected,association);var validated=AuthorityRecordValidator.Validate(actual,association);
    var metadataFile=M1Native.Open(scope.MetadataPath,false);files.Add(metadataFile);m=new FileStream(metadataFile.Handle,FileAccess.Read);byte[] mb=Read(m,33);if(mb.Length!=33||mb[32]!=10)throw new M1Failure("STORE_INSTALLATION_INVALID");string observed=Encoding.ASCII.GetString(mb,0,32);foreach(char c in observed)if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))throw new M1Failure("STORE_INSTALLATION_INVALID");if(observed==new string('0',32))throw new M1Failure("STORE_INSTALLATION_INVALID");if(observed!=validated.ExpectedInstallationId)throw new M1Failure("INSTALLATION_IDENTITY_MISMATCH");
    time();foreach(var file in files)file.Revalidate();var lease=new M1AuthorityLease(files,store,p,a,m,pb,ab,mb,validated);transferred=true;return lease;
   }finally{if(!transferred){if(m!=null)m.Dispose();if(a!=null)a.Dispose();if(p!=null)p.Dispose();M1Native.Close(files);}}
  }
  internal void Revalidate(Action time){lock(gate){lock(registryGate)if(disposed||!issued.Contains(this))throw new M1Failure("AUTHORITY_CHANGED");time();foreach(var file in held){time();file.Revalidate();}if(!Equal(profileBytes,Read(profile,32768))||!Equal(authorityBytes,Read(authority,32768))||!Equal(metadataBytes,Read(metadata,33)))throw new M1Failure("AUTHORITY_CHANGED");time();}}
  internal FileStream CreateClaim(string name,Action time){lock(gate){Revalidate(time);var handle=M1Native.CreateRelative(root.Handle,name,false);try{M1Native.Stamp(handle,false);var stream=new FileStream(handle,FileAccess.ReadWrite);handle=null;return stream;}finally{if(handle!=null)handle.Dispose();}}}
  public void Dispose(){lock(gate){if(disposed)return;lock(registryGate)issued.Remove(this);disposed=true;metadata.Dispose();authority.Dispose();profile.Dispose();M1Native.Close(held);}}
 }
 internal static class M1AuthorityLoader {
  internal static string ProductionStatus{get{return "AUTHORITY_NOT_PROVISIONED";}}
  internal static M1AuthorityLease Load(M1OfflineScope scope,Action requireOriginalDeadline){return M1AuthorityLease.Load(scope,requireOriginalDeadline);}
 }
}
