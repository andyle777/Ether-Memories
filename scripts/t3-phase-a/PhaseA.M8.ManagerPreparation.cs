using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M3;
using EtherMemories.PhaseA.M8;

// Manager-owned bootstrap IO. Parsing and held identities do not establish
// protected deployment provenance, authority, claim consumption or a permit.
public sealed partial class PhaseAIndependentControl {
 // USER objects below are disposable fixture resources, never authority.
 internal string AttachM8DisposableDesktop(M8Preparation preparation,M1Request request,string actor,string runtimeSid){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.NativeAcquisitionInProgress||preparation.PreparationInProgress)
    return "MANAGER_CONTEXT_INVALID";
   try{return preparation.SelectDisposableDesktop(actor,runtimeSid);}catch(InvalidOperationException e){return e.Message;}
  }
 }
 readonly M3OfflineAccounting m8PreparationAccounting=new M3OfflineAccounting();
 readonly object m8Session=new object();
 readonly HashSet<M8Preparation> m8Preparations=new HashSet<M8Preparation>();
 readonly HashSet<M8Preparation> m8Closing=new HashSet<M8Preparation>();
 // Confirmed native outcomes stay in the original manager's lifetime. Their
 // logical charge remains in the same pool after releasing the live handles.
 readonly HashSet<M8Preparation> m8EvidenceOwners=new HashSet<M8Preparation>();
 internal sealed class M8AccountingSnapshot {
  internal readonly long BootstrapBytes,IntendedTokenBytes,JobPipeBytes,ProcessThreadBytes,ChildTokenBytes,DesktopBytes,RetainedEvidenceBytes,PoolBytes;
  internal readonly bool ParseBusy;
  internal long OwnedBytes{get{return BootstrapBytes+IntendedTokenBytes+JobPipeBytes+ProcessThreadBytes+ChildTokenBytes+DesktopBytes+RetainedEvidenceBytes;}}
  internal M8AccountingSnapshot(long bootstrap,long intended,long jobPipes,long processThread,long child,long evidence,M3AccountingSnapshot pool,long desktop=0){
   BootstrapBytes=bootstrap;
   IntendedTokenBytes=intended;
   JobPipeBytes=jobPipes;
   ProcessThreadBytes=processThread;
   ChildTokenBytes=child;
   DesktopBytes=desktop;
   RetainedEvidenceBytes=evidence;
   PoolBytes=pool.ChargedBytes;
   ParseBusy=pool.ParseBusy;
  }
 }
 internal sealed partial class M8Preparation:IPhaseAControlledWorker,IPhaseARetainedTransportWorker,IPhaseAControllerEntryReceiver,IPhaseAControllerDecisionReceiver,IPhaseAProcessDeadlineReceiver,IPhaseAFixedDisposableAcquisitionContext {
  readonly PhaseAIndependentControl owner;internal readonly M1Request Request;readonly object session;readonly object resourceGate=new object();readonly M1OfflineScope offline;
  Stopwatch clock;long deadline;int authorizedThread;volatile bool terminal;M3EvidenceWork work;M3RetainedResource retainedResource;bool ownedIoUncertain;
  internal string Status="NOT_STARTED",ManagerProtectionStatus="MANAGER_PROTECTION_UNVERIFIED";internal readonly bool ProductionAuthorityVerified=false,SetupPermitIssued=false;
  // Logical envelopes, not measurements of native kernel or CLR memory.
  const int BootstrapReservationBytes=M3OfflineAccounting.CapacityBytes;
  const int NativeStageReservationBytes=65536;
  const int NativeStageEvidenceBytes=4096;
  internal bool LaunchTokenAcquiring; // Protected by the original manager gate.
  M3RetainedResource launchTokenReservation;
  SafeFileHandle launchToken;
  bool launchCallReturned,launchTokenCreated;
  internal int LaunchTokenAcquisitionError {get;private set;}
  internal string LaunchTokenCloseResult {get;private set;}
  internal int LaunchTokenCloseError {get;private set;}
  internal long LaunchSourceTokenId {get;private set;}
  internal long LaunchPrimaryTokenId {get;private set;}
  readonly PolicyToken launchPolicyToken=new PolicyToken();
  internal string LaunchTokenProtectionStatus {get;private set;}
  internal string LaunchPolicyTokenCloseResult {get{return launchPolicyToken.CloseResult;}}
  byte[] launchPrimaryStatistics;
  internal bool SuspendedProcessAcquiring; // Protected by the original manager gate.
  M3RetainedResource suspendedProcessReservation;
  EtherPhaseAAtomic suspendedProcess;
  SafeFileHandle suspendedProcessJob;
  bool jobReferenceHeld, suspendedProcessCleanupConfirmed;
  internal bool SuspendedProcessContained {get;private set;}
  internal bool SuspendedProcessExited {get{return suspendedProcess!=null&&suspendedProcess.TerminationObserved;}}
  internal PhaseAHandleCloseResult SuspendedProcessClose {get{return suspendedProcess==null?null:suspendedProcess.AcquiredCloseResult;}}
  internal bool ChildTokenAcquiring; // Protected by the original manager gate.
  M3RetainedResource childTokenReservation;
  SafeFileHandle childPrimaryToken;
  ChildQueryContext childQueryContext;
  bool childTokenOpenEntered,childTokenOpenReturned,childTokenOpened;
  internal int ChildTokenAcquisitionError {get;private set;}
  internal string ChildTokenCloseResult {get;private set;}
  internal int ChildTokenCloseError {get;private set;}
  internal long ChildPrimaryTokenId {get;private set;}
  internal long ChildAuthenticationId {get;private set;}
  internal bool ChildTokenFromOriginalProcess {get;private set;}
  byte[] childPrimaryStatistics;
  readonly PolicyToken childPolicyToken=new PolicyToken();
  internal string ChildTokenProtectionStatus {get;private set;}
  internal string ChildPolicyTokenCloseResult {get{return childPolicyToken.CloseResult;}}
  internal readonly bool ChildTokenSecurityPolicyVerified=false;
  internal bool JobPipesAcquiring;
  internal bool PreparationInProgress=true; // Protected by the manager gate.
  internal bool NativeAcquisitionInProgress {
   get{return LaunchTokenAcquiring||SuspendedProcessAcquiring||ChildTokenAcquiring||JobPipesAcquiring;}
  }
  M3RetainedResource jobPipeReservation;
  IntPtr ownedJob;
  PhaseAEtlPipes ownedPipes;
  bool jobCreationReturned,jobPipesReady,jobPipesClosed,jobCloseAttempted;
  M3RetainedResource desktopReservation;
  DesktopResource disposableDesktop;
  string desktopActor,desktopRuntime;
  internal bool HasDisposableDesktop{get{return desktopActor!=null;}}
  internal string DisposableDesktopEvidence{get{return disposableDesktop==null?"NOT_ACQUIRED":disposableDesktop.Evidence;}}
  internal string SelectDisposableDesktop(string actor,string runtimeSid){lock(resourceGate){
   RequireCurrent();
   if(offline==null||!offline.Registered||bootstrap==null||retainedResource==null||suspendedProcessReservation!=null||desktopActor!=null||
      (actor!="EM8CP06Broker"&&actor!="EM8CP06Legacy")||String.IsNullOrEmpty(runtimeSid))return "DISPOSABLE_DESKTOP_ASSOCIATION_INVALID";
   desktopActor=actor;desktopRuntime=runtimeSid;
   if(launchToken!=null){AcquireConfiguredDesktop();return "DESKTOP_RETAINED_DISPOSABLE";}
   return "DESKTOP_SELECTED_DISPOSABLE";
  }}
  void AcquireConfiguredDesktop(){
   if(disposableDesktop!=null){if(!disposableDesktop.Ready)throw new InvalidOperationException("DESKTOP_PREVIOUS_ACQUISITION_UNCERTAIN");return;}
   RequireCurrent();
   if(launchToken==null||!BootstrapObjects.Equal(launchPrimaryStatistics,BootstrapObjects.TokenStatistics(launchToken)))throw new InvalidOperationException("DESKTOP_ORIGINAL_TOKEN_UNVERIFIED");
   disposableDesktop=new DesktopResource(this);
   desktopReservation=ReserveNativeStage(disposableDesktop); // Before any native open or attachment.
   if(!launchPolicyToken.CaptureOrValidate(launchToken))throw new InvalidOperationException("DESKTOP_POLICY_TOKEN_UNVERIFIED");
   disposableDesktop.Acquire(desktopActor,desktopRuntime,launchToken,launchPolicyToken.Token);
   RequireCurrent();
  }
  sealed class DesktopResource:IM3RetainedResource {
   internal const uint ActorStationMask=0x000f006e,ActorDesktopMask=0x000f00cf;
   const string Prefix="EM8CP06-e2609d77f8c14949b591fe4018951e86-";
   const string OperatorSid="S-1-5-21-3074537918-2014470270-1281219890-1001";
   static object AttachmentGate{get{return EtherPhaseAAtomic.UserEnvironmentGate;}}
   readonly M8Preparation original;
   IntPtr station,desktop,previousStation,previousDesktop;
   SafeFileHandle runtimeProbe,threadProbe;
   bool changed,restorationAttempted,restored=true,stationAttempted,stationClosed,desktopAttempted,desktopClosed,runtimeAttempted,runtimeClosed,threadAttempted,threadClosed,closeEvidenceWritten;
   string actorSid,runtimeSid;byte[] stationDescriptor,desktopDescriptor;
   Stopwatch cleanupClock;int cleanupMilliseconds;
   bool CleanupCurrent{get{return cleanupClock!=null&&PhaseAFixedProcessLifecycle.CleanupLeft(cleanupClock,cleanupMilliseconds)>0;}}
   internal void SetCleanupBudget(Stopwatch clock,int milliseconds){cleanupClock=clock;cleanupMilliseconds=milliseconds;}
   internal bool Ready;internal string QualifiedName,Evidence="NOT_ACQUIRED";
   internal DesktopResource(M8Preparation preparation){original=preparation;}
   [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr OpenWindowStationW(string name,bool inherit,uint access);
   [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr OpenDesktopW(string name,uint flags,bool inherit,uint access);
   [DllImport("user32.dll",SetLastError=true)]static extern bool CloseWindowStation(IntPtr handle);
   [DllImport("user32.dll",SetLastError=true)]static extern bool CloseDesktop(IntPtr handle);
   [DllImport("user32.dll",SetLastError=true)]static extern bool SetProcessWindowStation(IntPtr handle);
   [DllImport("user32.dll")]static extern IntPtr GetProcessWindowStation();
   [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
   [DllImport("user32.dll",SetLastError=true)]static extern bool GetUserObjectSecurity(IntPtr h,ref uint info,byte[] bytes,uint size,out uint needed);
   [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool GetUserObjectInformationW(IntPtr h,int kind,byte[] bytes,uint size,out uint needed);
   [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
   [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
   [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr p,uint access,out SafeFileHandle token);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenThreadToken(IntPtr p,uint access,bool self,out SafeFileHandle token);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(SafeFileHandle token,int kind,IntPtr data,uint size,out uint needed);
   static void Need(bool value,string error){if(!value)throw new InvalidOperationException(error+"_"+Marshal.GetLastWin32Error());}
   static string User(SafeFileHandle token){
    IntPtr data=Marshal.AllocHGlobal(4096);try{uint needed;Need(GetTokenInformation(token,1,data,4096,out needed)&&needed<=4096,"DESKTOP_TOKEN_USER_UNVERIFIED");IntPtr sid=Marshal.ReadIntPtr(data);Need(sid.ToInt64()>=data.ToInt64()&&sid.ToInt64()<data.ToInt64()+needed,"DESKTOP_TOKEN_SID_BOUND");return new System.Security.Principal.SecurityIdentifier(sid).Value;}finally{Marshal.FreeHGlobal(data);}
   }
   static byte[] Descriptor(IntPtr handle){uint info=7,size;GetUserObjectSecurity(handle,ref info,null,0,out size);Need(size>=20&&size<=4096,"DESKTOP_DESCRIPTOR_BOUND");var bytes=new byte[size];Need(GetUserObjectSecurity(handle,ref info,bytes,size,out size),"DESKTOP_DESCRIPTOR_UNAVAILABLE");return bytes;}
   static string Name(IntPtr handle){uint size;var bytes=new byte[1024];Need(GetUserObjectInformationW(handle,2,bytes,1024,out size)&&size<=1024,"DESKTOP_NAME_UNAVAILABLE");return System.Text.Encoding.Unicode.GetString(bytes,0,(int)size).TrimEnd('\0');}
   void Policy(byte[] bytes,bool isStation){
    var sd=new RawSecurityDescriptor(bytes,0);Need(sd.Owner!=null&&sd.Owner.Value=="S-1-5-18"&&(sd.ControlFlags&ControlFlags.DiscretionaryAclProtected)!=0&&sd.DiscretionaryAcl!=null&&sd.DiscretionaryAcl.Count==5,"DESKTOP_PROTECTED_OWNER_POLICY");
    var expected=new Dictionary<string,int>{{"S-1-5-18",isStation?0xf037f:0xf01ff},{"S-1-5-32-544",isStation?0xf037f:0xf01ff},{OperatorSid,isStation?0xf037f:0xf01ff},{runtimeSid,isStation?0xf037f:0xf01ff},{actorSid,(int)(isStation?ActorStationMask:ActorDesktopMask)}};
    foreach(GenericAce item in sd.DiscretionaryAcl){var ace=item as CommonAce;Need(ace!=null&&!ace.IsCallback&&ace.AceFlags==AceFlags.None&&ace.AceQualifier==AceQualifier.AccessAllowed&&expected.ContainsKey(ace.SecurityIdentifier.Value)&&expected[ace.SecurityIdentifier.Value]==ace.AccessMask,"DESKTOP_EXPLICIT_DACL_MISMATCH");expected.Remove(ace.SecurityIdentifier.Value);}
    Need(expected.Count==0,"DESKTOP_PRINCIPAL_SUBSTITUTED");
   }
   internal void VerifyPolicy(SafeFileHandle token){
    Need(Ready&&restored&&User(token)==actorSid&&Name(station)+"\\"+Name(desktop)==QualifiedName,"DESKTOP_ORIGINAL_ASSOCIATION_UNVERIFIED");
    var sd=Descriptor(station);var dd=Descriptor(desktop);Policy(sd,true);Policy(dd,false);
    Need(BootstrapObjects.Equal(sd,stationDescriptor)&&BootstrapObjects.Equal(dd,desktopDescriptor),"DESKTOP_DESCRIPTOR_CHANGED");
    foreach(var pair in new[]{new KeyValuePair<byte[],uint>(sd,ActorStationMask),new KeyValuePair<byte[],uint>(dd,ActorDesktopMask)})
     for(uint bit=1;bit!=0&&bit<=0x80000;bit<<=1)if((pair.Value&bit)!=0)Need(WindowsAccess.CheckAnyHeld(pair.Key,token.DangerousGetHandle(),bit),"DESKTOP_ACTOR_ACCESS_DENIED");
   }
   internal void Acquire(string actor,string expectedRuntime,SafeFileHandle launch,SafeFileHandle policy){
    while(!Monitor.TryEnter(AttachmentGate,1))original.RequireCurrent();
    try{
     original.RequireCurrent();
     actorSid=User(launch);runtimeSid=expectedRuntime;
     Need(OpenProcessToken(GetCurrentProcess(),8,out runtimeProbe)&&User(runtimeProbe)==runtimeSid&&runtimeSid!=actorSid&&runtimeSid!=OperatorSid,"DESKTOP_RUNTIME_SEPARATION_UNVERIFIED");
     bool hasThread=OpenThreadToken(GetCurrentThread(),8,true,out threadProbe);int error=Marshal.GetLastWin32Error();Need(!hasThread&&error==1008,"DESKTOP_RUNTIME_THREAD_SUBSTITUTED");
     string stationName=Prefix+(actor=="EM8CP06Broker"?"Broker":"Legacy");QualifiedName=stationName+"\\ProtectedWorker";
     previousStation=GetProcessWindowStation();previousDesktop=GetThreadDesktop(GetCurrentThreadId());Need(previousStation!=IntPtr.Zero&&previousDesktop!=IntPtr.Zero,"DESKTOP_ORIGINAL_CONTEXT_UNAVAILABLE");
     station=OpenWindowStationW(stationName,false,0x20003);Need(station!=IntPtr.Zero,"DESKTOP_STATION_OPEN_FAILED");
     stationDescriptor=Descriptor(station);Policy(stationDescriptor,true);Need(Name(station)==stationName,"DESKTOP_STATION_SUBSTITUTED");uint needed;var flags=new byte[12];Need(GetUserObjectInformationW(station,1,flags,12,out needed)&&needed==12&&BitConverter.ToUInt32(flags,8)==0,"DESKTOP_STATION_INTERACTIVE_OR_UNVERIFIED");
     try{changed=true;restored=false;Need(SetProcessWindowStation(station),"DESKTOP_ATTACH_FAILED");desktop=OpenDesktopW("ProtectedWorker",0,false,0x20081);Need(desktop!=IntPtr.Zero,"DESKTOP_OPEN_FAILED");desktopDescriptor=Descriptor(desktop);Policy(desktopDescriptor,false);Need(Name(desktop)=="ProtectedWorker","DESKTOP_SUBSTITUTED");}
     finally{if(changed&&!restorationAttempted){restorationAttempted=true;try{restored=SetProcessWindowStation(previousStation)&&GetProcessWindowStation()==previousStation&&GetThreadDesktop(GetCurrentThreadId())==previousDesktop;}finally{if(!restored)EtherPhaseAAtomic.MarkUserEnvironmentUncertain();}}}
     Need(restored,"DESKTOP_ORIGINAL_CONTEXT_RESTORE_UNCONFIRMED");Ready=true;VerifyPolicy(policy);
     Evidence="station="+stationName+" desktop=ProtectedWorker visibility=0 owner=SYSTEM protectedDacl=True actorStationMask=000f006e actorDesktopMask=000f00cf runtimeStationMask=00020003 runtimeDesktopMask=00020081 restored=True originalM3Owner=True";
    }finally{Monitor.Exit(AttachmentGate);}
   }
   static bool CloseProbe(SafeFileHandle handle,ref bool attempted,ref bool confirmed){if(attempted)return confirmed;if(handle==null||handle.IsInvalid)return true;attempted=true;try{return confirmed=BootstrapObjects.CloseHandle(handle.DangerousGetHandle());}finally{handle.SetHandleAsInvalid();}}
   public bool TryClose(){lock(original.resourceGate){
    int left=cleanupClock==null?0:PhaseAFixedProcessLifecycle.CleanupLeft(cleanupClock,cleanupMilliseconds);
    if(left==0||!Monitor.TryEnter(AttachmentGate,left))return false;
    try{
    if(!restored)return false;bool closed=true;
    if(desktop!=IntPtr.Zero){if(desktopAttempted)closed&=desktopClosed;else{if(!CleanupCurrent)return false;desktopAttempted=true;desktopClosed=CloseDesktop(desktop);closed&=desktopClosed;if(desktopClosed)desktop=IntPtr.Zero;}}
    if(desktop==IntPtr.Zero&&station!=IntPtr.Zero){if(stationAttempted)closed&=stationClosed;else{if(!CleanupCurrent)return false;stationAttempted=true;stationClosed=CloseWindowStation(station);closed&=stationClosed;if(stationClosed)station=IntPtr.Zero;}}
    if(!CleanupCurrent)return false;closed&=CloseProbe(runtimeProbe,ref runtimeAttempted,ref runtimeClosed);
    if(!CleanupCurrent)return false;closed&=CloseProbe(threadProbe,ref threadAttempted,ref threadClosed);
    if(!closeEvidenceWritten){closeEvidenceWritten=true;Evidence+=" closeDesktop="+(desktop==IntPtr.Zero)+" closeStation="+(station==IntPtr.Zero)+" queryTokensClosed="+(runtimeClosed&&(threadProbe==null||threadProbe.IsInvalid||threadClosed));}return closed&&desktop==IntPtr.Zero&&station==IntPtr.Zero;
    }finally{Monitor.Exit(AttachmentGate);}
   }}
  }
  internal uint? JobActiveBeforeTermination {get;private set;}
  internal uint? JobActiveWithTerminatedProcessHandles {get;private set;}
  internal uint? JobActiveAfterProcessHandleRelease {get;private set;}
  internal int JobQueryError {get;private set;}
  internal string JobCloseResult {get;private set;}
  internal int JobCloseError {get;private set;}
  internal bool ManagedWorkerJoined {get;private set;}
  internal bool PendingIoCompleted {get;private set;}
  internal bool CleanupDeadlineExpired {get;private set;}
  internal string PipeCloseResult {get;private set;}
  internal string PipeCloseError {get;private set;}
  internal M8Preparation(PhaseAIndependentControl manager,M1Request request,object originalSession,M1OfflineScope scope){owner=manager;Request=request;session=originalSession;offline=scope;LaunchTokenCloseResult="NOT_ATTEMPTED";ChildTokenCloseResult="NOT_ATTEMPTED";JobCloseResult="NOT_ATTEMPTED";PipeCloseResult="NOT_ATTEMPTED";}
  internal bool Original(PhaseAIndependentControl manager,M1Request request,object originalSession){return Object.ReferenceEquals(owner,manager)&&Object.ReferenceEquals(Request,request)&&Object.ReferenceEquals(session,originalSession);}
  void IPhaseAProcessDeadlineReceiver.SetProcessDeadline(Stopwatch original,long end){
   clock=original;deadline=end;CaptureAuthorizationDeadline(original,end);
  }
  void IPhaseAControllerEntryReceiver.OnControllerEntry(){if(Interlocked.CompareExchange(ref authorizedThread,Thread.CurrentThread.ManagedThreadId,0)!=0)throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");}
  void IPhaseAControllerDecisionReceiver.OnControllerDecision(string decision){if(decision=="TIMEOUT_UNRESOLVED"||decision=="AGGREGATE_EXPIRED"||decision=="CLOCK_UNVERIFIED")terminal=true;}
  void RequireCurrent(){RequireCurrent(null);}
  void RequireCurrent(ProvenanceTrace trace){
   if(trace!=null)trace.At("environment.current");EtherPhaseAAtomic.RequireVerifiedUserEnvironment();
   if(trace!=null)trace.Check("environment.current",true);
   if(trace==null){if(terminal||clock==null||clock.ElapsedTicks>=deadline)throw new InvalidOperationException("TIMEOUT_UNRESOLVED");}
   else if(!trace.Check("preparation.nonterminal",!terminal)||!trace.Check("clock.available",clock!=null)||
     !trace.Check("deadline.current",clock.ElapsedTicks<deadline))throw new InvalidOperationException("TIMEOUT_UNRESOLVED");
  }
  M3RetainedResource ReserveNativeStage(IM3RetainedResource cleanup){
   EtherPhaseAAtomic.RequireVerifiedUserEnvironment();
   var reservation=owner.m8PreparationAccounting.BeginEvidenceWork(NativeStageReservationBytes,this);
   try{return reservation.HandOff(this,cleanup,NativeStageReservationBytes,NativeStageEvidenceBytes);}
   catch{reservation.Complete(0);reservation.Dispose();throw;} // Native acquisition has not started.
  }
  static long Held(M3RetainedResource lease){return lease==null?0:lease.HeldResourceBytes;}
  static long Evidence(M3RetainedResource lease){return lease==null?0:lease.RetainedEvidenceBytes;}
  internal M8AccountingSnapshot ReadAccounting(){
   lock(resourceGate)lock(owner.m8PreparationAccounting.Gate){
    return new M8AccountingSnapshot(work!=null?BootstrapReservationBytes:Held(retainedResource),
     Held(launchTokenReservation),Held(jobPipeReservation),Held(suspendedProcessReservation),Held(childTokenReservation),
     Evidence(launchTokenReservation)+Evidence(jobPipeReservation)+Evidence(suspendedProcessReservation)+Evidence(childTokenReservation)+Evidence(desktopReservation),
     owner.m8PreparationAccounting.Snapshot(),Held(desktopReservation));
   }
  }
  void IPhaseAFixedAcquisitionContext.RequireOriginalOwner(){
   lock(owner.gate){
    if(!owner.OwnsM8Preparation(this,Request)||owner.m8Closing.Contains(this)||NativeAcquisitionInProgress)
     throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
    lock(resourceGate){
     RequireCurrent();
     if(bootstrap==null||retainedResource==null||ownedIoUncertain)
      throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
    }
   }
  }
  IPhaseAFixedProcess IPhaseAFixedAcquisitionContext.CreateSuspended(IntPtr[] childHandles){
   ((IPhaseAFixedAcquisitionContext)this).RequireOriginalOwner();
   PhaseAFixedAdmission.RequireAuthoritativeClaim();
   throw new InvalidOperationException("M8_NATIVE_ACQUISITION_UNAVAILABLE");
  }
  IntPtr[] IPhaseAFixedDisposableAcquisitionContext.GetDisposableChildHandles(){
   ((IPhaseAFixedAcquisitionContext)this).RequireOriginalOwner();
   lock(resourceGate){
    RequireCurrent();
    if(offline==null||!offline.Registered||!jobPipesReady)throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
    return ownedPipes.ChildHandles();
   }
  }
  IPhaseAFixedProcess IPhaseAFixedDisposableAcquisitionContext.CreateDisposableSuspended(IntPtr[] childHandles){
   var acquired=owner.AcquireM8FixedDisposable(this,childHandles);
   Interlocked.Increment(ref FixedAdapterAcquisitions);return acquired;
  }
  internal int FixedAdapterAcquisitions;
  bool IPhaseAFixedDisposableAcquisitionContext.ReconcileDisposable(Stopwatch clock,int milliseconds){
   return offline!=null&&offline.Registered&&owner.ReconcileM8PreparationWithin(this,clock,milliseconds);
  }
  internal sealed class OwnedProcess:IPhaseAFixedProcess {
   readonly M8Preparation preparation;
   readonly EtherPhaseAAtomic process;
   internal OwnedProcess(M8Preparation preparation,EtherPhaseAAtomic process){this.preparation=preparation;this.process=process;}
   public void Resume(){
    if(preparation.ExecutionSelectedImage==null)throw new InvalidOperationException("DISPOSABLE_PROCESS_RESUME_DENIED");
    process.ResumeAuthorizedDisposableOperation(preparation);
   }
   public bool Wait(int milliseconds){if(milliseconds<0)throw new ArgumentOutOfRangeException("milliseconds");return process.Wait((uint)milliseconds);}
   public int ExitCode(){return process.ExitCode();}
   public void Terminate(){throw new InvalidOperationException("M8_MANAGER_RECONCILIATION_REQUIRED");}
   public void Close(){throw new InvalidOperationException("M8_MANAGER_RECONCILIATION_REQUIRED");}
   public bool JobEmpty(){
    lock(preparation.resourceGate){
     if(preparation.JobActiveAfterProcessHandleRelease==0)return true;
     return !preparation.jobCloseAttempted&&preparation.ownedJob!=IntPtr.Zero&&preparation.ObserveJob()==0;
    }
   }
  }
  internal string RetainOfflineLaunchToken(){
   lock(resourceGate){
    if(!LaunchTokenAcquiring||offline==null||!offline.Registered||bootstrap==null||
       retainedResource==null||ownedIoUncertain||Status!="BOOTSTRAP_PARSED_UNVERIFIED")
     return "MANAGER_CONTEXT_INVALID";
    if(launchTokenReservation!=null)return "LAUNCH_TOKEN_ALREADY_ATTEMPTED";
    RequireCurrent();
    if(!bootstrap.TokenCurrent()||!bootstrap.Revalidate())return "ORIGINAL_TOKEN_UNVERIFIED";
    RequireCurrent();
    launchTokenReservation=ReserveNativeStage(new LaunchTokenCleanup(this));
    // The out slot belongs to the charged preparation before Win32 runs.
    // Uncertain return or verification failure leaves that charge registered.
    LaunchTokenAcquisitionError=bootstrap.DuplicateLaunchPrimary(out launchToken);
    launchTokenCreated=LaunchTokenAcquisitionError==0;
    launchCallReturned=true;
    if(!launchTokenCreated)return "LAUNCH_TOKEN_DUPLICATION_FAILED";
    RequireCurrent();
    long sourceId,primaryId;
    if(!bootstrap.VerifyLaunchPrimary(launchToken,out sourceId,out primaryId))
     return "LAUNCH_TOKEN_PROVENANCE_UNVERIFIED";
    launchPrimaryStatistics=BootstrapObjects.TokenStatistics(launchToken);
    RequireCurrent();
    LaunchSourceTokenId=sourceId;
    LaunchPrimaryTokenId=primaryId;
    return "LAUNCH_TOKEN_RETAINED_DISPOSABLE";
   }
  }
  internal string AcquireOfflineSuspendedProcess(SafeFileHandle job,IntPtr[] expectedPipes=null,bool fixedAdapter=false,string verifierImage=null){
   lock(resourceGate){
    if(!SuspendedProcessAcquiring||offline==null||!offline.Registered||ownedIoUncertain||
       bootstrap==null||retainedResource==null||Status!="BOOTSTRAP_PARSED_UNVERIFIED")
     return "MANAGER_CONTEXT_INVALID";
    if(suspendedProcessReservation!=null)return "SUSPENDED_PROCESS_ALREADY_ATTEMPTED";
    RequireCurrent();
    if(launchTokenReservation==null||launchPrimaryStatistics==null||launchToken==null||launchToken.IsClosed||
       !bootstrap.TokenCurrent()||!bootstrap.Revalidate()||
       !BootstrapObjects.Equal(launchPrimaryStatistics,BootstrapObjects.TokenStatistics(launchToken)))
     return "LAUNCH_TOKEN_PROVENANCE_UNVERIFIED";
    bool useOwnedJob=jobPipeReservation!=null;
    if(useOwnedJob?(!jobPipesReady||job!=null):(job==null||job.IsInvalid||job.IsClosed))
     return "SUSPENDED_PROCESS_JOB_INVALID";
    var selected=useOwnedJob?ownedPipes.ChildHandles():null;
    if(fixedAdapter&&(expectedPipes==null||selected==null||expectedPipes.Length!=selected.Length||
       expectedPipes[0]!=selected[0]||expectedPipes[1]!=selected[1]||expectedPipes[2]!=selected[2]))
     return "M8_CHILD_PIPE_ASSOCIATION_INVALID";
    RequireCurrent();
    suspendedProcessReservation=ReserveNativeStage(new SuspendedProcessCleanup(this));
    if(verifierImage!=null)RequireDisposableVerifierImage(verifierImage);
    // Verification references fit the existing 64 KiB process-stage envelope.
    liveProvenance=new AcquisitionReferences();

    // Borrow the exact existing job for this transaction. The preparation owns
    // the acquired process and thread, while the caller keeps job ownership.
    if(!useOwnedJob){
     suspendedProcessJob=job;
     job.DangerousAddRef(ref jobReferenceHeld);
    }
    liveProvenance.CaptureInputs(launchToken.DangerousGetHandle(),useOwnedJob?ownedJob:job.DangerousGetHandle(),selected);
    suspendedProcess=new EtherPhaseAAtomic(useOwnedJob?ownedJob:job.DangerousGetHandle(),this);
    suspendedProcess.BindOriginalAcquisitionDeadline(this,RequireCurrent);
    if(desktopActor!=null){AcquireConfiguredDesktop();suspendedProcess.BindOriginalDisposableDesktop(this,disposableDesktop.QualifiedName);}
    RequireCurrent();
    if(verifierImage==null)suspendedProcess.AcquireDisposableSuspended(launchToken.DangerousGetHandle(),selected);
    else suspendedProcess.AcquireDisposableVerifierSuspended(launchToken.DangerousGetHandle(),verifierImage,selected);
    RegisterDisposableProvenance();
    suspendedProcess.UseOriginalAcquisitionHandles(liveProvenance.CaptureProcess);
    SuspendedProcessContained=suspendedProcess.HasOriginalSuspendedHandles&&suspendedProcess.InJob();
    if(useOwnedJob){
     try{
      ownedPipes.CloseParentWriters();
      JobActiveBeforeTermination=EtherPhaseAJob.ActiveProcesses(ownedJob);
     }
     catch{jobPipesReady=false;throw;}
    }
    RequireCurrent();
    return SuspendedProcessContained?"SUSPENDED_PROCESS_RETAINED_DISPOSABLE":"SUSPENDED_PROCESS_CONTAINMENT_UNVERIFIED";
   }
  }
  internal IPhaseAFixedProcess AcquireFixedDisposable(IntPtr[] childHandles){
   lock(resourceGate){
    string outcome=AcquireOfflineSuspendedProcess(null,childHandles,true,ExecutionSelectedImage);
    if(outcome!="SUSPENDED_PROCESS_RETAINED_DISPOSABLE")throw new InvalidOperationException(outcome);
    outcome=AcquireOfflineChildToken();
    if(outcome!="CHILD_TOKEN_RETAINED_DISPOSABLE")throw new InvalidOperationException(outcome);
    EvaluateAcquisitionProtection();
    RequireCurrent();
    return new OwnedProcess(this,suspendedProcess);
   }
  }
  static bool TokenStatisticsMatch(ProvenanceTrace trace,string name,byte[] expected,byte[] actual){
   bool same=BootstrapObjects.Equal(expected,actual);
   if(trace!=null){
    trace.Check(name,same);
    if(!same&&expected!=null&&actual!=null&&expected.Length>=56&&actual.Length>=56){
     trace.Check(name+".tokenId",BitConverter.ToUInt64(expected,0)==BitConverter.ToUInt64(actual,0));
     trace.Check(name+".authenticationId",BitConverter.ToUInt64(expected,8)==BitConverter.ToUInt64(actual,8));
     trace.Check(name+".modifiedId",BitConverter.ToUInt64(expected,48)==BitConverter.ToUInt64(actual,48));
    }
   }
   return same;
  }
  bool AcquisitionTokensCurrent(ProvenanceTrace trace=null){
   if(trace!=null)trace.At("bootstrap.present");
   return (trace==null?bootstrap!=null:trace.Check("bootstrap.present",bootstrap!=null))&&bootstrap.TokenCurrent(trace)&&
    (trace==null?ChildTokenFromOriginalProcess:trace.Check("childToken.originalSource",ChildTokenFromOriginalProcess))&&
    TokenStatisticsMatch(trace,"launch.statistics",launchPrimaryStatistics,BootstrapObjects.TokenStatistics(launchToken,trace,"launch.query"))&&
    TokenStatisticsMatch(trace,"child.statistics",childPrimaryStatistics,BootstrapObjects.TokenStatistics(childPrimaryToken,trace,"child.query"));
  }
  internal string EvaluateAcquisitionProtection(){
   lock(resourceGate){
    try{
     RequireCurrent();
     if(!AcquisitionTokensCurrent()||suspendedProcess.Wait(0))
      return "ACQUISITION_TOKEN_PROVENANCE_UNVERIFIED";
     if(!bootstrap.Revalidate())return "ACQUISITION_BOOTSTRAP_UNVERIFIED";
     RequireCurrent();
     LaunchTokenProtectionStatus=CheckAcquisitionToken(launchToken,launchPolicyToken);
     RequireCurrent();
     ChildTokenProtectionStatus=CheckAcquisitionToken(childPrimaryToken,childPolicyToken);
     if(disposableDesktop!=null){disposableDesktop.VerifyPolicy(launchPolicyToken.Token);disposableDesktop.VerifyPolicy(childPolicyToken.Token);}
     RequireCurrent();
     if(!AcquisitionTokensCurrent()||suspendedProcess.Wait(0))return "ACQUISITION_TOKEN_PROVENANCE_UNVERIFIED";
     if(!bootstrap.Revalidate())return "ACQUISITION_BOOTSTRAP_UNVERIFIED";
     RequireCurrent();
     if(LaunchTokenProtectionStatus=="ACQUISITION_MUTATION_ALLOWED"||ChildTokenProtectionStatus=="ACQUISITION_MUTATION_ALLOWED")
      return "ACQUISITION_MUTATION_ALLOWED";
     return LaunchTokenProtectionStatus=="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED"&&ChildTokenProtectionStatus==LaunchTokenProtectionStatus
      ? LaunchTokenProtectionStatus : "ACQUISITION_PROTECTION_UNVERIFIED";
    }catch{return "ACQUISITION_PROTECTION_UNVERIFIED";}
   }
  }
  string CheckAcquisitionToken(SafeFileHandle primary,PolicyToken access){
   try{
    if(!access.CaptureOrValidate(primary))return "ACQUISITION_ACCESS_TOKEN_UNVERIFIED";
    bool canMutate=bootstrap.TokenCanMutateHeldChain(access.Token,RequireCurrent);
    RequireCurrent();
    bool privileged=BootstrapObjects.DangerousPrivilegePresent(primary);
    if(canMutate)return "ACQUISITION_MUTATION_ALLOWED";
    if(privileged)return "ACQUISITION_PRIVILEGE_UNVERIFIED";
    return bootstrap.DescriptorPolicy()=="BOOTSTRAP_DESCRIPTOR_MATCH"
     ? "DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED" : "ACQUISITION_BOOTSTRAP_UNVERIFIED";
   }catch{return "ACQUISITION_PROTECTION_UNVERIFIED";}
  }
  // Each duplicate stays in its original primary-token reservation. A close
  // failure keeps the stage charged even if the independent primary closed.
  sealed class PolicyToken {
   internal SafeFileHandle Token;
   byte[] statistics;
   bool attempted,returned,created;
   internal string CloseResult="NOT_ATTEMPTED";
   internal int CloseError;
   internal bool CloseConfirmed{get{return !attempted||CloseResult=="CLOSED"||CloseResult=="NO_HANDLE";}}
   internal bool CaptureOrValidate(SafeFileHandle primary){
    if(!attempted){
     attempted=true;
     created=BootstrapObjects.DuplicatePolicyToken(primary,out Token);
     returned=true;
     if(created)statistics=BootstrapObjects.TokenStatistics(Token);
    }
    return created&&BootstrapObjects.Equal(statistics,BootstrapObjects.TokenStatistics(Token));
   }
   internal void Reconcile(){
    if(CloseConfirmed||CloseResult!="NOT_ATTEMPTED")return;
    if(returned&&!created&&(Token==null||Token.IsInvalid)){CloseResult="NO_HANDLE";return;}
    CloseResult="CLOSE_UNVERIFIED";
    if(Token==null||Token.IsClosed||Token.IsInvalid)return;
    try{
     if(!returned||!created)return;
     if(!BootstrapObjects.CloseHandle(Token.DangerousGetHandle())){
      CloseError=Marshal.GetLastWin32Error();
      CloseResult="CLOSE_FAILED";
      return;
     }
     CloseResult="CLOSED";
    }catch{}
    finally{
     Token.SetHandleAsInvalid();
     if(CloseResult=="CLOSED")Token=null;
    }
   }
  }
  sealed class SuspendedProcessCleanup:IM3RetainedResource {
   readonly M8Preparation preparation;
   internal SuspendedProcessCleanup(M8Preparation preparation){this.preparation=preparation;}
   public bool TryClose(){return preparation.suspendedProcessCleanupConfirmed&&
    (preparation.liveProvenance==null||preparation.liveProvenance.Closed);}
  }
  bool ReconcileSuspendedProcess(Stopwatch watch,int milliseconds){
   if(suspendedProcessReservation==null||suspendedProcessReservation.Closed)return true;
   if(!suspendedProcessCleanupConfirmed){
    Action observeTerminated=null;
    if(jobPipeReservation!=null)observeTerminated=ObserveJobWithTerminatedProcessHandles;
    if(suspendedProcess!=null&&!suspendedProcess.ReconcileAcquiredProcess(watch,milliseconds,observeTerminated))return false;
    if(jobReferenceHeld){
     suspendedProcessJob.DangerousRelease();
     jobReferenceHeld=false;
    }
    suspendedProcessJob=null;
    suspendedProcessCleanupConfirmed=true;
   }
   if(!CloseDisposableVerifierFixtures(watch,milliseconds))return false;
   return suspendedProcessReservation.Reconcile(this);
  }
  void ObserveJobWithTerminatedProcessHandles(){
   if(!JobActiveWithTerminatedProcessHandles.HasValue&&JobQueryError==0)
    JobActiveWithTerminatedProcessHandles=ObserveJob();
  }
  uint? ObserveJob(){
   try{return EtherPhaseAJob.ActiveProcesses(ownedJob);}
   catch(System.ComponentModel.Win32Exception error){
    // Query failure cannot establish emptiness or prevent an independent close.
    if(JobQueryError==0)JobQueryError=error.NativeErrorCode;
    return null;
   }
  }
  internal string AcquireOfflineJobPipes(){
   lock(resourceGate){
    if(!JobPipesAcquiring||offline==null||!offline.Registered||ownedIoUncertain||
       launchTokenReservation==null||launchPrimaryStatistics==null||suspendedProcessReservation!=null)
     return "MANAGER_CONTEXT_INVALID";
    if(jobPipeReservation!=null)return "JOB_PIPES_ALREADY_ATTEMPTED";
    RequireCurrent();
    jobPipeReservation=ReserveNativeStage(new JobPipeCleanup(this));
    EtherPhaseAJob.CreateRetained(ref ownedJob,ref jobCreationReturned);
    RequireCurrent();
    ownedPipes=new PhaseAEtlPipes(220,1024,true,new PhaseAEtlPipes.NativeOperations(),true,true,this);
    ownedPipes.InitializeOwnedEndpoints();
    RequireCurrent();
    jobPipesReady=ownedPipes.InitializationStatus=="READY";
    return jobPipesReady?"JOB_PIPES_RETAINED_DISPOSABLE":"JOB_PIPE_INITIALIZATION_UNVERIFIED";
   }
  }
  sealed class JobPipeCleanup:IM3RetainedResource {
   readonly M8Preparation preparation;
   internal JobPipeCleanup(M8Preparation preparation){this.preparation=preparation;}
   public bool TryClose(){return preparation.jobPipesClosed;}
  }
  bool ReconcilePipes(Stopwatch watch,int milliseconds){
   if(PipeCloseResult=="CLOSE_UNVERIFIED")return false;
   if(ownedPipes==null){PendingIoCompleted=true;PipeCloseResult="NO_OWNER";return true;}
   if(PipeCloseResult=="CLOSED")return true;
   if(!ownedPipes.CloseUnusedChildEndpoints(watch,milliseconds)||!ownedPipes.WaitOwnedIo(watch,milliseconds))return false;
   PendingIoCompleted=true;
   try{
    if(!ownedPipes.CloseOwnedAfterIo(watch,milliseconds))return false;
    PipeCloseResult="CLOSED";
    return true;
   }catch(InvalidOperationException error){
    PipeCloseResult="CLOSE_UNVERIFIED";
    PipeCloseError=error.Message;
    return false;
   }
  }
  bool ReconcileJobPipes(Stopwatch watch,int milliseconds,bool processReferencesReleased){
   if(jobPipeReservation==null){PendingIoCompleted=true;return true;}
   if(jobPipeReservation.Closed)return true;
   if(!jobPipesClosed){
    // Observe Job state separately. A terminated process can still count until
    // its references are gone, and an empty Job proves nothing about pipe I/O.
    if(processReferencesReleased&&ownedJob!=IntPtr.Zero&&JobActiveAfterProcessHandleRelease!=0&&
       PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)>0)
     JobActiveAfterProcessHandleRelease=ObserveJob();
    bool pipesClosed=ReconcilePipes(watch,milliseconds);
    if(!pipesClosed||!processReferencesReleased||!jobCreationReturned||jobCloseAttempted)return false;
    if(ownedJob!=IntPtr.Zero){
     while(JobActiveAfterProcessHandleRelease.HasValue&&JobActiveAfterProcessHandleRelease!=0){
      int remaining=PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds);
      if(remaining==0)return false;
      Thread.Sleep(Math.Min(5,remaining));
      if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
      JobActiveAfterProcessHandleRelease=ObserveJob();
     }
     if(JobActiveAfterProcessHandleRelease!=0)return false;
     if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
     jobCloseAttempted=true;
     JobCloseResult="CLOSE_UNVERIFIED";
     try{EtherPhaseAJob.Close(ownedJob);}
     catch(System.ComponentModel.Win32Exception error){
      JobCloseError=error.NativeErrorCode;
      JobCloseResult="CLOSE_FAILED";
      return false;
     }
     ownedJob=IntPtr.Zero;
     JobCloseResult="CLOSED";
    }else JobCloseResult="NO_HANDLE";
    jobPipesClosed=true;
   }
   return jobPipeReservation.Reconcile(this);
  }
  internal string AcquireOfflineChildToken(){
   lock(resourceGate){
    if(!ChildTokenAcquiring||offline==null||!offline.Registered||ownedIoUncertain||
       suspendedProcess==null||suspendedProcessReservation==null||!SuspendedProcessContained||
       (jobPipeReservation!=null&&!jobPipesReady))
     return "CHILD_TOKEN_ORIGINAL_PROCESS_UNAVAILABLE";
    if(childTokenReservation!=null)return "CHILD_TOKEN_ALREADY_ATTEMPTED";
    RequireCurrent();
    if(launchToken==null||!BootstrapObjects.Equal(launchPrimaryStatistics,BootstrapObjects.TokenStatistics(launchToken)))
     return "LAUNCH_TOKEN_PROVENANCE_UNVERIFIED";
    childTokenReservation=ReserveNativeStage(new ChildTokenCleanup(this));

    // Process creation keeps the trusted runtime caller. Only this query uses
    // the original worker identity: a different runtime principal need not
    // have rights to the worker's token. Reuse the original launch-stage
    // duplicate; neither an ambient token nor a caller-supplied identity wins.
    if(!launchPolicyToken.CaptureOrValidate(launchToken))return "LAUNCH_TOKEN_PROVENANCE_UNVERIFIED";
    childQueryContext=new ChildQueryContext();
    try{
     childQueryContext.Enter(launchPolicyToken.Token);
     RequireCurrent();
     ChildTokenAcquisitionError=suspendedProcess.OpenDisposableChildPrimaryToken(out childPrimaryToken,ref childTokenOpenEntered);
     childTokenOpened=ChildTokenAcquisitionError==0;
     childTokenOpenReturned=true;
    }finally{
     if(!childQueryContext.RestoreAndClose()){
      terminal=true;
      if(!childQueryContext.Restored)ownedIoUncertain=true;
      throw new InvalidOperationException("CHILD_TOKEN_QUERY_CONTEXT_UNVERIFIED");
     }
    }
    if(!childTokenOpened)return "CHILD_TOKEN_OPEN_WIN32_"+ChildTokenAcquisitionError;
    RequireCurrent();
    byte[] observed=BootstrapObjects.TokenStatistics(childPrimaryToken);
    if(BitConverter.ToInt32(observed,24)!=1||suspendedProcess.Wait(0))
     return "CHILD_TOKEN_PROVENANCE_UNVERIFIED";
    RequireCurrent();
    // TokenId is an observation about this token object. Neither a matching
    // TokenId nor logon session establishes the approved security policy.
    ChildPrimaryTokenId=BitConverter.ToInt64(observed,0);
    ChildAuthenticationId=BitConverter.ToInt64(observed,8);
    childPrimaryStatistics=observed;
    liveProvenance.CaptureChildToken(childPrimaryToken.DangerousGetHandle());
    ChildTokenFromOriginalProcess=true;
    return "CHILD_TOKEN_RETAINED_DISPOSABLE";
   }
  }
  sealed class ChildTokenCleanup:IM3RetainedResource {
   readonly M8Preparation preparation;
   internal ChildTokenCleanup(M8Preparation preparation){this.preparation=preparation;}
   public bool TryClose(){
    bool token=preparation.TryCloseChildToken();
    bool context=preparation.childQueryContext==null||preparation.childQueryContext.RestoreAndClose();
    return token&&context&&preparation.childPolicyToken.CloseConfirmed;
   }
  }
  // Temporary verification handles belong to the existing child-stage charge.
  // This synchronous scope never owns the launch token, process or authority.
  // No native close or context-restoration attempt is blindly retried.
  sealed class ChildQueryContext {
   [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
   [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenThreadToken(IntPtr thread,uint access,bool self,out SafeFileHandle token);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool SetThreadToken(IntPtr thread,SafeFileHandle token);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool RevertToSelf();
   [DllImport("kernelbase.dll")]static extern bool CompareObjectHandles(SafeFileHandle first,SafeFileHandle second);
   sealed class Slot {
    internal SafeFileHandle Token;
    bool entered,returned,created,closeAttempted,closed;
    internal int Open(uint access){
     entered=true;created=OpenThreadToken(GetCurrentThread(),access,true,out Token);
     int error=created?0:Marshal.GetLastWin32Error();returned=true;return error;
    }
    internal bool Close(){
     if(closeAttempted)return closed;
     closeAttempted=true;
     if(!entered){closed=true;return true;}
     if(returned&&!created&&(Token==null||Token.IsInvalid)){closed=true;return true;}
     try{
      if(!returned||!created||Token==null||Token.IsClosed||Token.IsInvalid)return false;
      closed=BootstrapObjects.CloseHandle(Token.DangerousGetHandle());return closed;
     }finally{if(Token!=null&&!Token.IsClosed)Token.SetHandleAsInvalid();}
    }
   }
   readonly Slot previous=new Slot(),effective=new Slot(),restored=new Slot();
   bool previousPresent,changeEntered,restoreAttempted;
   uint originalThread;
   internal bool Restored;
   internal void Enter(SafeFileHandle original){
    originalThread=GetCurrentThreadId();
    int error=previous.Open(0x000c); // QUERY | IMPERSONATE for exact restoration.
    if(error!=0&&error!=1008)throw new InvalidOperationException("CHILD_QUERY_ORIGINAL_CONTEXT_UNVERIFIED");
    previousPresent=error==0;
    changeEntered=true; // A native exception also leaves restoration required.
    if(!SetThreadToken(IntPtr.Zero,original))throw new InvalidOperationException("CHILD_QUERY_ACTOR_ASSIGNMENT_FAILED");
    if(effective.Open(8)!=0||!CompareObjectHandles(original,effective.Token))
     throw new InvalidOperationException("CHILD_QUERY_ACTOR_SUBSTITUTED");
   }
   internal bool RestoreAndClose(){
    if(!restoreAttempted){
     restoreAttempted=true;
     if(!changeEntered)Restored=true;
     else if(GetCurrentThreadId()==originalThread){
      try{
       bool returned=previousPresent?SetThreadToken(IntPtr.Zero,previous.Token):RevertToSelf();
       if(returned){int error=restored.Open(8);Restored=previousPresent
        ?error==0&&CompareObjectHandles(previous.Token,restored.Token):error==1008;}
      }catch{Restored=false;}
     }
    }
    // Preserve the restore association if restoration itself is uncertain.
    if(!Restored)return false;
    bool first=effective.Close(),second=restored.Close(),third=previous.Close();
    return first&&second&&third;
   }
  }
  bool TryCloseChildToken(){
   lock(resourceGate){
    if(ChildTokenCloseResult=="CLOSED"||ChildTokenCloseResult=="NO_HANDLE")return true;
    if(ChildTokenCloseResult!="NOT_ATTEMPTED")return false;
    if((!childTokenOpenEntered||childTokenOpenReturned&&!childTokenOpened)&&
       (childPrimaryToken==null||childPrimaryToken.IsInvalid)){
     ChildTokenCloseResult="NO_HANDLE";
     return true;
    }
    ChildTokenCloseResult="CLOSE_UNVERIFIED";
    if(!childTokenOpenReturned||!childTokenOpened||childPrimaryToken==null||childPrimaryToken.IsClosed||childPrimaryToken.IsInvalid){
     if(childPrimaryToken!=null&&!childPrimaryToken.IsClosed)childPrimaryToken.SetHandleAsInvalid();
     return false;
    }
    try{
     if(!BootstrapObjects.CloseHandle(childPrimaryToken.DangerousGetHandle())){
      ChildTokenCloseError=Marshal.GetLastWin32Error();
      ChildTokenCloseResult="CLOSE_FAILED";
      return false;
     }
     ChildTokenCloseResult="CLOSED";
     return true;
    }catch{return false;}
    finally{
     // A failed or ambiguous native close must not become a finalizer retry.
     childPrimaryToken.SetHandleAsInvalid();
     if(ChildTokenCloseResult=="CLOSED")childPrimaryToken=null;
    }
   }
  }
  sealed class LaunchTokenCleanup:IM3RetainedResource {
   readonly M8Preparation preparation;
   internal LaunchTokenCleanup(M8Preparation preparation){this.preparation=preparation;}
   public bool TryClose(){return preparation.TryCloseLaunchToken()&&preparation.launchPolicyToken.CloseConfirmed;}
  }
  bool TryCloseLaunchToken(){
   lock(resourceGate){
    if(LaunchTokenCloseResult=="CLOSED"||LaunchTokenCloseResult=="NO_HANDLE")return true;
    if(LaunchTokenCloseResult!="NOT_ATTEMPTED")return false;
    if(launchCallReturned&&!launchTokenCreated&&(launchToken==null||launchToken.IsInvalid)){
     LaunchTokenCloseResult="NO_HANDLE";
     return true;
    }
    if(!launchCallReturned||!launchTokenCreated||launchToken==null||launchToken.IsClosed||launchToken.IsInvalid){
     LaunchTokenCloseResult="CLOSE_UNVERIFIED";
     if(launchToken!=null&&!launchToken.IsClosed)launchToken.SetHandleAsInvalid();
     return false;
    }
    LaunchTokenCloseResult="CLOSE_UNVERIFIED";
    try{
     if(!BootstrapObjects.CloseHandle(launchToken.DangerousGetHandle())){
      LaunchTokenCloseError=Marshal.GetLastWin32Error();
      LaunchTokenCloseResult="CLOSE_FAILED";
      // Keep the failed outcome and charge. SafeHandle finalization must not
      // retry a close whose native outcome did not confirm release.
      launchToken.SetHandleAsInvalid();
      return false;
     }
     launchToken.SetHandleAsInvalid();
     launchToken=null;
     LaunchTokenCloseResult="CLOSED";
     return true;
    }catch{
     if(launchToken!=null&&!launchToken.IsClosed)launchToken.SetHandleAsInvalid();
     return false;
    }
   }
  }
  internal void CaptureOriginalCaller(){lock(resourceGate){try{EtherPhaseAAtomic.RequireVerifiedUserEnvironment();work=owner.m8PreparationAccounting.BeginEvidenceWork(BootstrapReservationBytes,this);ownedIoUncertain=true;bootstrap=new BootstrapObjects();ownedIoUncertain=false;bootstrap.CaptureCaller();}catch(InvalidOperationException e){Status=e.Message;}catch{Status="ORIGINAL_TOKEN_UNVERIFIED";}}}
  public void Execute(){
   if(Interlocked.CompareExchange(ref authorizedThread,-1,Thread.CurrentThread.ManagedThreadId)!=Thread.CurrentThread.ManagedThreadId||!owner.OwnsM8Preparation(this,Request))throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
   BootstrapObjects objects=bootstrap;
   try{RequireCurrent();if(Status!="NOT_STARTED")return;if(objects==null)throw new InvalidOperationException("ORIGINAL_TOKEN_UNVERIFIED");objects.FinishCallerCapture(RequireCurrent);RequireCurrent();if(!objects.TokenCurrent())throw new InvalidOperationException("ORIGINAL_TOKEN_UNVERIFIED");
    string file=offline==null?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"EtherMemories\T3\FIX_005\deployment-profile.json"):offline.ProfilePath;
    objects.Open(file,RequireCurrent);RequireCurrent();ManagerProtectionStatus=objects.ManagerProtection();RequireCurrent();ConsumeM8DisposableClaim();Status="BOOTSTRAP_PARSED_UNVERIFIED";
   }catch(M1Failure e){Status=e.Message;}catch(ArgumentException){Status="PROFILE_INVALID";}catch(InvalidOperationException e){Status=e.Message;}catch{Status="BOOTSTRAP_IO_UNVERIFIED";}
   finally{if(objects!=null)lock(resourceGate){try{long retained=Status=="BOOTSTRAP_PARSED_UNVERIFIED"?objects.RetainedBytes()+M8DisposableClaimCharge:BootstrapReservationBytes;retainedResource=work.HandOff(this,objects,retained);work=null;}catch{ownedIoUncertain=true;}}}
  }
  BootstrapObjects bootstrap;
  internal sealed class BootstrapObjects:IM3RetainedResource {
   internal string CapturedProfileDigest(){if(!parsed||bytes==null)throw new InvalidOperationException("PROFILE_NOT_PARSED");using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
   [DllImport("kernel32.dll",SetLastError=true)]static extern bool ReadFile(SafeFileHandle h,byte[] b,uint n,out uint read,IntPtr overlapped);
   [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetFilePointerEx(SafeFileHandle h,long distance,out long position,uint method);
   [DllImport("kernel32.dll",SetLastError=true)]internal static extern bool CloseHandle(IntPtr h);
   [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
   [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenThreadToken(IntPtr thread,uint access,bool openAsSelf,out SafeFileHandle token);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out SafeFileHandle token);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool DuplicateToken(SafeFileHandle existing,int level,out SafeFileHandle duplicate);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool DuplicateTokenEx(SafeFileHandle existing,uint desiredAccess,IntPtr attributes,int level,int type,out SafeFileHandle duplicate);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(SafeFileHandle token,int kind,byte[] data,uint length,out uint needed);
   [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool LookupPrivilegeValue(string system,string name,out long luid);
   readonly List<M1Opened> held=new List<M1Opened>(65);byte[] bytes;bool closeUncertain,parsed;
   Stopwatch cleanupClock;
   int cleanupMilliseconds;
   SafeFileHandle token,accessToken;byte[] originalTokenStatistics,accessTokenStatistics;
   // The handle is opened on the caller's thread before dispatch; all token
   // inspection and duplication happen in the original controlled worker.
   internal void CaptureCaller(){if(!OpenThreadToken(GetCurrentThread(),0x000a,true,out token)){int error=Marshal.GetLastWin32Error();if(error!=1008||!OpenProcessToken(GetCurrentProcess(),0x000a,out token))throw new InvalidOperationException("ORIGINAL_TOKEN_UNVERIFIED");}}
   internal void FinishCallerCapture(Action current){current();originalTokenStatistics=TokenStatistics(token);current();if(!DuplicateToken(token,2,out accessToken))throw new InvalidOperationException("ORIGINAL_TOKEN_UNVERIFIED");current();accessTokenStatistics=TokenStatistics(accessToken);current();}
   internal static byte[] TokenStatistics(SafeFileHandle source,ProvenanceTrace trace=null,string name="statistics"){
    uint length;bool valid=source!=null&&!source.IsClosed&&!source.IsInvalid;
    if(trace!=null){trace.At(name+".handle");trace.Check(name+".handle",valid);}if(!valid)throw new InvalidOperationException("ORIGINAL_TOKEN_UNVERIFIED");
    if(trace!=null)trace.At(name+".size");
    bool probe=GetTokenInformation(source,10,null,0,out length);int? code=probe?(int?)null:Marshal.GetLastWin32Error();
    if(trace!=null){trace.NativeOutcome(name+".sizeCall",probe,code);trace.Check(name+".sizeBound",length>=40&&length<=4096);}
    if(length<40||length>4096)throw new InvalidOperationException("ORIGINAL_TOKEN_UNVERIFIED");
    var result=new byte[length];uint actual;if(trace!=null)trace.At(name+".read");
    bool read=GetTokenInformation(source,10,result,length,out actual);code=read?(int?)null:Marshal.GetLastWin32Error();
    if(trace!=null)trace.Check(name+".read",read,code);
    if(!read)throw new InvalidOperationException("ORIGINAL_TOKEN_UNVERIFIED");
    if(trace!=null)trace.Check(name+".length",actual==length);
    if(actual!=length)throw new InvalidOperationException("ORIGINAL_TOKEN_UNVERIFIED");return result;
   }
   internal static bool Equal(byte[] a,byte[] b){if(a==null||b==null||a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
   internal bool TokenCurrent(ProvenanceTrace trace=null){try{return TokenStatisticsMatch(trace,"caller.statistics",originalTokenStatistics,TokenStatistics(token,trace,"caller.query"))&&TokenStatisticsMatch(trace,"access.statistics",accessTokenStatistics,TokenStatistics(accessToken,trace,"access.query"));}catch(Exception error){if(trace!=null)trace.Exception(error);return false;}}
   internal int DuplicateLaunchPrimary(out SafeFileHandle primary){
    const uint launchRights=0x000b; // TOKEN_ASSIGN_PRIMARY | TOKEN_DUPLICATE | TOKEN_QUERY
    if(DuplicateTokenEx(token,launchRights,IntPtr.Zero,2,1,out primary))return 0;
    int error=Marshal.GetLastWin32Error();
    return error==0?-1:error;
   }
   internal static bool DuplicatePolicyToken(SafeFileHandle primary,out SafeFileHandle access){return DuplicateToken(primary,2,out access);}
   internal bool VerifyLaunchPrimary(SafeFileHandle primary,out long sourceId,out long primaryId){
    sourceId=primaryId=0;
    try{
     if(!TokenCurrent())return false;
     byte[] observed=TokenStatistics(primary);
     // TOKEN_STATISTICS starts with TokenId and AuthenticationId. TokenType
     // follows the 64-bit ExpirationTime at byte 24.
     sourceId=BitConverter.ToInt64(originalTokenStatistics,0);
     primaryId=BitConverter.ToInt64(observed,0);
     return sourceId!=primaryId&&BitConverter.ToInt32(observed,24)==1&&
      BitConverter.ToInt64(originalTokenStatistics,8)==BitConverter.ToInt64(observed,8)&&TokenCurrent();
    }catch{return false;}
   }
   internal long RetainedBytes(){checked{long n=1048576+(bytes==null?0:bytes.Length)+(originalTokenStatistics==null?0:originalTokenStatistics.Length)+(accessTokenStatistics==null?0:accessTokenStatistics.Length);foreach(var item in held)n+=2L*(item.Path.Length+item.Original.Security.Length)+256;return n;}}
   internal static bool DangerousPrivilegePresent(SafeFileHandle source){uint length;GetTokenInformation(source,3,null,0,out length);if(length<4||length>65536)throw new InvalidOperationException("TOKEN_PRIVILEGES_UNVERIFIED");byte[] data=new byte[length];uint actual;if(!GetTokenInformation(source,3,data,length,out actual)||actual<4||actual>length)throw new InvalidOperationException("TOKEN_PRIVILEGES_UNVERIFIED");uint count=BitConverter.ToUInt32(data,0);if(count>(actual-4)/12)throw new InvalidOperationException("TOKEN_PRIVILEGES_UNVERIFIED");foreach(string name in new[]{"SeRestorePrivilege","SeTakeOwnershipPrivilege","SeDebugPrivilege","SeTcbPrivilege","SeCreateTokenPrivilege","SeImpersonatePrivilege","SeAssignPrimaryTokenPrivilege","SeLoadDriverPrivilege","SeManageVolumePrivilege","SeRelabelPrivilege","SeSecurityPrivilege"}){long luid;if(!LookupPrivilegeValue(null,name,out luid))throw new InvalidOperationException("TOKEN_PRIVILEGES_UNVERIFIED");for(int i=0;i<count;i++)if(BitConverter.ToInt64(data,4+i*12)==luid)return true;}return false;}
   internal bool TokenCanMutateHeldChain(SafeFileHandle access,Action current){
    foreach(var item in held){
     current();
     // Directory WRITE_DATA/APPEND name rights to create children. Check
     // replacement of the selected child through DELETE_CHILD separately.
     uint rights=WindowsAccess.SelectedMutationRights(item.Directory);
     if(WindowsAccess.CheckAnyHeld(Convert.FromBase64String(item.Original.Security),access.DangerousGetHandle(),rights))return true;
    }
    return false;
   }
   internal string DescriptorPolicy(){try{if(!TokenCurrent()||!Revalidate())return "BOOTSTRAP_PROTECTION_UNVERIFIED";var profile=new RawSecurityDescriptor(Convert.FromBase64String(held[held.Count-1].Original.Security),0);string sid=profile.Owner==null?null:profile.Owner.Value;if(sid!="S-1-5-18"&&sid!="S-1-5-32-544")return "BOOTSTRAP_OWNER_UNVERIFIED";if(profile.DiscretionaryAcl==null||(profile.ControlFlags&ControlFlags.DiscretionaryAclProtected)==0)return "BOOTSTRAP_DACL_UNVERIFIED";return TokenCurrent()&&Revalidate()?"BOOTSTRAP_DESCRIPTOR_MATCH":"BOOTSTRAP_PROTECTION_UNVERIFIED";}catch{return "BOOTSTRAP_PROTECTION_UNVERIFIED";}}
   internal string ManagerProtection(){try{
    if(!TokenCurrent()||!Revalidate())return "MANAGER_PROTECTION_UNVERIFIED";
    // Check selected objects and every held parent separately; a combined
    // AccessCheck denial cannot establish that every mutation right is denied.
    for(int i=0;i<held.Count;i++){var item=held[i];byte[] sd=Convert.FromBase64String(item.Original.Security);uint rights=WindowsAccess.SelectedMutationRights(item.Directory);if(WindowsAccess.CheckAnyHeld(sd,accessToken.DangerousGetHandle(),rights))return "MANAGER_MUTATION_ALLOWED";}
    string policy=DescriptorPolicy();if(policy!="BOOTSTRAP_DESCRIPTOR_MATCH")return policy;
    if(DangerousPrivilegePresent(token))return "MANAGER_PRIVILEGE_UNVERIFIED";
    return TokenCurrent()&&Revalidate()?"MANAGER_PROTECTION_VERIFIED":"MANAGER_PROTECTION_UNVERIFIED";
   }catch{return "MANAGER_PROTECTION_UNVERIFIED";}}
   internal void Open(string file,Action current){
    string directory=Path.GetDirectoryName(file);var drive=new DriveInfo(Path.GetPathRoot(directory));if(drive.DriveType!=DriveType.Fixed||drive.DriveFormat!="NTFS")throw new M1Failure("AUTHORITY_VOLUME_INVALID");
    var paths=new Stack<string>();var cursor=new DirectoryInfo(directory);while(cursor!=null){if(paths.Count>=64)throw new M1Failure("AUTHORITY_CHAIN_BOUND");paths.Push(cursor.FullName);cursor=cursor.Parent;}
    while(paths.Count>0){current();held.Add(M1Native.Open(paths.Pop(),true));}
    current();var profile=M1Native.Open(file,false);held.Add(profile);var buffer=new byte[32769];int count=0;long position;if(!SetFilePointerEx(profile.Handle,0,out position,0))throw new M1Failure("BOOTSTRAP_IO_UNVERIFIED");
    while(count<buffer.Length){current();var part=new byte[buffer.Length-count];uint n;if(!ReadFile(profile.Handle,part,(uint)part.Length,out n,IntPtr.Zero))throw new M1Failure("BOOTSTRAP_IO_UNVERIFIED");if(n==0)break;Buffer.BlockCopy(part,0,buffer,count,(int)n);count+=(int)n;}
    if(count==0||count>32768)throw new ArgumentException("PROFILE_SIZE");bytes=new byte[count];Buffer.BlockCopy(buffer,0,bytes,0,count);ProfileSchema.ReadUntrusted(bytes);foreach(var item in held){current();item.Revalidate();}current();parsed=true;
   }
   internal bool Reconcile(M3RetainedResource reservation,M8Preparation preparation,Stopwatch watch,int milliseconds){
    cleanupClock=watch;
    cleanupMilliseconds=milliseconds;
    try{return reservation.Reconcile(preparation);}
    finally{cleanupClock=null;}
   }
   bool CloseWithinBudget(SafeFileHandle handle){
    if(cleanupClock!=null&&PhaseAFixedProcessLifecycle.CleanupLeft(cleanupClock,cleanupMilliseconds)==0)return false;
    closeUncertain=true;
    if(handle.IsClosed||handle.IsInvalid||!CloseHandle(handle.DangerousGetHandle()))return false;
    handle.SetHandleAsInvalid();
    closeUncertain=false;
    return true;
   }
   public bool TryClose(){
    if(closeUncertain)return false;
    for(int i=held.Count-1;i>=0;i--){
     if(!CloseWithinBudget(held[i].Handle))return false;
     held.RemoveAt(i);
    }
    if(accessToken!=null){if(!CloseWithinBudget(accessToken))return false;accessToken=null;}
    if(token!=null){if(!CloseWithinBudget(token))return false;token=null;}
    originalTokenStatistics=null;accessTokenStatistics=null;bytes=null;
    return true;
   }
   internal bool Revalidate(ProvenanceTrace trace=null){try{
    bool valid=parsed&&bytes!=null;if(trace!=null)trace.Check("bootstrap.parsed",valid);if(!valid)return false;
    for(int i=0;i<held.Count;i++){string stage="bootstrap.object"+i;if(trace!=null)trace.At(stage);held[i].Revalidate();if(trace!=null)trace.Check(stage,true);}
    long p;if(trace!=null)trace.At("bootstrap.seek");bool ok=SetFilePointerEx(held[held.Count-1].Handle,0,out p,0);int? error=ok?(int?)null:Marshal.GetLastWin32Error();
    if(trace!=null)trace.Check("bootstrap.seek",ok,error);if(!ok)return false;
    byte[] read=new byte[bytes.Length+1];int count=0;
    while(count<read.Length){byte[] next=new byte[read.Length-count];uint n;if(trace!=null)trace.At("bootstrap.read");
     ok=ReadFile(held[held.Count-1].Handle,next,(uint)next.Length,out n,IntPtr.Zero);error=ok?(int?)null:Marshal.GetLastWin32Error();
     if(trace!=null)trace.Check("bootstrap.read",ok,error);if(!ok)return false;if(n==0)break;Buffer.BlockCopy(next,0,read,count,(int)n);count+=(int)n;
    }
    if(trace!=null)trace.Check("bootstrap.length",count==bytes.Length);if(count!=bytes.Length)return false;
    for(int i=0;i<count;i++)if(read[i]!=bytes[i]){if(trace!=null)trace.Check("bootstrap.bytes",false);return false;}
    if(trace!=null)trace.Check("bootstrap.bytes",true);return true;
   }catch(Exception error){if(trace!=null)trace.Exception(error);return false;}}
  }
  // Any ownership that cannot be associated with a checked resource remains
  // charged and registered until a genuine reconciliation can be established.
  void MarkOwnedIoUncertain(){lock(resourceGate){ownedIoUncertain=true;}}
  internal void NoteCleanupDeadlineExpired(){CleanupDeadlineExpired=true;}
  internal void HandOffOwnedResource(IM3RetainedResource resource,long bytes){lock(resourceGate){if(terminal||ownedIoUncertain||work==null||retainedResource!=null)throw new InvalidOperationException("M8_HANDOFF_UNAVAILABLE");retainedResource=work.HandOff(this,resource,bytes);work=null;}}
  internal bool ReleaseAfterJoin(Stopwatch watch,int milliseconds){
   ManagedWorkerJoined=true;
   int remaining=PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds);
   if(remaining==0||!Monitor.TryEnter(resourceGate,remaining))return false;
   try{
    terminal=true; // Cleanup may finish in stages. No new acquisition can follow the first release.
    if(ownedIoUncertain||PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
    bool referencesClosed=liveProvenance==null||liveProvenance.Close(watch,milliseconds);
    AbortPendingProvenance();
    bool processClosed=ReconcileSuspendedProcess(watch,milliseconds);
    if(!processClosed&&!SuspendedProcessExited)return false;
    // A confirmed exit (or confirmed absence) lets these owners reconcile
    // independently while retaining the bootstrap association on any failure.
    bool childTokenClosed=ReconcileToken(childTokenReservation,childPolicyToken,watch,milliseconds);
    bool launchTokenClosed=ReconcileToken(launchTokenReservation,launchPolicyToken,watch,milliseconds);
    bool jobPipesReconciled=ReconcileJobPipes(watch,milliseconds,processClosed&&referencesClosed);
    if(!processClosed||!referencesClosed||!jobPipesReconciled||!childTokenClosed||!launchTokenClosed||
       PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
    if(desktopReservation!=null&&!desktopReservation.Closed){
     disposableDesktop.SetCleanupBudget(watch,milliseconds);
     if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0||!desktopReservation.Reconcile(this))return false;
    }
    if(!CloseM8DisposableClaim(watch,milliseconds))return false;
    if(bootstrap!=null&&retainedResource==null){
     if(work==null)return false;
     try{retainedResource=work.HandOff(this,bootstrap,BootstrapReservationBytes);work=null;}catch{return false;}
    }
    if(retainedResource!=null){
     bool closed=bootstrap==null?retainedResource.Reconcile(this):bootstrap.Reconcile(retainedResource,this,watch,milliseconds);
     if(!closed)return false;
     retainedResource=null;
     bootstrap=null;
    }
    if(work!=null){work.Complete(0);work.Dispose();work=null;}
    return true;
   }finally{Monitor.Exit(resourceGate);}
  }
  bool ReconcileToken(M3RetainedResource reservation,PolicyToken policy,Stopwatch watch,int milliseconds){
   if(reservation==null||reservation.Closed)return true;
   if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
   policy.Reconcile();
   return PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)>0&&reservation.Reconcile(this);
  }
  internal bool BootstrapCurrent(){lock(resourceGate){try{RequireCurrent();return bootstrap!=null&&bootstrap.TokenCurrent()&&bootstrap.Revalidate();}catch{return false;}}}
  internal bool OriginalTokenCurrent(){lock(resourceGate){try{RequireCurrent();return bootstrap!=null&&bootstrap.TokenCurrent();}catch{return false;}}}
  internal string ManagerProtection(){lock(resourceGate){try{RequireCurrent();return bootstrap==null?"MANAGER_PROTECTION_UNVERIFIED":bootstrap.ManagerProtection();}catch{return "MANAGER_PROTECTION_UNVERIFIED";}}}
  internal string DescriptorPolicy(){lock(resourceGate){try{RequireCurrent();return bootstrap==null?"BOOTSTRAP_PROTECTION_UNVERIFIED":bootstrap.DescriptorPolicy();}catch{return "BOOTSTRAP_PROTECTION_UNVERIFIED";}}}
 }
 internal string PrepareM8Guarded(M1Request request,out M8Preparation preparation){return PrepareM8Core(request,null,out preparation);}
 internal string PrepareM8Offline(M1Request request,M1OfflineScope scope,out M8Preparation preparation){if(scope==null||!scope.Registered){preparation=null;return "MANAGER_CONTEXT_INVALID";}return PrepareM8Core(request,scope,out preparation);}
 string PrepareM8Core(M1Request request,M1OfflineScope scope,out M8Preparation preparation,M1OfflineScope claimScope=null){
  preparation=null;if(request==null)return "INVALID_REQUEST";long start;
  lock(gate){string key=request.Experiment+":"+request.Attempt;if(attempts.Contains(key))return "ATTEMPT_REPLAY";if(state!="READY")return "RESOURCE_UNRESOLVED";attempts.Add(key);reservationTimestamp=Stopwatch.GetTimestamp();start=aggregate.ElapsedTicks;preparation=new M8Preparation(this,request,m8Session,scope);m8Preparations.Add(preparation);state="RESERVED";}
  try{
   if(claimScope!=null)BindM8DisposableClaim(preparation,claimScope,start);
   preparation.CaptureOriginalCaller();
   string decision=RunWorker(preparation,request.BudgetMs,true,true,start);
   return decision=="WORKER_COMPLETE_CLEANUP_UNVERIFIED"?preparation.Status:decision;
  }finally{lock(gate)preparation.PreparationInProgress=false;}
 }
 internal bool OwnsM8Preparation(M8Preparation preparation,M1Request request){lock(gate)return preparation!=null&&request!=null&&m8Preparations.Contains(preparation)&&preparation.Original(this,request,m8Session);}
 internal PhaseAAtomicFixedProcessOperations CreateM8FixedProcessOperations(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation))
    throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
   return new PhaseAAtomicFixedProcessOperations(preparation);
  }
 }
 internal PhaseAAtomicFixedProcessOperations CreateM8DisposableFixedProcessOperations(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation))
    throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
   return PhaseAAtomicFixedProcessOperations.BindDisposable(preparation);
  }
 }
 IPhaseAFixedProcess AcquireM8FixedDisposable(M8Preparation preparation,IntPtr[] childHandles){
  lock(gate){
   if(!OwnsM8Preparation(preparation,preparation.Request)||m8Closing.Contains(preparation)||
      preparation.PreparationInProgress||preparation.NativeAcquisitionInProgress)
    throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
   preparation.SuspendedProcessAcquiring=true;
   preparation.ChildTokenAcquiring=true;
  }
  try{return preparation.AcquireFixedDisposable(childHandles);}
  finally{lock(gate){preparation.SuspendedProcessAcquiring=false;preparation.ChildTokenAcquiring=false;}}
 }
 internal string RetainM8OfflineLaunchToken(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.NativeAcquisitionInProgress)
    return "MANAGER_CONTEXT_INVALID";
   preparation.LaunchTokenAcquiring=true;
  }
  try{return preparation.RetainOfflineLaunchToken();}
  catch(InvalidOperationException error){return error.Message;}
  catch{return "LAUNCH_TOKEN_ACQUISITION_UNVERIFIED";}
  finally{lock(gate)preparation.LaunchTokenAcquiring=false;}
 }
 internal string AcquireM8OfflineSuspendedProcess(M8Preparation preparation,M1Request request,SafeFileHandle job){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.NativeAcquisitionInProgress)
    return "MANAGER_CONTEXT_INVALID";
   preparation.SuspendedProcessAcquiring=true;
  }
  try{return preparation.AcquireOfflineSuspendedProcess(job);}
  catch(System.ComponentModel.Win32Exception error){return "SUSPENDED_PROCESS_WIN32_"+error.NativeErrorCode;}
  catch(InvalidOperationException error){return error.Message;}
  catch{return "SUSPENDED_PROCESS_ACQUISITION_UNVERIFIED";}
  finally{lock(gate)preparation.SuspendedProcessAcquiring=false;}
 }
 internal string AcquireM8OfflineChildToken(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||
      preparation.NativeAcquisitionInProgress)
    return "MANAGER_CONTEXT_INVALID";
   preparation.ChildTokenAcquiring=true;
  }
  try{return preparation.AcquireOfflineChildToken();}
  catch(InvalidOperationException error){return error.Message;}
  catch{return "CHILD_TOKEN_ACQUISITION_UNVERIFIED";}
  finally{lock(gate)preparation.ChildTokenAcquiring=false;}
 }
 internal string AcquireM8OfflineJobPipes(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.NativeAcquisitionInProgress)
    return "MANAGER_CONTEXT_INVALID";
   preparation.JobPipesAcquiring=true;
  }
  try{return preparation.AcquireOfflineJobPipes();}
  catch(System.ComponentModel.Win32Exception error){return "JOB_PIPE_WIN32_"+error.NativeErrorCode;}
  catch(InvalidOperationException error){return error.Message;}
  catch{return "JOB_PIPE_ACQUISITION_UNVERIFIED";}
  finally{lock(gate)preparation.JobPipesAcquiring=false;}
 }
 internal bool ValidateM8Bootstrap(M8Preparation preparation,M1Request request){lock(gate)return OwnsM8Preparation(preparation,request)&&preparation.BootstrapCurrent();}
 internal bool ValidateM8OriginalToken(M8Preparation preparation,M1Request request){lock(gate)return OwnsM8Preparation(preparation,request)&&preparation.OriginalTokenCurrent();}
 internal string CheckM8ManagerProtection(M8Preparation preparation,M1Request request){lock(gate)return OwnsM8Preparation(preparation,request)?preparation.ManagerProtection():"MANAGER_CONTEXT_INVALID";}
 internal string CheckM8AcquisitionProtection(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.NativeAcquisitionInProgress)
    return "MANAGER_CONTEXT_INVALID";
   return preparation.EvaluateAcquisitionProtection();
  }
 }
 internal string CheckM8BootstrapDescriptor(M8Preparation preparation,M1Request request){lock(gate)return OwnsM8Preparation(preparation,request)?preparation.DescriptorPolicy():"MANAGER_CONTEXT_INVALID";}
 internal bool HandOffM8Resource(M8Preparation preparation,M1Request request,IM3RetainedResource resource,long bytes){lock(gate){if(!OwnsM8Preparation(preparation,request))return false;try{preparation.HandOffOwnedResource(resource,bytes);return true;}catch(InvalidOperationException){return false;}}}
 internal long M8ReservedBytes(M8Preparation preparation){lock(gate){if(preparation==null||!m8Preparations.Contains(preparation)||!preparation.Original(this,preparation.Request,m8Session))throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");return m8PreparationAccounting.Snapshot().ChargedBytes;}}
 internal M8AccountingSnapshot ReadM8Accounting(M8Preparation preparation,M1Request request){
  lock(gate){
   if(preparation==null||request==null||!preparation.Original(this,request,m8Session)||
      (!m8Preparations.Contains(preparation)&&!m8EvidenceOwners.Contains(preparation)))
    throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
  }
  return preparation.ReadAccounting();
 }
 internal bool ReconcileM8Preparation(M8Preparation preparation,int milliseconds){
  return ReconcileM8PreparationWithin(preparation,Stopwatch.StartNew(),milliseconds);
 }
 bool ReconcileM8PreparationWithin(M8Preparation preparation,Stopwatch watch,int milliseconds){
  if(preparation==null||watch==null||!watch.IsRunning||milliseconds<1||milliseconds>5000||
     !Monitor.TryEnter(gate,PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)))return false;
  try{
   if(!m8Preparations.Contains(preparation)||!preparation.Original(this,preparation.Request,m8Session)||
      preparation.PreparationInProgress||preparation.NativeAcquisitionInProgress||
      preparation.AuthorizationReserved||preparation.ExecutionControllerBusy||!m8Closing.Add(preparation))return false;
   preparation.AbortAvailableAuthorization();
  }finally{Monitor.Exit(gate);}
  try{
   if(!WaitForFixedProcessWorker(preparation,milliseconds,watch))return false;
   try{if(!preparation.ReleaseAfterJoin(watch,milliseconds))return false;ReleaseFixedProcessWorker(preparation);}catch{return false;}
   bool hasEvidence=preparation.ReadAccounting().RetainedEvidenceBytes!=0;
   lock(gate){
    if(Object.ReferenceEquals(retainedWorker,preparation))return false;
    if(hasEvidence)m8EvidenceOwners.Add(preparation);
    ReleaseM8ExecutionAssociations(preparation);
    return m8Preparations.Remove(preparation);
   }
  }finally{
   if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)preparation.NoteCleanupDeadlineExpired();
   lock(gate)m8Closing.Remove(preparation);
  }
 }
}
