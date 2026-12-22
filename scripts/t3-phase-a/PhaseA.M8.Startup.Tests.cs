using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.AccessControl;
using System.Collections.Generic;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16B;

// Diagnostic only; all acquired resources use the original CP-05/M8 owner.
public static class M8StartupTests {
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool LogonUserW(string name,string domain,IntPtr password,int type,int provider,out SafeFileHandle token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool ImpersonateLoggedOnUser(SafeFileHandle token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool RevertToSelf();
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("kernel32.dll")]static extern uint GetCurrentProcessId();
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool ProcessIdToSessionId(uint pid,out uint session);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(SafeFileHandle token,int kind,byte[] data,uint length,out uint needed);
 [DllImport("advapi32.dll",SetLastError=true,EntryPoint="GetTokenInformation")]static extern bool GetTokenInformationRaw(SafeFileHandle token,int kind,IntPtr data,uint length,out uint needed);
 [StructLayout(LayoutKind.Sequential)]struct Luid {internal uint Low;internal int High;}
 [StructLayout(LayoutKind.Sequential)]struct LsaString {internal ushort Length,MaximumLength;internal IntPtr Buffer;}
 [StructLayout(LayoutKind.Sequential)]struct LogonData {internal uint Size;internal Luid Id;internal LsaString User,Domain,Package;internal uint Type,Session;internal IntPtr Sid;}
 [DllImport("secur32.dll")]static extern uint LsaGetLogonSessionData(ref Luid id,out IntPtr data);
 [DllImport("secur32.dll")]static extern uint LsaFreeReturnBuffer(IntPtr data);
 [DllImport("kernel32.dll",SetLastError=true)]static extern uint GetProcessId(IntPtr process);
 [DllImport("kernel32.dll",SetLastError=true)]static extern uint GetThreadId(IntPtr thread);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetProcessTimes(IntPtr process,out long creation,out long exit,out long kernel,out long user);
 [DllImport("ntdll.dll")]static extern int NtQueryInformationProcess(IntPtr process,int kind,byte[] bytes,int length,out int returned);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool ReadProcessMemory(IntPtr process,IntPtr address,byte[] bytes,IntPtr size,out IntPtr read);
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr GetProcessWindowStation();
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr GetThreadDesktop(uint thread);
 [DllImport("user32.dll",SetLastError=true)]static extern bool GetUserObjectSecurity(IntPtr handle,ref uint kind,byte[] bytes,uint size,out uint needed);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool GetUserObjectInformationW(IntPtr handle,int kind,byte[] bytes,uint size,out uint needed);
 [StructLayout(LayoutKind.Sequential)]struct Mapping {internal uint Read,Write,Execute,All;}
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool AccessCheck(byte[] descriptor,SafeFileHandle token,uint requested,ref Mapping mapping,byte[] privileges,ref uint size,out uint granted,out bool allowed);
 static void Need(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
 public static uint RuntimeSession(){uint session;Need(ProcessIdToSessionId(GetCurrentProcessId(),out session),"STARTUP_RUNTIME_SESSION_UNVERIFIED");return session;}
 static object Field(object obj,string name){return obj.GetType().GetField(name,Hidden).GetValue(obj);}
 static uint Session(SafeFileHandle token){uint needed;var data=new byte[4];Need(GetTokenInformation(token,12,data,4,out needed)&&needed==4,"STARTUP_TOKEN_SESSION_UNVERIFIED");return BitConverter.ToUInt32(data,0);}
 static string Integrity(SafeFileHandle token){uint needed;GetTokenInformationRaw(token,25,IntPtr.Zero,0,out needed);Need(needed>=IntPtr.Size&&needed<=1024,"STARTUP_INTEGRITY_BOUND");IntPtr data=Marshal.AllocHGlobal((int)needed);try{uint actual;Need(GetTokenInformationRaw(token,25,data,needed,out actual),"STARTUP_INTEGRITY_UNVERIFIED");return new System.Security.Principal.SecurityIdentifier(Marshal.ReadIntPtr(data)).Value;}finally{Marshal.FreeHGlobal(data);}}
 static long NetworkAuthentication(SafeFileHandle token,string actorSid,StringBuilder evidence,ref bool closed,out string proof){
  uint needed;var stats=new byte[56];Need(GetTokenInformation(token,10,stats,56,out needed)&&needed==56,"STARTUP_AUTHENTICATION_UNVERIFIED");
  Need(BitConverter.ToUInt32(stats,24)==2,"STARTUP_NETWORK_SOURCE_NOT_IMPERSONATION_TOKEN");
  var id=new Luid{Low=BitConverter.ToUInt32(stats,8),High=BitConverter.ToInt32(stats,12)};IntPtr data;uint status=LsaGetLogonSessionData(ref id,out data);
  Need(status==0&&data!=IntPtr.Zero,"STARTUP_LOGON_SESSION_UNAVAILABLE_"+status.ToString("x8"));
  try{
   Need(unchecked((uint)Marshal.ReadInt32(data))>=(uint)Marshal.SizeOf(typeof(LogonData)),"STARTUP_LOGON_DATA_BOUND");
   var session=(LogonData)Marshal.PtrToStructure(data,typeof(LogonData));
   Need(session.Type==3&&session.Id.Low==id.Low&&session.Id.High==id.High&&session.Sid!=IntPtr.Zero&&new System.Security.Principal.SecurityIdentifier(session.Sid).Value==actorSid,"STARTUP_NETWORK_SESSION_SUBSTITUTED");
  }finally{uint released=LsaFreeReturnBuffer(data);if(released!=0)closed=false;evidence.AppendLine("lsaReleaseStatus="+released.ToString("x8")+" retainedBuffer="+(released==0?"NONE":data.ToInt64().ToString("x")));Need(released==0,"STARTUP_LOGON_BUFFER_RELEASE_UNCONFIRMED");}
  proof="logonType=3 sourceTokenType=2 actorSidVerified=True authenticationIdVerified=True lsaBufferFreed=True";
  evidence.AppendLine(proof+" authenticationId="+BitConverter.ToInt64(stats,8).ToString("x16"));
  return BitConverter.ToInt64(stats,8);
 }
 static byte[] Read(IntPtr process,long address,int size){Need(address>0&&size>0&&size<=4096,"REMOTE_READ_BOUND");var bytes=new byte[size];IntPtr count;Need(ReadProcessMemory(process,new IntPtr(address),bytes,new IntPtr(size),out count)&&count.ToInt64()==size,"ORIGINAL_PROCESS_MEMORY_UNAVAILABLE");return bytes;}
 static string Unicode(IntPtr process,byte[] parameters,int offset){int size=BitConverter.ToUInt16(parameters,offset);Need(size<=2048&&(size&1)==0,"REMOTE_STRING_BOUND");return size==0?"":Encoding.Unicode.GetString(Read(process,BitConverter.ToInt64(parameters,offset+8),size));}
 static string EnvironmentBlock(IntPtr process,long address){var text=new StringBuilder();for(int i=0;i<4096;i+=2){var pair=Read(process,address+i,2);char c=(char)BitConverter.ToUInt16(pair,0);if(c=='\0'&&text.Length>0&&text[text.Length-1]=='\0')return text.ToString().Replace("\0","|");text.Append(c);}throw new InvalidOperationException("REMOTE_ENVIRONMENT_BOUND");}
 static string ProcessSnapshot(IntPtr process,IntPtr thread){
  Need(IntPtr.Size==8,"DIAGNOSTIC_X64_REQUIRED");int size;var wow=new byte[8];Need(NtQueryInformationProcess(process,26,wow,8,out size)==0&&BitConverter.ToInt64(wow,0)==0,"DIAGNOSTIC_WOW64_UNSUPPORTED");
  var basic=new byte[48];Need(NtQueryInformationProcess(process,0,basic,basic.Length,out size)==0,"ORIGINAL_PEB_UNAVAILABLE");
  var peb=Read(process,BitConverter.ToInt64(basic,8),40);var p=Read(process,BitConverter.ToInt64(peb,32),240);
  Need(BitConverter.ToUInt32(p,4)>=240,"PROCESS_PARAMETERS_UNVERIFIED");long created,exited,kernel,user;Need(GetProcessTimes(process,out created,out exited,out kernel,out user),"ORIGINAL_CREATION_TIME_UNAVAILABLE");
  return "pid="+GetProcessId(process)+" createdFILETIME="+created+" thread="+GetThreadId(thread)+" cwd="+Unicode(process,p,56)+" image="+Unicode(process,p,96)+" command="+Unicode(process,p,112)+" configuredDesktop="+Unicode(process,p,192)+" environment="+EnvironmentBlock(process,BitConverter.ToInt64(p,128));
 }
 static string UserObject(string label,IntPtr handle,SafeFileHandle policy,bool station){
  if(handle==IntPtr.Zero)return label+" unavailable Win32="+Marshal.GetLastWin32Error();
  uint needed;var name=new byte[1024];if(!GetUserObjectInformationW(handle,2,name,(uint)name.Length,out needed))return label+" name unavailable Win32="+Marshal.GetLastWin32Error();
  string result=label+" name="+Encoding.Unicode.GetString(name,0,(int)needed).TrimEnd('\0');
  var flags=new byte[12];if(GetUserObjectInformationW(handle,1,flags,12,out needed))result+=" flags="+BitConverter.ToUInt32(flags,8).ToString("x8");
  uint kind=7;GetUserObjectSecurity(handle,ref kind,null,0,out needed);if(needed<20||needed>4096)return result+" descriptor unavailable Win32="+Marshal.GetLastWin32Error();
  var sd=new byte[needed];if(!GetUserObjectSecurity(handle,ref kind,sd,needed,out needed))return result+" descriptor unavailable Win32="+Marshal.GetLastWin32Error();
  result+=" sddl="+new RawSecurityDescriptor(sd,0).GetSddlForm(AccessControlSections.All);
  var map=station?new Mapping{Read=0x20303,Write=0x2001c,Execute=0x20060,All=0xf037f}:new Mapping{Read=0x20041,Write=0x200be,Execute=0x20100,All=0xf01ff};
  foreach(uint requested in station?new uint[]{0x123,0xf037f}:new uint[]{0x81,0xf01ff}){
   uint length=1024,granted;bool allowed;var privilege=new byte[length];bool native=AccessCheck(sd,policy,requested,ref map,privilege,ref length,out granted,out allowed);
   result+=" AccessCheck(requested="+requested.ToString("x")+",native="+native+",granted="+granted.ToString("x")+",allowed="+allowed+",error="+(native?0:Marshal.GetLastWin32Error())+")";
  }return result;
 }
 sealed class Probe {internal string Name,Image;internal M1OfflineScope Scope;internal M1Request Request;internal PhaseAIndependentControl Manager;internal PhaseAIndependentControl.M8Preparation Preparation;internal StringBuilder Log=new StringBuilder();internal bool CleanupAttempted,CleanupComplete,EvidenceComplete;}
 static bool ReconcileProbe(Probe p){
  if(p.CleanupAttempted)return p.CleanupComplete;p.CleanupAttempted=true;
  try{p.CleanupComplete=p.Manager.ReconcileM8Preparation(p.Preparation,5000);p.Log.AppendLine("reconciled="+p.CleanupComplete+" logicalBytes="+p.Preparation.ReadAccounting().PoolBytes+" job="+p.Preparation.JobActiveBeforeTermination+"->"+p.Preparation.JobActiveWithTerminatedProcessHandles+"->"+p.Preparation.JobActiveAfterProcessHandleRelease);p.Log.AppendLine(p.Preparation.DisposableDesktopEvidence);
  }catch(Exception failure){p.CleanupComplete=false;p.Log.AppendLine("cleanupUnverified="+failure.GetType().Name);}
  if(p.Preparation.PendingIoCompleted&&p.Preparation.ExecutionPipes!=null){
   var pipes=p.Preparation.ExecutionPipes;p.EvidenceComplete=!pipes.Overflow&&!pipes.ReadFailed;
   p.Log.AppendLine("pipeOverflow="+pipes.Overflow+" pipeReadFailed="+pipes.ReadFailed);
   // Retain bounded adverse prefixes; diagnostic capture is not response acceptance.
   try{p.Log.AppendLine("stdout="+pipes.StdoutText());}catch(Exception e){p.EvidenceComplete=false;p.Log.AppendLine("stdoutUnverified="+e.GetType().Name);}
   try{p.Log.AppendLine("stderr="+pipes.StderrText());}catch(Exception e){p.EvidenceComplete=false;p.Log.AppendLine("stderrUnverified="+e.GetType().Name);}
  }
  return p.CleanupComplete;
 }
 public static bool Run(byte[] profile,string scripts,SecureString password,string actorSid,string runtimeSid,string evidence,Action<string,string,string> seal,bool dedicatedDesktop){
  Need(dedicatedDesktop,"NETWORK_ONLY_QUALIFICATION_RETIRED");
  SafeFileHandle caller=null;IntPtr secret=IntPtr.Zero;bool impersonating=false,closed=true,restoreAttempted=false,authEntered=false,authReturned=false,authCreated=false;var probes=new List<Probe>();var authenticationEvidence=new StringBuilder();
  try{
   M8LocalFixtureTests.RequireActualRuntimePrimary(runtimeSid,true);secret=Marshal.SecureStringToGlobalAllocUnicode(password);
   authEntered=true;authCreated=LogonUserW("EM8CP06Broker",".",secret,3,0,out caller);authReturned=true;Need(authCreated,"STARTUP_ACTOR_LOGON_FAILED_"+Marshal.GetLastWin32Error());Need(M8FixtureMetadata.TokenSid(caller)==actorSid,"STARTUP_ACTOR_SUBSTITUTED");
   string authenticationProof;long originalAuthentication;
   // LSA session queries run as their genuine owner, never with administrator
   // or Runtime authority substituted for the actor's authentication session.
   impersonating=true;restoreAttempted=false;Need(ImpersonateLoggedOnUser(caller),"STARTUP_AUTHENTICATION_CONTEXT_FAILED");
   try{originalAuthentication=NetworkAuthentication(caller,actorSid,authenticationEvidence,ref closed,out authenticationProof);}finally{restoreAttempted=true;bool restored=RevertToSelf();impersonating=!restored;Need(restored,"STARTUP_AUTHENTICATION_CONTEXT_RESTORE_FAILED");}
   // Complete trusted sealing before creating either independent deadline.
   foreach(string name in new[]{"Native","Managed","Worker"}){
    var probe=new Probe{Name=name,Scope=M1OfflineScope.Create()};probes.Add(probe);
    probe.Image=Path.Combine(probe.Scope.DirectoryPath,"PhaseA.M8.DisposableVerifier.exe");File.Copy(Path.Combine(scripts,"PhaseA.M8.Startup."+name+".exe"),probe.Image);File.WriteAllBytes(probe.Scope.ProfilePath,profile);seal(probe.Scope.ProfilePath,null,null);
   }
   foreach(var p in probes){
    p.Log.AppendLine(authenticationProof);
    p.Request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_CONTROL_PERMISSIVE,60000);p.Manager=new PhaseAIndependentControl(60000);
    impersonating=true;restoreAttempted=false;Need(ImpersonateLoggedOnUser(caller),"STARTUP_CALLER_ASSIGNMENT_FAILED");string status;
    try{status=p.Manager.PrepareM8Offline(p.Request,p.Scope,out p.Preparation);}finally{restoreAttempted=true;bool restored=RevertToSelf();impersonating=!restored;Need(restored,"STARTUP_CALLER_RESTORE_FAILED");}
    Need(status=="BOOTSTRAP_PARSED_UNVERIFIED","STARTUP_PREPARATION_"+status);
    Need(p.Manager.RetainM8OfflineLaunchToken(p.Preparation,p.Request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","STARTUP_ORIGINAL_TOKEN_MISSING");Need(p.Manager.AcquireM8OfflineJobPipes(p.Preparation,p.Request)=="JOB_PIPES_RETAINED_DISPOSABLE","STARTUP_JOB_PIPE_MISSING");
    var intended=(SafeFileHandle)Field(p.Preparation,"launchToken");uint runtimeSession;Need(ProcessIdToSessionId(GetCurrentProcessId(),out runtimeSession),"STARTUP_RUNTIME_SESSION_UNVERIFIED");
    p.Log.AppendLine("callerTokenSession="+Session(caller)+" launchTokenSession="+Session(intended)+" runtimeSession="+runtimeSession+" launchIntegrity="+Integrity(intended));
    Need(Session(intended)==runtimeSession&&Integrity(intended)=="S-1-16-8192","STARTUP_TARGET_SESSION_OR_INTEGRITY_MISMATCH");
    Need(p.Manager.AttachM8DisposableDesktop(p.Preparation,p.Request,"EM8CP06Broker",runtimeSid)=="DESKTOP_RETAINED_DISPOSABLE","STARTUP_ORIGINAL_DESKTOP_ATTACHMENT_FAILED");
    M8LocalFixtureTests.RequireActualRuntimePrimary(runtimeSid,true);status=p.Manager.AcquireM8DisposableVerifier(p.Preparation,p.Request,p.Image);Need(status=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE","STARTUP_PROCESS_"+status);
    Need(p.Manager.AcquireM8OfflineChildToken(p.Preparation,p.Request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","STARTUP_CHILD_TOKEN_MISSING");
    string protection=p.Manager.CheckM8AcquisitionProtection(p.Preparation,p.Request);Need(protection=="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED","STARTUP_PROTECTION_"+protection);
    var childToken=(SafeFileHandle)Field(p.Preparation,"childPrimaryToken");Need(Session(childToken)==runtimeSession&&Integrity(childToken)=="S-1-16-8192","STARTUP_ACTUAL_SESSION_OR_INTEGRITY_MISMATCH");
    Need(p.Preparation.ChildAuthenticationId==originalAuthentication,"STARTUP_ACTUAL_AUTHENTICATION_SUBSTITUTED");p.Log.AppendLine("actualAuthenticationMatchesOriginal=True");
    typeof(M8ProtectedClosureTests).GetMethod("Token",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{p.Log,"intended",intended});
    typeof(M8ProtectedClosureTests).GetMethod("Token",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{p.Log,"actual",childToken});
    p.Log.AppendLine("kind="+p.Name+" createApi=CreateProcessAsUserW success=true protection="+protection+" launchToken="+p.Preparation.LaunchPrimaryTokenId.ToString("x16")+" actualToken="+p.Preparation.ChildPrimaryTokenId.ToString("x16")+" authenticationId="+p.Preparation.ChildAuthenticationId.ToString("x16")+" sid="+actorSid);
    p.Preparation.ExecutionProcess.UseOriginalAcquisitionHandles((process,thread)=>p.Log.AppendLine(ProcessSnapshot(process,thread)));
    lock(Field(p.Preparation,"resourceGate")){
    var policy=(SafeFileHandle)Field(Field(p.Preparation,"launchPolicyToken"),"Token");
    p.Log.AppendLine(UserObject("runtimeWindowStation",GetProcessWindowStation(),policy,true));
    p.Log.AppendLine(UserObject("runtimeDesktop",GetThreadDesktop(GetCurrentThreadId()),policy,false));
    p.Log.AppendLine(UserObject("childPrimaryDesktop",GetThreadDesktop(p.Preparation.ExecutionProcess.OriginalThreadId()),policy,false));
    }
    p.Manager.CopyM8DisposableVerifierReferences(p.Preparation,p.Request);p.Preparation.ExecutionPipes.StartReaders();p.Manager.ResumeM8DisposableVerifier(p.Preparation,p.Request);
    while(p.Preparation.ExecutionCurrent()&&!p.Preparation.ExecutionProcess.Wait(10)){}
    bool exited=p.Preparation.ExecutionProcess.Wait(0);uint code=exited?unchecked((uint)p.Preparation.ExecutionProcess.ExitCode()):0xffffffff;p.Log.AppendLine("processExitObserved="+exited+" exit="+(exited?code.ToString("x8"):"UNOBSERVED")+" deadlineCurrent="+p.Preparation.ExecutionCurrent());
    Need(exited,"STARTUP_PROBE_DEADLINE_EXPIRED");
    Need(ReconcileProbe(p),"STARTUP_PROBE_NATIVE_CLEANUP_UNCONFIRMED");
    Need(p.EvidenceComplete,"STARTUP_PROBE_DIAGNOSTIC_OVERFLOW_OR_READ_FAILURE");
    if(p.Name=="Native")Need(code==0&&p.Log.ToString().ToLowerInvariant().Contains("\\em8cp06broker"),"STARTUP_NATIVE_INITIALIZATION_FAILED_"+code.ToString("x8"));
    if(p.Name=="Managed"){string text=p.Log.ToString();Need(code==37&&text.Contains("M8_MANAGED_ENTRY")&&text.Contains("M8_MANAGED_COMPLETE")&&text.Contains("windowStation=EM8CP06-e2609d77f8c14949b591fe4018951e86-Broker desktop=ProtectedWorker")&&text.Contains("windowStationFlags=00000000"),"STARTUP_CLR_INITIALIZATION_FAILED_"+code.ToString("x8"));}
    if(p.Name=="Worker")Need(code==4&&p.Log.ToString().Contains("calls=0")&&p.Log.ToString().Contains("FileNotFoundException"),"STARTUP_FIXED_WORKER_MANAGED_REJECTION_UNVERIFIED_"+code.ToString("x8"));
   }
  }finally{
   try{
    if(impersonating){if(restoreAttempted)closed=false;else{restoreAttempted=true;try{closed&=RevertToSelf();}catch{closed=false;}}}
    if(secret!=IntPtr.Zero)Marshal.ZeroFreeGlobalAllocUnicode(secret);
    foreach(var p in probes){
     if(p.Preparation!=null){
      // Independent owners must still reconcile if another owner's evidence
      // read, publication or cleanup fails. Publication is not cleanup proof.
      closed&=ReconcileProbe(p);
     }
     try{File.WriteAllText(Path.Combine(evidence,"startup-"+p.Name+".log"),p.Log.ToString());}catch{closed=false;}
    }
   }finally{
    try{if(caller!=null&&!caller.IsInvalid){try{closed&=M1AuthorityLease.CloseM8Native(caller.DangerousGetHandle());}finally{caller.SetHandleAsInvalid();}}
     else if(authEntered&&(!authReturned||authCreated))closed=false;
    }catch{closed=false;}
    // Never mask the original acquisition failure with an output-file failure.
    try{File.WriteAllText(Path.Combine(evidence,"startup-authentication.log"),authenticationEvidence.ToString());}catch{closed=false;}
    try{File.WriteAllText(Path.Combine(evidence,"startup-cleanup.txt"),"allCheckedClosed="+closed+" allStartupEvidenceVerified="+probes.TrueForAll(p=>p.Preparation!=null&&p.CleanupComplete&&p.EvidenceComplete)+" noOperationCoreInMinimalProbes=true noProductionAuthority=true");}catch{closed=false;}
   }
  }return closed;
 }
}
