using System;
using System.IO;
using System.Text;
using System.Security;
using System.Security.Cryptography;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16A;
using EtherMemories.PhaseA.R16C3B;
// Test-only original-caller authentication. Windows authenticates the fresh
// local account; the existing M8 owner acquires all launch/child resources.
public static class M8LocalFixtureTests {
 // Read the held old/new publication snapshot without denying atomic replacement.
 // This is fixture-control I/O, not a parsed profile or an authority issuer.
 public static string ReadSharedSealResult(string path,Action whileOpen=null){
  var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
  var handle=input.SafeFileHandle;bool held=false,attempted=false,confirmed=false;
  try{
   handle.DangerousAddRef(ref held);long length=input.Length;
   Need(length>0&&length<=8192,"SEAL_RESULT_BOUND");
   if(whileOpen!=null)whileOpen();
   var bytes=new byte[(int)length];int position=0;
   while(position<bytes.Length){int read=input.Read(bytes,position,bytes.Length-position);Need(read>0,"SEAL_RESULT_INCOMPLETE");position+=read;}
   Need(input.ReadByte()==-1,"SEAL_RESULT_BOUND");return new UTF8Encoding(false,true).GetString(bytes).TrimStart('\ufeff');
  }finally{
   bool closed=false;try{closed=CloseRuntimeProbeOnce(handle,ref attempted,ref confirmed,M1AuthorityLease.CloseM8Native);}
   finally{if(held)handle.DangerousRelease();input.Dispose();}
   Need(closed,"SEAL_RESULT_READER_CLOSE_UNCONFIRMED");
  }
 }
 public static bool CloseCompilerProcess(System.Diagnostics.Process process){
  Need(process.WaitForExit(0),"COMPILER_EXIT_UNCONFIRMED");
  var handle=process.SafeHandle;bool held=false;
  try{handle.DangerousAddRef(ref held);return !handle.IsClosed&&!handle.IsInvalid&&M1AuthorityLease.CloseM8Native(handle.DangerousGetHandle());}
  finally{handle.SetHandleAsInvalid();if(held)handle.DangerousRelease();process.Dispose();}
 }
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool LogonUserW(string name,string domain,IntPtr password,int type,int provider,out SafeFileHandle token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool ImpersonateLoggedOnUser(SafeFileHandle token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool RevertToSelf();
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool DuplicateToken(SafeFileHandle source,int level,out SafeFileHandle duplicate);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenThreadToken(IntPtr thread,uint access,bool self,out SafeFileHandle token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out SafeFileHandle token);
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetHandleInformation(SafeFileHandle token,out uint flags);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(SafeFileHandle token,int cls,byte[] buffer,uint size,out uint needed);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool LookupPrivilegeValue(string host,string name,out long luid);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool AdjustTokenPrivileges(SafeFileHandle token,bool disable,byte[] state,uint length,byte[] previous,out uint needed);
 static object Field(object value,string name){return value.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(value);}
 static void Need(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
 static bool CloseRuntimeProbeOnce(SafeFileHandle token,ref bool attempted,ref bool confirmed,Func<IntPtr,bool> nativeClose){
  if(attempted)return confirmed;attempted=true;
  if(token==null||token.IsInvalid||token.IsClosed)return false;
  try{confirmed=nativeClose(token.DangerousGetHandle());return confirmed;}finally{token.SetHandleAsInvalid();}
 }
 public static void RuntimeCloseRegression(){
  SafeFileHandle token=null;Need(OpenProcessToken(GetCurrentProcess(),8,out token),"RUNTIME_CLOSE_QUERY_FAILED");int calls=0;bool attempted=false,confirmed=false;
  Func<IntPtr,bool> close=handle=>{calls++;return M1AuthorityLease.CloseM8Native(handle);};
  Need(CloseRuntimeProbeOnce(token,ref attempted,ref confirmed,close)&&CloseRuntimeProbeOnce(token,ref attempted,ref confirmed,close)&&calls==1,"CONFIRMED_RUNTIME_QUERY_CLOSE_REPEATED");
  // Modeled failure only: this numeric value is never passed to a native API
  // and is not used as token identity or authorization evidence.
  var modeled=new SafeFileHandle(new IntPtr(1),false);attempted=false;confirmed=false;calls=0;
  Func<IntPtr,bool> reject=handle=>{calls++;return false;};
  Need(!CloseRuntimeProbeOnce(modeled,ref attempted,ref confirmed,reject)&&!CloseRuntimeProbeOnce(modeled,ref attempted,ref confirmed,reject)&&calls==1,"UNCERTAIN_RUNTIME_QUERY_CLOSE_RETRIED");
  Console.WriteLine("PASS actual query handle closed exactly once; modeled failed-close retained without retry");
 }
 static void RuntimePrivileges(SafeFileHandle token,string expectedSid,bool requireEnabled=false){
  Need(M8FixtureMetadata.TokenSid(token)==expectedSid,"RUNTIME_EFFECTIVE_IDENTITY_SUBSTITUTED");
  byte[] buffer=new byte[4096];uint actual;Need(GetTokenInformation(token,3,buffer,(uint)buffer.Length,out actual)&&actual>=4&&actual<=buffer.Length,"RUNTIME_PRIVILEGES_UNVERIFIED");
  uint count=BitConverter.ToUInt32(buffer,0);Need(count<=(actual-4)/12,"RUNTIME_PRIVILEGES_BOUND");
  foreach(string name in new[]{"SeAssignPrimaryTokenPrivilege","SeIncreaseQuotaPrivilege"}){long luid;Need(LookupPrivilegeValue(null,name,out luid),"RUNTIME_PRIVILEGE_NAME_UNVERIFIED");bool found=false;for(int i=0;i<count;i++)if(BitConverter.ToInt64(buffer,4+i*12)==luid)found=!requireEnabled||(BitConverter.ToUInt32(buffer,12+i*12)&2)!=0;Need(found,"RUNTIME_REQUIRED_PRIVILEGE_ABSENT_"+name);}
 }
 public sealed class RuntimeCallerScope:IDisposable {
  SafeFileHandle token;readonly byte[] previous=new byte[28];bool entered,returned,restoreNeeded,disposed,closeAttempted,closeConfirmed,cleanupConfirmed;
  internal RuntimeCallerScope(string expectedSid){
   RequireActualRuntimePrimary(expectedSid);
   Need(OpenProcessToken(GetCurrentProcess(),0x28,out token),"RUNTIME_PRIMARY_ADJUST_HANDLE_UNAVAILABLE");
   try{
    RuntimePrivileges(token,expectedSid);byte[] state=new byte[28];Buffer.BlockCopy(BitConverter.GetBytes(2),0,state,0,4);
    string[] names={"SeAssignPrimaryTokenPrivilege","SeIncreaseQuotaPrivilege"};
    for(int i=0;i<2;i++){long luid;Need(LookupPrivilegeValue(null,names[i],out luid),"RUNTIME_PRIVILEGE_NAME_UNVERIFIED");Buffer.BlockCopy(BitConverter.GetBytes(luid),0,state,4+i*12,8);Buffer.BlockCopy(BitConverter.GetBytes(2),0,state,12+i*12,4);}
    uint needed;entered=true;bool changed=AdjustTokenPrivileges(token,false,state,28,previous,out needed);int error=Marshal.GetLastWin32Error();returned=true;restoreNeeded=changed&&BitConverter.ToUInt32(previous,0)>0;
    Need(changed&&error==0&&needed<=28&&BitConverter.ToUInt32(previous,0)<=2,"RUNTIME_PRIVILEGE_ENABLE_UNVERIFIED");RuntimePrivileges(token,expectedSid,true);
   }catch{Dispose();throw;}
  }
  public void Dispose(){
   if(disposed){Need(cleanupConfirmed,"RUNTIME_PREVIOUS_CLEANUP_UNCERTAIN");return;}disposed=true;bool restored=!entered||returned;
   try{if(restoreNeeded){uint needed;var ignored=new byte[28];restored=AdjustTokenPrivileges(token,false,previous,28,ignored,out needed)&&Marshal.GetLastWin32Error()==0;}}
   finally{bool closed=CloseRuntimeProbeOnce(token,ref closeAttempted,ref closeConfirmed,M1AuthorityLease.CloseM8Native);cleanupConfirmed=restored&&closed;Need(cleanupConfirmed,"RUNTIME_PRIVILEGE_RESTORE_OR_CLOSE_UNCERTAIN");}
  }
 }
 public static RuntimeCallerScope BeginRuntimeCaller(string expectedSid){return new RuntimeCallerScope(expectedSid);}
 public static string RequireActualRuntimePrimary(string expectedSid,bool requireEnabled=false){
  SafeFileHandle primary=null,thread=null;bool primaryAttempted=false,primaryConfirmed=false,threadAttempted=false,threadConfirmed=false;
  try{
   Need(OpenProcessToken(GetCurrentProcess(),8,out primary),"ACTUAL_RUNTIME_PRIMARY_QUERY_FAILED");
   RuntimePrivileges(primary,expectedSid,requireEnabled);byte[] statistics=M8FixtureMetadata.TokenStatistics(primary);Need(BitConverter.ToInt32(statistics,24)==1,"RUNTIME_PROCESS_PRIMARY_TYPE_UNVERIFIED");
   bool hasThread=OpenThreadToken(GetCurrentThread(),8,true,out thread);int error=Marshal.GetLastWin32Error();
   Need(!hasThread&&error==1008,"RUNTIME_FACTORY_THREAD_IMPERSONATION_REJECTED");
   return "actualProcessPrimarySid="+M8FixtureMetadata.TokenSid(primary)+" authenticationId="+BitConverter.ToInt64(statistics,8).ToString("x16")+" threadToken=ERROR_NO_TOKEN";
  }finally{
   bool closed=true;
   if(thread!=null&&!thread.IsInvalid)closed=CloseRuntimeProbeOnce(thread,ref threadAttempted,ref threadConfirmed,M1AuthorityLease.CloseM8Native)&&closed;
   if(primary!=null&&!primary.IsInvalid)closed=CloseRuntimeProbeOnce(primary,ref primaryAttempted,ref primaryConfirmed,M1AuthorityLease.CloseM8Native)&&closed;
   Need(closed,"ACTUAL_PRIMARY_QUERY_CLOSE_UNCERTAIN");
  }
 }
 public static void RuntimePrimaryGuardRegression(){
  bool rejected=false;try{RequireActualRuntimePrimary("S-1-5-18");}catch(InvalidOperationException error){rejected=error.Message=="RUNTIME_EFFECTIVE_IDENTITY_SUBSTITUTED";}
  Need(rejected,"FOREIGN_PROCESS_PRIMARY_ALLOWED_NATIVE_FACTORY");Console.WriteLine("PASS actual process-primary identity rejects foreign Runtime binding before any factory call");
 }
 public static void VerifyLegacyFilePolicy(byte[] descriptor,bool control){
  SafeFileHandle source=null,token=null;bool attempted=false,confirmed=false,sourceAttempted=false,sourceConfirmed=false;try{Need(OpenProcessToken(GetCurrentProcess(),0xa,out source),"POLICY_ACTUAL_TOKEN_QUERY_FAILED");Need(DuplicateToken(source,2,out token),"POLICY_ACTUAL_IMPERSONATION_DUPLICATE_FAILED");
   foreach(uint right in new uint[]{1,2,4,0x10000})Need(WindowsAccess.CheckAnyHeld(descriptor,token.DangerousGetHandle(),right)==control,"LEGACY_FILE_PERMISSION_MISMATCH_"+right.ToString("x"));
   foreach(uint right in new uint[]{0x20000,0x80})Need(WindowsAccess.CheckAnyHeld(descriptor,token.DangerousGetHandle(),right),"LEGACY_METADATA_NOT_GRANTED");
   foreach(uint right in new uint[]{0x40000,0x80000})Need(!WindowsAccess.CheckAnyHeld(descriptor,token.DangerousGetHandle(),right),"LEGACY_OWNER_OR_DACL_MUTATION_GRANTED");
  }finally{bool closed=token==null||token.IsInvalid||CloseRuntimeProbeOnce(token,ref attempted,ref confirmed,M1AuthorityLease.CloseM8Native);closed=(source==null||source.IsInvalid||CloseRuntimeProbeOnce(source,ref sourceAttempted,ref sourceConfirmed,M1AuthorityLease.CloseM8Native))&&closed;Need(closed,"POLICY_TOKEN_CLOSE_UNCERTAIN");}
 }
 static ReceiptValue Replace(ReceiptValue value,string name,ReceiptValue replacement){var indices=Enumerable.Range(0,value.Count).ToArray();return ReceiptValue.Object(indices.Select(value.Name).ToArray(),indices.Select(i=>value.Name(i)==name?replacement:value.Get(i)).ToArray());}
 static byte[] FixtureProfile(byte[] profile,FixedOperationCore core,string runtimeSid,string brokerSid,string legacySid){
  var bind=typeof(M8FixtureIntegrationTests).GetMethod("BindFixtureProfile",BindingFlags.Static|BindingFlags.NonPublic);
  var bytes=(byte[])bind.Invoke(null,new object[]{profile,core});int nodes;var value=ReceiptCanonicalJson.DecodeOwned(bytes,out nodes);var principals=value.Get("principals");
  principals=Replace(principals,"provisioner",ReceiptValue.String(runtimeSid));principals=Replace(principals,"brokerActor",ReceiptValue.String(brokerSid));principals=Replace(principals,"legacyActor",ReceiptValue.String(legacySid));
  return ReceiptCanonicalJson.Encode(Replace(value,"principals",principals));
 }
 static void ArchiveClaim(M1OfflineScope scope,string evidence,string name){
  if(scope==null)return;string target=Path.Combine(evidence,"retained-offline-claims",name);Directory.CreateDirectory(target);var record=new StringBuilder();
  foreach(string path in Directory.GetFiles(scope.DirectoryPath,"*",SearchOption.AllDirectories)){
   Need((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"CLAIM_ARCHIVE_REPARSE_REJECTED");string relative=path.Substring(scope.DirectoryPath.Length+1);byte[] bytes=File.ReadAllBytes(path);Need(bytes.Length<=1048576,"CLAIM_ARCHIVE_BOUND");var stamp=M1Native.Inspect(path,false);string destination=Path.Combine(target,relative);Directory.CreateDirectory(Path.GetDirectoryName(destination));File.WriteAllBytes(destination,bytes);
   record.AppendLine(path+"|"+stamp.Volume+"|"+stamp.Index+"|"+M8FixtureMetadata.Digest(bytes)+"|"+stamp.Security);
  }
  File.WriteAllText(Path.Combine(target,"original-object-identities.txt"),record.ToString());
 }
 public static void RunProtectedMatrix(byte[] profile,string image,CngKey signer,RSAParameters pin,string runtimeSid,string brokerSid,string legacySid,SecureString brokerPassword,SecureString legacyPassword,string evidence,Action<string,string,string> seal,bool useDesktop=false){
  string matrixLog=Path.Combine(evidence,"protected-matrix.log");
  foreach(string name in FixedOperationCore.ScenarioIds){
   bool control=new[]{"READ_CONTROL_PERMISSIVE","OVERWRITE_CONTROL_PERMISSIVE","CREATE_CONTROL_PROBE","DELETE_CONTROL_PERMISSIVE","RENAME_CONTROL_PERMISSIVE"}.Contains(name);
   bool broker=!control&&FixedOperationCore.FixtureExpectedAllowed(name);string actor=broker?"EM8CP06Broker":"EM8CP06Legacy",sid=broker?brokerSid:legacySid;SecureString password=broker?brokerPassword:legacyPassword;
   FixedOperationCore core=null;M1OfflineScope claim=null;PhaseAIndependentControl manager=null;PhaseAIndependentControl.M8Preparation preparation=null;SafeFileHandle actorToken=null;IntPtr secret=IntPtr.Zero;bool impersonating=false,executionObserved=false;
   File.AppendAllText(matrixLog,"BEGIN "+name+" actor="+sid+Environment.NewLine);
   try{
    RequireActualRuntimePrimary(runtimeSid);var bootstrap=M1OfflineScope.Create();string selectedImage=Path.Combine(bootstrap.DirectoryPath,"PhaseA.M8.DisposableFixedWorker.exe");File.Copy(image,selectedImage);
    // Seal the actual producer's objects BEFORE its immutable M4 capture.
    core=FixedOperationCore.CreateDisposableForFixtureManager(candidate=>{File.WriteAllBytes(bootstrap.ProfilePath,profile);seal(bootstrap.ProfilePath,selectedImage,candidate.Root);});
    File.WriteAllBytes(bootstrap.ProfilePath,FixtureProfile(profile,core,runtimeSid,brokerSid,legacySid));seal(bootstrap.ProfilePath,selectedImage,null);
    secret=Marshal.SecureStringToGlobalAllocUnicode(password);Need(LogonUserW(actor,".",secret,useDesktop?3:2,0,out actorToken),"MATRIX_ORIGINAL_ACTOR_LOGON_FAILED");Need(M8FixtureMetadata.TokenSid(actorToken)==sid,"MATRIX_ACTOR_SUBSTITUTED");
    if(name=="READ_COMMITTED_AUTHORIZED"){
     impersonating=true;Need(ImpersonateLoggedOnUser(actorToken),"ORIGINAL_COMMITTED_ACTOR_UNAVAILABLE");try{var committed=core.Execute("CREATE_COMMITTED_AUTHORIZED");Need(committed.Observed=="ALLOWED"&&core.HasOriginalCommittedPrecondition(),"ORIGINAL_COMMITTED_PRECONDITION_UNVERIFIED");}finally{Need(RevertToSelf(),"COMMITTED_ACTOR_REVERT_FAILED");impersonating=false;}
    }
    claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());manager=new PhaseAIndependentControl(60000);var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),(Scenario)Enum.Parse(typeof(Scenario),name),60000);
    impersonating=true;Need(ImpersonateLoggedOnUser(actorToken),"MATRIX_ORIGINAL_CALLER_ASSIGNMENT_FAILED");string prepared;
    try{prepared=manager.PrepareM8DisposableProvisionedFixtureExecution(request,bootstrap,claim,core,out preparation);}finally{Need(RevertToSelf(),"MATRIX_ORIGINAL_CALLER_REVERT_FAILED");impersonating=false;}
    Need(prepared=="BOOTSTRAP_PARSED_UNVERIFIED","MATRIX_PREPARATION_"+prepared);
    Need(manager.BindM8DisposableFixtureProvisioner(preparation,request,core)=="DISPOSABLE_PROVISIONER_BOUND_UNVERIFIED_PROTECTION","ORIGINAL_RUNTIME_CUSTODY_BINDING_FAILED");
    if(useDesktop)Need(manager.AttachM8DisposableDesktop(preparation,request,actor,runtimeSid)=="DESKTOP_SELECTED_DISPOSABLE","MATRIX_ORIGINAL_DESKTOP_BINDING_FAILED");
    RequireActualRuntimePrimary(runtimeSid);
    M8EndToEndTests.RunPreparedFixture(manager,preparation,request,selectedImage,signer,pin,observed=>{
     executionObserved=true;File.AppendAllText(matrixLog,"OBSERVED "+name+" decision="+observed.Decision+" protection="+observed.Protection+" timely="+observed.Timely+" reconciled="+observed.Reconciled+" outcome="+(observed.Result==null?"NONE":observed.Result.Outcome.ToString())+" retainedLogical="+observed.RetainedBytes+" nativeExit="+(observed.ExitCode.HasValue?unchecked((uint)observed.ExitCode.Value).ToString("x8"):"UNOBSERVED")+" diagnostic="+observed.Diagnostic+" beforeBootstrapNative="+observed.BeforeBootstrapNative+" originalThreadId="+observed.BeforeBootstrapThreadId+" bootstrapPrimaryThreadSuspended="+observed.BootstrapSuspended+" finalResumed="+observed.FinalResumed+" processWideQuiescence=NOT_ESTABLISHED provenance="+observed.ProvenanceDiagnostic+Environment.NewLine);
    });
    File.AppendAllText(matrixLog,"PASS "+name+Environment.NewLine);
   }catch(Exception error){File.AppendAllText(matrixLog,"FIRST_FAIL "+name+" "+error+Environment.NewLine);throw;}
   finally{
    if(impersonating)Need(RevertToSelf(),"MATRIX_FINAL_REVERT_UNCERTAIN");
    if(preparation!=null&&!executionObserved){bool closed=manager.ReconcileM8Preparation(preparation,5000);File.AppendAllText(matrixLog,"CLEANUP reconciled="+closed+" logical="+preparation.ReadAccounting().PoolBytes+Environment.NewLine);}
    if(core!=null&&preparation==null)File.AppendAllText(matrixLog,"UNATTACHED_CORE_CLEANUP="+core.TryCleanup().Status+Environment.NewLine);
    if(secret!=IntPtr.Zero)Marshal.ZeroFreeGlobalAllocUnicode(secret);
    if(actorToken!=null&&!actorToken.IsInvalid){bool closed=M1AuthorityLease.CloseM8Native(actorToken.DangerousGetHandle());actorToken.SetHandleAsInvalid();Need(closed,"MATRIX_EXTERNAL_ACTOR_CLOSE_UNCERTAIN");}
    ArchiveClaim(claim,evidence,name);
   }
  }
 }
 public static void RuntimeGuardRegression(){
  SafeFileHandle token=null;try{Need(OpenProcessToken(GetCurrentProcess(),8,out token),"RUNTIME_GUARD_QUERY_FAILED");bool rejected=false;try{RuntimePrivileges(token,M8FixtureMetadata.TokenSid(token));}catch(InvalidOperationException error){rejected=error.Message.StartsWith("RUNTIME_REQUIRED_PRIVILEGE_ABSENT_");}Need(rejected,"UNPRIVILEGED_RUNTIME_ACCEPTED");}
  finally{if(token!=null&&!token.IsInvalid){bool closed=M1AuthorityLease.CloseM8Native(token.DangerousGetHandle());token.SetHandleAsInvalid();Need(closed,"RUNTIME_GUARD_QUERY_CLOSE_UNCERTAIN");}}
  Console.WriteLine("PASS actual ordinary caller token rejected before native acquisition; query handle checked closed");
 }
 public static bool Qualify(byte[] profile,string actor,SecureString password,string expectedSid,string expectedRuntimeSid,string evidence,Action<string,string,string> sealOriginalProfile){
  Need(actor=="EM8CP06Broker"||actor=="EM8CP06Legacy","LOCAL_ACTOR_NOT_APPROVED");
  Need(Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\')=="C:\\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86\\Temp","ORIGINAL_DISPOSABLE_TEMP_REQUIRED");
  Need(expectedRuntimeSid!=expectedSid&&expectedRuntimeSid!="S-1-5-21-3074537918-2014470270-1281219890-1001","RUNTIME_WORKER_OR_PERSONAL_IDENTITY_REJECTED");
  var log=new StringBuilder();SafeFileHandle authentication=null,runtime=null,runtimeProbe=null;IntPtr secret=IntPtr.Zero,runtimeSecret=IntPtr.Zero;
  PhaseAIndependentControl manager=null;PhaseAIndependentControl.M8Preparation preparation=null;
  bool impersonating=false,nativeClosed=true,authenticationClosed=true,runtimeClosed=true,qualified=false,logonEntered=false,logonReturned=false,logonSucceeded=false,callerReverted=true;
  bool runtimeEntered=false,runtimeReturned=false,runtimeSucceeded=false,probeEntered=false,probeReturned=false,probeSucceeded=false;
  bool probeCloseAttempted=false,probeCloseConfirmed=false;
  try{
   log.AppendLine(RequireActualRuntimePrimary(expectedRuntimeSid,true));
   runtimeEntered=true;runtimeSucceeded=OpenProcessToken(GetCurrentProcess(),8,out runtime);int runtimeError=Marshal.GetLastWin32Error();runtimeReturned=true;
   if(!runtimeSucceeded)throw new System.ComponentModel.Win32Exception(runtimeError,"ACTUAL_RUNTIME_PRIMARY_QUERY_FAILED");
   RuntimePrivileges(runtime,expectedRuntimeSid);uint flags;Need(GetHandleInformation(runtime,out flags)&&(flags&1)==0,"RUNTIME_TOKEN_INHERITANCE_UNVERIFIED");
   log.AppendLine("freshRuntimeSid="+expectedRuntimeSid+" requiredPrivilegesPresent=true nonInheritable=true");
   typeof(M8ProtectedClosureTests).GetMethod("Token",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{log,"runtime",runtime});
   secret=Marshal.SecureStringToGlobalAllocUnicode(password);
   logonEntered=true;logonSucceeded=LogonUserW(actor,".",secret,2,0,out authentication);int logonError=Marshal.GetLastWin32Error();logonReturned=true;
   if(!logonSucceeded)throw new System.ComponentModel.Win32Exception(logonError,"ORIGINAL_ACTOR_AUTHENTICATION_FAILED");
   Need(M8FixtureMetadata.TokenSid(authentication)==expectedSid,"AUTHENTICATED_ACTOR_SUBSTITUTED");
   log.AppendLine("actor="+actor+" actualSid="+M8FixtureMetadata.TokenSid(authentication));
   var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,profile);Need(sealOriginalProfile!=null,"ORIGINAL_PROFILE_SEAL_REQUIRED");sealOriginalProfile(scope.ProfilePath,null,null);
   var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_CONTROL_PERMISSIVE,20000);
   manager=new PhaseAIndependentControl(30000);
   impersonating=true;callerReverted=false;Need(ImpersonateLoggedOnUser(authentication),"ORIGINAL_ACTOR_IMPERSONATION_FAILED");
   string prepared;
   try{prepared=manager.PrepareM8Offline(request,scope,out preparation);}
   finally{callerReverted=RevertToSelf();Need(callerReverted,"ORIGINAL_CALLER_REVERT_UNVERIFIED");impersonating=false;}
   log.AppendLine("prepare="+prepared);Need(prepared=="BOOTSTRAP_PARSED_UNVERIFIED","ORIGINAL_ACTOR_PREPARATION_FAILED");
   string launch=manager.RetainM8OfflineLaunchToken(preparation,request);log.AppendLine("intended="+launch);Need(launch=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","ORIGINAL_LAUNCH_TOKEN_UNAVAILABLE");
   var intended=(SafeFileHandle)Field(preparation,"launchToken");Need(M8FixtureMetadata.TokenSid(intended)==expectedSid,"INTENDED_TOKEN_NOT_ORIGINAL_ACTOR");
   typeof(M8ProtectedClosureTests).GetMethod("Token",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{log,"intended",intended});
   log.AppendLine("intendedSid="+M8FixtureMetadata.TokenSid(intended)+" tokenId="+preparation.LaunchPrimaryTokenId.ToString("x16"));
   log.AppendLine(RequireActualRuntimePrimary(expectedRuntimeSid,true));
   string pipes=manager.AcquireM8OfflineJobPipes(preparation,request);log.AppendLine("jobPipes="+pipes);Need(pipes=="JOB_PIPES_RETAINED_DISPOSABLE","ORIGINAL_JOB_PIPE_ACQUISITION_FAILED");
   string process=manager.AcquireM8OfflineSuspendedProcess(preparation,request,null);log.AppendLine("process="+process);
   Need(process=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE","ORIGINAL_CROSS_IDENTITY_LAUNCH_FAILED_"+process);
   string child=manager.AcquireM8OfflineChildToken(preparation,request);
   log.AppendLine("actualChild="+child);Need(child=="CHILD_TOKEN_RETAINED_DISPOSABLE","ORIGINAL_CHILD_TOKEN_UNAVAILABLE");
   log.AppendLine("afterChildQuery="+RequireActualRuntimePrimary(expectedRuntimeSid,true));
   var actual=(SafeFileHandle)Field(preparation,"childPrimaryToken");Need(M8FixtureMetadata.TokenSid(actual)==expectedSid&&preparation.ChildTokenFromOriginalProcess,"ACTUAL_CHILD_TOKEN_PROVENANCE_FAILED");
   impersonating=true;callerReverted=false;Need(ImpersonateLoggedOnUser(authentication),"ORIGINAL_POLICY_ACTOR_ASSIGNMENT_FAILED");
   string protection;
   try{protection=manager.CheckM8AcquisitionProtection(preparation,request);}finally{callerReverted=RevertToSelf();Need(callerReverted,"ORIGINAL_POLICY_ACTOR_REVERT_UNVERIFIED");impersonating=false;}
   log.AppendLine("originalTokenProtection="+protection+" intended="+preparation.LaunchTokenProtectionStatus+" actual="+preparation.ChildTokenProtectionStatus);
   Need(protection=="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED","ORIGINAL_BOTH_TOKEN_PROTECTION_UNVERIFIED_"+protection);
   typeof(M8ProtectedClosureTests).GetMethod("Token",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{log,"actualChild",actual});
   Need(!preparation.ExecutionProcess.Wait(0)&&preparation.SuspendedProcessContained,"SUSPENDED_CHILD_NOT_CONTAINED");
   log.AppendLine("actualChildSid="+M8FixtureMetadata.TokenSid(actual)+" tokenId="+preparation.ChildPrimaryTokenId.ToString("x16")+" originalProcessHandle=true childRemainsSuspended=true originalPid="+preparation.ExecutionProcess.Pid);
   Need(!preparation.ProductionAuthorityVerified&&!preparation.SetupPermitIssued,"PRODUCTION_AUTHORITY_PROMOTED");qualified=true;
  }catch(Exception error){log.AppendLine("failureType="+error.GetType().Name+" failure="+error.Message);if(error is System.ComponentModel.Win32Exception)log.AppendLine("nativeError="+((System.ComponentModel.Win32Exception)error).NativeErrorCode);}
  finally{
   if(secret!=IntPtr.Zero)Marshal.ZeroFreeGlobalAllocUnicode(secret);
   if(runtimeSecret!=IntPtr.Zero)Marshal.ZeroFreeGlobalAllocUnicode(runtimeSecret);
   if(impersonating){callerReverted=RevertToSelf();if(!callerReverted)log.AppendLine("CALLER_REVERT_UNCERTAIN");}
   try{if(preparation!=null){nativeClosed=false;nativeClosed=manager.ReconcileM8Preparation(preparation,5000);log.AppendLine("nativeResourcesConfirmedClosed="+nativeClosed+" poolBytes="+preparation.ReadAccounting().PoolBytes+" managedJoined="+preparation.ManagedWorkerJoined+" launchClose="+preparation.LaunchTokenCloseResult+" childClose="+preparation.ChildTokenCloseResult+" jobClose="+preparation.JobCloseResult+" pipesClose="+preparation.PipeCloseResult);
    log.AppendLine("job="+preparation.JobActiveBeforeTermination+"->"+preparation.JobActiveWithTerminatedProcessHandles+"->"+preparation.JobActiveAfterProcessHandleRelease);
   }}catch(Exception error){nativeClosed=false;log.AppendLine("originalCleanupFailure="+error.GetType().Name);}
   if(authentication!=null&&!authentication.IsInvalid){try{authenticationClosed=M1AuthorityLease.CloseM8Native(authentication.DangerousGetHandle());}finally{authentication.SetHandleAsInvalid();}}
   else authenticationClosed=!logonEntered||logonReturned&&!logonSucceeded;
   authenticationClosed&=callerReverted;
   if(probeCloseAttempted)runtimeClosed&=probeCloseConfirmed;
   else if(runtimeProbe!=null&&!runtimeProbe.IsInvalid&&!runtimeProbe.IsClosed){runtimeClosed=CloseRuntimeProbeOnce(runtimeProbe,ref probeCloseAttempted,ref probeCloseConfirmed,M1AuthorityLease.CloseM8Native)&&runtimeClosed;}
   else runtimeClosed&=!probeEntered||probeReturned&&!probeSucceeded;
   if(runtime!=null&&!runtime.IsInvalid){runtimeClosed=M1AuthorityLease.CloseM8Native(runtime.DangerousGetHandle())&&runtimeClosed;runtime.SetHandleAsInvalid();}
   else runtimeClosed&=!runtimeEntered||runtimeReturned&&!runtimeSucceeded;
   runtimeClosed&=callerReverted;
   log.AppendLine("runtimeHandlesConfirmedClosed="+runtimeClosed);
   log.AppendLine("authenticationHandleConfirmedClosed="+authenticationClosed+" neverResumed=true qualified="+qualified);
   File.WriteAllText(Path.Combine(evidence,"cross-identity-"+actor+".log"),log.ToString());
   File.WriteAllText(Path.Combine(evidence,"qualification-cleanup.json"),"{\"nativeResourcesConfirmedClosed\":"+(nativeClosed?"true":"false")+",\"authenticationHandlesConfirmedClosed\":"+(authenticationClosed?"true":"false")+",\"runtimeHandlesConfirmedClosed\":"+(runtimeClosed?"true":"false")+",\"neverResumed\":true}");
   Console.Write(log.ToString());
  }
  return qualified&&nativeClosed&&authenticationClosed&&runtimeClosed;
 }
}
