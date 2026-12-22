using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;
using EtherMemories.PhaseA.R16A;
using EtherMemories.PhaseA.M4;
using System.Collections.Generic;
using Microsoft.Win32.SafeHandles;

namespace EtherMemories.PhaseA.M8 {
 // A bounded held-object view, not an authorization or F01/F02 issuer. The
 // original manager registers this resource before Open; the child independently
 // opens the fixed adjacent profile and verifies the signed digest before IO.
 internal sealed class M8FixtureMetadata {
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr attributes,uint disposition,uint flags,IntPtr template);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern uint GetFileAttributesW(string path);
  [StructLayout(LayoutKind.Sequential)]struct Disposition {internal byte Delete;}
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetFileInformationByHandle(SafeFileHandle handle,int kind,ref Disposition data,uint length);
  sealed class Slot {internal string Path;internal SafeFileHandle Raw;internal M1Opened Opened;internal bool NoHandle,Uncertain,Transient,ConfirmedClosed,DeleteAttempted,DeleteConfirmed;}
  readonly List<Slot> slots=new List<Slot>();
  readonly List<M1Opened> selected=new List<M1Opened>();
  readonly object sync=new object();
  readonly Func<IntPtr,bool> closeNative=M1AuthorityLease.CloseM8Native;
  internal string Root,ProfileSha256,ProvisionerSid;
  string brokerSid,legacySid;
  byte[] canonical;
  bool closing,closed;
  readonly Dictionary<string,byte[]> beforeData=new Dictionary<string,byte[]>(StringComparer.Ordinal);
  M1Opened OpenHeld(string path,bool directory,bool absentAllowed=false,bool data=false,bool deletion=false){
   if(slots.Count>=64)throw new InvalidOperationException("FIXTURE_HANDLE_BOUND");
   var slot=new Slot{Path=path};slots.Add(slot);
   slot.Raw=CreateFileW(path,deletion?0x00030080U:data?0x80020080U:0x00020080U,7,IntPtr.Zero,3,0x00200000U|(directory?0x02000000U:0U),IntPtr.Zero);
   if(slot.Raw==null||slot.Raw.IsInvalid){int error=Marshal.GetLastWin32Error();slot.NoHandle=true;if(slot.Raw!=null)slot.Raw.Dispose();if(absentAllowed&&(error==2||error==3))return null;throw new System.ComponentModel.Win32Exception(error,"FIXTURE_OPEN_UNVERIFIED");}
   try{slot.Opened=new M1Opened(slot.Raw,path,directory);if(Convert.FromBase64String(slot.Opened.Original.Security).Length>16384)throw new InvalidOperationException("FIXTURE_DESCRIPTOR_BOUND");return slot.Opened;}
   catch{if(slot.Opened==null)slot.Uncertain=true;throw;}
  }
  internal static string Digest(byte[] bytes){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
  internal bool Open(string profilePath,string expectedProfile=null,bool ordinaryControlFallback=false){lock(sync){
   if(slots.Count!=0||closing)throw new InvalidOperationException("FIXTURE_VIEW_ALREADY_OPENED");
   var profile=OpenHeld(Path.GetFullPath(profilePath),false,false,true);byte[] bytes;
   using(var borrowed=new SafeFileHandle(profile.Handle.DangerousGetHandle(),false))using(var stream=new FileStream(borrowed,FileAccess.Read)){
    if(stream.Length<1||stream.Length>32768)throw new InvalidOperationException("FIXTURE_PROFILE_BOUND");bytes=new byte[(int)stream.Length];int n=0;while(n<bytes.Length){int read=stream.Read(bytes,n,bytes.Length-n);if(read==0)throw new EndOfStreamException();n+=read;}
   }
   ProfileSchema.ReadUntrusted(bytes);ProfileSha256=Digest(bytes);if(expectedProfile!=null&&expectedProfile!=ProfileSha256)throw new InvalidOperationException("FIXTURE_PROFILE_SUBSTITUTED");
   int nodes;var parsed=ReceiptCanonicalJson.DecodeOwned(bytes,out nodes);var schema=parsed.Get("fixture").Get("root");Root=schema.Get("canonicalPath").AsString();
   brokerSid=parsed.Get("principals").Get("brokerActor").AsString();legacySid=parsed.Get("principals").Get("legacyActor").AsString();
   ProvisionerSid=parsed.Get("principals").Get("provisioner").AsString();
   // This permits only the historical unverified CONTROL fixture. The child
   // rejects every protected request after CP-05 if no attachment was opened.
   if(ordinaryControlFallback&&!Directory.Exists(Root))return false;
   var paths=new Stack<string>();for(var cursor=new DirectoryInfo(Root);cursor!=null;cursor=cursor.Parent){if(paths.Count>=16)throw new InvalidOperationException("FIXTURE_CHAIN_BOUND");paths.Push(cursor.FullName);}
   while(paths.Count>0)OpenHeld(paths.Pop(),true);
   var root=slots[slots.Count-1].Opened;selected.Add(root);
   var original=root.Original;string owner=new System.Security.AccessControl.RawSecurityDescriptor(Convert.FromBase64String(original.Security),0).Owner.Value;
   if(original.Volume!=schema.Get("volumeSerial").AsString()||original.Index!=schema.Get("fileIndex").AsString()||owner!=schema.Get("ownerSid").AsString()||Digest(Convert.FromBase64String(original.Security))!=schema.Get("securityDescriptorSha256").AsString())throw new InvalidOperationException("FIXTURE_PROFILE_OBJECT_MISMATCH");
   selected.Add(OpenHeld(Path.Combine(Root,"protected"),true));selected.Add(OpenHeld(Path.Combine(Root,"control"),true));
   foreach(string relative in FixedOperationCore.FixedInventoryForAttachment)selected.Add(OpenHeld(Path.Combine(Root,relative.Replace('/',Path.DirectorySeparatorChar)),false,true));
   canonical=Build();if(canonical.Length>131072)throw new InvalidOperationException("FIXTURE_SETUP_BOUND");RequireCurrent();return true;
  }}
  byte[] Build(){var entries=new List<ReceiptValue>();for(int i=0;i<selected.Count;i++){
   var item=selected[i];var stamp=item==null?null:M1Native.Stamp(item.Handle,item.Directory);
   entries.Add(ReceiptValue.Object(new[]{"slot","present","volume","fileId","security","attributes","links"},ReceiptValue.UInt((uint)i),ReceiptValue.Bool(item!=null),ReceiptValue.String(stamp==null?"":stamp.Volume),ReceiptValue.String(stamp==null?"":stamp.Index),ReceiptValue.String(stamp==null?"":stamp.Security),ReceiptValue.UInt(stamp==null?0:stamp.Attributes),ReceiptValue.UInt(stamp==null?0:stamp.Links)));
  }return ReceiptCanonicalJson.Encode(ReceiptValue.Object(new[]{"class","fixture","directories","files"},ReceiptValue.String("DISPOSABLE_HELD_FIXTURE_OBJECTS_NOT_PRODUCTION"),ReceiptValue.String(Path.GetFileName(Root)),ReceiptValue.Array(entries.Take(3).ToArray()),ReceiptValue.Array(entries.Skip(3).ToArray())));}
  internal byte[] SetupBytes(){lock(sync){RequireCurrent();return (byte[])canonical.Clone();}}
  internal void RequireCurrent(){lock(sync){if(closing||closed||canonical==null)throw new InvalidOperationException("FIXTURE_VIEW_TERMINAL");foreach(var slot in slots){if(slot.Transient)continue;if(slot.Opened!=null)slot.Opened.Revalidate();else if(slot.NoHandle){uint attributes=GetFileAttributesW(slot.Path);int error=Marshal.GetLastWin32Error();if(attributes!=UInt32.MaxValue||(error!=2&&error!=3))throw new InvalidOperationException("FIXTURE_ABSENT_OBJECT_SUBSTITUTED");}}if(Digest(Build())!=Digest(canonical))throw new InvalidOperationException("FIXTURE_OBJECT_SUBSTITUTED");}}
  internal M4Snapshot Observe(FixedOperationCore original,string stage,Action current=null){lock(sync){
   var dirs=new List<M4DirectoryObservation>();var files=new List<M4FileObservation>();string error=null;
   try{
    if(closing||closed||!String.Equals(original.Root,Root,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("ORIGINAL_FIXTURE_OBSERVER_MISMATCH");
    for(int i=0;i<3;i++){if(current!=null)current();selected[i].Revalidate();dirs.Add(new M4DirectoryObservation(i==0?"":i==1?"protected":"control",selected[i].Original,null));}
    foreach(string relative in FixedOperationCore.FixedInventoryForAttachment){
     if(current!=null)current();
     M1Opened opened=null;Slot slot=null;M1Stamp identity=null;long? length=null,count=null;string digest=null,readError=null;bool completed=false;bool? present=null;
     try{
      int index=slots.Count;opened=OpenHeld(Path.Combine(Root,relative.Replace('/',Path.DirectorySeparatorChar)),false,true,true);slot=slots[index];slot.Transient=true;
      if(opened==null)present=false;
      else{
       present=true;identity=opened.Original;
       using(var borrowed=new SafeFileHandle(opened.Handle.DangerousGetHandle(),false))using(var stream=new FileStream(borrowed,FileAccess.Read)){
        length=stream.Length;if(length>FixedOperationCore.MaxFixtureBytes)throw new IOException("FIXTURE_SIZE_BOUND");var bytes=new byte[FixedOperationCore.MaxFixtureBytes+1];int n=0;
        while(n<bytes.Length){int read=stream.Read(bytes,n,bytes.Length-n);if(read==0)break;n+=read;}if(n>FixedOperationCore.MaxFixtureBytes||n!=length.Value||stream.Length!=length.Value)throw new IOException("FIXTURE_OBSERVATION_CHANGED");
        var observed=bytes.Take(n).ToArray();count=n;digest=Digest(observed);completed=true;
        if(stage=="CP06_ORIGINAL_FIXTURE_BEFORE")beforeData[relative]=observed;
       }
       opened.Revalidate();
      }
     }catch(System.ComponentModel.Win32Exception failure){readError="FILE_OPEN_WIN32_"+failure.NativeErrorCode;}
     catch{readError="FILE_READ_UNVERIFIED";}
     finally{if(opened!=null){if(!opened.CloseM8CheckedNative(closeNative)){slot.Uncertain=true;readError="FILE_CLOSE_UNVERIFIED";}else slot.ConfirmedClosed=true;}}
     files.Add(new M4FileObservation(relative,present,identity,length,count,digest,completed,readError));
    }
    foreach(string directory in new[]{"","protected","control"})foreach(string path in Directory.EnumerateFileSystemEntries(directory==""?Root:Path.Combine(Root,directory))){string relative=directory==""?Path.GetFileName(path):directory+"/"+Path.GetFileName(path);if(directory==""&&(relative=="protected"||relative=="control"))continue;if(!FixedOperationCore.FixedInventoryForAttachment.Contains(relative))throw new InvalidOperationException("UNEXPECTED_FIXED_INVENTORY_ENTRY");}
   }catch(Exception failure){error=failure is InvalidOperationException?failure.Message:"FIXTURE_OBSERVER_UNVERIFIED";}
   return new M4Snapshot(stage,original.FixtureId,dirs,files,error);
  }}
  internal byte[] OriginalBytes(string relative){lock(sync){byte[] value;return beforeData.TryGetValue(relative,out value)?(byte[])value.Clone():null;}}
  internal void RequireSignedBinding(string profileSha256,string fixtureSha256){lock(sync){RequireCurrent();if(ProfileSha256!=profileSha256||Digest(canonical)!=fixtureSha256)throw new InvalidOperationException("SIGNED_FIXTURE_BINDING_MISMATCH");}}
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(SafeFileHandle token,int kind,IntPtr bytes,uint length,out uint needed);
  internal static string TokenSid(SafeFileHandle token){uint needed;GetTokenInformation(token,1,IntPtr.Zero,0,out needed);if(needed<8||needed>4096)throw new InvalidOperationException("FIXTURE_TOKEN_USER_BOUND");IntPtr memory=Marshal.AllocHGlobal((int)needed);try{uint actual;if(!GetTokenInformation(token,1,memory,needed,out actual)||actual>needed)throw new InvalidOperationException("FIXTURE_TOKEN_USER_UNVERIFIED");return new System.Security.Principal.SecurityIdentifier(Marshal.ReadIntPtr(memory)).Value;}finally{Marshal.FreeHGlobal(memory);}}
  internal static byte[] TokenStatistics(SafeFileHandle token){
   uint needed;GetTokenInformation(token,10,IntPtr.Zero,0,out needed);if(needed<40||needed>4096)throw new InvalidOperationException("FIXTURE_TOKEN_STATISTICS_BOUND");
   IntPtr memory=Marshal.AllocHGlobal((int)needed);try{uint actual;if(!GetTokenInformation(token,10,memory,needed,out actual)||actual!=needed)throw new InvalidOperationException("FIXTURE_TOKEN_STATISTICS_UNVERIFIED");var bytes=new byte[needed];Marshal.Copy(memory,bytes,0,bytes.Length);return bytes;}finally{Marshal.FreeHGlobal(memory);}
  }
  internal void RequireProtectedTokens(SafeFileHandle launch,SafeFileHandle child,Scenario scenario){lock(sync){
   RequireCurrent();string name=scenario.ToString();bool allowed=FixedOperationCore.FixtureExpectedAllowed(name);string role=allowed?brokerSid:legacySid;
   var rootSd=new System.Security.AccessControl.RawSecurityDescriptor(Convert.FromBase64String(selected[0].Original.Security),0);
   if((rootSd.Owner.Value!="S-1-5-18"&&rootSd.Owner.Value!="S-1-5-32-544")||rootSd.DiscretionaryAcl==null||(rootSd.ControlFlags&System.Security.AccessControl.ControlFlags.DiscretionaryAclProtected)==0)throw new InvalidOperationException("FIXTURE_OWNER_DACL_UNVERIFIED");
   foreach(var token in new[]{launch,child}){
    if(TokenSid(token)!=role)throw new InvalidOperationException("FIXTURE_ORIGINAL_ACTOR_ROLE_MISMATCH");
    foreach(var slot in slots){if(slot.Opened==null||!slot.Opened.Directory)continue;
     if(WindowsAccess.CheckAnyHeld(Convert.FromBase64String(slot.Opened.Original.Security),token.DangerousGetHandle(),WindowsAccess.SelectedMutationRights(true)))throw new InvalidOperationException("FIXTURE_ANCESTOR_MUTATION_ALLOWED");
     if(String.Equals(slot.Path,Root,StringComparison.OrdinalIgnoreCase))break;
    }
    string target=FixedOperationCore.FixtureTarget(name),operation=FixedOperationCore.FixtureOperation(name);int index=Array.IndexOf(FixedOperationCore.FixedInventoryForAttachment,target);
    var file=selected[3+index];var parent=selected[target.StartsWith("protected/",StringComparison.Ordinal)?1:2];
    if(operation=="Create"){
     if(file!=null)throw new InvalidOperationException("FIXTURE_CREATE_TARGET_PRESENT");
     bool create=WindowsAccess.CheckAnyHeld(Convert.FromBase64String(parent.Original.Security),token.DangerousGetHandle(),2);
     if(create!=allowed)throw new InvalidOperationException("FIXTURE_ACTOR_CREATE_POLICY_MISMATCH");
    }else{
     if(file==null)throw new InvalidOperationException("FIXTURE_SOURCE_ABSENT");uint mask=operation=="Read"?1U:operation=="Overwrite"?2U:0x10000U;
     bool granted=WindowsAccess.CheckAnyHeld(Convert.FromBase64String(file.Original.Security),token.DangerousGetHandle(),mask);
     if(!allowed&&(operation=="Delete"||operation=="Rename"))granted|=WindowsAccess.CheckAnyHeld(Convert.FromBase64String(parent.Original.Security),token.DangerousGetHandle(),0x40);
     if(granted!=allowed)throw new InvalidOperationException("FIXTURE_ACTOR_OPERATION_POLICY_MISMATCH");
    }
   }
  }}
  internal FixedOperationCore Borrow(){lock(sync){RequireCurrent();return FixedOperationCore.AttachUntrustedFixtureView(Root);}}
  readonly Dictionary<string,Slot> deletionSlots=new Dictionary<string,Slot>(StringComparer.OrdinalIgnoreCase);
  bool deletionFailed;
  Slot DeletionSlot(string path,bool directory,M1Stamp expected){
   Slot slot;if(deletionSlots.TryGetValue(path,out slot))return slot;
   int index=slots.Count;var opened=OpenHeld(path,directory,false,false,true);slot=slots[index];slot.Transient=true;
   if(expected==null||!opened.Original.Same(expected)){slot.Uncertain=true;throw new InvalidOperationException("FIXTURE_CLEANUP_OBJECT_SUBSTITUTED");}
   deletionSlots.Add(path,slot);return slot;
  }
  bool MarkDeleted(Slot slot){
   if(slot.DeleteAttempted)return slot.DeleteConfirmed;
   slot.DeleteAttempted=true;var disposition=new Disposition{Delete=1};
   if(!SetFileInformationByHandle(slot.Opened.Handle,4,ref disposition,1)){deletionFailed=true;return false;}
   slot.DeleteConfirmed=true;return true;
  }
  bool ClosePath(string path,Stopwatch watch,int milliseconds){bool confirmed=true;for(int i=slots.Count-1;i>=0;i--){var slot=slots[i];if(!String.Equals(slot.Path,path,StringComparison.OrdinalIgnoreCase)||slot.NoHandle||slot.ConfirmedClosed)continue;if(slot.Uncertain){confirmed=false;continue;}if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;if(slot.Opened==null||!slot.Opened.CloseM8CheckedNative(closeNative))confirmed=false;else slot.ConfirmedClosed=true;}return confirmed;}
  static bool Absent(string path){uint attributes=GetFileAttributesW(path);int error=Marshal.GetLastWin32Error();return attributes==UInt32.MaxValue&&(error==2||error==3);}
  internal bool DeleteOriginal(FixedOperationCore original,M4Snapshot observed,Stopwatch watch,int milliseconds){
   int remaining=PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds);if(remaining==0||!System.Threading.Monitor.TryEnter(sync,remaining))return false;
   try{
    if(deletionFailed||observed==null||!observed.Complete||!String.Equals(original.Root,Root,StringComparison.OrdinalIgnoreCase)||!original.FixtureVerificationConfirmed())return false;
    closing=true;
    try{
     // Acquire/validate directory DELETE handles BEFORE any destructive step.
     // A worker token without cleanup rights defers here, without ACL changes.
     string parent=original.OriginalFixtureParent;
     var parentOriginal=slots.FirstOrDefault(s=>s.Opened!=null&&!s.Transient&&String.Equals(s.Path,parent,StringComparison.OrdinalIgnoreCase));
     if(parentOriginal==null)return false;
     var parentDelete=DeletionSlot(parent,true,parentOriginal.Opened.Original);
     var rootDelete=DeletionSlot(Root,true,observed.Directories[0].Identity);
     var protectedDelete=DeletionSlot(Path.Combine(Root,"protected"),true,observed.Directories[1].Identity);
     var controlDelete=DeletionSlot(Path.Combine(Root,"control"),true,observed.Directories[2].Identity);
     foreach(var file in observed.Files)if(file.Present==true)DeletionSlot(Path.Combine(Root,file.Relative.Replace('/',Path.DirectorySeparatorChar)),false,file.Identity);
     foreach(var file in observed.Files)if(file.Present==true){if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;if(!MarkDeleted(deletionSlots[Path.Combine(Root,file.Relative.Replace('/',Path.DirectorySeparatorChar))]))return false;}
     // Delete-pending files remain pinned by metadata references until these
     // independent checked closes succeed. Never infer closure from Dispose.
     foreach(string relative in FixedOperationCore.FixedInventoryForAttachment){string path=Path.Combine(Root,relative.Replace('/',Path.DirectorySeparatorChar));if(!ClosePath(path,watch,milliseconds)||!Absent(path))return false;}
     foreach(var directory in new[]{Tuple.Create(Path.Combine(Root,"protected"),protectedDelete),Tuple.Create(Path.Combine(Root,"control"),controlDelete),Tuple.Create(Root,rootDelete),Tuple.Create(parent,parentDelete)}){
      if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
      if(!MarkDeleted(directory.Item2)||!ClosePath(directory.Item1,watch,milliseconds)||!Absent(directory.Item1))return false;
     }
     return Reconcile(watch,milliseconds);
    }catch{return false;}
   }finally{System.Threading.Monitor.Exit(sync);}
  }
  internal bool Reconcile(Stopwatch watch,int milliseconds){int remaining=PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds);if(remaining==0||!System.Threading.Monitor.TryEnter(sync,remaining))return false;try{
   if(closed)return true;closing=true;bool complete=true;
   // Files first. Uncertain file closure keeps the selected directory chain.
   foreach(bool directory in new[]{false,true}){
    for(int i=slots.Count-1;i>=0;i--){var slot=slots[i];if(slot.NoHandle||slot.ConfirmedClosed)continue;if(slot.Uncertain){complete=false;continue;}if(slot.Opened!=null&&slot.Opened.Directory!=directory)continue;if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;if(slot.Opened==null||!slot.Opened.CloseM8CheckedNative(closeNative))complete=false;else slot.ConfirmedClosed=true;}
    if(!complete)return false;
   }
   if(complete){closed=true;canonical=null;selected.Clear();slots.Clear();beforeData.Clear();deletionSlots.Clear();}return complete;
  }finally{System.Threading.Monitor.Exit(sync);}}
 }
}

namespace EtherMemories.PhaseA.R16A {
 public sealed partial class FixedOperationCore {
  M1Stamp m8CommittedIdentity;
  M1Opened m8CommittedVerification;
  bool m8CommittedCloseUncertain;
  partial void OnM8CommittedHandle(SafeFileHandle handle){m8CommittedIdentity=M1Native.Stamp(handle,false);}
  partial void ValidateM8CommittedIdentity(ref bool valid){
   valid=false;if(m8CommittedIdentity==null||m8CommittedCloseUncertain)return;
   try{
    m8CommittedVerification=M1Native.Open(Path.Combine(Root,"protected","committed.bin"),false);
    valid=m8CommittedIdentity.Same(m8CommittedVerification.Original);
   }catch{valid=false;}
   finally{if(m8CommittedVerification!=null){if(!m8CommittedVerification.CloseM8Checked()){m8CommittedCloseUncertain=true;valid=false;}else m8CommittedVerification=null;}}
  }
  partial void CloseM8FixtureVerification(ref bool confirmed){if(m8CommittedCloseUncertain)confirmed=false;}
 }
}

namespace EtherMemories.PhaseA.M1 {
 internal sealed partial class M1Opened {
  bool m8CloseAttempted,m8CloseConfirmed;
  internal bool CloseM8Checked(){return CloseM8CheckedNative(null);}
  internal bool CloseM8CheckedNative(Func<IntPtr,bool> closeNative){
   if(m8CloseAttempted)return m8CloseConfirmed;m8CloseAttempted=true;
   try{m8CloseConfirmed=closeNative==null?M1AuthorityLease.CloseM8Native(Handle.DangerousGetHandle()):closeNative(Handle.DangerousGetHandle());return m8CloseConfirmed;}
   finally{Handle.SetHandleAsInvalid();}
  }
 }
 internal sealed partial class M1AuthorityLease {
  [DllImport("kernel32.dll",EntryPoint="CloseHandle",SetLastError=true)]internal static extern bool CloseM8Native(IntPtr handle);
  internal bool CloseM8Checked(Stopwatch watch,int milliseconds){
   lock(gate){
    bool confirmed=true;
    for(int i=held.Count-1;i>=0;i--){if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;if(!held[i].CloseM8Checked())confirmed=false;}
    if(!confirmed)return false;
    if(!disposed){metadata.Dispose();authority.Dispose();profile.Dispose();lock(registryGate)issued.Remove(this);disposed=true;}
    return true;
   }
  }
 }
 internal sealed partial class M1Preparation {
  bool claimM8CloseAttempted,claimM8Closed;
  internal void ExecuteForM8(PhaseAIndependentControl original,PhaseAIndependentControl.M1Reservation reservation,Stopwatch clock,long deadline){
   if(!Bind(original,reservation))throw new M1Failure("M8_CLAIM_BINDING_INVALID");
   retainClaimForM8=true;
   ((IPhaseAProcessDeadlineReceiver)this).SetProcessDeadline(clock,deadline);
   ((IPhaseAControllerEntryReceiver)this).OnControllerEntry();Execute();
   if(Status!="CONSUMED_OFFLINE_PRELAUNCH_ONLY")throw new M1Failure(Status);
  }
  internal bool CloseForM8(Stopwatch watch,int milliseconds){
   lock(leaseGate){
    terminal=true;
    if(ownedM8Claim!=null){
     if(!claimM8CloseAttempted){claimM8CloseAttempted=true;
      try{claimM8Closed=M1AuthorityLease.CloseM8Native(ownedM8Claim.SafeFileHandle.DangerousGetHandle());}
      finally{ownedM8Claim.SafeFileHandle.SetHandleAsInvalid();}
      if(claimM8Closed)ownedM8Claim.Dispose();
     }
     if(!claimM8Closed)return false;
    }
    bool confirmed=lease==null||lease.CloseM8Checked(watch,milliseconds);
    return confirmed&&!m8AcquisitionUncertain;
   }
  }
 }
}

public sealed partial class PhaseAIndependentControl {
 internal sealed partial class M8Preparation:IPhaseADisposableOperationAuthorization {
  bool IPhaseADisposableOperationAuthorization.ValidateOriginalAcquisition(EtherPhaseAAtomic process){
   lock(owner.gate){
    if(!Object.ReferenceEquals(process,suspendedProcess)||!ExecutionControllerBusy||!ExecutionAttempted||authorizationState!="CONSUMED"||
     !ExecutionCurrent())return false;
    try{owner.RequireM8Execution(this,Request);
     return M8ControlScenario(Request.Scenario)||owner.CheckM8AcquisitionProtection(this,Request)=="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED";
    }catch{return false;}
   }
  }
  internal bool ExecutionControllerBusy,ExecutionAttempted;
  internal string ExecutionFixtureOutcome="NOT_ATTACHED";
  internal string ExecutionFixtureEvidence="";
  internal string ExecutionSelectedImage;
  internal string ExecutionProfilePath {get{return Path.Combine(offline.DirectoryPath,"profile.json");}}
  internal void RequireProtectedFixtureTokens(){
   if(!System.Threading.Monitor.TryEnter(resourceGate))throw new InvalidOperationException("FIXTURE_ORIGINAL_CONTEXT_BUSY");
   try{RequireCurrent();if(executionFixture==null||EvaluateAcquisitionProtection()!="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED")throw new InvalidOperationException("ORIGINAL_FIXTURE_PROTECTION_UNVERIFIED");executionFixture.RequireSeparateProvisioner(launchPolicyToken.Token,childPolicyToken.Token);executionFixture.Metadata.RequireProtectedTokens(launchPolicyToken.Token,childPolicyToken.Token,Request.Scenario);}
   finally{System.Threading.Monitor.Exit(resourceGate);}
  }
  internal void SelectM8ExecutionImage(string image){
   lock(resourceGate){RequireCurrent();
    if(executionSetup==null||ExecutionSelectedImage!=null||suspendedProcessReservation!=null||
     !String.Equals(Path.GetFullPath(image),Path.Combine(offline.DirectoryPath,"PhaseA.M8.DisposableFixedWorker.exe"),StringComparison.OrdinalIgnoreCase))
     throw new InvalidOperationException("ORIGINAL_EXECUTION_IMAGE_SELECTION_REQUIRED");
    ExecutionSelectedImage=Path.GetFullPath(image);
   }
  }
  internal M8ExecutionObservation ExecutionObservation;
  M1Opened executionImage;
  internal string ExecutionImageSha256;
  void OpenM8ExecutionImage(string image){
   executionImage=M1Native.Open(image,false);
   using(var borrowed=new Microsoft.Win32.SafeHandles.SafeFileHandle(executionImage.Handle.DangerousGetHandle(),false))
   using(var file=new FileStream(borrowed,FileAccess.Read))using(var sha=SHA256.Create()){
    if(file.Length<1||file.Length>1048576)throw new InvalidOperationException("EXECUTION_IMAGE_BOUND");
    ExecutionImageSha256=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant();
   }
   executionImage.Revalidate();
  }
  bool CloseM8ExecutionImage(){if(executionImage==null)return true;if(!executionImage.CloseM8Checked())return false;executionImage=null;return true;}
  internal bool ExecutionCurrent(){try{RequireCurrent();return true;}catch{return false;}}
  internal void RevalidateExecutionImage(){executionImage.Revalidate();}
  internal PhaseAEtlPipes ExecutionPipes{get{return ownedPipes;}}
  internal EtherPhaseAAtomic ExecutionProcess{get{return suspendedProcess;}}
  internal string ExecutionSessionId{get{return owner.m8ExecutionSessionId;}}
  internal string ProtectedProfileDigest{get{return bootstrap.CapturedProfileDigest();}}
  internal readonly Func<byte[],byte[]> TransformM8DisposableFrame=bytes=>bytes;
  internal M1Preparation executionClaim;
  internal M1Reservation executionReservation;
  internal M8DisposableSetup executionSetup;
  internal FixedOperationCore executionFixtureCandidate;
  internal bool executionFixtureRequiresProvisioner;
  internal M8OriginalFixture executionFixture;
  internal int FixtureAttemptLeft(){
   if(!ExecutionCurrent())return 0;long ticks=deadline-clock.ElapsedTicks;if(ticks<=0)return 0;
   return (int)Math.Min(60000M,decimal.Floor((decimal)ticks*1000M/Stopwatch.Frequency));
  }
  internal string BindFixtureProvisioner(){lock(resourceGate){RequireCurrent();return executionFixture.BindProvisioner();}}
  internal string ExecutionSetupId,ExecutionOriginalClaimSha256,ExecutionOriginalRunId,ExecutionOriginalAuthoritySha256;
  internal long M8DisposableClaimCharge {get{return executionClaim==null?0:262144+(executionFixtureCandidate==null?0:M8OriginalFixture.ReservedBytes);}}
  void ConsumeM8DisposableClaim(){
   if(executionClaim==null)return;
   executionClaim.ExecuteForM8(owner,executionReservation,clock,deadline);
   RequireCurrent();executionSetup=new M8DisposableSetup(this,executionClaim.Binding);
   if(executionFixtureCandidate!=null){
    // CaptureOriginalCaller already reserved the original 16 MiB work envelope.
    // Register before transferring or opening fixture resources. Retain the
    // original envelope when any open/transfer/close remains uncertain.
    executionFixture=new M8OriginalFixture(this,executionFixtureCandidate);
    executionFixture.Attach();RequireCurrent();
   }
   ExecutionSetupId=executionSetup.Id;ExecutionOriginalClaimSha256=executionClaim.Binding.OriginalClaimSha256;
   ExecutionOriginalRunId=executionClaim.Binding.RunId;ExecutionOriginalAuthoritySha256=executionClaim.Binding.Lease.AuthoritySha256;
  }
  bool CloseM8DisposableClaim(Stopwatch watch,int milliseconds){
   if(executionClaim==null)return true;
   if(!executionClaim.CloseForM8(watch,milliseconds))return false;
   if(executionFixture!=null&&!executionFixture.Reconcile(watch,milliseconds))return false;
   return true;
  }
 }
 readonly string m8ExecutionSessionId=Guid.NewGuid().ToString("N");
 readonly Dictionary<M1Request,FixedOperationCore> m8FixtureCandidates=new Dictionary<M1Request,FixedOperationCore>();
 readonly HashSet<M1Request> m8ProvisionerFixtures=new HashSet<M1Request>();
 internal sealed class M8OriginalFixture {
  internal const int ReservedBytes=8388608;
  readonly M8Preparation preparation;
  internal FixedOperationCore Core;
  internal M4Origin Source;
  bool transferred,closed;
  internal M4Snapshot Before,After;
  internal M8FixtureMetadata Metadata;
  internal bool IndependentObservationsVerified;
  bool expectedChangesVerified;
  long expectedReadLength;
  string expectedReadDigest;
  bool afterAttempted;
  string setupDigest;
  // This is the existing fixture resource lifetime, not an authority issuer or
  // token source for process creation. Its two non-inheritable tokens are never
  // exposed to the worker or the atomic factory. The original 8 MiB fixture
  // envelope is reserved before this owner or either token can be acquired.
  [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
  [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetHandleInformation(SafeFileHandle handle,out uint flags);
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenThreadToken(IntPtr thread,uint access,bool self,out SafeFileHandle token);
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out SafeFileHandle token);
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool DuplicateTokenEx(SafeFileHandle source,uint access,IntPtr attributes,int level,int type,out SafeFileHandle token);
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool SetThreadToken(IntPtr thread,SafeFileHandle token);
  [DllImport("advapi32.dll",EntryPoint="SetThreadToken",SetLastError=true)]static extern bool ClearThreadToken(IntPtr thread,IntPtr token);
  readonly SafeFileHandle[] provisionerTokens=new SafeFileHandle[10];
  readonly bool[] provisionerCloseAttempted=new bool[10],provisionerCloseConfirmed=new bool[10];
  int nextProvisionerProbe=2;
  readonly Func<IntPtr,bool> provisionerCloseNative=M1AuthorityLease.CloseM8Native;
  readonly object provisionerTokenGate=new object();
  byte[] provisionerSourceStatistics,provisionerStatistics;
  string provisionerSid;
  bool provisionerBindingAttempted,provisionerReady,provisionerCaptureUncertain,provisionerContextUncertain,provisionerDeletionConfirmed;
  System.Threading.Thread provisionerThread;
  string provisionerError;
  bool provisionerOperationConfirmed;
  internal bool ProvisionerRequired {get{return preparation.executionFixtureRequiresProvisioner;}}
  internal bool Ready {get{return !closed&&!provisionerDeletionConfirmed&&preparation.ExecutionCurrent()&&(!ProvisionerRequired||provisionerReady&&ProvisionerCurrent());}}
  bool ProvisionerCurrent(){lock(provisionerTokenGate){try{bool current=!provisionerContextUncertain&&!provisionerCaptureUncertain&&
    provisionerStatistics!=null&&provisionerStatistics.SequenceEqual(M8FixtureMetadata.TokenStatistics(provisionerTokens[1]))&&
    provisionerSourceStatistics.SequenceEqual(M8FixtureMetadata.TokenStatistics(provisionerTokens[0]))&&
    provisionerSid==M8FixtureMetadata.TokenSid(provisionerTokens[1]);if(!current)provisionerContextUncertain=true;return current;}catch{provisionerContextUncertain=true;return false;}}}
  internal string BindProvisioner(){
   if(!ProvisionerRequired||closed||provisionerBindingAttempted)return "PROVISIONER_BINDING_UNAVAILABLE";
   provisionerBindingAttempted=true;
   try{
    if(!transferred||Metadata==null||Core==null||!Object.ReferenceEquals(Source,Core.OriginalForM4)||!preparation.ExecutionCurrent())throw new InvalidOperationException("PROVISIONER_ORIGINAL_ASSOCIATION_REQUIRED");
    provisionerCaptureUncertain=true;
    bool opened=OpenThreadToken(GetCurrentThread(),0x000a,true,out provisionerTokens[0]);int error=Marshal.GetLastWin32Error();provisionerCaptureUncertain=false;
    if(!opened){
     if(error!=1008||(provisionerTokens[0]!=null&&!provisionerTokens[0].IsInvalid))throw new System.ComponentModel.Win32Exception(error);
     if(provisionerTokens[0]!=null)provisionerTokens[0].Dispose();provisionerCaptureUncertain=true;
     opened=OpenProcessToken(GetCurrentProcess(),0x000a,out provisionerTokens[0]);error=Marshal.GetLastWin32Error();provisionerCaptureUncertain=false;
     if(!opened)throw new System.ComponentModel.Win32Exception(error);
    }
    if(!preparation.ExecutionCurrent())throw new InvalidOperationException("TIMEOUT_UNRESOLVED");
    provisionerSourceStatistics=M8FixtureMetadata.TokenStatistics(provisionerTokens[0]);provisionerSid=M8FixtureMetadata.TokenSid(provisionerTokens[0]);
    if(provisionerSid!=Metadata.ProvisionerSid)throw new InvalidOperationException("PROVISIONER_IDENTITY_MISMATCH");
    provisionerCaptureUncertain=true;bool duplicated=DuplicateTokenEx(provisionerTokens[0],0x000c,IntPtr.Zero,2,2,out provisionerTokens[1]);error=Marshal.GetLastWin32Error();provisionerCaptureUncertain=false;
    if(!duplicated)throw new System.ComponentModel.Win32Exception(error);
    provisionerStatistics=M8FixtureMetadata.TokenStatistics(provisionerTokens[1]);
    if(BitConverter.ToInt64(provisionerStatistics,0)==BitConverter.ToInt64(provisionerSourceStatistics,0)||BitConverter.ToInt64(provisionerStatistics,8)!=BitConverter.ToInt64(provisionerSourceStatistics,8))throw new InvalidOperationException("PROVISIONER_TOKEN_PROVENANCE_UNVERIFIED");
    foreach(var handle in provisionerTokens.Take(2)){uint flags;if(!GetHandleInformation(handle,out flags)||(flags&1)!=0)throw new InvalidOperationException("PROVISIONER_TOKEN_INHERITANCE_UNVERIFIED");}
    if(!RunProvisioner(0,null,0))return provisionerError??"PROVISIONER_OBSERVATION_UNVERIFIED";
    if(!preparation.ExecutionCurrent())return "TIMEOUT_UNRESOLVED";
    provisionerReady=true;return "DISPOSABLE_PROVISIONER_BOUND_UNVERIFIED_PROTECTION";
   }catch(System.ComponentModel.Win32Exception error){return "PROVISIONER_WIN32_"+error.NativeErrorCode;}
   catch(InvalidOperationException error){return error.Message;}
   catch{return "PROVISIONER_ACQUISITION_UNVERIFIED";}
  }
  internal void RequireSeparateProvisioner(SafeFileHandle launch,SafeFileHandle child){
   if(!ProvisionerRequired||!Ready||provisionerSid==M8FixtureMetadata.TokenSid(launch)||provisionerSid==M8FixtureMetadata.TokenSid(child))throw new InvalidOperationException("FIXTURE_SEPARATE_PROVISIONER_UNVERIFIED");
  }
  bool JoinProvisioner(Stopwatch cleanup,int milliseconds){
   if(provisionerThread==null)return true;
   int left=cleanup==null?preparation.FixtureAttemptLeft():PhaseAFixedProcessLifecycle.CleanupLeft(cleanup,milliseconds);
   if(provisionerThread.IsAlive&&(left==0||!provisionerThread.Join(left)))return false;
   provisionerThread.Join(0); // Publish completed worker observations before use.
   provisionerThread=null;return true;
  }
  bool RunProvisioner(int operation,Stopwatch cleanup,int milliseconds){
   if(!JoinProvisioner(cleanup,milliseconds)||!ProvisionerCurrent())return false;
   Action current=()=>{if((cleanup==null?preparation.FixtureAttemptLeft():PhaseAFixedProcessLifecycle.CleanupLeft(cleanup,milliseconds))==0)throw new InvalidOperationException(cleanup==null?"TIMEOUT_UNRESOLVED":"FIXTURE_CLEANUP_DEADLINE_EXPIRED");};
   try{current();}catch(InvalidOperationException error){provisionerError=error.Message;return false;}
   provisionerOperationConfirmed=false;provisionerError=null;
   // A joined, explicitly requested fixed-stage worker isolates impersonation
   // from the caller. It has no queue, autonomous cleanup or arbitrary callback
   // interface. In-flight calls retain this thread, tokens and their charge.
   if(nextProvisionerProbe==provisionerTokens.Length){provisionerError="PROVISIONER_VERIFICATION_HANDLE_BOUND";return false;}
   int probe=nextProvisionerProbe++; // Register before the verification open.
   provisionerThread=new System.Threading.Thread(()=>{
    bool assigned=false;
    try{
     current();if(!ProvisionerCurrent()||!SetThreadToken(IntPtr.Zero,provisionerTokens[1]))throw new InvalidOperationException("PROVISIONER_IMPERSONATION_UNVERIFIED");assigned=true;
     provisionerCaptureUncertain=true;bool observed=OpenThreadToken(GetCurrentThread(),8,true,out provisionerTokens[probe]);provisionerCaptureUncertain=false;
     if(!observed||!provisionerStatistics.SequenceEqual(M8FixtureMetadata.TokenStatistics(provisionerTokens[probe])))throw new InvalidOperationException("PROVISIONER_EFFECTIVE_TOKEN_SUBSTITUTED");
     current();
     if(operation==0){Metadata.RequireCurrent();CaptureBefore();provisionerOperationConfirmed=true;}
     else if(operation==1){ObserveAfterOriginal(current);provisionerOperationConfirmed=After!=null&&After.Complete;}
     else if(operation==2){provisionerOperationConfirmed=Metadata.DeleteOriginal(Core,After??Before,cleanup,milliseconds);if(provisionerOperationConfirmed)provisionerDeletionConfirmed=true;}
     else throw new InvalidOperationException("PROVISIONER_FIXED_STAGE_INVALID");
     current();if(!ProvisionerCurrent())throw new InvalidOperationException("PROVISIONER_TOKEN_CHANGED");
    }catch(Exception error){provisionerOperationConfirmed=false;provisionerError=error is InvalidOperationException?error.Message:"PROVISIONER_STAGE_"+error.GetType().Name;}
    finally{
     if(cleanup!=null&&PhaseAFixedProcessLifecycle.CleanupLeft(cleanup,milliseconds)==0){provisionerOperationConfirmed=false;provisionerError="FIXTURE_CLEANUP_DEADLINE_EXPIRED";}
     else if(!CloseProvisionerToken(probe)){provisionerContextUncertain=true;provisionerOperationConfirmed=false;provisionerError="PROVISIONER_VERIFICATION_CLOSE_UNVERIFIED";}
     if(assigned){try{if(!ClearThreadToken(IntPtr.Zero,IntPtr.Zero))throw new InvalidOperationException();}catch{provisionerContextUncertain=true;provisionerOperationConfirmed=false;provisionerError="PROVISIONER_REVERT_UNVERIFIED";}}
    }
   });
   provisionerThread.IsBackground=true;
   try{
    if(System.Threading.ExecutionContext.IsFlowSuppressed())provisionerThread.Start();
    else using(System.Threading.ExecutionContext.SuppressFlow())provisionerThread.Start();
   }catch{provisionerThread=null;provisionerError="PROVISIONER_WORKER_START_UNVERIFIED";return false;}
   if(!JoinProvisioner(cleanup,milliseconds)){provisionerError=cleanup==null?"TIMEOUT_UNRESOLVED":"FIXTURE_CLEANUP_DEADLINE_EXPIRED";return false;}
   return provisionerOperationConfirmed&&!provisionerContextUncertain;
  }
  bool CloseProvisioner(Stopwatch watch,int milliseconds){
   if(!JoinProvisioner(watch,milliseconds)||provisionerCaptureUncertain||provisionerContextUncertain)return false;
   bool confirmed=true;
   for(int i=provisionerTokens.Length-1;i>=0;i--){
    if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
    confirmed&=CloseProvisionerToken(i);
   }return confirmed;
  }
  bool CloseProvisionerToken(int index){lock(provisionerTokenGate){
   if(provisionerCloseAttempted[index])return provisionerCloseConfirmed[index];var token=provisionerTokens[index];if(token==null||token.IsInvalid)return true;
   provisionerCloseAttempted[index]=true;try{provisionerCloseConfirmed[index]=provisionerCloseNative(token.DangerousGetHandle());}catch{provisionerCloseConfirmed[index]=false;}finally{token.SetHandleAsInvalid();}return provisionerCloseConfirmed[index];
  }}
  internal M8OriginalFixture(M8Preparation original,FixedOperationCore core){
   preparation=original;Core=core;Source=core.OriginalForM4;
   if(Source==null||!Object.ReferenceEquals(Source.Core,Core))throw new InvalidOperationException("ORIGINAL_FIXTURE_SOURCE_REQUIRED");
  }
  internal void Attach(){
   if(preparation.Request.Scenario==Scenario.READ_COMMITTED_AUTHORIZED&&!Core.HasOriginalCommittedPrecondition())throw new InvalidOperationException("ORIGINAL_COMMITTED_PRECONDITION_REQUIRED");
   Core.TransferFixtureCleanup(this);transferred=true;
   Metadata=new M8FixtureMetadata();Metadata.Open(preparation.ExecutionProfilePath,preparation.ProtectedProfileDigest);
   if(!String.Equals(Core.Root,Metadata.Root,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("ORIGINAL_FIXTURE_ROOT_SUBSTITUTED");
   if(ProvisionerRequired)return; // No actor-side protected-content observation.
   CaptureBefore();
  }
  void CaptureBefore(){
   Before=Metadata.Observe(Core,"CP06_ORIGINAL_FIXTURE_BEFORE",()=>{if(!preparation.ExecutionCurrent())throw new InvalidOperationException("FIXTURE_ORIGINAL_DEADLINE_EXPIRED");});
   if(!Before.Complete)throw new InvalidOperationException("ORIGINAL_FIXTURE_OBSERVATION_UNVERIFIED");
   Source.RequireDirectories(Before.Directories);Source.RequireSeeds(Before);
   setupDigest=M8FixtureMetadata.Digest(Metadata.SetupBytes());
   int target=Array.IndexOf(FixedOperationCore.FixedInventoryForAttachment,FixedOperationCore.FixtureTarget(preparation.Request.Scenario.ToString()));
   expectedReadLength=Before.Files[target].Length??0;expectedReadDigest=Before.Files[target].Digest;
  }
  static bool SameFile(M4FileObservation before,M4FileObservation after){return before.Present==after.Present&&(before.Present==false||(before.Identity!=null&&before.Identity.Same(after.Identity)&&before.Length==after.Length&&before.Digest==after.Digest));}
  internal void ObserveAfter(Stopwatch cleanup=null,int milliseconds=5000){afterAttempted=true;if(ProvisionerRequired){RunProvisioner(1,cleanup,milliseconds);return;}ObserveAfterOriginal(cleanup==null?(Action)null:()=>{if(PhaseAFixedProcessLifecycle.CleanupLeft(cleanup,milliseconds)==0)throw new InvalidOperationException("FIXTURE_CLEANUP_DEADLINE_EXPIRED");});}
  void ObserveAfterOriginal(Action current){After=Metadata.Observe(Core,"CP06_ORIGINAL_FIXTURE_AFTER",current);if(!After.Complete)return;
   string scenario=preparation.Request.Scenario.ToString(),operation=FixedOperationCore.FixtureOperation(scenario),relative=FixedOperationCore.FixtureTarget(scenario);int target=Array.IndexOf(FixedOperationCore.FixedInventoryForAttachment,relative);
   bool allowed=FixedOperationCore.FixtureExpectedAllowed(scenario);int renamed=relative.StartsWith("protected/",StringComparison.Ordinal)?3:7;
   expectedChangesVerified=true;
   for(int i=0;i<8;i++)if((!allowed||operation=="Read"||i!=target&&(operation!="Rename"||i!=renamed))&&!SameFile(Before.Files[i],After.Files[i]))expectedChangesVerified=false;
   var a=Before.Files[target];var b=After.Files[target];
   if(allowed&&operation=="Create")expectedChangesVerified&=a.Present==false&&b.Present==true&&b.Length==1&&b.Digest==M8FixtureMetadata.Digest(new byte[]{65});
   if(allowed&&operation=="Overwrite"){
    var bytes=Metadata.OriginalBytes(relative);if(bytes==null)expectedChangesVerified=false;else{if(bytes.Length==0)bytes=new byte[1];bytes[0]=65;expectedChangesVerified&=a.Identity!=null&&a.Identity.Same(b.Identity)&&b.Length==bytes.Length&&b.Digest==M8FixtureMetadata.Digest(bytes);}
   }
   if(allowed&&operation=="Delete")expectedChangesVerified&=a.Present==true&&b.Present==false;
   if(allowed&&operation=="Rename"){var moved=After.Files[renamed];expectedChangesVerified&=a.Present==true&&Before.Files[renamed].Present==false&&b.Present==false&&moved.Present==true&&a.Identity.Same(moved.Identity)&&a.Digest==moved.Digest&&a.Length==moved.Length;}
  }
  internal void RequireAfterObservation(){afterAttempted=true;}
  internal bool AcceptsOriginalResult(WireResult result){
   if(!IndependentObservationsVerified||result==null||(result.Facts&(Facts.OPERATION_STARTED|Facts.OPERATION_COMPLETED))!=(Facts.OPERATION_STARTED|Facts.OPERATION_COMPLETED))return false;
   string scenario=preparation.Request.Scenario.ToString(),operation=FixedOperationCore.FixtureOperation(scenario);bool allowed=FixedOperationCore.FixtureExpectedAllowed(scenario);
   if(!allowed)return result.Outcome==Outcome.ACCESS_DENIED&&result.Reason==Reason.ACCESS_DENIED&&result.NativeError==5&&result.ByteCount==0;
   if(result.Outcome!=Outcome.ALLOWED||result.Reason!=Reason.NONE||result.NativeError!=0)return false;
   if(operation=="Read")return result.ByteCount==(ulong)expectedReadLength&&M8Hex(result.ContentDigest)==expectedReadDigest;
   if(operation=="Create"||operation=="Overwrite")return result.ByteCount==1&&(result.Facts&(Facts.WRITE_FLUSH_COMPLETED|Facts.EXPLICIT_STREAM_CLOSE_COMPLETED))==(Facts.WRITE_FLUSH_COMPLETED|Facts.EXPLICIT_STREAM_CLOSE_COMPLETED);
   return result.ByteCount==0;
  }
  internal void RequireSetupDigest(byte[] proposed){if(proposed==null||M8Hex(proposed)!=M8FixtureMetadata.Digest(Metadata.SetupBytes()))throw new InvalidOperationException("ORIGINAL_FIXTURE_SETUP_DIGEST_MISMATCH");}
  internal bool Reconcile(Stopwatch clock,int milliseconds){
   if(closed)return true;
   if(!JoinProvisioner(clock,milliseconds))return false;
   if(!transferred){if(Core!=null&&!Core.FixtureVerificationConfirmed())return false;closed=true;Core=null;Source=null;preparation.executionFixtureCandidate=null;return true;}
   if(PhaseAFixedProcessLifecycle.CleanupLeft(clock,milliseconds)==0)return false;
   if((Before==null||!Before.Complete)&&!preparation.ExecutionAttempted&&preparation.ExecutionProcess==null){
    if(Metadata!=null&&!Metadata.Reconcile(clock,milliseconds))return false;
    if(!CloseProvisioner(clock,milliseconds))return false;
    if(!Core.ReturnUnusedFixtureCleanup(this))return false;
    preparation.ExecutionFixtureOutcome="RETURNED_UNEXECUTED_FIXTURE_TO_ORIGINAL_PRODUCER";
    closed=true;Before=null;After=null;Metadata=null;Core=null;Source=null;preparation.executionFixtureCandidate=null;return true;
   }
   if(afterAttempted&&After==null&&preparation.SuspendedProcessExited&&preparation.PendingIoCompleted)ObserveAfter(clock,milliseconds);
   if(afterAttempted&&(After==null||!After.Complete)){preparation.ExecutionFixtureOutcome="INDEPENDENT_FIXTURE_OBSERVATION_UNVERIFIED";return false;}
   if(After!=null){Source.RequireDirectories(After.Directories);foreach(int seed in new[]{0,4})foreach(int index in new[]{seed,seed==0?3:7}){var file=After.Files[index];if(file.Present==true&&!Source.Factory.Files[seed].Identity.Same(file.Identity))return false;}}
   if(After!=null&&preparation.ExecutionAttempted&&preparation.FixedAdapterAcquisitions==1){string evidence="profile="+preparation.ProtectedProfileDigest+"\nfixture="+setupDigest+"\n"+Before+After;if(evidence.Length>4096)return false;preparation.ExecutionFixtureEvidence=evidence;}
   // Once deletion/absence and metadata closes are confirmed, only pending
   // token closure remains. Do not reopen deleted objects or query a token
   // already confirmed closed when a later reservation resumes this stage.
   if(Metadata==null||(ProvisionerRequired?!provisionerDeletionConfirmed&&!RunProvisioner(2,clock,milliseconds):!Metadata.DeleteOriginal(Core,After??Before,clock,milliseconds)))return false;
   if(!CloseProvisioner(clock,milliseconds))return false;
   var result=Core.CompleteOriginalFixtureCleanup(this);
   if(result.Status!="COMPLETE_OFFLINE")return false;
   IndependentObservationsVerified=Before!=null&&Before.Complete&&After!=null&&After.Complete&&expectedChangesVerified;
   preparation.ExecutionFixtureOutcome=IndependentObservationsVerified?"COMPLETE_ORIGINAL_FIXTURE_VERIFIED":afterAttempted?"COMPLETE_FIXTURE_CLEANUP_ADVERSE_EVIDENCE_RETAINED":"COMPLETE_PREEXECUTION_FIXTURE_RELEASE";
   closed=true;Before=null;After=null;Metadata=null;Source=null;Core=null;preparation.executionFixtureCandidate=null;return true;
  }
  internal FixedOperationCore Borrow(){if(!transferred||closed||!Ready)throw new InvalidOperationException("ORIGINAL_FIXTURE_TERMINAL_OR_PROVISIONER_UNBOUND");return FixedOperationCore.AttachOriginalFixture(Core);}
 }
 internal sealed class M8ExecutionObservation {
  internal string Decision="NOT_RUN",Protection="NOT_CHECKED",Diagnostic="",ProvenanceDiagnostic="",BeforeBootstrapNative="NOT_OBSERVED";
  internal uint BeforeBootstrapThreadId;
  internal bool Timely,Reconciled,BootstrapSuspended,FinalResumed;
  internal bool PendingIoBeforeCleanup;
  internal long LiveBytes,RetainedBytes,AcceptedQpc,BeforeCleanupBytes,OriginalDeadlineQpc;
  internal byte[] Frame;
  internal WireResult Result;
  internal int? ExitCode;
  internal readonly string EvidenceClass="DISPOSABLE_NATIVE_END_TO_END_NOT_PRODUCTION";
 }
 // Setup-only capability for this authorized disposable execution. It is not
 // the production M1 setup permit; RequireM1Setup and CanCreateChild stay denied.
 internal sealed class M8DisposableSetup {
  internal readonly M8Preparation Preparation;internal readonly M1PrelaunchBinding Claim;
  internal readonly string Id=Guid.NewGuid().ToString("N");
  internal readonly bool ProductionAuthority=false;
  internal M8DisposableSetup(M8Preparation preparation,M1PrelaunchBinding claim){Preparation=preparation;Claim=claim;}
 }
 void BindM8DisposableClaim(M8Preparation preparation,M1OfflineScope scope,long start){
  if(scope==null||!scope.Registered)throw new M1Failure("M8_DISPOSABLE_CLAIM_SCOPE_INVALID");
  lock(gate){
   var worker=new M1Preparation(scope,preparation.Request);
   var original=new M1Reservation(m1Issuer,this,m1Session,preparation.Request,worker);
   preparation.executionClaim=worker;preparation.executionReservation=original;
   FixedOperationCore fixture;if(m8FixtureCandidates.TryGetValue(preparation.Request,out fixture)){preparation.executionFixtureCandidate=fixture;preparation.executionFixtureRequiresProvisioner=!M8ControlScenario(preparation.Request.Scenario)||m8ProvisionerFixtures.Contains(preparation.Request);}
   m1Reservations.Add(original);OnM1ReservedForComposition(original,start);
  }
 }
 internal string PrepareM8DisposableExecution(M1Request request,M1OfflineScope bootstrap,M1OfflineScope claim,out M8Preparation preparation){
  if(bootstrap==null||!bootstrap.Registered||claim==null||!claim.Registered){preparation=null;return "MANAGER_CONTEXT_INVALID";}
  return PrepareM8Core(request,bootstrap,out preparation,claim);
 }
 internal string PrepareM8DisposableFixtureExecution(M1Request request,M1OfflineScope bootstrap,M1OfflineScope claim,FixedOperationCore originalFixture,out M8Preparation preparation){
  preparation=null;if(request==null||originalFixture==null||originalFixture.IsAttachedFixture)return "ORIGINAL_FIXTURE_SOURCE_REQUIRED";
  if(originalFixture.FixtureCleanupReserved)return "FIXTURE_OWNERSHIP_UNAVAILABLE";
  lock(gate){
   if(m8FixtureCandidates.ContainsKey(request))return "FIXTURE_PREPARATION_ALREADY_RESERVED";
   m8FixtureCandidates.Add(request,originalFixture);
  }
  try{return PrepareM8DisposableExecution(request,bootstrap,claim,out preparation);}
  finally{lock(gate)m8FixtureCandidates.Remove(request);}
 }
 internal string PrepareM8DisposableProvisionedFixtureExecution(M1Request request,M1OfflineScope bootstrap,M1OfflineScope claim,FixedOperationCore originalFixture,out M8Preparation preparation){
  preparation=null;if(request==null)return "ORIGINAL_FIXTURE_SOURCE_REQUIRED";
  lock(gate){if(!m8ProvisionerFixtures.Add(request))return "FIXTURE_PREPARATION_ALREADY_RESERVED";}
  try{return PrepareM8DisposableFixtureExecution(request,bootstrap,claim,originalFixture,out preparation);}
  finally{lock(gate)m8ProvisionerFixtures.Remove(request);}
 }
 internal string BindM8DisposableFixtureProvisioner(M8Preparation preparation,M1Request request,FixedOperationCore originalFixture){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.PreparationInProgress||preparation.NativeAcquisitionInProgress||preparation.ExecutionControllerBusy||preparation.ExecutionAttempted||
    preparation.executionFixture==null||!Object.ReferenceEquals(preparation.executionFixture.Core,originalFixture))return "PROVISIONER_ORIGINAL_ASSOCIATION_REQUIRED";
   preparation.ExecutionControllerBusy=true;
  }
  try{return preparation.BindFixtureProvisioner();}
  catch(InvalidOperationException error){return error.Message;}
  finally{lock(gate)preparation.ExecutionControllerBusy=false;}
 }
 void RequireM8Execution(M8Preparation preparation,M1Request request){
  RequireM8DisposableVerifier(preparation,request);
  if(preparation.executionFixture!=null&&!preparation.executionFixture.Ready)throw new InvalidOperationException("ORIGINAL_FIXTURE_PROVISIONER_UNBOUND");
  var setup=preparation.executionSetup;
  if(setup==null||!Object.ReferenceEquals(setup.Preparation,preparation)||setup.ProductionAuthority||
   ValidateM1Binding(setup.Claim,request,preparation.executionClaim,setup.Claim.RunId)!="M1_BINDING_CURRENT")
   throw new InvalidOperationException("M8_ORIGINAL_DISPOSABLE_SETUP_REQUIRED");
 }
 bool MatchesM8ExecutionAssociation(M8Preparation preparation,UntrustedAuthorizationHandoff payload){
  if(preparation.executionClaim==null)return true;
  try{
   RequireM8Execution(preparation,preparation.Request);var claim=preparation.executionSetup.Claim;var a=payload.Root.Get("association");
   if(preparation.executionFixture!=null){preparation.executionFixture.Metadata.RequireSignedBinding(a.Get("profileSha256").AsString(),a.Get("fixtureReceiptSha256").AsString());if(!M8ControlScenario(preparation.Request.Scenario))preparation.RequireProtectedFixtureTokens();}
   if(!M8ControlScenario(preparation.Request.Scenario)&&CheckM8AcquisitionProtection(preparation,preparation.Request)!="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED")return false;
   return a.Get("installation").AsString()==claim.Installation&&a.Get("hostBindingId").AsString()==claim.Lease.HostBindingId&&
    a.Get("controllerRun").AsString()==claim.RunId&&a.Get("authoritySha256").AsString()==claim.Lease.AuthoritySha256&&
    a.Get("profileSha256").AsString()==preparation.ProtectedProfileDigest&&a.Get("workerSha256").AsString()==preparation.ExecutionImageSha256&&
    a.Get("claimSha256").AsString()==claim.OriginalClaimSha256&&
    a.Get("setupPermitRef").AsString()==preparation.executionSetup.Id&&a.Get("nonce").AsString()==Convert.ToBase64String(claim.Nonce);
  }catch{return false;}
 }
 static bool M8ControlScenario(Scenario scenario){return M8DisposableExecutionRules.Control(scenario);}
 static string M8Hex(byte[] bytes){return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();}
 UntrustedAuthorizationHandoff FormM8ExecutionHandoff(M8Preparation preparation,byte[] challenge,byte[] fixtureDigest){
  RequireM8Execution(preparation,preparation.Request);preparation.RevalidateExecutionImage();
  var native=ReadM8DisposableAcquisitionEvidence(preparation,preparation.Request);if(native==null)throw new InvalidOperationException("ORIGINAL_NATIVE_EVIDENCE_REQUIRED");
  var request=preparation.Request;var claim=preparation.executionSetup.Claim;byte[] acquisition;
  using(var sha=SHA256.Create())acquisition=sha.ComputeHash(ReceiptCanonicalJson.Encode(native));
  byte[] worker=Enumerable.Range(0,32).Select(i=>Convert.ToByte(preparation.ExecutionImageSha256.Substring(i*2,2),16)).ToArray();
  byte[] context=OperationProtocolV2.ComputeContextDigest(request.Scenario,claim.Installation,request.Experiment,request.Attempt,claim.RunId,
   (uint)request.BudgetMs,worker,fixtureDigest,acquisition,claim.Nonce);
  var association=ReceiptValue.Object(new[]{"installation","hostBindingId","experiment","attempt","controllerRun","sessionId","reservationId","scenario",
   "workerSha256","authoritySha256","epochId","sourceId","recordId","clockDomainId","nonce","v2ContextDigest","claimSha256","fixtureReceiptSha256",
   "acquisitionReceiptSha256","profileSha256","setupPermitRef","budgetMs"},
   ReceiptValue.String(claim.Installation),ReceiptValue.String(claim.Lease.HostBindingId),ReceiptValue.String(request.Experiment),ReceiptValue.String(request.Attempt),
   ReceiptValue.String(claim.RunId),ReceiptValue.String(preparation.ExecutionSessionId),ReceiptValue.String(preparation.executionReservation.RunId),ReceiptValue.String(request.Scenario.ToString()),
   ReceiptValue.String(M8Hex(worker)),ReceiptValue.String(claim.Lease.AuthoritySha256),ReceiptValue.String(preparation.ExecutionSessionId),native.Get("sourceId"),native.Get("recordId"),
   ReceiptValue.String(preparation.ExecutionSessionId),ReceiptValue.String(Convert.ToBase64String(claim.Nonce)),ReceiptValue.String(M8Hex(context)),
   ReceiptValue.String(claim.OriginalClaimSha256),ReceiptValue.String(M8Hex(fixtureDigest)),ReceiptValue.String(M8Hex(acquisition)),
   ReceiptValue.String(preparation.ProtectedProfileDigest),ReceiptValue.String(preparation.executionSetup.Id),ReceiptValue.UInt((uint)request.BudgetMs));
  return UntrustedAuthorizationHandoff.FromUntrustedValue(ReceiptValue.Object(new[]{"schema","association","child","childChallenge","clock"},
   ReceiptValue.String(UntrustedAuthorizationHandoff.Schema),association,native.Get("child"),ReceiptValue.String(Convert.ToBase64String(challenge)),
   ReadM8DisposableAuthorizationClock(preparation,request)));
 }
 void ObserveM8BeforeBootstrap(M8Preparation preparation,M8ExecutionObservation observation){
  // Observe live custody only: do not publish the immutable M5 snapshot before
  // the bootstrap boundary where its existing first publication belongs.
  var native=ReadM8DisposableProvenance(preparation,preparation.Request);
  if(native==null)throw new InvalidOperationException("ORIGINAL_NATIVE_EVIDENCE_REQUIRED_BEFORE_BOOTSTRAP");
  byte[] bytes=ReceiptCanonicalJson.Encode(native);
  if(bytes.Length>512)throw new InvalidOperationException("PRE_BOOTSTRAP_NATIVE_DIAGNOSTIC_BOUND");
  observation.BeforeBootstrapNative=Encoding.UTF8.GetString(bytes);
  observation.BeforeBootstrapThreadId=preparation.ExecutionProcess.OriginalThreadId();
 }
 internal M8ExecutionObservation RunM8DisposableFixedWorker(M8Preparation preparation,M1Request request,string image,CngKey key,RSAParameters independentKey,string fault){
  var observation=new M8ExecutionObservation();PhaseAEtlPipes pipes=null;UntrustedAuthorizationHandoff payload=null;
  PhaseAFixedProcessLifecycle lifecycle=null;IPhaseAFixedProcess child=null;
  lock(gate){RequireM8Execution(preparation,request);if(preparation.ExecutionAttempted)throw new InvalidOperationException("EXECUTION_REPLAY");
   preparation.ExecutionAttempted=true;preparation.ExecutionControllerBusy=true;preparation.ExecutionObservation=observation;}
  try{
   string[] faults={"none","bad-signature","child-substitution","token-substitution","context-substitution","fixture-substitution","pipe-substitution","verification-timeout","late-response","blocked-io","worker-failure","uncertain-close"};
   if(!faults.Contains(fault))throw new InvalidOperationException("DISPOSABLE_FAULT_INVALID");
   if(RetainM8OfflineLaunchToken(preparation,request)!="LAUNCH_TOKEN_RETAINED_DISPOSABLE"||AcquireM8OfflineJobPipes(preparation,request)!="JOB_PIPES_RETAINED_DISPOSABLE")
    throw new InvalidOperationException("ORIGINAL_NATIVE_ACQUISITION_FAILED");
   preparation.SelectM8ExecutionImage(image);
   var adapter=CreateM8DisposableFixedProcessOperations(preparation,request);
   var worker=new PhaseAFixedTransportWorker(adapter);lifecycle=worker.ProcessLifecycle;
   child=lifecycle.AcquireDisposableSuspended();
   observation.LiveBytes=ReadM8Accounting(preparation,request).PoolBytes;
   observation.Protection=CheckM8AcquisitionProtection(preparation,request);
   if(!M8ControlScenario(request.Scenario)&&observation.Protection!="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED"){
    observation.Decision="PROTECTED_OPERATION_DENIED_"+observation.Protection;return observation;
   }
   if(!M8ControlScenario(request.Scenario)&&preparation.executionFixture==null)throw new InvalidOperationException("ORIGINAL_PROTECTED_FIXTURE_REQUIRED");
   if(!M8ControlScenario(request.Scenario))preparation.RequireProtectedFixtureTokens();
   // Control-only execution remains unverified same-user evidence. Adverse
   // protection facts never authorize a protected scenario or production entry.
   if(observation.Protection!="ACQUISITION_MUTATION_ALLOWED"&&observation.Protection!="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED")throw new InvalidOperationException("UNEXPECTED_DISPOSABLE_TOKEN_POLICY");
   long[] references=CopyM8DisposableVerifierReferences(preparation,request);
   var clock=ReadM8DisposableAuthorizationClock(preparation,request);string cutoff=clock.Get("effectiveDeadlineTick").AsString();
   observation.OriginalDeadlineQpc=Int64.Parse(cutoff);
   HoldM8DisposableVerifierFixture(preparation,request,"cp05.case",Encoding.ASCII.GetBytes(cutoff+"|"+fault+"|"+preparation.executionSetup.Id));
   ObserveM8BeforeBootstrap(preparation,observation);
   pipes=preparation.ExecutionPipes;pipes.StartReaders();ResumeM8DisposableVerifier(preparation,request);
   byte[] prefix=null;
   while(preparation.ExecutionCurrent()){
    prefix=pipes.DiagnosticSnapshot();if(prefix.Length>=72||child.Wait(0))break;System.Threading.Thread.Sleep(1);
   }
   if((prefix==null||prefix.Length<72||prefix[0]!=77||prefix[1]!=56||prefix[2]!=67||prefix[3]!=49)&&child.Wait(0)){
    observation.ExitCode=child.ExitCode();
    throw new InvalidOperationException("BOOTSTRAP_CHILD_EXIT_0x"+unchecked((uint)observation.ExitCode.Value).ToString("x8"));
   }
   if(prefix==null||prefix.Length<72||prefix[0]!=77||prefix[1]!=56||prefix[2]!=67||prefix[3]!=49||
    BitConverter.ToUInt32(prefix,36)!=preparation.ExecutionProcess.OriginalThreadId())throw new InvalidOperationException("BOOTSTRAP_ORIGINAL_THREAD_REQUIRED");
   while(preparation.ExecutionCurrent()&&!preparation.ExecutionProcess.ObserveDisposableBootstrapSuspended())System.Threading.Thread.Sleep(1);
   if(!preparation.ExecutionCurrent())throw new TimeoutException();observation.BootstrapSuspended=true;
   if(preparation.executionFixture!=null)preparation.executionFixture.RequireSetupDigest(prefix.Skip(40).Take(32).ToArray());
   payload=FormM8ExecutionHandoff(preparation,prefix.Skip(4).Take(32).ToArray(),prefix.Skip(40).Take(32).ToArray());
   using(var memory=new MemoryStream())using(var writer=new BinaryWriter(memory)){
    writer.Write(payload.CanonicalBytes.Length);writer.Write(payload.CanonicalBytes);foreach(long reference in references)writer.Write(reference);
    HoldM8DisposableVerifierFixture(preparation,request,"cp05.trust",memory.ToArray());
   }
   byte[] signature=AuthorizeM8DisposableHandoff(preparation,request,payload,key,independentKey);
   if(signature==null||!preparation.ExecutionProcess.ObserveDisposableBootstrapSuspended())throw new InvalidOperationException("AUTHORIZATION_NOT_RELEASED_WHILE_SUSPENDED");
   byte[] frame=M8BootstrapFrame.Encode(payload,signature,OperationProtocolV2.EncodeRequest(payload.Request));
   frame=preparation.TransformM8DisposableFrame(frame);
   RequireM8Execution(preparation,request);preparation.RevalidateExecutionImage();
   if(!preparation.ExecutionCurrent())throw new TimeoutException();
   child.Resume();observation.FinalResumed=true;
   pipes.StartOwnedBoundedRequest(frame,preparation,preparation.ExecutionCurrent,M8BootstrapFrame.Validate);
   while(preparation.ExecutionCurrent()&&!pipes.WaitRequestWorker(1)){}
   if(pipes.WaitRequestWorker(0))pipes.TryCloseRequest();
   while(preparation.ExecutionCurrent()&&!child.Wait(1)){}
   observation.Decision=preparation.ExecutionCurrent()&&child.Wait(0)?"CHILD_EXIT_OBSERVED":"DEADLINE_EXPIRED_RETAINED";
   if(child.Wait(0))observation.ExitCode=child.ExitCode();
  }catch(Exception error){observation.Decision=error.GetType().Name+":"+error.Message;}
  finally{
   var cleanupClock=Stopwatch.StartNew();
   if(preparation.executionFixture!=null&&observation.FinalResumed){
    preparation.executionFixture.RequireAfterObservation();
    try{if(preparation.ExecutionProcess.Wait(0))preparation.executionFixture.ObserveAfter(cleanupClock,5000);}catch{preparation.ExecutionFixtureOutcome="INDEPENDENT_FIXTURE_OBSERVATION_UNVERIFIED";}
   }
   if(pipes!=null){
    observation.PendingIoBeforeCleanup=!pipes.WaitReaders(0);
    observation.BeforeCleanupBytes=ReadM8Accounting(preparation,request).PoolBytes;
    // Observation grace spends the same cleanup budget. It grants no extra
    // authorization time and cannot change the original deadline decision.
    if(fault=="late-response"||fault=="verification-timeout")
     if(preparation.ExecutionProcess.Wait((uint)Math.Min(500,PhaseAFixedProcessLifecycle.CleanupLeft(cleanupClock,5000))))
      observation.ExitCode=preparation.ExecutionProcess.ExitCode();
   }
   lock(gate)preparation.ExecutionControllerBusy=false;
   observation.Reconciled=lifecycle==null?ReconcileM8PreparationWithin(preparation,cleanupClock,5000):lifecycle.Reconcile(cleanupClock,5000);
   observation.RetainedBytes=ReadM8Accounting(preparation,request).PoolBytes;
   // Original-owner evidence survives reconciliation and is kept separate
   // from untrusted child stderr and the external fail-closed decision.
   observation.ProvenanceDiagnostic=ReadM8ProvenanceDiagnostic(preparation,request);
   if(pipes!=null&&preparation.PendingIoCompleted){
    var diagnostic=pipes.DiagnosticSnapshot();
    bool prefixPresent=diagnostic.Length>=72&&diagnostic[0]==77&&diagnostic[1]==56&&diagnostic[2]==67&&diagnostic[3]==49;
    observation.Diagnostic=Encoding.ASCII.GetString(diagnostic.Skip(prefixPresent?72:0).ToArray());
    try{observation.Frame=pipes.OwnedResponseBytes();
     if(payload!=null&&observation.Frame.Length==220){observation.Result=OperationProtocolV2.DecodeResult(observation.Frame,new ResponseExpectation(payload.Request,4096,false));}
    }catch{observation.Decision+=";RESPONSE_UNVERIFIED";}
   }
   observation.AcceptedQpc=Stopwatch.GetTimestamp();
   bool fixtureCleanup=preparation.executionFixture==null?observation.Diagnostic.Contains("calls=1 replay=False cleanup=COMPLETE_OFFLINE closeUncertain=0"):
    preparation.executionFixture.AcceptsOriginalResult(observation.Result)&&preparation.ExecutionFixtureOutcome=="COMPLETE_ORIGINAL_FIXTURE_VERIFIED"&&observation.Diagnostic.Contains("calls=1 replay=False cleanup=DEFERRED_TO_ORIGINAL_FIXTURE_OWNER closeUncertain=0");
   if(observation.Result!=null&&observation.Reconciled&&payload!=null&&fixtureCleanup&&
    observation.ExitCode==0&&observation.AcceptedQpc>=0&&observation.AcceptedQpc<observation.OriginalDeadlineQpc-1)
    observation.Timely=true;
  }
  return observation;
 }
 void ReleaseM8ExecutionAssociations(M8Preparation preparation){
  if(preparation.executionClaim==null)return;
  if(preparation.executionClaim.Binding!=null)m1Bindings.Remove(preparation.executionClaim.Binding);
  m1Reservations.Remove(preparation.executionReservation);
  m2OriginalStarts.Remove(preparation.executionReservation);
  // Live authority buffers no longer belong to a released reservation.
  // Keep the bounded original association facts, never a reconstructed permit.
  preparation.executionClaim=null;preparation.executionReservation=null;preparation.executionSetup=null;
 }
}
