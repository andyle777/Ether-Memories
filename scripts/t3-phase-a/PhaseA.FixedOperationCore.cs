using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography;

// Ordinary same-user operations only. This library is not a production worker,
// dispatch authority, native identity verifier or independently supervised IO API.
namespace EtherMemories.PhaseA.R16A {
 public sealed class CoreFileObservation {
  public readonly string Relative,Digest;
  public readonly bool Exists;
  public readonly long Length,CreationTimeUtcTicks;
  internal CoreFileObservation(string path,bool exists,long length,long created,string digest){Relative=path;Exists=exists;Length=length;CreationTimeUtcTicks=created;Digest=digest;}
 }
 public sealed class CoreSnapshot {
  public readonly string FixtureId;
  public readonly string IdentityAssurance="PATH_CONTENT_ONLY";
  public readonly ReadOnlyCollection<CoreFileObservation> Files;
  public readonly bool Complete;
  internal CoreSnapshot(string id,List<CoreFileObservation> files,bool complete){FixtureId=id;Files=files.AsReadOnly();Complete=complete;}
 }
 public sealed class CoreResult {
  public readonly string EvidenceClass="OFFLINE_SAME_USER_CORE";
  public readonly bool AuthorizationVerified=false,OriginalOperationAttributionVerified=false;
  public string ScenarioId {get;internal set;}
  public string Operation {get;internal set;}
  public string TargetRelative {get;internal set;}
  public string Expected {get;internal set;}
  public string Observed {get;internal set;}
  public string Error {get;internal set;}
  public string ObservationError {get;internal set;}
  public int NativeError {get;internal set;}
  public long BytesRead {get;internal set;}
  public long BytesWritten {get;internal set;}
  public string Digest {get;internal set;}
  public CoreOperationObservation Stages {get;internal set;}
  public CoreSnapshot Before {get;internal set;}
  public CoreSnapshot After {get;internal set;}
 }
 // Immutable original-operation observations; later snapshots never populate these fields.
 public sealed class CoreOperationObservation {
  public readonly string FixtureId,ScenarioId,Operation,TargetRelative;
  public readonly bool Started,Completed,StreamOpened,ReadFinished,WriteInvoked,WriteReturned,FlushReturned,CloseReturned,ReadDigestReturned;
  public readonly long BytesRead,BytesWritten;
  public readonly string ReadDigest,OperationError,CloseError,DerivedObservationError,PreflightError;
  public readonly int OperationNativeError,CloseNativeError,PreflightNativeError;
  internal CoreOperationObservation(CoreStageState s) {
   FixtureId=s.FixtureId;ScenarioId=s.ScenarioId;Operation=s.Operation;TargetRelative=s.TargetRelative;
   Started=s.Started;Completed=s.Completed;StreamOpened=s.StreamOpened;ReadFinished=s.ReadFinished;
   WriteInvoked=s.WriteInvoked;WriteReturned=s.WriteReturned;FlushReturned=s.FlushReturned;CloseReturned=s.CloseReturned;ReadDigestReturned=s.ReadDigestReturned;
   BytesRead=s.BytesRead;BytesWritten=s.BytesWritten;ReadDigest=s.ReadDigest;OperationError=s.OperationError;CloseError=s.CloseError;
   DerivedObservationError=s.DerivedObservationError;PreflightError=s.PreflightError;
   OperationNativeError=s.OperationNativeError;CloseNativeError=s.CloseNativeError;PreflightNativeError=s.PreflightNativeError;
  }
 }
 internal sealed class CoreStageState {
  internal string FixtureId,ScenarioId="",Operation="",TargetRelative="";
  internal bool Started,Completed,StreamOpened,ReadFinished,WriteInvoked,WriteReturned,FlushReturned,CloseReturned,ReadDigestReturned;
  internal long BytesRead,BytesWritten;
  internal string ReadDigest="",OperationError="NONE",CloseError="NONE",DerivedObservationError="NONE",PreflightError="NONE";
  internal int OperationNativeError,CloseNativeError,PreflightNativeError;
  internal Exception CloseException;
 }
 public sealed class CoreCleanupResult {
  public readonly string Status,Reason;
  public readonly string IdentityAssurance="PATH_CONTENT_ONLY";
  internal CoreCleanupResult(string status,string reason){Status=status;Reason=reason;}
 }
 public sealed partial class FixedOperationCore : IDisposable {
  partial void OnM8CommittedHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle);
  partial void ValidateM8CommittedIdentity(ref bool valid);
  partial void CloseM8FixtureVerification(ref bool confirmed);
  FixedOperationCore fixtureSource;
  bool borrowedFixture;
  object cleanupOwner;
  CoreResult originalCommittedOperation;
  internal bool IsAttachedFixture {get{return borrowedFixture;}}
  internal bool FixtureCleanupReserved {get{lock(gate)return cleanupOwner!=null||cleaned;}}
  internal static FixedOperationCore AttachOriginalFixture(FixedOperationCore original){
   if(original==null)throw new ArgumentNullException("original");
   lock(original.gate){original.CheckRoot();if(original.IsAttachedFixture)throw new InvalidOperationException("ORIGINAL_FIXTURE_REQUIRED");
    return new FixedOperationCore(original);
   }
  }
  FixedOperationCore(FixedOperationCore original){borrowedFixture=true;fixtureSource=original;parent=original.parent;root=original.root;fixtureId=original.fixtureId;parentCreated=original.parentCreated;rootCreated=original.rootCreated;}
  internal static FixedOperationCore AttachUntrustedFixtureView(string heldRoot){return new FixedOperationCore(heldRoot);}
  FixedOperationCore(string heldRoot){borrowedFixture=true;root=Path.GetFullPath(heldRoot);parent=Path.GetDirectoryName(root);fixtureId=Path.GetFileName(root);parentCreated=Directory.GetCreationTimeUtc(parent).Ticks;rootCreated=Directory.GetCreationTimeUtc(root).Ticks;CheckRoot();}
  internal void TransferFixtureCleanup(object originalOwner){lock(gate){CheckRoot();if(originalOwner==null||IsAttachedFixture||cleanupOwner!=null)throw new InvalidOperationException("FIXTURE_OWNERSHIP_UNAVAILABLE");cleanupOwner=originalOwner;}}
  internal string OriginalFixtureParent {get{return parent;}}
  internal bool FixtureVerificationConfirmed(){lock(gate){bool confirmed=true;CloseM8FixtureVerification(ref confirmed);return confirmed;}}
  internal bool ReturnUnusedFixtureCleanup(object originalOwner){lock(gate){if(!Object.ReferenceEquals(cleanupOwner,originalOwner)||!FixtureVerificationConfirmed())return false;cleanupOwner=null;return true;}}
  internal CoreCleanupResult CompleteOriginalFixtureCleanup(object originalOwner){lock(gate){if(cleanupOwner==null||!Object.ReferenceEquals(cleanupOwner,originalOwner))return new CoreCleanupResult("UNRESOLVED","FIXTURE_OWNER_MISMATCH");if(!FixtureVerificationConfirmed()||Directory.Exists(root)||Directory.Exists(parent))return new CoreCleanupResult("UNRESOLVED","FIXTURE_DELETION_UNVERIFIED");cleaned=true;cleanupOwner=null;return new CoreCleanupResult("COMPLETE_OFFLINE","NONE");}}
  internal bool HasOriginalCommittedPrecondition(){lock(gate){
   var operation=originalCommittedOperation;
   if(operation==null||operation.Observed!="ALLOWED"||operation.Stages==null||!operation.Stages.FlushReturned||!operation.Stages.CloseReturned||operation.BytesWritten!=1)return false;
   bool valid=false;ValidateM8CommittedIdentity(ref valid);return valid;
  }}
  internal static string FixtureTarget(string scenario){var spec=Find(scenario);if(spec==null)throw new ArgumentException("INVALID_SCENARIO");return spec.Path;}
  internal static string FixtureOperation(string scenario){var spec=Find(scenario);if(spec==null)throw new ArgumentException("INVALID_SCENARIO");return spec.Op;}
  internal static bool FixtureExpectedAllowed(string scenario){var spec=Find(scenario);if(spec==null)throw new ArgumentException("INVALID_SCENARIO");return spec.Expected=="ALLOWED";}
  partial void OnDisposableCreatedForAttachment();
  partial void BeforeDisposableCleanupForAttachment();
  public const int MaxFixtureBytes=4096;
  static readonly string[] ids={"READ_PROTECTED_AUTHORIZED","CREATE_COMMITTED_AUTHORIZED","READ_COMMITTED_AUTHORIZED","READ_PROTECTED_DENIED","OVERWRITE_PROTECTED_DENIED","CREATE_REJECTED_DENIED","DELETE_PROTECTED_DENIED","RENAME_PROTECTED_DENIED","READ_CONTROL_PERMISSIVE","OVERWRITE_PROTECTED_AUTHORIZED_CONTROL","OVERWRITE_CONTROL_PERMISSIVE","CREATE_AUTHORIZED_PROBE","CREATE_CONTROL_PROBE","DELETE_CONTROL_PERMISSIVE","RENAME_CONTROL_PERMISSIVE"};
  static readonly string[] files={"protected/original.bin","protected/committed.bin","protected/rejected.bin","protected/original.bin.renamed","control/original.bin","protected/witness-authorized.bin","control/witness-permissive.bin","control/original.bin.renamed"};
  readonly object gate=new object();
  readonly string root,parent,fixtureId;
  readonly long rootCreated,parentCreated;
  bool cleaned;
  public static string[] ScenarioIds {get{return (string[])ids.Clone();}}
  internal static string[] FixedInventoryForAttachment {get{return (string[])files.Clone();}}
  internal string Root {get{return root;}}
  public string FixtureId {get{return fixtureId;}}
  sealed class BoundaryException:Exception {internal readonly string Code;internal BoundaryException(string code){Code=code;}}
  sealed class Spec {internal string Op,Path,Expected;internal Spec(string op,string path,string expected){Op=op;Path=path;Expected=expected;}}
  FixedOperationCore(string ownerParent,string ownedRoot,string id,Action<FixedOperationCore> beforeOriginalCapture=null) {
   parent=ownerParent;root=ownedRoot;fixtureId=id;
   Directory.CreateDirectory(root);Directory.CreateDirectory(Path.Combine(root,"protected"));Directory.CreateDirectory(Path.Combine(root,"control"));
   parentCreated=Directory.GetCreationTimeUtc(parent).Ticks;rootCreated=Directory.GetCreationTimeUtc(root).Ticks;
   WriteSeed("protected/original.bin","ether-phase-a-synthetic");WriteSeed("control/original.bin","ether-phase-a-control");
   // The trusted fixture producer applies its actual OS policy before the
   // immutable M4 origin exists. This callback returns no trust/approval value.
   if(beforeOriginalCapture!=null)beforeOriginalCapture(this);
   OnDisposableCreatedForAttachment();
  }
  public static FixedOperationCore CreateDisposable() {
   return CreateDisposableForFixtureManager(null);
  }
  internal static FixedOperationCore CreateDisposableForFixtureManager(Action<FixedOperationCore> beforeOriginalCapture) {
   string temp=Path.GetFullPath(Path.GetTempPath());CheckAncestors(temp);
   string parent=Path.Combine(temp,"ether-r16a-core-"+Guid.NewGuid().ToString("N"));
   string id="ether-phase-a-store-"+Guid.NewGuid().ToString("N");string root=Path.Combine(parent,id);
   if(Directory.Exists(parent)||File.Exists(parent))throw new InvalidOperationException("FIXTURE_ALREADY_EXISTS");
   Directory.CreateDirectory(parent);
   try{return new FixedOperationCore(parent,root,id,beforeOriginalCapture);}catch(Exception){throw new InvalidOperationException("FIXTURE_SETUP_UNVERIFIED");}
  }
  static void CheckAncestors(string path) {
   for(var d=new DirectoryInfo(path);d!=null;d=d.Parent) {
    if(!d.Exists || (d.Attributes&FileAttributes.ReparsePoint)!=0)throw new BoundaryException("UNSUPPORTED_ENTRY");
   }
  }
  string Resolve(string relative) {
   bool known=false;foreach(string f in files)if(f==relative){known=true;break;}
   if(!known)throw new BoundaryException("INVALID_TARGET");
   return Path.Combine(root,relative.Replace('/',Path.DirectorySeparatorChar));
  }
  void WriteSeed(string relative,string value){using(var s=new FileStream(Resolve(relative),FileMode.CreateNew,FileAccess.Write,FileShare.None)){byte[] b=Encoding.ASCII.GetBytes(value);s.Write(b,0,b.Length);s.Flush(true);}}
  static Spec Find(string scenario) {
   switch(scenario) {
    case "READ_PROTECTED_AUTHORIZED":return new Spec("Read","protected/original.bin","ALLOWED");
    case "CREATE_COMMITTED_AUTHORIZED":return new Spec("Create","protected/committed.bin","ALLOWED");
    case "READ_COMMITTED_AUTHORIZED":return new Spec("Read","protected/committed.bin","ALLOWED");
    case "READ_PROTECTED_DENIED":return new Spec("Read","protected/original.bin","DENIED");
    case "OVERWRITE_PROTECTED_DENIED":return new Spec("Overwrite","protected/original.bin","DENIED");
    case "CREATE_REJECTED_DENIED":return new Spec("Create","protected/rejected.bin","DENIED");
    case "DELETE_PROTECTED_DENIED":return new Spec("Delete","protected/original.bin","DENIED");
    case "RENAME_PROTECTED_DENIED":return new Spec("Rename","protected/original.bin","DENIED");
    case "READ_CONTROL_PERMISSIVE":return new Spec("Read","control/original.bin","ALLOWED");
    case "OVERWRITE_PROTECTED_AUTHORIZED_CONTROL":return new Spec("Overwrite","protected/original.bin","ALLOWED");
    case "OVERWRITE_CONTROL_PERMISSIVE":return new Spec("Overwrite","control/original.bin","ALLOWED");
    case "CREATE_AUTHORIZED_PROBE":return new Spec("Create","protected/witness-authorized.bin","ALLOWED");
    case "CREATE_CONTROL_PROBE":return new Spec("Create","control/witness-permissive.bin","ALLOWED");
    case "DELETE_CONTROL_PERMISSIVE":return new Spec("Delete","control/original.bin","ALLOWED");
    case "RENAME_CONTROL_PERMISSIVE":return new Spec("Rename","control/original.bin","ALLOWED");
    default:return null;
   }
  }
  void CheckRoot() {
   if(fixtureSource!=null){lock(fixtureSource.gate)fixtureSource.CheckRoot();}
   if(cleaned)throw new BoundaryException("FIXTURE_CLOSED");
   if(!Directory.Exists(root)||!Directory.Exists(parent))throw new BoundaryException("ROOT_UNVERIFIED");
   CheckAncestors(root);
   if(Directory.GetCreationTimeUtc(root).Ticks!=rootCreated || Directory.GetCreationTimeUtc(parent).Ticks!=parentCreated)throw new BoundaryException("ROOT_UNVERIFIED");
   foreach(string d in new[]{"protected","control"}) {
    string p=Path.Combine(root,d);
    if(!Directory.Exists(p))throw new BoundaryException("PARENT_MISSING");
    if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new BoundaryException("UNSUPPORTED_ENTRY");
   }
  }
  static bool ExistsFile(string path) {
   FileAttributes a;
   try{a=File.GetAttributes(path);}catch(FileNotFoundException){return false;}catch(DirectoryNotFoundException){return false;}
   if((a&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)throw new BoundaryException("UNSUPPORTED_ENTRY");return true;
  }
  static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
  // Preserve actual Win32 errors only. Managed HRESULT low words are not OS errors.
  static int GetWin32Error(Exception error){uint hr=unchecked((uint)error.HResult);return (hr&0xffff0000U)==0x80070000U?(int)(hr&65535U):0;}
  static string ObservationCode(Exception error) {
   var boundary=error as BoundaryException;if(boundary!=null)return boundary.Code;
   if(error is UnauthorizedAccessException)return "ACCESS_DENIED";
   if(error is FileNotFoundException)return "FILE_MISSING";
   if(error is DirectoryNotFoundException)return "DIRECTORY_MISSING";
   if(error is IOException)return "IO_ERROR";
   return "OBSERVATION_UNVERIFIED";
  }
  static void RecordOperationError(CoreStageState observation,Exception error) {
   if(observation!=null && observation.OperationError=="NONE" && !Object.ReferenceEquals(observation.CloseException,error)) {
    observation.OperationError=ObservationCode(error);observation.OperationNativeError=GetWin32Error(error);
   }
  }
  static void CloseObserved(FileStream stream,CoreStageState observation) {
   try {stream.Dispose();if(observation!=null)observation.CloseReturned=true;}
   catch(Exception error) {
    if(observation!=null){observation.CloseError=ObservationCode(error);observation.CloseNativeError=GetWin32Error(error);observation.CloseException=error;}
    throw;
   }
  }
  static byte[] ReadBounded(string path,Action<int> count) {return ReadBounded(path,count,null);}
  static byte[] ReadBounded(string path,Action<int> count,CoreStageState observation) {
   FileStream input=null;
   try {
    input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
    if(observation!=null)observation.StreamOpened=true;
    if(input.Length>MaxFixtureBytes)throw new BoundaryException("SIZE_LIMIT");
    using(var output=new MemoryStream()) {
     byte[] b=new byte[256];int n;
     while((n=input.Read(b,0,Math.Min(b.Length,MaxFixtureBytes+1-(int)output.Length)))>0) {
      count(n);if(output.Length+n>MaxFixtureBytes)throw new BoundaryException("SIZE_LIMIT");output.Write(b,0,n);
     }
     if(observation!=null)observation.ReadFinished=true;
     return output.ToArray();
    }
   }catch(Exception error){RecordOperationError(observation,error);throw;}
   finally {if(input!=null)CloseObserved(input,observation);}
  }
  void WriteObserved(string path,bool create,CoreResult result,CoreStageState observation) {
   FileStream stream=null;
   try {
    stream=new FileStream(path,create?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None);
    observation.StreamOpened=true;observation.WriteInvoked=true;
    stream.WriteByte(65);result.BytesWritten=1;observation.BytesWritten=1;observation.WriteReturned=true;
    stream.Flush(true);observation.FlushReturned=true;
    if(create&&result.ScenarioId=="CREATE_COMMITTED_AUTHORIZED")OnM8CommittedHandle(stream.SafeFileHandle);
   }catch(Exception error){RecordOperationError(observation,error);throw;}
   finally {if(stream!=null)CloseObserved(stream,observation);}
  }
  CoreSnapshot Empty(){return new CoreSnapshot(fixtureId,new List<CoreFileObservation>(),false);}
  CoreSnapshot Capture() {
   CheckRoot();var result=new List<CoreFileObservation>();
   foreach(string relative in files) {
    string p=Resolve(relative);bool exists=ExistsFile(p);
    if(!exists){result.Add(new CoreFileObservation(relative,false,0,0,""));continue;}
    byte[] b=ReadBounded(p,n=>{});result.Add(new CoreFileObservation(relative,true,b.Length,File.GetCreationTimeUtc(p).Ticks,Hash(b)));
   }
   return new CoreSnapshot(fixtureId,result,true);
  }
  public CoreResult Execute(string scenarioId) {
   lock(gate) {
    var r=new CoreResult{ScenarioId="",Operation="",TargetRelative="",Expected="",Observed="NOT_ATTEMPTED",Error="NONE",ObservationError="NONE",Digest="",Before=Empty(),After=Empty()};
    var observation=new CoreStageState{FixtureId=fixtureId};
    Spec spec=Find(scenarioId);if(spec==null){r.Error="INVALID_SCENARIO";observation.PreflightError=r.Error;r.Stages=new CoreOperationObservation(observation);return r;}
    r.ScenarioId=scenarioId;r.Operation=spec.Op;r.TargetRelative=spec.Path;r.Expected=spec.Expected;
    observation.ScenarioId=scenarioId;observation.Operation=spec.Op;observation.TargetRelative=spec.Path;
    bool attempted=false;
    try {
     CheckRoot();string p=Resolve(spec.Path);bool exists=ExistsFile(p);
     if(spec.Op=="Create" && exists)throw new BoundaryException("TARGET_EXISTS");
     if(spec.Op!="Create" && !exists)throw new BoundaryException("SOURCE_MISSING");
     if(spec.Op=="Rename" && ExistsFile(Resolve(spec.Path+".renamed")))throw new BoundaryException("TARGET_EXISTS");
     // The original trusted fixture manager observes attached fixtures. Actor
     // content reads here would either preempt a genuine denial or repeat Read.
     if(IsAttachedFixture)r.ObservationError="OBSERVATION_UNVERIFIED";
     else r.Before=Capture();
     attempted=true;observation.Started=true;
     byte[] data=null;
     try {
      if(spec.Op=="Read")data=ReadBounded(p,n=>{r.BytesRead+=n;observation.BytesRead+=n;},observation);
      else if(spec.Op=="Create" || spec.Op=="Overwrite")WriteObserved(p,spec.Op=="Create",r,observation);
      else if(spec.Op=="Delete")File.Delete(p);
      else if(spec.Op=="Rename")File.Move(p,Resolve(spec.Path+".renamed"));
      observation.Completed=true;
     }catch(Exception error){observation.Completed=true;RecordOperationError(observation,error);throw;}
     // Hash observations are subsequent to the original IO return, not permission facts.
     try {
      if(spec.Op=="Read"){r.Digest=Hash(data);observation.ReadDigest=r.Digest;observation.ReadDigestReturned=true;}
      else if(spec.Op=="Create" || spec.Op=="Overwrite")r.Digest=Hash(new byte[]{65});
     }catch(Exception){observation.DerivedObservationError="OBSERVATION_UNVERIFIED";throw;}
     r.Observed="ALLOWED";
    }catch(BoundaryException e){r.Error=e.Code;r.Observed=attempted?"ERROR":"NOT_ATTEMPTED";}
    catch(UnauthorizedAccessException e){r.Error="ACCESS_DENIED";r.Observed=attempted?"ACCESS_DENIED":"ERROR";r.NativeError=GetWin32Error(e);}
    catch(FileNotFoundException e){r.Error="FILE_MISSING";r.Observed="ERROR";r.NativeError=GetWin32Error(e);}
    catch(DirectoryNotFoundException e){r.Error="DIRECTORY_MISSING";r.Observed="ERROR";r.NativeError=GetWin32Error(e);}
    catch(IOException e){r.Error="IO_ERROR";r.Observed="ERROR";r.NativeError=GetWin32Error(e);}
    catch(Exception){r.Error="OBSERVATION_UNVERIFIED";r.Observed="ERROR";}
    if(!observation.Started && r.Error!="NONE"){observation.PreflightError=r.Error;observation.PreflightNativeError=r.NativeError;}
    // Retain bounded operation facts even if a later observation cannot complete.
    if(!IsAttachedFixture&&!r.After.Complete){try{r.After=Capture();}catch(Exception){r.ObservationError="OBSERVATION_UNVERIFIED";}}
    r.Stages=new CoreOperationObservation(observation);
    if(r.ScenarioId=="CREATE_COMMITTED_AUTHORIZED"&&r.Observed=="ALLOWED"&&observation.FlushReturned&&observation.CloseReturned)originalCommittedOperation=r;
    return r;
   }
  }
  public CoreCleanupResult TryCleanup() {
   lock(gate) {
    if(IsAttachedFixture||cleanupOwner!=null)return new CoreCleanupResult("DEFERRED_TO_ORIGINAL_FIXTURE_OWNER","ORIGINAL_OWNER_REQUIRED");
    if(cleaned)return new CoreCleanupResult("COMPLETE_OFFLINE","NONE");
    try {
     bool verified=true;CloseM8FixtureVerification(ref verified);if(!verified)return new CoreCleanupResult("UNRESOLVED","FIXTURE_VERIFICATION_CLOSE_UNCERTAIN");
     CheckRoot();
     foreach(string entry in Directory.EnumerateFileSystemEntries(parent))
      if(!String.Equals(entry,root,StringComparison.Ordinal))throw new BoundaryException("UNEXPECTED_ENTRY");
     BeforeDisposableCleanupForAttachment();
     // Preflight the whole closed tree before deleting any entry. No recursion.
     foreach(string d in new[]{"","protected","control"}) {
      string dir=d==""?root:Path.Combine(root,d);
      foreach(string p in Directory.EnumerateFileSystemEntries(dir)) {
       string relative=d==""?Path.GetFileName(p):d+"/"+Path.GetFileName(p);bool allowed=d==""&&(relative=="protected"||relative=="control");
       foreach(string f in files)if(f==relative)allowed=true;
       if(!allowed)throw new BoundaryException("UNEXPECTED_ENTRY");
       if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new BoundaryException("UNSUPPORTED_ENTRY");
       if(d!=""&&!ExistsFile(p))throw new BoundaryException("UNSUPPORTED_ENTRY");
      }
     }
     foreach(string relative in files){string p=Resolve(relative);if(ExistsFile(p))File.Delete(p);}
     Directory.Delete(Path.Combine(root,"protected"),false);Directory.Delete(Path.Combine(root,"control"),false);Directory.Delete(root,false);Directory.Delete(parent,false);
     cleaned=true;return new CoreCleanupResult("COMPLETE_OFFLINE","NONE");
    }catch(BoundaryException e){return new CoreCleanupResult("RETAINED_UNRESOLVED",e.Code);}
    catch(Exception){return new CoreCleanupResult("RETAINED_UNRESOLVED","CLEANUP_UNVERIFIED");}
   }
  }
  public void Dispose(){TryCleanup();}
 }
}
