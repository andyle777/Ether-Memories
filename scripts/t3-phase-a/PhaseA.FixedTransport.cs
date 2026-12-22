using System;
using System.IO;
using System.Threading;
using System.Collections;
using System.Runtime.CompilerServices;

// Synthetic claim storage only. No returned record is a dispatch permit, and
// this class cannot authorize native or LIVE execution.
internal static class PhaseASyntheticAdmissionStore {
 internal const string InstallationIdentityMismatch="INSTALLATION_IDENTITY_MISMATCH";
 internal sealed class Permit {
  internal readonly object Manager;internal readonly PhaseAFixedTransportWorker Worker;internal readonly PhaseAWorkerRequest Request;internal readonly string RunId,Installation;
  internal int Stage;internal PhaseAEtlPipes Pipe;
  internal System.Collections.Generic.List<IDisposable> IdentityLease;
  private Permit(object manager,PhaseAFixedTransportWorker worker,PhaseAWorkerRequest request,string runId,string installation){Manager=manager;Worker=worker;Request=request;RunId=runId;Installation=installation;}
  internal static Permit Issue(object manager,PhaseAFixedTransportWorker worker,PhaseAWorkerRequest request,string runId,string installation){return new Permit(manager,worker,request,runId,installation);}
 }
 static readonly object permitGate=new object();
 static readonly System.Collections.Generic.HashSet<Permit> issued=new System.Collections.Generic.HashSet<Permit>();
 internal static void Release(Permit permit){
  if(permit==null)return;
  lock(permitGate){issued.Remove(permit);if(permit.IdentityLease!=null){for(int i=permit.IdentityLease.Count-1;i>=0;i--)permit.IdentityLease[i].Dispose();permit.IdentityLease=null;}}
 }
 internal sealed class Result {
  internal readonly string Status;
  internal readonly Permit Capability;
  internal Result(string status,Permit capability=null){Status=status;Capability=capability;}
 }
 internal static bool AuthorizeFactory(Permit permit,object manager,PhaseAFixedTransportWorker worker,PhaseAWorkerRequest request){lock(permitGate){if(permit==null||!issued.Contains(permit)||permit.Stage!=0||!Object.ReferenceEquals(permit.Manager,manager)||!Object.ReferenceEquals(permit.Worker,worker)||!Object.ReferenceEquals(permit.Request,request))return false;permit.Stage=1;return true;}}
 internal static bool BindPipe(Permit permit,PhaseAEtlPipes pipe){lock(permitGate){if(permit==null||!issued.Contains(permit)||permit.Stage!=1||pipe==null)return false;permit.Pipe=pipe;permit.Stage=2;return true;}}
 internal static bool AuthorizeWriter(Permit permit,PhaseAEtlPipes pipe,byte[] frame){lock(permitGate){if(permit==null||!issued.Contains(permit)||permit.Stage!=2||!Object.ReferenceEquals(permit.Pipe,pipe)||frame==null)return false;byte[] expected=PhaseATransportProtocol.EncodeRequest(permit.Request);if(frame.Length!=expected.Length)return false;for(int i=0;i<frame.Length;i++)if(frame[i]!=expected[i])return false;permit.Stage=3;return true;}}
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
 struct FileInfo {
  internal uint Attributes,CreationLow,CreationHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;
 }
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
 static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
 [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
 static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle,out FileInfo info);
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
 struct SecurityAttributes {internal int Length;internal IntPtr Descriptor;internal int Inherit;}
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
 static extern bool CreateDirectoryW(string path,ref SecurityAttributes security);
 internal static string ProductionStatus(){return "AUTHORITY_NOT_PROVISIONED";}
 static string Root(){return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EtherMemories","T3","FIX_005","Admission-Test");}
 // The offline manager provisions this separate authority. It is logically
 // independent of the mutable store, not a boundary against equivalent code
 // or filesystem authority. Production requires future administrator setup.
 static string AuthorityRoot(){return Root()+"-Authority";}
 static bool Hex(string value){if(value==null||value.Length!=32)return false;foreach(char c in value)if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))return false;return value!=new string('0',32);}
 static void ProtectedAcl(string root,System.Security.Principal.SecurityIdentifier user){
  var security=System.IO.Directory.GetAccessControl(root,System.Security.AccessControl.AccessControlSections.Access|System.Security.AccessControl.AccessControlSections.Owner);
  var owner=(System.Security.Principal.SecurityIdentifier)security.GetOwner(typeof(System.Security.Principal.SecurityIdentifier));
  if(!user.Equals(owner)||!security.AreAccessRulesProtected)throw new InvalidOperationException("STORE_ACL_INVALID");
  var system=new System.Security.Principal.SecurityIdentifier("S-1-5-18");var admin=new System.Security.Principal.SecurityIdentifier("S-1-5-32-544");
  bool u=false,s=false,a=false;
  foreach(System.Security.AccessControl.FileSystemAccessRule rule in security.GetAccessRules(true,true,typeof(System.Security.Principal.SecurityIdentifier))){
   var sid=(System.Security.Principal.SecurityIdentifier)rule.IdentityReference;
   if(rule.IsInherited || rule.AccessControlType!=System.Security.AccessControl.AccessControlType.Allow || !(sid.Equals(user)||sid.Equals(system)||sid.Equals(admin)))throw new InvalidOperationException("STORE_ACL_INVALID");
   bool full=(rule.FileSystemRights & System.Security.AccessControl.FileSystemRights.FullControl)==System.Security.AccessControl.FileSystemRights.FullControl;
   if(sid.Equals(user)&&full)u=true;if(sid.Equals(system)&&full)s=true;if(sid.Equals(admin)&&full)a=true;
  }
  if(!u||!s||!a)throw new InvalidOperationException("STORE_ACL_INVALID");
 }
 static Microsoft.Win32.SafeHandles.SafeFileHandle OpenChecked(string path,bool directory){
  var handle=CreateFileW(path,directory?0x80U:0x80000080U,directory?3U:1U,IntPtr.Zero,3,0x00200000U|(directory?0x02000000U:0U),IntPtr.Zero);
  if(handle==null||handle.IsInvalid){if(handle!=null)handle.Dispose();throw new InvalidOperationException("STORE_OPEN_FAILED");}
  FileInfo info;
  if(!GetFileInformationByHandle(handle,out info)||(info.Attributes&0x400U)!=0||(((info.Attributes&0x10U)!=0)!=directory)){handle.Dispose();throw new InvalidOperationException("STORE_PATH_INVALID");}
  return handle;
 }
 // Explicit synthetic provisioning only. Existing test roots are never reset.
 internal static string Provision(){
  string local=System.IO.Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
  var handles=new System.Collections.Generic.List<Microsoft.Win32.SafeHandles.SafeFileHandle>();IntPtr descriptor=IntPtr.Zero;
  try {
   var volume=new System.IO.DriveInfo(System.IO.Path.GetPathRoot(local));if(volume.DriveType!=System.IO.DriveType.Fixed||volume.DriveFormat!="NTFS")return "STORE_VOLUME_INVALID";
   var chain=new System.Collections.Generic.Stack<string>();var cursor=new System.IO.DirectoryInfo(local);while(cursor!=null){chain.Push(cursor.FullName);cursor=cursor.Parent;}
   while(chain.Count>0)handles.Add(OpenChecked(chain.Pop(),true));
   var user=System.Security.Principal.WindowsIdentity.GetCurrent().User;if(user==null)return "STORE_IDENTITY_INVALID";
   var security=new System.Security.AccessControl.DirectorySecurity();security.SetOwner(user);security.SetAccessRuleProtection(true,false);
   var flags=System.Security.AccessControl.InheritanceFlags.ContainerInherit|System.Security.AccessControl.InheritanceFlags.ObjectInherit;
   foreach(var sid in new System.Security.Principal.SecurityIdentifier[]{user,new System.Security.Principal.SecurityIdentifier("S-1-5-18"),new System.Security.Principal.SecurityIdentifier("S-1-5-32-544")})
    security.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(sid,System.Security.AccessControl.FileSystemRights.FullControl,flags,System.Security.AccessControl.PropagationFlags.None,System.Security.AccessControl.AccessControlType.Allow));
   byte[] raw=security.GetSecurityDescriptorBinaryForm();descriptor=System.Runtime.InteropServices.Marshal.AllocHGlobal(raw.Length);System.Runtime.InteropServices.Marshal.Copy(raw,0,descriptor,raw.Length);
   var attrs=new SecurityAttributes{Length=System.Runtime.InteropServices.Marshal.SizeOf(typeof(SecurityAttributes)),Descriptor=descriptor,Inherit=0};
   string path=local;string[] parts={"EtherMemories","T3","FIX_005","Admission-Test"};
   for(int i=0;i<parts.Length;i++){
    path=System.IO.Path.Combine(path,parts[i]);bool created=CreateDirectoryW(path,ref attrs);int error=created?0:System.Runtime.InteropServices.Marshal.GetLastWin32Error();
    if(!created && (error!=183 || i==parts.Length-1))return i==parts.Length-1&&error==183?"STORE_ALREADY_EXISTS":"STORE_CREATE_FAILED";
    handles.Add(OpenChecked(path,true));
   }
   ProtectedAcl(path,user);
   byte[] identity=System.Text.Encoding.ASCII.GetBytes(Guid.NewGuid().ToString("N")+"\n");
   using(var file=new System.IO.FileStream(System.IO.Path.Combine(path,"installation.id"),System.IO.FileMode.CreateNew,System.IO.FileAccess.Write,System.IO.FileShare.None)){file.Write(identity,0,identity.Length);file.Flush(true);}
   string authority=path+"-Authority";
   if(!CreateDirectoryW(authority,ref attrs))return "AUTHORITY_CREATE_FAILED";
   handles.Add(OpenChecked(authority,true));ProtectedAcl(authority,user);
   byte[] record=System.Text.Encoding.UTF8.GetBytes("phasea-synthetic-authority-v1|"+System.IO.Path.GetFullPath(path)+"|"+System.Text.Encoding.ASCII.GetString(identity));
   using(var file=new System.IO.FileStream(System.IO.Path.Combine(authority,"installation.expected"),System.IO.FileMode.CreateNew,System.IO.FileAccess.Write,System.IO.FileShare.None)){file.Write(record,0,record.Length);file.Flush(true);}
   return "SYNTHETIC_STORE_PROVISIONED";
  } catch {return "STORE_PROVISION_UNVERIFIED";}
  finally {if(descriptor!=IntPtr.Zero)System.Runtime.InteropServices.Marshal.FreeHGlobal(descriptor);for(int i=handles.Count-1;i>=0;i--)handles[i].Dispose();}
 }
 internal static Result Claim(PhaseAWorkerRequest q){return ClaimCore(q,null,null,Guid.NewGuid().ToString("N"));}
 internal static Result ClaimForWorker(PhaseAWorkerRequest request,object manager,PhaseAFixedTransportWorker worker,string runId){
  var reservation=manager as PhaseAIndependentControl.FixedReservation;
  if(reservation==null || !reservation.TryUse(request,worker,runId))
   return new Result("MANAGER_CONTEXT_INVALID");
  return ClaimCore(request,reservation,worker,runId);
 }
 static Result ClaimCore(PhaseAWorkerRequest q,object manager,PhaseAFixedTransportWorker worker,string runId){
  if(q==null||!Hex(q.Experiment)||!Hex(q.Attempt))return new Result("INVALID_REQUEST");
  string root=System.IO.Path.GetFullPath(Root());
  if(!System.IO.Directory.Exists(root))return new Result("STORE_NOT_PROVISIONED");
  string authority=System.IO.Path.GetFullPath(AuthorityRoot());
  if(!System.IO.Directory.Exists(authority))return new Result("AUTHORITY_NOT_PROVISIONED");
  var handles=new System.Collections.Generic.List<Microsoft.Win32.SafeHandles.SafeFileHandle>();
  var lease=new System.Collections.Generic.List<IDisposable>();
  try {
   var volume=new System.IO.DriveInfo(System.IO.Path.GetPathRoot(root));if(volume.DriveType!=System.IO.DriveType.Fixed||volume.DriveFormat!="NTFS")throw new InvalidOperationException("STORE_VOLUME_INVALID");
   var chain=new System.Collections.Generic.Stack<string>();var cursor=new System.IO.DirectoryInfo(root);while(cursor!=null){chain.Push(cursor.FullName);cursor=cursor.Parent;}
   while(chain.Count>0)handles.Add(OpenChecked(chain.Pop(),true));
   var user=System.Security.Principal.WindowsIdentity.GetCurrent().User;if(user==null)throw new InvalidOperationException("STORE_IDENTITY_INVALID");
   ProtectedAcl(root,user);
   handles.Add(OpenChecked(authority,true));ProtectedAcl(authority,user);
   var expectedStream=new System.IO.FileStream(OpenChecked(System.IO.Path.Combine(authority,"installation.expected"),false),System.IO.FileAccess.Read);lease.Add(expectedStream);
   byte[] expectedBytes=new byte[32768];int expectedCount=0,expectedRead;while(expectedCount<expectedBytes.Length&&(expectedRead=expectedStream.Read(expectedBytes,expectedCount,expectedBytes.Length-expectedCount))>0)expectedCount+=expectedRead;
   string prefix="phasea-synthetic-authority-v1|"+root+"|";
   string expectedText=new System.Text.UTF8Encoding(false,true).GetString(expectedBytes,0,expectedCount);
   if(!expectedText.StartsWith(prefix,StringComparison.Ordinal) || expectedText.Length!=prefix.Length+33 || expectedText[expectedText.Length-1]!='\n')throw new InvalidOperationException("STORE_AUTHORITY_INVALID");
   string expected=expectedText.Substring(prefix.Length,32);if(!Hex(expected))throw new InvalidOperationException("STORE_AUTHORITY_INVALID");
   string install;
   {
    var stream=new System.IO.FileStream(OpenChecked(System.IO.Path.Combine(root,"installation.id"),false),System.IO.FileAccess.Read);lease.Add(stream);
    byte[] data=new byte[34];int count=0,n;while(count<data.Length&&(n=stream.Read(data,count,data.Length-count))>0)count+=n;
    if(count!=33||data[32]!=10)throw new InvalidOperationException("STORE_INSTALLATION_INVALID");
    install=System.Text.Encoding.ASCII.GetString(data,0,32);if(!Hex(install))throw new InvalidOperationException("STORE_INSTALLATION_INVALID");
    if(!String.Equals(install,expected,StringComparison.Ordinal))
     return new Result(InstallationIdentityMismatch);
   }
   string key="phasea-admission-v1|"+expected+"|"+q.Experiment+"|"+q.Attempt;
   string digest;using(var sha=System.Security.Cryptography.SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(key))).Replace("-","").ToLowerInvariant();
   string path=System.IO.Path.Combine(root,"claim-"+digest+".v1");
   string record="phasea-synthetic-claim-v1|"+install+"|"+q.Experiment+"|"+q.Attempt+"|"+runId+"|"+user.Value+"|SYNTHETIC_OFFLINE|CONTROLLED_WAIT|CLAIMED_UNRESOLVED\n";
   byte[] bytes=System.Text.Encoding.UTF8.GetBytes(record);
   System.IO.FileStream claim;
   try{claim=new System.IO.FileStream(path,System.IO.FileMode.CreateNew,System.IO.FileAccess.ReadWrite,System.IO.FileShare.None);}
   catch(System.IO.IOException ex){int error=ex.HResult & 0xffff;if(error==80||error==183)return new Result("ATTEMPT_CONSUMED");throw;}
   using(var stream=claim){
    stream.Write(bytes,0,bytes.Length);stream.Flush(true);stream.Position=0;
    byte[] read=new byte[bytes.Length+1];int count=0,n;while(count<read.Length&&(n=stream.Read(read,count,read.Length-count))>0)count+=n;
    if(count!=bytes.Length)throw new InvalidOperationException("CLAIM_VERIFY_FAILED");for(int i=0;i<count;i++)if(read[i]!=bytes[i])throw new InvalidOperationException("CLAIM_VERIFY_FAILED");
   }
   if(manager==null)return new Result("CLAIM_RECORDED_SYNTHETIC_ONLY");
   var permit=Permit.Issue(manager,worker,q,runId,expected);
   foreach(var handle in handles)lease.Add(handle);handles.Clear();permit.IdentityLease=lease;lease=null;
   lock(permitGate)issued.Add(permit);
   return new Result("CLAIM_RECORDED_SYNTHETIC_ONLY",permit);
  } catch {return new Result("STORE_OR_CLAIM_UNVERIFIED");}
  finally {if(lease!=null)for(int i=lease.Count-1;i>=0;i--)lease[i].Dispose();for(int i=handles.Count-1;i>=0;i--)handles[i].Dispose();}
 }
}

// No authenticated, durable admission capability is currently connected.
// Denial is deliberate; this is not an in-memory or durable claim registry.
internal static class PhaseAFixedAdmission {
 internal static void RequireAuthoritativeClaim(){throw new InvalidOperationException("ADMISSION_AUTHORITY_UNAVAILABLE");}
}

// Binds an in-process session to its original adapter. This is not an
// authentication boundary against arbitrary code in the hosting process.
public static class PhaseAAggregateBinding {
 sealed class Holder { internal readonly object Adapter; internal Holder(object value){Adapter=value;} }
 static readonly ConditionalWeakTable<Hashtable,Holder> bindings=new ConditionalWeakTable<Hashtable,Holder>();
 public static bool Bind(Hashtable session,object adapter){if(session==null)return false;try{bindings.Add(session,new Holder(adapter));return true;}catch(ArgumentException){return false;}}
 public static bool Matches(Hashtable session,object adapter){Holder holder;return session!=null && bindings.TryGetValue(session,out holder) && Object.ReferenceEquals(holder.Adapter,adapter);}
}

// Parses a single fixed synthetic frame. Call only on a separately supervised
// worker: awaiting EOF may block. It confers no native or LIVE authority.
public static class PhaseAFixedWorkerInput {
 public static PhaseAWorkerRequest Read(Stream input) {
  if(input==null || !input.CanRead)throw new ArgumentException("INPUT_INVALID");
  byte[] frame=new byte[PhaseATransportProtocol.MaxRequestBytes];int used=0;
  while(used<frame.Length){int n=input.Read(frame,used,frame.Length-used);if(n<=0 || n>frame.Length-used)throw new ArgumentException("FRAME_TRUNCATED");used+=n;}
  if(input.ReadByte()!=-1)throw new ArgumentException("FRAME_TRAILING");
  return PhaseATransportProtocol.DecodeRequest(frame);
 }

 // Writes the correlated acknowledgement before the fixed operation completes.
 public static void RunControlledWait(Stream input,Stream output,Stream diagnostic) {
  PhaseAEtlPipes.WriteStartupMarker(diagnostic);
  var request=Read(input);
  byte[] response=PhaseATransportProtocol.EncodeSyntheticResponse(request,true);
  output.Write(response,0,response.Length-1);
  output.Flush();
  Thread.Sleep(1);
  output.WriteByte(response[response.Length-1]);
  output.Flush();
 }
}

internal interface IPhaseAFixedProcessOperations : IPhaseAPipeOperations {
 IPhaseAFixedProcess CreateSuspended(IntPtr[] childHandles);
 Stream OpenRead(IntPtr handle);
}

internal interface IPhaseAFixedProcess {
 void Resume();
 bool Wait(int milliseconds);
 int ExitCode();
 void Terminate();
 bool JobEmpty();
 void Close();
}

// Owned by one fixed worker. Startup, I/O and observation run on its controller
// worker thread. Reconciliation runs only after that thread has exited.
internal sealed class PhaseAFixedProcessLifecycle {
 readonly IPhaseAFixedProcessOperations operations;
 readonly PhaseAAtomicFixedProcessOperations atomic;
 System.Diagnostics.Stopwatch attemptClock;
 long deadline;
 PhaseAEtlPipes pipes;
 IPhaseAFixedProcess child;
 bool launchUnconfirmed,terminationRequested;
 long exitedAt,streamsCompleteAt;
 volatile string outcome="PROCESS_NOT_COMPLETED";
 internal PhaseAFixedProcessLifecycle(IPhaseAFixedProcessOperations operations){this.operations=operations;atomic=operations as PhaseAAtomicFixedProcessOperations;}
 internal bool IsDisposable{get{return atomic!=null&&atomic.IsDisposable;}}
 internal long ProcessExitedAt{get{return Interlocked.Read(ref exitedAt);}}
 internal long StreamsCompleteAt{get{return Interlocked.Read(ref streamsCompleteAt);}}
 internal string Outcome{get{return outcome;}}
 internal void SetDeadline(System.Diagnostics.Stopwatch clock,long end){attemptClock=clock;deadline=end;}
 internal void OwnPipes(PhaseAEtlPipes value){pipes=value;}
 internal long AcknowledgedAt{get{return pipes==null?0:pipes.StartupAcknowledgedAt;}}
 internal long OperationEnteredAt{get{return pipes==null?0:pipes.OperationEnteredAt;}}
 static int WaitMilliseconds(long ticks){
  if(ticks<=0)return 0;
  return (int)Math.Min(60000,Math.Ceiling(ticks*1000.0/System.Diagnostics.Stopwatch.Frequency));
 }
 int Remaining(){return WaitMilliseconds(deadline-attemptClock.ElapsedTicks);}
 void RequireTime(){if(Remaining()==0)throw new TimeoutException("PROCESS_DEADLINE_EXPIRED");}
 void ExpireWait(){
  // WaitOne/WaitForExit can return just before the Stopwatch deadline.
  // Keep the controller's exact deadline authoritative for the decision.
  int left;
  while((left=Remaining())>0)Thread.Sleep(left);
  throw new TimeoutException("PROCESS_DEADLINE_EXPIRED");
 }
 void RecordExit(){Interlocked.CompareExchange(ref exitedAt,System.Diagnostics.Stopwatch.GetTimestamp(),0);}
 void RecordStreams(){Interlocked.CompareExchange(ref streamsCompleteAt,System.Diagnostics.Stopwatch.GetTimestamp(),0);}

 void AcquireSuspended(){
  launchUnconfirmed=true;
  var childHandles=IsDisposable?atomic.GetDisposableChildHandles():pipes.ChildHandles();
  child=operations.CreateSuspended(childHandles);
  if(child==null)throw new InvalidOperationException("PROCESS_START_UNCONFIRMED");
  launchUnconfirmed=false;
 }
 internal IPhaseAFixedProcess AcquireDisposableSuspended(){
  if(!IsDisposable)throw new InvalidOperationException("DISPOSABLE_ACQUISITION_REQUIRED");
  AcquireSuspended();
  return child;
 }
 internal void Execute(PhaseAWorkerRequest request,PhaseASyntheticAdmissionStore.Permit permit,Action noteDispatch){
  if(IsDisposable)throw new InvalidOperationException("DISPOSABLE_ACQUISITION_ONLY");
  RequireTime();
  AcquireSuspended();
  RequireTime();
  pipes.CloseParentWriters();
  pipes.StartProcessReaders(request,operations);
  RequireTime();
  child.Resume();
  if(!pipes.WaitStartup(Remaining()))ExpireWait();
  RequireTime();
  if(!pipes.StartProcessRequest(PhaseATransportProtocol.EncodeRequest(request),permit,()=>Remaining()>0))ExpireWait();
  noteDispatch();
  string write=pipes.WaitRequest(Remaining());
  if(write=="WRITE_UNRESOLVED")ExpireWait();
  if(write!="WRITE_COMPLETED")throw new InvalidOperationException("PROCESS_REQUEST_UNVERIFIED");
  if(!pipes.WaitRequestWorker(Remaining()))ExpireWait();
  if(!pipes.TryCloseRequest())throw new InvalidOperationException("PROCESS_REQUEST_UNVERIFIED");
  if(!child.Wait(Remaining()))ExpireWait();
  RecordExit();
  if(!pipes.WaitReaders(Remaining()))ExpireWait();
  RecordStreams();
  string result=pipes.CompleteProcessResponse(request);
  if(OperationEnteredAt==0 || child.ExitCode()!=0 || result!="SYNTHETIC_SUCCESS")
   throw new InvalidOperationException("PROCESS_OPERATION_UNVERIFIED");
  outcome=result;
 }

 internal bool Reconcile(System.Diagnostics.Stopwatch cleanupClock,int cleanupMs){
  if(IsDisposable)return atomic.ReconcileDisposable(cleanupClock,cleanupMs);
  if(launchUnconfirmed)return false;
  if(child!=null){
   if(ProcessExitedAt==0 && !child.Wait(0)){
    if(!terminationRequested){terminationRequested=true;child.Terminate();}
    if(!child.Wait(CleanupLeft(cleanupClock,cleanupMs)))return false;
   }
   RecordExit();
   if(!child.JobEmpty())return false;
  }
  if(pipes!=null){
   if(pipes.RequestState!="NOT_STARTED" && !pipes.WaitRequestWorker(CleanupLeft(cleanupClock,cleanupMs)))return false;
   if(!pipes.WaitReaders(CleanupLeft(cleanupClock,cleanupMs)))return false;
   RecordStreams();
   pipes.Dispose();
  }
  if(child!=null)child.Close();
  return true;
 }
 internal static int CleanupLeft(System.Diagnostics.Stopwatch clock,int milliseconds){
  return Math.Max(0,milliseconds-(int)Math.Min(clock.ElapsedMilliseconds,milliseconds));
 }
}

// Only assembly-internal resource injection is available. This is a fixed
// synthetic transport path. Native authority remains independently guarded.
public sealed class PhaseAFixedTransportWorker : IPhaseAControlledWorker, IPhaseARetainedTransportWorker, IPhaseAControllerDecisionReceiver, IPhaseAControllerEntryReceiver, IPhaseAProcessDeadlineReceiver {
 readonly object gate=new object(); readonly IPhaseAPipeOperations backend;
 readonly PhaseAFixedProcessLifecycle process;
 int processAttemptOwned;
 readonly PhaseASyntheticOwnership processOwnership=new PhaseASyntheticOwnership();
 readonly PhaseASyntheticProcessResource processResource=new PhaseASyntheticProcessResource();
 PhaseAWorkerRequest request; PhaseAEtlPipes owner; string requestState="REQUEST_PENDING";object managerContext;string runId;string admissionStatus="NOT_ATTEMPTED";
 bool timedOut,started,ownerCreated; long enteredAt,workerExitAt,writerExitAt; int authorizedThread;
 internal PhaseAFixedTransportWorker(IPhaseAPipeOperations backend){
  if(backend==null)throw new ArgumentNullException("backend");
  this.backend=backend;
  var operations=backend as IPhaseAFixedProcessOperations;
  if(operations!=null)process=new PhaseAFixedProcessLifecycle(operations);
 }
 public bool IsProcessBacked{get{return process!=null;}}
 internal PhaseAFixedProcessLifecycle ProcessLifecycle{get{return process;}}
 internal bool TryOwnProcessAttempt(){return Interlocked.CompareExchange(ref processAttemptOwned,1,0)==0;}
 void IPhaseAProcessDeadlineReceiver.SetProcessDeadline(System.Diagnostics.Stopwatch clock,long deadline){
  if(process!=null)process.SetDeadline(clock,deadline);
 }
 internal bool Bind(PhaseAWorkerRequest q,object manager,string run){lock(gate){if(request!=null || q==null || manager==null || (process!=null&&process.IsDisposable) || !processOwnership.Reserve(q,processResource))return false;request=q;managerContext=manager;runId=run;return true;}}
 void IPhaseAControllerDecisionReceiver.OnControllerDecision(string value){if(value=="TIMEOUT_UNRESOLVED"){lock(gate){timedOut=true;}processOwnership.MarkTimeout();}}
 void IPhaseAControllerEntryReceiver.OnControllerEntry(){if(Interlocked.CompareExchange(ref authorizedThread,Thread.CurrentThread.ManagedThreadId,0)!=0)throw new InvalidOperationException("ENTRY_ALREADY_AUTHORIZED");}
 public bool RequestStarted{get{lock(gate)return started;}}
 public string AdmissionStatus{get{lock(gate)return admissionStatus;}}
 public bool OwnerCreated{get{lock(gate)return ownerCreated;}}
 public long EntryTimestamp{get{return Interlocked.Read(ref enteredAt);}}
 public long WorkerExitTimestamp{get{return Interlocked.Read(ref workerExitAt);}}
 public long WriterExitTimestamp{get{return Interlocked.Read(ref writerExitAt);}}
 public string RequestDecision{get{lock(gate)return timedOut?"REQUEST_TIMED_OUT":requestState;}}
 public bool OwnershipRetained{get{lock(gate)return owner!=null;}}
 public bool ProcessResourceRetained{get{return processOwnership.IsRetained;}}
 public string RequestEndpointStatus{get{PhaseAEtlPipes p;lock(gate)p=owner;return p==null?"NOT_ACQUIRED":p.EndpointStatus("requestWrite");}}
 public bool WaitWriter(int milliseconds){PhaseAEtlPipes p;lock(gate)p=owner;bool exited=p!=null && p.WaitRequestWorker(milliseconds);if(exited)Interlocked.CompareExchange(ref writerExitAt,System.Diagnostics.Stopwatch.GetTimestamp(),0);return exited;}
 public bool TryCloseRequest(){PhaseAEtlPipes p;lock(gate)p=owner;return p!=null && p.TryCloseRequest();}
 public void Execute(){
  int id=Thread.CurrentThread.ManagedThreadId;if(Interlocked.CompareExchange(ref authorizedThread,-1,id)!=id)throw new InvalidOperationException("ENTRY_NOT_AUTHORIZED");
  Interlocked.Exchange(ref enteredAt,System.Diagnostics.Stopwatch.GetTimestamp());
  PhaseAWorkerRequest q;lock(gate)q=request;
  if(q==null)throw new InvalidOperationException("REQUEST_UNBOUND");
  PhaseASyntheticAdmissionStore.Permit admissionPermit=null;
  try {
   if(!processOwnership.BeginStartup(processResource) || !processOwnership.Acquire(processResource))throw new InvalidOperationException("PROCESS_RESOURCE_UNAVAILABLE");
   var admission=PhaseASyntheticAdmissionStore.ClaimForWorker(q,managerContext,this,runId);
   admissionPermit=admission.Capability;
   lock(gate){admissionStatus=admission.Status;if(timedOut)return;}
   if(admission.Capability==null)throw new InvalidOperationException("ADMISSION_UNVERIFIED");
   PhaseAEtlPipes p=PhaseAEtlPipes.CreateWithRequest(process==null?1024:PhaseATransportProtocol.MaxResponseBytes,1024,backend,admission.Capability,managerContext,this,q);
   lock(gate){owner=p;ownerCreated=true;}
   if(process!=null)process.OwnPipes(p);
   if(p.InitializationStatus!="READY")throw new InvalidOperationException("PIPE_INITIALIZATION_FAILED");
   lock(gate){if(timedOut)return;}
   if(process!=null){
    process.Execute(q,admission.Capability,()=>{lock(gate){started=true;requestState="REQUEST_STARTED";}});
    lock(gate){requestState="REQUEST_COMPLETED";}
    return;
   }
   byte[] frame=PhaseATransportProtocol.EncodeRequest(q);
   p.StartRequest(frame,admission.Capability);lock(gate){started=true;requestState="REQUEST_STARTED";}
   string result=p.WaitRequest(q.BudgetMs);
   lock(gate){requestState=result=="WRITE_COMPLETED"?"REQUEST_COMPLETED":result=="WRITE_FAILED"?"REQUEST_FAILED":"REQUEST_OWNERSHIP_UNRESOLVED";}
  } catch {lock(gate){requestState="REQUEST_FAILED";}throw;}
  finally {PhaseASyntheticAdmissionStore.Release(admissionPermit);Interlocked.Exchange(ref workerExitAt,System.Diagnostics.Stopwatch.GetTimestamp());}
 }
}

public sealed partial class PhaseAIndependentControl {
 static readonly object fixedReservationIssuer=new object();

 internal sealed class FixedReservation {
  readonly PhaseAWorkerRequest request;
  readonly PhaseAFixedTransportWorker worker;
  internal readonly string RunId;
  int used;

  internal FixedReservation(object issuer,PhaseAWorkerRequest request,PhaseAFixedTransportWorker worker){
   if(!Object.ReferenceEquals(issuer,fixedReservationIssuer))
    throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
   this.request=request;
   this.worker=worker;
   RunId=Guid.NewGuid().ToString("N");
  }

  internal bool TryUse(PhaseAWorkerRequest candidate,PhaseAFixedTransportWorker candidateWorker,string runId){
   return Object.ReferenceEquals(request,candidate) &&
    Object.ReferenceEquals(worker,candidateWorker) &&
    String.Equals(RunId,runId,StringComparison.Ordinal) &&
    Interlocked.CompareExchange(ref used,1,0)==0;
  }
 }

 public string RunFixedTransport(PhaseAWorkerRequest request,PhaseAFixedTransportWorker worker){
  if(worker!=null && worker.IsProcessBacked)return "PROCESS_ADAPTER_REQUIRED";
  return RunFixedTransportCore(request,worker);
 }
 internal string RunFixedProcessTransport(PhaseAWorkerRequest request,PhaseAFixedTransportWorker worker){
  if(worker==null || !worker.IsProcessBacked)return "PROCESS_WORKER_REQUIRED";
  return RunFixedTransportCore(request,worker);
 }
 string RunFixedTransportCore(PhaseAWorkerRequest request,PhaseAFixedTransportWorker worker){
  if(request==null || worker==null || worker.GetType()!=typeof(PhaseAFixedTransportWorker))return "WORKER_TYPE_REJECTED";
  long attemptStarted;
  lock(gate){
   string key=request.Experiment+":"+request.Attempt;
   if(attempts.Contains(key))return "ATTEMPT_REPLAY";
   if(state!="READY")return "RESOURCE_UNRESOLVED";
   attempts.Add(key);
   reservationTimestamp=System.Diagnostics.Stopwatch.GetTimestamp();
   attemptStarted=aggregate.ElapsedTicks;
   var reservation=new FixedReservation(fixedReservationIssuer,request,worker);
   if(!worker.Bind(request,reservation,reservation.RunId)){
    state="OWNERSHIP_UNCONFIRMED";
    return state;
   }
   state="RESERVED";
  }
  return RunWorker(worker,request.BudgetMs,true,true,attemptStarted);
 }
}
public sealed class PhaseAFixedTransportAdapter {
 readonly PhaseAIndependentControl control;readonly PhaseAWorkerRequest request;readonly PhaseAFixedTransportWorker worker;
 static PhaseAFixedTransportAdapter processLane;
 readonly object cleanupGate=new object();
 int processStarted;
 volatile string cleanup="NOT_ATTEMPTED";
 long reconciliationTimestamp;
 bool mayReconcile;
 public PhaseAFixedTransportAdapter(int budget,PhaseAWorkerRequest request,PhaseAFixedTransportWorker worker){if(request==null || worker==null)throw new ArgumentException("INVALID_FIXED_ADAPTER");this.request=request;this.worker=worker;control=new PhaseAIndependentControl(budget);}
 public int AttemptBudgetMs{get{return request.BudgetMs;}}
 public bool WorkerStarted{get{return control.WorkerStarted;}}
 public string State{get{return control.State;}}
 public string RequestDecision{get{return worker.RequestDecision;}}
 public string AdmissionStatus{get{return worker.AdmissionStatus;}}
 public bool IsProcessBacked{get{return worker.IsProcessBacked;}}
 public bool ProcessExited{get{return ProcessExitedAt>0;}}
 public bool StreamsComplete{get{return StreamsCompleteAt>0;}}
 public long ProcessExitedAt{get{return IsProcessBacked?worker.ProcessLifecycle.ProcessExitedAt:0;}}
 public long StreamsCompleteAt{get{return IsProcessBacked?worker.ProcessLifecycle.StreamsCompleteAt:0;}}
 public long StartupAcknowledgedAt{get{return IsProcessBacked?worker.ProcessLifecycle.AcknowledgedAt:0;}}
 public long OperationEnteredAt{get{return IsProcessBacked?worker.ProcessLifecycle.OperationEnteredAt:0;}}
 public string ProcessOutcome{get{return !IsProcessBacked?"NOT_APPLICABLE":State=="TIMEOUT_UNRESOLVED"?"PROCESS_TIMED_OUT":worker.ProcessLifecycle.Outcome;}}
 public string CleanupStatus{get{return cleanup;}}
 public long ReconciliationTimestamp{get{return Interlocked.Read(ref reconciliationTimestamp);}}
 public long DeadlineTimestamp{get{return control.DeadlineTimestamp;}}
 public long DeadlineUncertaintyTicks{get{return control.DeadlineUncertaintyTicks;}}
 public long WorkerCompletionTimestamp{get{return worker.WorkerExitTimestamp;}}
 public bool ProcessAttemptStarted{get{return Volatile.Read(ref processStarted)!=0;}}
 public long ReservationTimestamp{get{return control.ReservationTimestamp;}}
 public long DispatchTimestamp{get{return control.DispatchTimestamp;}}
 public long DecisionTimestamp{get{return control.DecisionTimestamp;}}
 public long EntryTimestamp{get{return worker.EntryTimestamp;}}
 public long WriterExitTimestamp{get{return worker.WriterExitTimestamp;}}
 public string Run(){return IsProcessBacked?RunProcess(1000):control.RunFixedTransport(request,worker);}
 public string RunProcess(int cleanupMs){
  if(!IsProcessBacked || cleanupMs<1 || cleanupMs>5000)throw new ArgumentException("PROCESS_ADAPTER_INVALID");
  if(Interlocked.CompareExchange(ref processLane,this,null)!=null)return "RESOURCE_UNRESOLVED";
  if(!worker.TryOwnProcessAttempt()){
   Interlocked.CompareExchange(ref processLane,null,this);
   return "ATTEMPT_REPLAY";
  }
  Volatile.Write(ref processStarted,1);
  cleanup="RESOURCE_RETAINED";
  string decision=control.RunFixedProcessTransport(request,worker);
  lock(cleanupGate){mayReconcile=true;}
  StartReconciliation(cleanupMs);
  return decision;
 }
 public bool StartReconciliation(int cleanupMs){
  if(!IsProcessBacked || cleanupMs<1 || cleanupMs>5000)return false;
  lock(cleanupGate){
   if(!mayReconcile || cleanup!="RESOURCE_RETAINED")return false;
   cleanup="IN_PROGRESS";
   try{
    var thread=new Thread(()=>Reconcile(cleanupMs)){IsBackground=true};
    thread.Start();
    return true;
   }catch{cleanup="FAILED";return false;}
  }
 }
 void Reconcile(int cleanupMs){
  var watch=System.Diagnostics.Stopwatch.StartNew();
  string outcome="RESOURCE_RETAINED";
  try{
   if(!control.WaitForFixedProcessWorker(worker,cleanupMs) || !worker.ProcessLifecycle.Reconcile(watch,cleanupMs)){
    return;
   }
   control.ReleaseFixedProcessWorker(worker);
   Interlocked.Exchange(ref reconciliationTimestamp,System.Diagnostics.Stopwatch.GetTimestamp());
   Interlocked.CompareExchange(ref processLane,null,this);
   outcome="CONFIRMED";
  }catch{outcome="FAILED";}
  finally{
   if(outcome!="CONFIRMED")Interlocked.Exchange(ref reconciliationTimestamp,System.Diagnostics.Stopwatch.GetTimestamp());
   cleanup=outcome;
  }
 }
}
