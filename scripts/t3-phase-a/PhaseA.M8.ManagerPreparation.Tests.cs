using System;
using System.Reflection;
using System.Threading;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.M3;
using EtherMemories.PhaseA.M8;
public static class M8ManagerPreparationTests {
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenThreadToken(IntPtr thread,uint access,bool self,out SafeFileHandle token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool SetThreadToken(IntPtr thread,SafeFileHandle token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool RevertToSelf();
 public static void ChildQueryContext(){
  var type=typeof(PhaseAIndependentControl.M8Preparation).GetNestedType("ChildQueryContext",BindingFlags.NonPublic);
  Need(type!=null,"ORIGINAL_CHILD_QUERY_CONTEXT_MISSING");
  const BindingFlags calls=BindingFlags.Instance|BindingFlags.NonPublic;
  SafeFileHandle primary;Need(OpenProcessToken(GetCurrentProcess(),10,out primary),"QUERY_CONTEXT_PRIMARY_OPEN");
  using(primary){
   IntPtr raw;Need(DuplicateToken(primary.DangerousGetHandle(),2,out raw),"QUERY_CONTEXT_DUPLICATE");
   using(var intended=new SafeFileHandle(raw,true)){
    for(int incoming=0;incoming<2;incoming++){
     SafeFileHandle incomingToken=null;
     if(incoming==1){IntPtr incomingRaw;Need(DuplicateToken(primary.DangerousGetHandle(),2,out incomingRaw),"QUERY_CONTEXT_INCOMING_DUPLICATE");incomingToken=new SafeFileHandle(incomingRaw,true);Need(!CompareObjectHandles(incomingToken,intended)&&SetThreadToken(IntPtr.Zero,incomingToken),"QUERY_CONTEXT_INCOMING_SET");}
     object context=Activator.CreateInstance(type,true);
     try{
      type.GetMethod("Enter",calls).Invoke(context,new object[]{intended});
      SafeFileHandle observed;Need(OpenThreadToken(GetCurrentThread(),8,true,out observed),"QUERY_CONTEXT_EFFECTIVE_MISSING");
      using(observed)Need(CompareObjectHandles(observed,intended),"QUERY_CONTEXT_WRONG_TOKEN_OBJECT");
      Need((bool)type.GetMethod("RestoreAndClose",calls).Invoke(context,null),"QUERY_CONTEXT_NOT_RESTORED_CLOSED");
      Need((bool)type.GetMethod("RestoreAndClose",calls).Invoke(context,null),"QUERY_CONTEXT_REPEAT_NOT_IDEMPOTENT");
      bool present=OpenThreadToken(GetCurrentThread(),8,true,out observed);int error=Marshal.GetLastWin32Error();
      using(observed)Need(incoming==1?present&&CompareObjectHandles(observed,incomingToken):!present&&error==1008,"QUERY_CONTEXT_ORIGINAL_NOT_RESTORED");
     }finally{Need(RevertToSelf(),"QUERY_CONTEXT_TEST_REVERT");if(incomingToken!=null)incomingToken.Dispose();}
    }
    // Actual capture, then injected loss of checked custody: no native close retry.
    object uncertain=Activator.CreateInstance(type,true);type.GetMethod("Enter",calls).Invoke(uncertain,new object[]{intended});
    var probe=type.GetField("effective",calls).GetValue(uncertain);
    var token=(SafeFileHandle)probe.GetType().GetField("Token",calls).GetValue(probe);token.Dispose();
    Need(!(bool)type.GetMethod("RestoreAndClose",calls).Invoke(uncertain,null),"QUERY_CONTEXT_LOST_HANDLE_ACCEPTED");
    Need(!(bool)type.GetMethod("RestoreAndClose",calls).Invoke(uncertain,null),"QUERY_CONTEXT_LOST_HANDLE_RETRIED");
    Need((bool)type.GetField("Restored",calls).GetValue(uncertain),"QUERY_CONTEXT_LOST_HANDLE_PREVENTED_RESTORE");
    object failed=Activator.CreateInstance(type,true);
    bool denied=false;using(var invalid=new SafeFileHandle(new IntPtr(-1234),false)){
     try{type.GetMethod("Enter",calls).Invoke(failed,new object[]{invalid});}catch(TargetInvocationException error){denied=error.InnerException.Message=="CHILD_QUERY_ACTOR_ASSIGNMENT_FAILED";}
    }
    Need(denied&&(bool)type.GetMethod("RestoreAndClose",calls).Invoke(failed,null),"QUERY_CONTEXT_FAILED_ASSIGNMENT_NOT_RESTORED");
    object ambiguous=Activator.CreateInstance(type,true);type.GetMethod("Enter",calls).Invoke(ambiguous,new object[]{intended});
    type.GetField("restoreAttempted",calls).SetValue(ambiguous,true); // Inject an ambiguous in-flight restore outcome.
    Need(!(bool)type.GetMethod("RestoreAndClose",calls).Invoke(ambiguous,null),"QUERY_CONTEXT_AMBIGUOUS_RESTORE_ACCEPTED");
    Need(!(bool)type.GetMethod("RestoreAndClose",calls).Invoke(ambiguous,null),"QUERY_CONTEXT_AMBIGUOUS_RESTORE_RETRIED");
    Need(RevertToSelf(),"QUERY_CONTEXT_INJECTED_RESTORE_TEST_RESET");
    // Test harness alone settles the modeled outcome and releases its probes.
    type.GetField("Restored",calls).SetValue(ambiguous,true);
    Need((bool)type.GetMethod("RestoreAndClose",calls).Invoke(ambiguous,null),"QUERY_CONTEXT_INJECTED_PROBES_NOT_CLOSED");
   }
  }
  Console.WriteLine("PASS child query uses exact original token object; no-thread/existing-thread restoration; checked close and uncertainty latch");
 }
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool DuplicateToken(IntPtr token,int level,out IntPtr duplicate);
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
 [DllImport("kernel32.dll",SetLastError=true)]static extern uint GetProcessId(IntPtr process);
 [DllImport("kernel32.dll",SetLastError=true)]static extern uint GetProcessIdOfThread(IntPtr thread);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool DuplicateHandle(IntPtr sourceProcess,SafeFileHandle source,IntPtr targetProcess,out SafeFileHandle copy,uint access,bool inherit,uint options);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out SafeFileHandle token);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetHandleInformation(IntPtr handle,out uint flags);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetHandleInformation(IntPtr handle,uint mask,uint flags);
 [DllImport("kernelbase.dll")]static extern bool CompareObjectHandles(SafeFileHandle first,SafeFileHandle second);
 [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]static extern IntPtr CreateEventW(IntPtr attributes,bool manual,bool initial,string name);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetEvent(IntPtr handle);
 sealed class Resource:IM3RetainedResource {internal bool Fail,Throw,Closed; public bool TryClose(){if(Throw)throw new Exception("CLOSE_UNCERTAIN");if(Fail)return false;Closed=true;return true;}}
 static void Reject(Action action,string message){try{action();}catch(InvalidOperationException){return;}throw new Exception(message);}
 static void HandoffTests(){
  var pool=new M3OfflineAccounting();var owner=new object();var foreign=new object();var resource=new Resource();var work=pool.BeginEvidenceWork(8L*1048576,owner);
  Reject(()=>work.HandOff(foreign,resource,1048576),"FOREIGN_HANDOFF_ACCEPTED");Need(pool.Snapshot().ParseBusy&&pool.Snapshot().ChargedBytes==8L*1048576,"FOREIGN_CHANGED_RESERVATION");
  var retained=work.HandOff(owner,resource,1048576);Need(!pool.Snapshot().ParseBusy&&pool.Snapshot().ChargedBytes==1048576,"HANDOFF_ACCOUNTING");
  Reject(()=>work.HandOff(owner,resource,1048576),"DUPLICATE_HANDOFF_ACCEPTED");Need(!retained.Reconcile(foreign),"FOREIGN_RECONCILED_LEASE");
  Reject(()=>pool.BeginEvidenceWork(16L*1048576),"RETAINED_CAPACITY_OVERCOMMITTED");using(var second=pool.BeginEvidenceWork(15L*1048576)){second.Complete(0);}Need(pool.Snapshot().ChargedBytes==1048576,"RETAINED_CAPACITY_LOST");
  resource.Fail=true;Need(!retained.Reconcile(owner),"UNCERTAIN_CLEANUP_ACCEPTED");Need(pool.Snapshot().ChargedBytes==1048576&&!resource.Closed,"UNCERTAIN_CHARGE_RELEASED");
  resource.Fail=false;resource.Throw=true;Need(!retained.Reconcile(owner)&&pool.Snapshot().ChargedBytes==1048576,"THROWN_CLEANUP_RELEASED");resource.Throw=false;Need(retained.Reconcile(owner)&&resource.Closed&&pool.Snapshot().ChargedBytes==0,"RECONCILIATION_FAILED");Need(!retained.Reconcile(owner),"DUPLICATE_RECONCILE_ACCEPTED");
 }
 static void TokenCaptureDeadline(){
  var resource=new PhaseAIndependentControl.M8Preparation.BootstrapObjects();resource.CaptureCaller();int checks=0;bool expired=false;
  try{resource.FinishCallerCapture(()=>{checks++;if(checks==2){Thread.Sleep(20);throw new InvalidOperationException("TIMEOUT_UNRESOLVED");}});}catch(InvalidOperationException e){expired=e.Message=="TIMEOUT_UNRESOLVED";}
  Need(expired&&!resource.TokenCurrent(),"EXPIRED_TOKEN_CAPTURE_BECAME_CURRENT");var duplicate=resource.GetType().GetField("accessToken",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(resource);Need(duplicate==null,"DUPLICATE_AFTER_DEADLINE");Need(resource.TryClose(),"EXPIRED_TOKEN_HANDLE_NOT_CLOSED");
 }
 static void AtomicUncertainClose(){
  var t=typeof(EtherPhaseAAtomic);var instance=(EtherPhaseAAtomic)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);var flags=BindingFlags.Instance|BindingFlags.NonPublic;t.GetField("processLock",flags).SetValue(instance,new object());var invalid=new IntPtr(0x12345678);var close=t.GetMethod("CloseOwned",flags);foreach(string role in new[]{"process","thread"}){var field=t.GetField(role,flags);field.SetValue(instance,invalid);Need((int)close.Invoke(instance,new object[]{role})!=0,"INVALID_CLOSE_SUCCEEDED:"+role);Need((IntPtr)field.GetValue(instance)==invalid,"UNCERTAIN_OWNERSHIP_LOST:"+role);}Reject(()=>instance.Wait(0),"UNCERTAIN_PROCESS_REUSED");Reject(()=>instance.Resume(),"UNCERTAIN_THREAD_REUSED");
 }
 static void AtomicWaitOwnership(){
  var t=typeof(EtherPhaseAAtomic);var instance=(EtherPhaseAAtomic)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);var flags=BindingFlags.Instance|BindingFlags.NonPublic;t.GetField("processLock",flags).SetValue(instance,new object());IntPtr signal=CreateEventW(IntPtr.Zero,true,false,null);Need(signal!=IntPtr.Zero,"WAIT_FIXTURE_FAILED");t.GetField("process",flags).SetValue(instance,signal);var users=t.GetField("activeProcessWaits",flags);Need(users!=null,"WAIT_OWNERSHIP_MISSING");bool waited=false;var waiter=new Thread(()=>{waited=instance.Wait(5000);});waiter.Start();var watch=System.Diagnostics.Stopwatch.StartNew();while((int)users.GetValue(instance)==0&&watch.ElapsedMilliseconds<3000)Thread.Sleep(1);Need((int)users.GetValue(instance)>0,"WAIT_DID_NOT_START");var close=t.GetMethod("CloseOwned",flags);Need((int)close.Invoke(instance,new object[]{"process"})!=0,"ACTIVE_HANDLE_CLOSED");Need(SetEvent(signal)&&waiter.Join(5000)&&waited,"WAIT_DID_NOT_COMPLETE");Need((int)close.Invoke(instance,new object[]{"process"})==0,"WAIT_HANDLE_NOT_CLOSED");
 }
 static void AtomicDeferredClose(){int thread=0,process=0;var state=PhaseAHandleCloseState.CreateInjected(role=>{if(role=="thread"){thread++;return 0;}process++;return process==1?Int32.MinValue:0;});var first=state.CloseObserved();Need(first.ThreadClose=="CLOSED"&&first.ProcessClose=="DEFERRED","ACTIVE_CLOSE_NOT_DEFERRED");var second=state.CloseObserved();Need(second.ThreadClose=="CLOSED"&&second.ProcessClose=="CLOSED"&&thread==1&&process==2,"DEFERRED_CLOSE_NOT_RECONCILED");int failed=0;var bad=PhaseAHandleCloseState.CreateInjected(role=>{if(role=="process")failed++;return role=="process"?6:0;});bad.CloseObserved();bad.CloseObserved();Need(failed==1,"FAILED_NATIVE_CLOSE_RETRIED");}
 static void SuspendCount(){Need(EtherPhaseAAtomic.ResumeReleased(1)&&!EtherPhaseAAtomic.ResumeReleased(0)&&!EtherPhaseAAtomic.ResumeReleased(2)&&!EtherPhaseAAtomic.ResumeReleased(UInt32.MaxValue),"SUSPEND_COUNT_CLASSIFICATION");}
 static MethodInfo Get(string name){var m=typeof(PhaseAIndependentControl).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance);if(m==null)throw new Exception("MANAGER_PREPARATION_MISSING:"+name);return m;}
 static object Call(PhaseAIndependentControl owner,string name,object[] args){try{return Get(name).Invoke(owner,args);}catch(TargetInvocationException e){throw e.InnerException;}}
 static void Need(bool b,string s){if(!b)throw new Exception(s);}
 public static string LaunchTokenOwnership(byte[] profile){
  var prepared=PrepareLaunchTokenFixture(profile);
  var manager=prepared.Item1;
  var preparation=prepared.Item2;
  var request=preparation.Request;
  var copy=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);
  var foreign=new PhaseAIndependentControl(30000);
  try{
   long before=manager.M8ReservedBytes(preparation);
   Need(foreign.RetainM8OfflineLaunchToken(preparation,request)=="MANAGER_CONTEXT_INVALID","FOREIGN_MANAGER_RETAINED_LAUNCH_TOKEN");
   Need(manager.RetainM8OfflineLaunchToken(preparation,copy)=="MANAGER_CONTEXT_INVALID","COPIED_REQUEST_RETAINED_LAUNCH_TOKEN");
   Need(manager.M8ReservedBytes(preparation)==before,"REJECTED_LAUNCH_CHARGED");
   string status=manager.RetainM8OfflineLaunchToken(preparation,request);
   Need(status=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","LAUNCH_TOKEN_NOT_RETAINED:"+status);
   Need(preparation.LaunchSourceTokenId!=preparation.LaunchPrimaryTokenId,"DUPLICATE_HANDLE_MISTAKEN_FOR_NEW_PRIMARY_TOKEN");
   long retained=manager.M8ReservedBytes(preparation);
   Need(retained==before+65536,"LAUNCH_TOKEN_UNACCOUNTED");
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_ALREADY_ATTEMPTED"&&manager.M8ReservedBytes(preparation)==retained,"SECOND_LAUNCH_TOKEN_ACQUIRED");
   Need(!foreign.ReconcileM8Preparation(preparation,1000)&&preparation.LaunchTokenCloseResult=="NOT_ATTEMPTED","FOREIGN_MANAGER_CLOSED_LAUNCH_TOKEN");
  }finally{Need(manager.ReconcileM8Preparation(preparation,5000),"LAUNCH_TOKEN_NOT_RECONCILED");}
  Need(preparation.LaunchTokenCloseResult=="CLOSED"&&!manager.ReconcileM8Preparation(preparation,1000),"LAUNCH_TOKEN_CLOSE_NOT_CONFIRMED_ONCE");
  Need(ManagerPool(manager).Snapshot().ChargedBytes==4096,"LAUNCH_TOKEN_LIVE_CHARGE_NOT_RELEASED");
  Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="MANAGER_CONTEXT_INVALID","RECONCILED_PREPARATION_RETAINED_LAUNCH_TOKEN");
  LaunchTokenNativeFailure(profile);
  LaunchTokenCapacity(profile);
  LaunchTokenUncertainClose(profile);
  return "PASS AL-02 native primary-token ownership, foreign/copied/stale denial, native acquisition failure and checked cleanup";
 }
 public static string IntegratedNative(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  var copied=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);
  var foreign=new PhaseAIndependentControl(30000);
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  var pool=ManagerPool(manager);
  long bootstrap=manager.ReadM8Accounting(preparation,request).BootstrapBytes;
  SafeFileHandle heldWriter=null;
  try{
   Need(manager.ValidateM8Bootstrap(preparation,request)&&manager.ValidateM8OriginalToken(preparation,request),"ADAPTER_BOOTSTRAP_LOST");
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","ADAPTER_NATIVE_RESOURCES_NOT_READY");
   var adapter=manager.CreateM8DisposableFixedProcessOperations(preparation,request);
   var worker=new PhaseAFixedTransportWorker(adapter);
   var lifecycle=worker.ProcessLifecycle;
   var q=PhaseAWorkerRequest.Parse(new System.Collections.Hashtable{
    {"schema","phasea.worker.synthetic.v1"},{"experiment",request.Experiment},{"attempt",request.Attempt},
    {"operation","CONTROLLED_WAIT"},{"budgetMs",500},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});
   Need(!worker.Bind(q,manager,"test")&&!worker.OwnerCreated&&!worker.RequestStarted,
    "SUSPENDED_DISPOSABLE_ADAPTER_COULD_ENTER_TRANSPORT");
   Need(FixedAdapterDenial(()=>{IntPtr read,write;adapter.CreatePair(out read,out write);})=="M8_MANAGER_PIPE_OWNER_REQUIRED",
    "FIXED_WORKER_CREATED_COMPETING_PIPE_OWNER");
   var pipes=(PhaseAEtlPipes)preparation.GetType().GetField("ownedPipes",fields).GetValue(preparation);
   long fill=M3OfflineAccounting.CapacityBytes-manager.M8ReservedBytes(preparation);
   lock(pool.Gate)pool.Charge(fill);
   try{Need(FixedAdapterDenial(()=>lifecycle.AcquireDisposableSuspended())=="M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE"&&
    preparation.GetType().GetField("suspendedProcess",fields).GetValue(preparation)==null,"FIXED_WORKER_CREATED_PROCESS_WITHOUT_ACCOUNTING");}
   finally{lock(pool.Gate)pool.ReturnTransient(fill);}
   Need(FixedAdapterDenial(()=>foreign.CreateM8DisposableFixedProcessOperations(preparation,request))=="MANAGER_CONTEXT_INVALID"&&
    FixedAdapterDenial(()=>manager.CreateM8DisposableFixedProcessOperations(preparation,copied))=="MANAGER_CONTEXT_INVALID","FIXED_WORKER_ACCEPTED_FOREIGN_ASSOCIATION");
   var handles=pipes.ChildHandles();
   handles[0]=handles[1];
   Need(FixedAdapterDenial(()=>adapter.CreateSuspended(handles))=="M8_CHILD_PIPE_ASSOCIATION_INVALID","FIXED_WORKER_ACCEPTED_SUBSTITUTED_PIPE");
   heldWriter=CopyLocalHandle(pipes.StdoutWrite);
   var child=lifecycle.AcquireDisposableSuspended();
   Need(!child.Wait(0)&&preparation.ChildTokenFromOriginalProcess&&preparation.SuspendedProcessContained&&
    FixedAdapterDenial(()=>child.Resume())=="DISPOSABLE_PROCESS_RESUME_DENIED","FIXED_WORKER_DID_NOT_BIND_SUSPENDED_CHILD");
   Need(FixedAdapterDenial(()=>child.Close())=="M8_MANAGER_RECONCILIATION_REQUIRED","FIXED_WORKER_CAN_CLOSE_OUTSIDE_MANAGER");
   TrackAccounting("adapter-complete",manager,preparation,bootstrap,65536,65536,65536,65536,0);
   Need(preparation.LaunchTokenProtectionStatus=="ACQUISITION_MUTATION_ALLOWED"&&
    preparation.ChildTokenProtectionStatus=="ACQUISITION_MUTATION_ALLOWED"&&!preparation.ChildTokenSecurityPolicyVerified,
    "HELD_TOKEN_MUTATION_RIGHTS_NOT_OBSERVED");
   var originalField=preparation.GetType().GetField("childPrimaryToken",fields);
   var original=originalField.GetValue(preparation);
   SafeFileHandle substitute;
   Need(OpenProcessToken(GetCurrentProcess(),8,out substitute),"POLICY_SUBSTITUTE_TOKEN_NOT_OPENED");
   using(substitute){
    originalField.SetValue(preparation,substitute);
    try{Need(manager.CheckM8AcquisitionProtection(preparation,request)=="ACQUISITION_TOKEN_PROVENANCE_UNVERIFIED","TOKEN_POLICY_ACCEPTED_SUBSTITUTE");}
    finally{originalField.SetValue(preparation,original);}
   }
   Need(manager.CheckM8AcquisitionProtection(preparation,request)=="ACQUISITION_MUTATION_ALLOWED"&&
    manager.CheckM8AcquisitionProtection(preparation,copied)=="MANAGER_CONTEXT_INVALID","ORIGINAL_TOKEN_POLICY_NOT_REVALIDATED");
   Need(FixedAdapterDenial(()=>manager.CreateM8FixedProcessOperations(preparation,request))=="ADMISSION_AUTHORITY_UNAVAILABLE"&&
    !preparation.ProductionAuthorityVerified&&!preparation.SetupPermitIssued,"FIXED_WORKER_PROMOTED_DISPOSABLE_ACQUISITION");
   pipes.StartReaders();
   Need(!lifecycle.Reconcile(System.Diagnostics.Stopwatch.StartNew(),200)&&preparation.SuspendedProcessExited&&
    preparation.CleanupDeadlineExpired&&!preparation.PendingIoCompleted&&preparation.JobCloseResult=="NOT_ATTEMPTED",
    "ADAPTER_DID_NOT_RETAIN_PENDING_IO_ON_SHARED_DEADLINE");
   TrackAccounting("adapter-pending-io",manager,preparation,bootstrap,0,65536,0,0,3L*4096);
   heldWriter.Dispose();
   bool left=false,right=false;
   using(var start=new ManualResetEvent(false)){
    var first=new Thread(()=>{start.WaitOne();left=lifecycle.Reconcile(System.Diagnostics.Stopwatch.StartNew(),5000);}){IsBackground=true};
    var second=new Thread(()=>{start.WaitOne();right=manager.ReconcileM8Preparation(preparation,5000);}){IsBackground=true};
    first.Start();
    second.Start();
    start.Set();
    Need(first.Join(6000)&&second.Join(6000)&&left!=right,"ADAPTER_AND_MANAGER_DID_NOT_SHARE_EXCLUSIVITY");
   }
   Need(!lifecycle.Reconcile(System.Diagnostics.Stopwatch.StartNew(),5000),"FIXED_WORKER_DID_NOT_RECONCILE_EXACTLY_ONCE");
   var close=preparation.SuspendedProcessClose;
   Need(preparation.SuspendedProcessExited&&close.ProcessClose=="CLOSED"&&close.ThreadClose=="CLOSED"&&
    preparation.JobActiveBeforeTermination==1&&preparation.JobActiveWithTerminatedProcessHandles<=1&&
    preparation.JobActiveAfterProcessHandleRelease==0&&preparation.JobCloseResult=="CLOSED"&&preparation.PipeCloseResult=="CLOSED"&&
    preparation.LaunchTokenCloseResult=="CLOSED"&&preparation.ChildTokenCloseResult=="CLOSED"&&
    preparation.LaunchPolicyTokenCloseResult=="CLOSED"&&preparation.ChildPolicyTokenCloseResult=="CLOSED",
    "FIXED_WORKER_NATIVE_CLOSURE_NOT_VERIFIED");
   Console.WriteLine("Adapter Job ActiveProcesses: {0} -> {1} -> {2}",preparation.JobActiveBeforeTermination,
    preparation.JobActiveWithTerminatedProcessHandles,preparation.JobActiveAfterProcessHandleRelease);
   TrackAccounting("adapter-reconciled",manager,preparation,0,0,0,0,0,4L*4096);
  }finally{
   if(heldWriter!=null)heldWriter.Dispose();
   if(manager.OwnsM8Preparation(preparation,request))Need(manager.ReconcileM8Preparation(preparation,5000),"ADAPTER_FIXTURE_NOT_RECONCILED");
  }
  IntegratedPartialNative(profile);
  IntegratedPolicyCloseUncertainty(profile);
  return "PASS fixed worker uses the original M8 acquisition, effective token checks and reconciliation";
 }
 static void IntegratedPartialNative(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  var pool=ManagerPool(manager);
  long bootstrap=manager.ReadM8Accounting(preparation,request).BootstrapBytes;
  try{
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","PARTIAL_ADAPTER_FIXTURE_NOT_READY");
   var worker=new PhaseAFixedTransportWorker(manager.CreateM8DisposableFixedProcessOperations(preparation,request));
   long fill=M3OfflineAccounting.CapacityBytes-manager.M8ReservedBytes(preparation)-65536;
   lock(pool.Gate)pool.Charge(fill);
   try{Need(FixedAdapterDenial(()=>worker.ProcessLifecycle.AcquireDisposableSuspended())=="M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE"&&
    preparation.SuspendedProcessContained&&!preparation.ChildTokenFromOriginalProcess,"CHILD_TOKEN_BYPASSED_CAPACITY_AFTER_PROCESS_CREATION");}
   finally{lock(pool.Gate)pool.ReturnTransient(fill);}
   TrackAccounting("adapter-child-token-capacity-denied",manager,preparation,bootstrap,65536,65536,65536,0,0);
   Need(worker.ProcessLifecycle.Reconcile(System.Diagnostics.Stopwatch.StartNew(),5000)&&preparation.SuspendedProcessExited&&
    preparation.SuspendedProcessClose.ProcessClose=="CLOSED"&&preparation.SuspendedProcessClose.ThreadClose=="CLOSED"&&
    preparation.JobCloseResult=="CLOSED"&&preparation.JobActiveAfterProcessHandleRelease==0,"ADAPTER_LOST_PARTIAL_CHILD");
   TrackAccounting("adapter-partial-reconciled",manager,preparation,0,0,0,0,0,3L*4096);
  }finally{if(manager.OwnsM8Preparation(preparation,request))Need(manager.ReconcileM8Preparation(preparation,5000),"PARTIAL_ADAPTER_FIXTURE_NOT_RECONCILED");}
 }
 static void IntegratedPolicyCloseUncertainty(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  try{
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","POLICY_CLOSE_FIXTURE_NOT_READY");
   var lifecycle=new PhaseAFixedTransportWorker(manager.CreateM8DisposableFixedProcessOperations(preparation,request)).ProcessLifecycle;
   lifecycle.AcquireDisposableSuspended();
   var policy=preparation.GetType().GetField("childPolicyToken",fields).GetValue(preparation);
   var accessToken=(SafeFileHandle)policy.GetType().GetField("Token",fields).GetValue(policy);
   accessToken.Dispose(); // Inject loss of checked custody of a genuine duplicate.
   long bootstrap=manager.ReadM8Accounting(preparation,request).BootstrapBytes;
   for(int attempt=0;attempt<2;attempt++){
    Need(!lifecycle.Reconcile(System.Diagnostics.Stopwatch.StartNew(),5000)&&
     preparation.ChildPolicyTokenCloseResult=="CLOSE_UNVERIFIED"&&preparation.ChildTokenCloseResult=="CLOSED"&&
     preparation.LaunchPolicyTokenCloseResult=="CLOSED"&&preparation.JobCloseResult=="CLOSED",
     "UNCERTAIN_POLICY_TOKEN_WAS_RELEASED_OR_BLOCKED_INDEPENDENT_CLEANUP");
    TrackAccounting("adapter-child-policy-close-uncertain-"+attempt,manager,preparation,bootstrap,0,0,0,65536,3L*4096);
   }
  }finally{if(manager.OwnsM8Preparation(preparation,request))manager.ReconcileM8Preparation(preparation,5000);}
 }
 public static string NativeAccounting(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  var pool=ManagerPool(manager);
  long bootstrap=manager.ReadM8Accounting(preparation,request).BootstrapBytes;
  Need(bootstrap>0,"BOOTSTRAP_HANDOFF_NOT_ACCOUNTED");
  TrackAccounting("bootstrap",manager,preparation,bootstrap,0,0,0,0,0);
  try{
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","ACCOUNTING_LAUNCH_TOKEN_MISSING");
   TrackAccounting("launch",manager,preparation,bootstrap,65536,0,0,0,0);
   Need(manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","ACCOUNTING_JOB_PIPES_MISSING");
   TrackAccounting("job-pipes",manager,preparation,bootstrap,65536,65536,0,0,0);
   Need(manager.AcquireM8OfflineSuspendedProcess(preparation,request,null)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE","ACCOUNTING_CHILD_MISSING");
   TrackAccounting("process-thread",manager,preparation,bootstrap,65536,65536,65536,0,0);
   Need(manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","ACCOUNTING_CHILD_TOKEN_MISSING");
   TrackAccounting("complete",manager,preparation,bootstrap,65536,65536,65536,65536,0);
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_ALREADY_ATTEMPTED"&&
    manager.AcquireM8OfflineJobPipes(preparation,request)=="MANAGER_CONTEXT_INVALID"&&
    manager.AcquireM8OfflineSuspendedProcess(preparation,request,null)=="SUSPENDED_PROCESS_ALREADY_ATTEMPTED"&&
    manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_ALREADY_ATTEMPTED","REPEAT_NATIVE_STAGE_ACCEPTED");
   TrackAccounting("after-repeat-acquisition",manager,preparation,bootstrap,65536,65536,65536,65536,0);
   var child=(EtherPhaseAAtomic)preparation.GetType().GetField("suspendedProcess",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(preparation);
   Need(!child.Wait(0)&&FixedAdapterDenial(()=>child.Resume())=="DISPOSABLE_PROCESS_RESUME_DENIED","ACCOUNTING_CHILD_NOT_SUSPENDED");
   bool first=false,second=false;
   using(var start=new ManualResetEvent(false)){
    var one=new Thread(()=>{start.WaitOne();first=manager.ReconcileM8Preparation(preparation,5000);}){IsBackground=true};
    var two=new Thread(()=>{start.WaitOne();second=manager.ReconcileM8Preparation(preparation,5000);}){IsBackground=true};
    one.Start();
    two.Start();
    start.Set();
    Need(one.Join(6000)&&two.Join(6000)&&first!=second,"NATIVE_RECONCILIATION_NOT_EXACTLY_ONCE");
   }
  }finally{
   if(manager.OwnsM8Preparation(preparation,request))Need(manager.ReconcileM8Preparation(preparation,5000),"ACCOUNTING_RECONCILIATION_FAILED");
  }
  Need(preparation.ManagedWorkerJoined&&preparation.SuspendedProcessExited&&preparation.PendingIoCompleted&&
   preparation.PipeCloseResult=="CLOSED"&&preparation.JobCloseResult=="CLOSED","ACCOUNTING_WITHOUT_CHECKED_NATIVE_CLEANUP");
  Console.WriteLine("Accounting Job ActiveProcesses: before={0}, signalled={1}, references released={2}",
   preparation.JobActiveBeforeTermination,preparation.JobActiveWithTerminatedProcessHandles,preparation.JobActiveAfterProcessHandleRelease);
  Need(preparation.JobActiveBeforeTermination==1&&preparation.JobActiveWithTerminatedProcessHandles<=1&&
   preparation.JobActiveAfterProcessHandleRelease==0,"NATIVE_JOB_ACCOUNTING_SEQUENCE_DRIFT");
  TrackAccounting("after-checked-close",manager,preparation,0,0,0,0,0,4L*4096);
  Need(!manager.ReconcileM8Preparation(preparation,5000),"REPEATED_NATIVE_RECONCILIATION_SUCCEEDED");
  Reject(()=>new PhaseAIndependentControl(30000).ReadM8Accounting(preparation,request),"FOREIGN_EVIDENCE_ACCOUNTING_READ");
  Reject(()=>pool.BeginEvidenceWork(M3OfflineAccounting.CapacityBytes-4L*4096+1),"RETAINED_EVIDENCE_NOT_COUNTED_AGAINST_CAPACITY");
  TrackAccounting("after-repeat-cleanup-and-capacity-denial",manager,preparation,0,0,0,0,0,4L*4096);
  return "PASS native accounting retained the four evidence records after releasing resources";
 }
 static void TrackAccounting(string stage,PhaseAIndependentControl manager,PhaseAIndependentControl.M8Preparation preparation,
  long bootstrap,long intended,long jobPipes,long processThread,long child,long evidence){
  var view=manager.ReadM8Accounting(preparation,preparation.Request);
  Console.WriteLine("Logical bytes [{0}] bootstrap={1} launch={2} job-pipes={3} process-thread={4} child-token={5} evidence={6} pool={7} parserBusy={8}",
   stage,view.BootstrapBytes,view.IntendedTokenBytes,view.JobPipeBytes,view.ProcessThreadBytes,view.ChildTokenBytes,
   view.RetainedEvidenceBytes,view.PoolBytes,view.ParseBusy);
  Need(view.BootstrapBytes==bootstrap&&view.IntendedTokenBytes==intended&&view.JobPipeBytes==jobPipes&&
   view.ProcessThreadBytes==processThread&&view.ChildTokenBytes==child&&view.RetainedEvidenceBytes==evidence&&
   view.OwnedBytes==view.PoolBytes&&!view.ParseBusy,"ACCOUNTING_CONSERVATION:"+stage);
 }
 public static string JobPipeOwnership(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  var foreign=new PhaseAIndependentControl(30000);
  var copied=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  var copies=new System.Collections.Generic.List<SafeFileHandle>();
  var parentNames=new[]{"stdoutRead","stderrRead","requestWrite"};
  var selectedNames=new[]{"stdoutWrite","stderrWrite","requestRead"};
  PhaseAEtlPipes pipes=null;
  try{
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","JOB_PIPE_LAUNCH_TOKEN_MISSING");
   long before=manager.M8ReservedBytes(preparation);
   Need(foreign.AcquireM8OfflineJobPipes(preparation,request)=="MANAGER_CONTEXT_INVALID"&&
    manager.AcquireM8OfflineJobPipes(preparation,copied)=="MANAGER_CONTEXT_INVALID","FOREIGN_OR_COPIED_JOB_PIPE_OWNER");
   var pool=ManagerPool(manager);
   long fill=M3OfflineAccounting.CapacityBytes-before;
   lock(pool.Gate)pool.Charge(fill);
   try{Need(manager.AcquireM8OfflineJobPipes(preparation,request)=="M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE","JOB_PIPES_ACQUIRED_WITHOUT_CAPACITY");}
   finally{lock(pool.Gate)pool.ReturnTransient(fill);}
   string status=manager.AcquireM8OfflineJobPipes(preparation,request);
   Need(status=="JOB_PIPES_RETAINED_DISPOSABLE","JOB_PIPE_OWNERSHIP_MISSING:"+status);
   Need(manager.M8ReservedBytes(preparation)==before+65536,"JOB_PIPES_UNCHARGED");
   pipes=(PhaseAEtlPipes)preparation.GetType().GetField("ownedPipes",fields).GetValue(preparation);
   var job=(IntPtr)preparation.GetType().GetField("ownedJob",fields).GetValue(preparation);
   var selected=pipes.ChildHandles();
   Need(EtherPhaseAJob.ActiveProcesses(job)==0&&selected.Length==3,"NEW_JOB_OR_PIPE_SELECTION_INVALID");
   var excluded=new System.Collections.Generic.List<IntPtr>{job};
   foreach(string name in parentNames)excluded.Add((IntPtr)typeof(PhaseAEtlPipes).GetField(name,fields).GetValue(pipes));
   var bootstrap=preparation.GetType().GetField("bootstrap",fields).GetValue(preparation);
   foreach(string name in new[]{"token","accessToken"})
    excluded.Add(((SafeFileHandle)bootstrap.GetType().GetField(name,fields).GetValue(bootstrap)).DangerousGetHandle());
   excluded.Add(((SafeFileHandle)preparation.GetType().GetField("launchToken",fields).GetValue(preparation)).DangerousGetHandle());
   foreach(IntPtr handle in excluded)Need(!IsInheritable(handle),"PARENT_PIPE_JOB_OR_TOKEN_MARKED_INHERITABLE");
   foreach(IntPtr handle in selected){
    Need(IsInheritable(handle),"SELECTED_CHILD_PIPE_NOT_INHERITABLE");
    copies.Add(CopyLocalHandle(handle));
   }
   using(var sentinel=new SafeFileHandle(CreateEventW(IntPtr.Zero,true,false,null),true)){
    Need(!sentinel.IsInvalid&&SetHandleInformation(sentinel.DangerousGetHandle(),1,1),"INHERITABLE_SENTINEL_NOT_READY");
    status=manager.AcquireM8OfflineSuspendedProcess(preparation,request,null);
    Need(status=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&preparation.SuspendedProcessContained,"OWNED_JOB_PIPE_LAUNCH_FAILED:"+status);
    var child=(EtherPhaseAAtomic)preparation.GetType().GetField("suspendedProcess",fields).GetValue(preparation);
    var process=(IntPtr)typeof(EtherPhaseAAtomic).GetField("process",fields).GetValue(child);
    for(int index=0;index<selected.Length;index++)
     Need(ChildHasObject(process,selected[index],copies[index]),"CHILD_DID_NOT_INHERIT:"+selectedNames[index]);
    excluded.Add(sentinel.DangerousGetHandle());
    foreach(IntPtr handle in excluded){
     using(var borrowed=new SafeFileHandle(handle,false))
      Need(!ChildHasObject(process,handle,borrowed),"UNSELECTED_PARENT_OBJECT_INHERITED");
    }
    foreach(string name in selectedNames)Need(pipes.EndpointStatus(name)=="CLOSED","PARENT_CHILD_PIPE_COPY_NOT_CLOSED:"+name);
    foreach(string name in parentNames)Need(pipes.EndpointStatus(name)=="OWNED","PARENT_PIPE_RELEASED_EARLY:"+name);
    Need(!child.Wait(0)&&FixedAdapterDenial(()=>child.Resume())=="DISPOSABLE_PROCESS_RESUME_DENIED","JOB_PIPE_CHILD_NOT_HELD_SUSPENDED");
    Need(manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","JOB_PIPE_CHILD_TOKEN_NOT_JOINED");
   }
  }finally{
   foreach(var copy in copies)copy.Dispose();
   Need(manager.ReconcileM8Preparation(preparation,5000),"JOB_PIPE_RECONCILIATION_FAILED");
  }
  foreach(string name in parentNames)Need(pipes.EndpointStatus(name)=="CLOSED","PARENT_PIPE_NOT_RECONCILED:"+name);
  Need(preparation.JobCloseResult=="CLOSED"&&preparation.SuspendedProcessExited&&preparation.ChildTokenCloseResult=="CLOSED"&&
   preparation.LaunchTokenCloseResult=="CLOSED","JOB_PIPE_PROCESS_OR_TOKEN_CLOSE_UNVERIFIED");
  Need(preparation.JobActiveBeforeTermination==1&&preparation.JobActiveWithTerminatedProcessHandles.HasValue&&
   preparation.JobActiveAfterProcessHandleRelease==0,"JOB_ACCOUNTING_OBSERVATIONS_MISSING");
  Need(ManagerPool(manager).Snapshot().ChargedBytes==4L*4096,"JOB_PIPE_ACCOUNTING_NOT_RECONCILED");
  Need(manager.AcquireM8OfflineJobPipes(preparation,request)=="MANAGER_CONTEXT_INVALID","RECONCILED_JOB_PIPE_OWNER_REUSED");
  Console.WriteLine("Native Job ActiveProcesses: before termination {0}, after termination with handles retained {1}, after handle release {2}",
   preparation.JobActiveBeforeTermination,preparation.JobActiveWithTerminatedProcessHandles,preparation.JobActiveAfterProcessHandleRelease);
  JobPipeNoProcessCleanup(profile);
  ManagedWorkerJoinGate(profile);
  DeferredProcessCloseCleanup(profile);
  PendingNativeIoCleanup(profile);
  JobPipeUncertainClose(profile);
  RequestCloseUncertainty(profile);
  PartialNativePipes();
  return "PASS AL-05 manager-owned Job and three pipes, exact child inheritance, checked endpoint transitions and bounded cleanup";
 }
 static void ManagedWorkerJoinGate(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  Need(manager.WaitForFixedProcessWorker(preparation,5000),"JOIN_FIXTURE_WORKER_UNAVAILABLE");
  Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","JOIN_FIXTURE_TOKEN_UNAVAILABLE");
  long charge=manager.M8ReservedBytes(preparation);
  // Model a worker still running after the controller returned its decision.
  using(var release=new ManualResetEvent(false)){
   var worker=new Thread(()=>release.WaitOne()){IsBackground=true};
   worker.Start();
   try{
    typeof(PhaseAIndependentControl).GetField("retainedThread",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(manager,worker);
    Need(!manager.ReconcileM8Preparation(preparation,30)&&!preparation.ManagedWorkerJoined&&
     preparation.CleanupDeadlineExpired&&preparation.LaunchTokenCloseResult=="NOT_ATTEMPTED"&&
     manager.M8ReservedBytes(preparation)==charge,"MANAGED_WORKER_BARRIER_LOST_OWNERSHIP");
   }finally{release.Set();Need(worker.Join(5000),"JOIN_FIXTURE_DID_NOT_EXIT");}
  }
  Need(manager.ReconcileM8Preparation(preparation,5000)&&preparation.ManagedWorkerJoined&&
   preparation.CleanupDeadlineExpired&&preparation.LaunchTokenCloseResult=="CLOSED","EXITED_WORKER_NOT_RECONCILED");
  TrackAccounting("after-managed-worker-join",manager,preparation,0,0,0,0,0,4096);
 }
 static bool IsInheritable(IntPtr handle){
  uint flags;
  Need(GetHandleInformation(handle,out flags),"HANDLE_INHERITANCE_NOT_OBSERVED");
  return (flags&1)!=0;
 }
 static SafeFileHandle CopyLocalHandle(IntPtr handle){
  SafeFileHandle copy;
  IntPtr process=GetCurrentProcess();
  using(var borrowed=new SafeFileHandle(handle,false))
   Need(DuplicateHandle(process,borrowed,process,out copy,0,false,2),"PIPE_IDENTITY_REFERENCE_NOT_ACQUIRED");
  return copy;
 }
 static bool ChildHasObject(IntPtr childProcess,IntPtr candidate,SafeFileHandle expected){
  SafeFileHandle duplicate;
  using(var borrowed=new SafeFileHandle(candidate,false)){
   if(!DuplicateHandle(childProcess,borrowed,GetCurrentProcess(),out duplicate,0,false,2)){
    int error=Marshal.GetLastWin32Error();
    Need(error==6,"CHILD_HANDLE_OBSERVATION_UNVERIFIED:"+error);
    return false;
   }
  }
  using(duplicate)return CompareObjectHandles(duplicate,expected);
 }
 static void JobPipeNoProcessCleanup(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","PARTIAL_JOB_PIPE_FIXTURE_TOKEN_MISSING");
  Need(manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","PARTIAL_JOB_PIPE_FIXTURE_NOT_READY");
  Need(manager.ReconcileM8Preparation(preparation,5000)&&preparation.JobCloseResult=="CLOSED"&&
   preparation.JobActiveAfterProcessHandleRelease==0&&!preparation.SuspendedProcessExited&&
   ManagerPool(manager).Snapshot().ChargedBytes==2L*4096,"JOB_PIPES_WITHOUT_CHILD_NOT_RECONCILED");
  TrackAccounting("partial-after-close",manager,preparation,0,0,0,0,0,2L*4096);
 }
 static void PendingNativeIoCleanup(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  long bootstrap=manager.ReadM8Accounting(preparation,request).BootstrapBytes;
  try{
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","PENDING_IO_FIXTURE_NOT_READY");
   var pipes=(PhaseAEtlPipes)preparation.GetType().GetField("ownedPipes",fields).GetValue(preparation);
   var job=(IntPtr)preparation.GetType().GetField("ownedJob",fields).GetValue(preparation);
   using(var heldWriter=CopyLocalHandle(pipes.StdoutWrite)){
    Need(manager.AcquireM8OfflineSuspendedProcess(preparation,request,null)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&
     manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","PENDING_IO_CHILD_NOT_READY");
    pipes.StartReaders();
    Need(!pipes.WaitReaders(0),"NATIVE_PIPE_READ_DID_NOT_BLOCK");
    var clock=System.Diagnostics.Stopwatch.StartNew();
    Need(!manager.ReconcileM8Preparation(preparation,200),"ACTIVE_NATIVE_PIPE_CLEANUP_ACCEPTED");
    Console.WriteLine("Pending native read cleanup elapsed {0} ms",clock.ElapsedMilliseconds);
    Need(clock.ElapsedMilliseconds>=190&&clock.ElapsedMilliseconds<2000,"PENDING_NATIVE_IO_DID_NOT_SHARE_CLEANUP_DEADLINE");
    Need(preparation.ManagedWorkerJoined&&preparation.CleanupDeadlineExpired&&preparation.SuspendedProcessExited&&
     preparation.SuspendedProcessClose.ProcessClose=="CLOSED"&&preparation.SuspendedProcessClose.ThreadClose=="CLOSED"&&
     preparation.JobActiveAfterProcessHandleRelease==0&&EtherPhaseAJob.ActiveProcesses(job)==0&&
     !preparation.PendingIoCompleted&&preparation.PipeCloseResult=="NOT_ATTEMPTED"&&
     preparation.JobCloseResult=="NOT_ATTEMPTED"&&!pipes.WaitReaders(0),"PENDING_IO_LOST_INDEPENDENT_PROCESS_EVIDENCE");
    TrackAccounting("while-native-read-pending",manager,preparation,bootstrap,0,65536,0,0,3L*4096);
   }
   Need(manager.ReconcileM8Preparation(preparation,5000)&&preparation.PendingIoCompleted&&preparation.CleanupDeadlineExpired&&
    preparation.PipeCloseResult=="CLOSED"&&pipes.EndpointStatus("stdoutRead")=="CLOSED"&&
    pipes.EndpointStatus("stderrRead")=="CLOSED"&&preparation.JobCloseResult=="CLOSED"&&
    !manager.ReconcileM8Preparation(preparation,5000),
    "COMPLETED_NATIVE_READ_NOT_CHECKED_RECONCILED");
   TrackAccounting("after-native-read-completion",manager,preparation,0,0,0,0,0,4L*4096);
  }finally{
   if(manager.OwnsM8Preparation(preparation,request))manager.ReconcileM8Preparation(preparation,5000);
  }
 }
 static void DeferredProcessCloseCleanup(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  long bootstrap=manager.ReadM8Accounting(preparation,request).BootstrapBytes;
  Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
   manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE"&&
   manager.AcquireM8OfflineSuspendedProcess(preparation,request,null)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&
   manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","DEFERRED_PROCESS_FIXTURE_NOT_READY");
  var child=(EtherPhaseAAtomic)preparation.GetType().GetField("suspendedProcess",fields).GetValue(preparation);
  Need(FixedAdapterDenial(()=>child.Resume())=="DISPOSABLE_PROCESS_RESUME_DENIED","DEFERRED_PROCESS_FIXTURE_CAN_RESUME");
  var active=typeof(EtherPhaseAAtomic).GetField("activeProcessWaits",fields);
  var processLock=typeof(EtherPhaseAAtomic).GetField("processLock",fields).GetValue(child);
  // Hold the active-use count across the signalled wait boundary deterministically.
  lock(processLock)active.SetValue(child,1);
  try{
   for(int attempt=0;attempt<2;attempt++){
    Need(!manager.ReconcileM8Preparation(preparation,5000)&&preparation.SuspendedProcessExited&&
     preparation.SuspendedProcessClose.ProcessClose=="DEFERRED"&&preparation.SuspendedProcessClose.ThreadClose=="CLOSED"&&
     !preparation.JobActiveAfterProcessHandleRelease.HasValue&&preparation.JobCloseResult=="NOT_ATTEMPTED"&&
     preparation.PendingIoCompleted&&preparation.PipeCloseResult=="CLOSED"&&child.Wait(0),
     "ACTIVE_WAIT_DID_NOT_DEFER_ONLY_DEPENDENT_CLOSURES");
    TrackAccounting("process-close-deferred-"+attempt,manager,preparation,bootstrap,0,65536,65536,0,2L*4096);
   }
  }finally{
   lock(processLock)active.SetValue(child,0);
   Need(manager.ReconcileM8Preparation(preparation,5000),"DEFERRED_PROCESS_CLOSE_DID_NOT_RECONCILE");
  }
  Console.WriteLine("Deferred-close Job ActiveProcesses: before={0}, signalled={1}, references released={2}",
   preparation.JobActiveBeforeTermination,preparation.JobActiveWithTerminatedProcessHandles,preparation.JobActiveAfterProcessHandleRelease);
  Need(preparation.SuspendedProcessClose.ProcessClose=="CLOSED"&&preparation.JobCloseResult=="CLOSED"&&
   preparation.JobActiveBeforeTermination==1&&preparation.JobActiveWithTerminatedProcessHandles.HasValue&&
   preparation.JobActiveAfterProcessHandleRelease==0&&!manager.ReconcileM8Preparation(preparation,5000),
   "DEFERRED_PROCESS_CLOSE_OUTCOME_NOT_RETAINED");
  TrackAccounting("after-deferred-close",manager,preparation,0,0,0,0,0,4L*4096);
 }
 // Run actual pipe operations except where a test injects a boundary failure.
 sealed class PipeBoundaryFault:IPhaseAPipeOperations {
  readonly PhaseAEtlPipes.NativeOperations native=new PhaseAEtlPipes.NativeOperations();
  internal bool FailPrivacy;
  internal IntPtr FailClose;
  internal int CloseFailures;
  public void CreatePair(out IntPtr read,out IntPtr write){native.CreatePair(out read,out write);}
  public void MakePrivate(IntPtr handle){
   if(FailPrivacy)throw new InvalidOperationException("INJECTED_PIPE_PRIVACY_FAILURE");
   native.MakePrivate(handle);
  }
  public bool Close(IntPtr handle){
   if(handle==FailClose){CloseFailures++;return false;}
   return native.Close(handle);
  }
  public Stream OpenRequest(IntPtr handle){return native.OpenRequest(handle);}
 }
 static void PartialNativePipes(){
  var fault=new PipeBoundaryFault{FailPrivacy=true};
  var pipes=new PhaseAEtlPipes(220,1024,true,fault,true);
  try{
   pipes.InitializeOwnedEndpoints();
   Need(pipes.InitializationStatus=="INITIALIZATION_FAILED"&&pipes.EndpointStatus("stdoutRead")=="OWNED"&&
    pipes.EndpointStatus("stdoutWrite")=="OWNED"&&pipes.EndpointStatus("stderrRead")=="NOT_ACQUIRED",
    "PARTIAL_PIPE_ACQUISITION_NOT_RETAINED");
  }finally{pipes.Dispose();}
  Need(pipes.EndpointStatus("stdoutRead")=="CLOSED"&&pipes.EndpointStatus("stdoutWrite")=="CLOSED",
   "PARTIAL_PIPE_ENDPOINTS_NOT_CHECKED_CLOSED");
 }
 static void JobPipeUncertainClose(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","UNCERTAIN_JOB_PIPE_TOKEN_MISSING");
  Need(manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","UNCERTAIN_JOB_PIPE_FIXTURE_NOT_READY");
  var pipes=(PhaseAEtlPipes)preparation.GetType().GetField("ownedPipes",fields).GetValue(preparation);
  var fault=new PipeBoundaryFault{FailClose=(IntPtr)typeof(PhaseAEtlPipes).GetField("stdoutRead",fields).GetValue(pipes)};
  typeof(PhaseAEtlPipes).GetField("operations",fields).SetValue(pipes,fault);
  long charge=manager.M8ReservedBytes(preparation);
  for(int attempt=0;attempt<2;attempt++)
   Need(!manager.ReconcileM8Preparation(preparation,5000)&&manager.OwnsM8Preparation(preparation,request)&&
    manager.M8ReservedBytes(preparation)==charge-65536+4096&&pipes.EndpointStatus("stdoutRead")=="FAILED_UNKNOWN"&&
    preparation.PendingIoCompleted&&preparation.PipeCloseResult=="CLOSE_UNVERIFIED"&&preparation.PipeCloseError=="PIPE_CLOSE_FAILED"&&
    preparation.JobCloseResult=="NOT_ATTEMPTED"&&preparation.LaunchTokenCloseResult=="CLOSED"&&
    pipes.EndpointStatus("stderrRead")=="CLOSED"&&fault.CloseFailures==1,"UNCERTAIN_PIPE_CLOSE_BLOCKED_INDEPENDENT_CLEANUP_OR_RETRIED");
 }
 sealed class RequestStreamCloseFault:MemoryStream {
  internal int Attempts;
  protected override void Dispose(bool disposing){Attempts++;throw new IOException("INJECTED_REQUEST_STREAM_CLOSE_FAILED");}
 }
 static void RequestCloseUncertainty(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
   manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","REQUEST_CLOSE_FIXTURE_NOT_READY");
  var pipes=(PhaseAEtlPipes)preparation.GetType().GetField("ownedPipes",fields).GetValue(preparation);
  var payload=PhaseAWorkerRequest.Parse(new System.Collections.Hashtable{
   {"schema","phasea.worker.synthetic.v1"},{"experiment",request.Experiment},{"attempt",request.Attempt},
   {"operation","CONTROLLED_WAIT"},{"budgetMs",500},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});
  var stream=new RequestStreamCloseFault();
  var writer=new PhaseARequestWriter(stream,PhaseATransportProtocol.EncodeRequest(payload));
  // Exercise the writer's real completion boundary with an injected stream.
  typeof(PhaseAEtlPipes).GetField("requestWriter",fields).SetValue(pipes,writer);
  writer.Start();
  Need(writer.WaitWorker(5000)&&stream.Attempts==1,"REQUEST_CLOSE_FAULT_NOT_OBSERVED");
  long bootstrap=manager.ReadM8Accounting(preparation,request).BootstrapBytes;
  for(int attempt=0;attempt<2;attempt++){
   Need(!manager.ReconcileM8Preparation(preparation,5000)&&preparation.PendingIoCompleted&&
    preparation.PipeCloseResult=="CLOSE_UNVERIFIED"&&preparation.JobCloseResult=="NOT_ATTEMPTED"&&
    pipes.EndpointStatus("requestWrite")=="OWNED"&&pipes.EndpointStatus("stdoutRead")=="CLOSED"&&
    pipes.EndpointStatus("stderrRead")=="CLOSED"&&stream.Attempts==1,
    "REQUEST_CLOSE_FAILURE_BLOCKED_INDEPENDENT_ENDPOINTS_OR_WAS_RETRIED");
   TrackAccounting("uncertain-request-close-"+attempt,manager,preparation,bootstrap,0,65536,0,0,4096);
  }
 }
 public static string ChildTokenOwnership(byte[] profile,Func<IntPtr> createJob){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  var copied=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);
  var foreign=new PhaseAIndependentControl(30000);
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  using(var job=new SafeFileHandle(createJob(),true)){
   try{
    var child=PrepareChildTokenProcess(manager,preparation,job);
    var pool=ManagerPool(manager);
    long before=pool.Snapshot().ChargedBytes;
    Need(foreign.AcquireM8OfflineChildToken(preparation,request)=="MANAGER_CONTEXT_INVALID"&&
     manager.AcquireM8OfflineChildToken(preparation,copied)=="MANAGER_CONTEXT_INVALID","FOREIGN_OR_COPIED_CHILD_TOKEN_ACQUISITION");
    long fill=M3OfflineAccounting.CapacityBytes-before;
    lock(pool.Gate)pool.Charge(fill);
    try{Need(manager.AcquireM8OfflineChildToken(preparation,request)=="M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE","CHILD_TOKEN_ACQUIRED_WITHOUT_CAPACITY");}
    finally{lock(pool.Gate)pool.ReturnTransient(fill);}

    string status=null;
    var processLock=typeof(EtherPhaseAAtomic).GetField("processLock",fields).GetValue(child);
    var acquisition=new Thread(()=>{status=manager.AcquireM8OfflineChildToken(preparation,request);}){IsBackground=true};
    lock(processLock){
     acquisition.Start();
     var watch=System.Diagnostics.Stopwatch.StartNew();
     while(pool.Snapshot().ChargedBytes==before&&watch.ElapsedMilliseconds<3000)Thread.Sleep(1);
     Need(pool.Snapshot().ChargedBytes==before+65536,"CHILD_TOKEN_NEVER_RESERVED");
     Need(!acquisition.Join(20),"CHILD_TOKEN_OPEN_IGNORED_PROCESS_LOCK");
     Need(!manager.ReconcileM8Preparation(preparation,1000),"RECONCILED_DURING_CHILD_TOKEN_ACQUISITION");
    }
    Need(acquisition.Join(5000),"CHILD_TOKEN_ACQUISITION_DID_NOT_RETURN");
    Need(status=="CHILD_TOKEN_RETAINED_DISPOSABLE","CHILD_TOKEN_NOT_RETAINED:"+status);
    Need(manager.M8ReservedBytes(preparation)==before+65536,"CHILD_TOKEN_UNACCOUNTED");
    var actual=(SafeFileHandle)preparation.GetType().GetField("childPrimaryToken",fields).GetValue(preparation);
    var intended=(SafeFileHandle)preparation.GetType().GetField("launchToken",fields).GetValue(preparation);
    Need(actual!=null&&intended!=null&&!actual.IsClosed&&!intended.IsClosed&&
     actual.DangerousGetHandle()!=intended.DangerousGetHandle(),"LAUNCH_AND_CHILD_HANDLES_NOT_INDEPENDENT");
    var originalProcess=(IntPtr)typeof(EtherPhaseAAtomic).GetField("process",fields).GetValue(child);
    SafeFileHandle directToken;
    Need(OpenProcessToken(originalProcess,8,out directToken),"ORIGINAL_PROCESS_TOKEN_OBSERVATION_FAILED");
    using(directToken){
     var observed=PhaseAIndependentControl.M8Preparation.BootstrapObjects.TokenStatistics(directToken);
     Need(preparation.ChildTokenFromOriginalProcess&&preparation.ChildPrimaryTokenId==BitConverter.ToInt64(observed,0)&&
      preparation.ChildAuthenticationId==BitConverter.ToInt64(observed,8)&&BitConverter.ToInt32(observed,24)==1,
      "CHILD_TOKEN_NOT_FROM_ORIGINAL_PROCESS");
    }
    Need(!preparation.ChildTokenSecurityPolicyVerified&&!preparation.ProductionAuthorityVerified&&
     !preparation.SetupPermitIssued&&!child.Wait(0),"CHILD_TOKEN_OR_PROCESS_PROMOTED");
    Need(FixedAdapterDenial(()=>child.Resume())=="DISPOSABLE_PROCESS_RESUME_DENIED","DISPOSABLE_CHILD_COULD_RESUME");
    Need(manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_ALREADY_ATTEMPTED","DUPLICATE_CHILD_TOKEN_ACQUISITION");
   }finally{Need(manager.ReconcileM8Preparation(preparation,5000),"CHILD_TOKEN_NOT_RECONCILED");}
  }
  Need(preparation.ChildTokenCloseResult=="CLOSED"&&preparation.LaunchTokenCloseResult=="CLOSED"&&
   preparation.SuspendedProcessExited&&preparation.SuspendedProcessClose.ProcessClose=="CLOSED"&&
   preparation.SuspendedProcessClose.ThreadClose=="CLOSED","CHILD_TOKEN_TRANSACTION_CLOSURE_UNVERIFIED");
  Need(manager.AcquireM8OfflineChildToken(preparation,request)=="MANAGER_CONTEXT_INVALID","RECONCILED_OWNER_REACQUIRED_CHILD_TOKEN");
  Need(ManagerPool(manager).Snapshot().ChargedBytes==3L*4096,"CHILD_TOKEN_LIVE_CHARGE_NOT_RELEASED");
  ChildTokenOpenFailure(profile,createJob);
  ChildTokenUncertainClose(profile,createJob);
  return "PASS AL-04 original-handle primary-token provenance, ownership, native open failure, and bounded reconciliation";
 }
 static EtherPhaseAAtomic PrepareChildTokenProcess(PhaseAIndependentControl manager,PhaseAIndependentControl.M8Preparation preparation,SafeFileHandle job){
  var request=preparation.Request;
  Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","CHILD_TOKEN_LAUNCH_TOKEN_MISSING");
  Need(manager.AcquireM8OfflineSuspendedProcess(preparation,request,job)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE","CHILD_TOKEN_PROCESS_MISSING");
  return (EtherPhaseAAtomic)preparation.GetType().GetField("suspendedProcess",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(preparation);
 }
 static void ChildTokenOpenFailure(byte[] profile,Func<IntPtr> createJob){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  using(var job=new SafeFileHandle(createJob(),true)){
   try{
    var child=PrepareChildTokenProcess(manager,preparation,job);
    var processField=typeof(EtherPhaseAAtomic).GetField("process",fields);
    var original=(IntPtr)processField.GetValue(child);
    var currentProcess=GetCurrentProcess();
    SafeFileHandle waitOnly;
    // Same process object, with SYNCHRONIZE alone. Windows can wait but
    // OpenProcessToken must reject a handle without PROCESS_QUERY rights.
    using(var borrowed=new SafeFileHandle(original,false))
     Need(DuplicateHandle(currentProcess,borrowed,currentProcess,out waitOnly,0x00100000,false,0),"WAIT_ONLY_PROCESS_DUPLICATION_FAILED");
    long before=manager.M8ReservedBytes(preparation);
    using(waitOnly){
     processField.SetValue(child,waitOnly.DangerousGetHandle());
     try{
      string denial=manager.AcquireM8OfflineChildToken(preparation,preparation.Request);
      Need(denial=="CHILD_TOKEN_OPEN_WIN32_5"&&preparation.ChildTokenAcquisitionError==5,"NATIVE_CHILD_TOKEN_ACCESS_DENIAL_NOT_OBSERVED:"+denial);
      Need(!preparation.ChildTokenFromOriginalProcess&&!child.Wait(0)&&preparation.LaunchTokenCloseResult=="NOT_ATTEMPTED"&&
       child.HasOriginalSuspendedHandles&&manager.M8ReservedBytes(preparation)==before+65536,"NATIVE_OPEN_FAILURE_LOST_ORIGINAL_OWNERSHIP");
     }finally{processField.SetValue(child,original);}
    }
   }finally{Need(manager.ReconcileM8Preparation(preparation,5000),"FAILED_CHILD_TOKEN_OPEN_NOT_RECONCILED");}
  }
  Need(preparation.ChildTokenCloseResult=="NO_HANDLE"&&preparation.LaunchTokenCloseResult=="CLOSED"&&
   ManagerPool(manager).Snapshot().ChargedBytes==3L*4096,"FAILED_CHILD_TOKEN_OPEN_ACCOUNTING_NOT_RECONCILED");
 }
 static void ChildTokenUncertainClose(byte[] profile,Func<IntPtr> createJob){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  using(var job=new SafeFileHandle(createJob(),true)){
   PrepareChildTokenProcess(manager,preparation,job);
   Need(manager.AcquireM8OfflineChildToken(preparation,preparation.Request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","UNCERTAIN_CHILD_TOKEN_FIXTURE_NOT_READY");
   var actual=(SafeFileHandle)preparation.GetType().GetField("childPrimaryToken",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(preparation);
   long charged=manager.M8ReservedBytes(preparation);
   long bootstrapCharge=manager.ReadM8Accounting(preparation,preparation.Request).BootstrapBytes;
   actual.Dispose(); // Inject loss of checked custody after a genuine native open.
   for(int retry=0;retry<2;retry++){
    Need(!manager.ReconcileM8Preparation(preparation,5000)&&preparation.ChildTokenCloseResult=="CLOSE_UNVERIFIED"&&
     preparation.SuspendedProcessExited&&manager.OwnsM8Preparation(preparation,preparation.Request)&&
     manager.M8ReservedBytes(preparation)==charged-2L*65536+2L*4096&&preparation.LaunchTokenCloseResult=="CLOSED",
     "UNCERTAIN_CHILD_TOKEN_MUST_NOT_BLOCK_CHECKED_LAUNCH_TOKEN_CLOSURE");
    TrackAccounting("uncertain-child-close-"+retry,manager,preparation,bootstrapCharge,0,0,0,65536,2L*4096);
   }
  }
 }
 public static string SuspendedProcessOwnership(byte[] profile,Func<IntPtr> createJob){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  var copied=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);
  var foreign=new PhaseAIndependentControl(30000);
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  var atomicField=preparation.GetType().GetField("suspendedProcess",fields);
  using(var job=new SafeFileHandle(createJob(),true)){
   Thread waiter=null;
   bool waitSignalled=false;
   try{
    Need(manager.RetainM8OfflineLaunchToken(preparation,preparation.Request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","PROCESS_LAUNCH_TOKEN_MISSING");
    long before=manager.M8ReservedBytes(preparation);
    Need(foreign.AcquireM8OfflineSuspendedProcess(preparation,request,job)=="MANAGER_CONTEXT_INVALID"&&
     manager.AcquireM8OfflineSuspendedProcess(preparation,copied,job)=="MANAGER_CONTEXT_INVALID"&&
     manager.M8ReservedBytes(preparation)==before,"FOREIGN_OR_COPIED_PROCESS_ACQUISITION");
    var pool=ManagerPool(manager);
    long fill=M3OfflineAccounting.CapacityBytes-before;
    lock(pool.Gate)pool.Charge(fill);
    try{
     Need(manager.AcquireM8OfflineSuspendedProcess(preparation,request,job)=="M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE"&&
      atomicField.GetValue(preparation)==null,"UNACCOUNTED_PROCESS_ACQUISITION");
    }finally{lock(pool.Gate)pool.ReturnTransient(fill);}
    string status=manager.AcquireM8OfflineSuspendedProcess(preparation,request,job);
    Need(status=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE","SUSPENDED_PROCESS_NOT_RETAINED:"+status);
    Need(manager.M8ReservedBytes(preparation)==before+65536,"SUSPENDED_PROCESS_UNACCOUNTED");
    var child=(EtherPhaseAAtomic)atomicField.GetValue(preparation);
    Need(child.HasOriginalSuspendedHandles&&child.Pid>0&&preparation.SuspendedProcessContained&&!child.Wait(0),"ORIGINAL_SUSPENDED_HANDLES_UNVERIFIED");
    var processHandle=(IntPtr)typeof(EtherPhaseAAtomic).GetField("process",fields).GetValue(child);
    var threadHandle=(IntPtr)typeof(EtherPhaseAAtomic).GetField("thread",fields).GetValue(child);
    Need(GetProcessId(processHandle)==(uint)child.Pid&&GetProcessIdOfThread(threadHandle)==(uint)child.Pid,"PRIMARY_THREAD_NOT_BOUND_TO_ORIGINAL_PROCESS");
    Need(FixedAdapterDenial(()=>child.Resume())=="DISPOSABLE_PROCESS_RESUME_DENIED","DISPOSABLE_PROCESS_COULD_RESUME");
    Need(manager.AcquireM8OfflineSuspendedProcess(preparation,request,job)=="SUSPENDED_PROCESS_ALREADY_ATTEMPTED","DUPLICATE_PROCESS_ACQUISITION");
    Need(!foreign.ReconcileM8Preparation(preparation,1000),"FOREIGN_PROCESS_CLEANUP");

    // Inject an ambiguous native return into the observation, then restore the
    // real successful return before proceeding to checked native cleanup.
    var nativeReturned=typeof(EtherPhaseAAtomic).GetField("creationReturned",fields);
    nativeReturned.SetValue(child,false);
    try{
     Need(!manager.ReconcileM8Preparation(preparation,1000)&&!child.Wait(0)&&
      manager.M8ReservedBytes(preparation)==before+65536,"UNCERTAIN_CREATION_RELEASED_OWNER_OR_CHARGE");
    }finally{nativeReturned.SetValue(child,true);}

    var resourceLock=preparation.GetType().GetField("resourceGate",fields).GetValue(preparation);
    bool earlyCleanup=true;
    var shortCleanup=new Thread(()=>{earlyCleanup=manager.ReconcileM8Preparation(preparation,10);}){IsBackground=true};
    lock(resourceLock){
     shortCleanup.Start();
     Need(shortCleanup.Join(1500)&&!earlyCleanup,"CLEANUP_BUDGET_DID_NOT_BOUND_RESOURCE_GATE");
    }
    Need(manager.OwnsM8Preparation(preparation,request)&&manager.M8ReservedBytes(preparation)==before+65536,"CLEANUP_TIMEOUT_RELEASED_OWNER_OR_CHARGE");

    waiter=new Thread(()=>{waitSignalled=child.Wait(5000);}){IsBackground=true};
    waiter.Start();
    var active=typeof(EtherPhaseAAtomic).GetField("activeProcessWaits",fields);
    var watch=System.Diagnostics.Stopwatch.StartNew();
    while((int)active.GetValue(child)==0&&watch.ElapsedMilliseconds<1500)Thread.Sleep(1);
    Need((int)active.GetValue(child)>0,"NATIVE_WAITER_NOT_ACTIVE");
    var deferred=child.CloseObserved();
    Need(deferred.ThreadClose=="CLOSED"&&deferred.ProcessClose=="DEFERRED","NATIVE_WAIT_CLOSE_NOT_DEFERRED");
    Need(manager.M8ReservedBytes(preparation)==before+65536,"DEFERRED_CLOSE_RELEASED_CHARGE");
   }finally{
    bool reconciled=manager.ReconcileM8Preparation(preparation,5000);
    if(waiter!=null)Need(waiter.Join(5000)&&waitSignalled,"ORIGINAL_WAIT_DID_NOT_OBSERVE_TERMINATION");
    if(!reconciled)reconciled=manager.ReconcileM8Preparation(preparation,5000);
    Need(reconciled,"SUSPENDED_PROCESS_NOT_RECONCILED");
   }
   Need(manager.AcquireM8OfflineSuspendedProcess(preparation,request,job)=="MANAGER_CONTEXT_INVALID","RECONCILED_PROCESS_OWNER_REUSED");
  }
  var closed=preparation.SuspendedProcessClose;
  Need(preparation.SuspendedProcessExited&&closed!=null&&closed.ProcessClose=="CLOSED"&&closed.ThreadClose=="CLOSED","TERMINATION_OR_CHECKED_CLOSE_MISSING");
  Need(ManagerPool(manager).Snapshot().ChargedBytes==2L*4096,"SUSPENDED_PROCESS_LIVE_CHARGE_NOT_RELEASED");
  SuspendedProcessFailure(profile,createJob);
  return "PASS AL-03 native suspended process and primary-thread ownership, active-wait deferral, bounded reconciliation and explicit launch failure";
 }
 static void SuspendedProcessFailure(byte[] profile,Func<IntPtr> createJob){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  using(var job=new SafeFileHandle(createJob(),true)){
   try{
    Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","FAILED_LAUNCH_FIXTURE_NOT_READY");
    var tokenField=preparation.GetType().GetField("launchToken",fields);
    var original=(SafeFileHandle)tokenField.GetValue(preparation);
    SafeFileHandle queryOnly;
    var currentProcess=GetCurrentProcess();
    Need(DuplicateHandle(currentProcess,original,currentProcess,out queryOnly,8,false,0),"QUERY_ONLY_LAUNCH_TOKEN_DUPLICATION_FAILED");
    long before=manager.M8ReservedBytes(preparation);
    using(queryOnly){
     tokenField.SetValue(preparation,queryOnly);
     try{
      string status=manager.AcquireM8OfflineSuspendedProcess(preparation,request,job);
      Need(status=="SUSPENDED_PROCESS_WIN32_5","EXPLICIT_LAUNCH_FAILURE_NOT_OBSERVED:"+status);
      Need(manager.M8ReservedBytes(preparation)==before+65536,"FAILED_LAUNCH_CHARGE_MISSING");
      var child=(EtherPhaseAAtomic)preparation.GetType().GetField("suspendedProcess",fields).GetValue(preparation);
      Need(child.Pid==0&&!child.HasOriginalSuspendedHandles&&!preparation.SuspendedProcessContained,"FAILED_EXPLICIT_LAUNCH_CREATED_CHILD");
     }finally{tokenField.SetValue(preparation,original);}
    }
   }finally{Need(manager.ReconcileM8Preparation(preparation,5000),"FAILED_ACQUISITION_NOT_RECONCILED");}
  }
  Need(ManagerPool(manager).Snapshot().ChargedBytes==2L*4096,"FAILED_ACQUISITION_LIVE_CHARGE_NOT_RELEASED");
 }
 static Tuple<PhaseAIndependentControl,PhaseAIndependentControl.M8Preparation> PrepareLaunchTokenFixture(byte[] profile){
  var scope=M1OfflineScope.Create();
  File.WriteAllBytes(scope.ProfilePath,profile);
  var request=new M1Request(new string('a',32),new string('b',32),Scenario.READ_PROTECTED_AUTHORIZED,10000);
  var manager=new PhaseAIndependentControl(30000);
  PhaseAIndependentControl.M8Preparation preparation;
  Need(manager.PrepareM8Offline(request,scope,out preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","LAUNCH_TOKEN_FIXTURE_NOT_READY");
  return Tuple.Create(manager,preparation);
 }
 static M3OfflineAccounting ManagerPool(PhaseAIndependentControl manager){
  return (M3OfflineAccounting)typeof(PhaseAIndependentControl).GetField("m8PreparationAccounting",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(manager);
 }
 static void LaunchTokenCapacity(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var pool=ManagerPool(manager);
  long before=pool.Snapshot().ChargedBytes;
  long fill=M3OfflineAccounting.CapacityBytes-before;
  using(var work=pool.BeginEvidenceWork(fill)){work.Complete(fill);}
  Need(manager.RetainM8OfflineLaunchToken(preparation,preparation.Request)=="M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE","TOKEN_ACQUISITION_PASSED_FULL_POOL");
  var tokenField=preparation.GetType().GetField("launchToken",BindingFlags.Instance|BindingFlags.NonPublic);
  Need(tokenField.GetValue(preparation)==null&&preparation.LaunchTokenCloseResult=="NOT_ATTEMPTED","TOKEN_ACQUIRED_WITHOUT_CAPACITY");
  Need(manager.ReconcileM8Preparation(preparation,5000)&&pool.Snapshot().ChargedBytes==fill,"CAPACITY_DENIAL_CHANGED_EXISTING_CHARGES");
 }
 static void LaunchTokenNativeFailure(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var preparation=fixture.Item2;
  var manager=fixture.Item1;
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  var bootstrap=preparation.GetType().GetField("bootstrap",fields).GetValue(preparation);
  var tokenField=bootstrap.GetType().GetField("token",fields);
  var original=(SafeFileHandle)tokenField.GetValue(bootstrap);
  SafeFileHandle queryOnly;
  var currentProcess=GetCurrentProcess();
  Need(DuplicateHandle(currentProcess,original,currentProcess,out queryOnly,8,false,0),"QUERY_ONLY_HANDLE_DUPLICATION_FAILED");
  using(queryOnly){
   tokenField.SetValue(bootstrap,queryOnly);
   try{
    Need(manager.ValidateM8OriginalToken(preparation,preparation.Request),"SAME_TOKEN_HANDLE_CHANGED_PROVENANCE");
    long before=manager.M8ReservedBytes(preparation);
    string status=manager.RetainM8OfflineLaunchToken(preparation,preparation.Request);
    Need(status=="LAUNCH_TOKEN_DUPLICATION_FAILED"&&preparation.LaunchTokenAcquisitionError==5,"NATIVE_DUPLICATION_FAILURE_NOT_OBSERVED:"+status);
    Need(manager.M8ReservedBytes(preparation)==before+65536,"FAILED_ACQUISITION_ACCOUNTING_LOST");
   }finally{tokenField.SetValue(bootstrap,original);}
  }
  Need(manager.ReconcileM8Preparation(preparation,5000)&&preparation.LaunchTokenCloseResult=="NO_HANDLE","FAILED_ACQUISITION_NOT_RECONCILED");
 }
 static void LaunchTokenUncertainClose(byte[] profile){
  var fixture=PrepareLaunchTokenFixture(profile);
  var preparation=fixture.Item2;
  var manager=fixture.Item1;
  Need(manager.RetainM8OfflineLaunchToken(preparation,preparation.Request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","UNCERTAIN_LAUNCH_FIXTURE_NOT_READY");
  var held=(SafeFileHandle)preparation.GetType().GetField("launchToken",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(preparation);
  long retained=manager.M8ReservedBytes(preparation);
  held.Dispose(); // Simulate loss of checked ownership after actual native acquisition.
  for(int attempt=0;attempt<2;attempt++){
   Need(!manager.ReconcileM8Preparation(preparation,5000),"UNCERTAIN_LAUNCH_CLEANUP_ACCEPTED");
   Need(preparation.LaunchTokenCloseResult=="CLOSE_UNVERIFIED"&&manager.M8ReservedBytes(preparation)==retained,"UNCERTAIN_LAUNCH_OWNERSHIP_OR_CHARGE_LOST");
  }
 }
 static string FixedAdapterDenial(Action attempt){
  try{attempt();}catch(InvalidOperationException e){return e.Message;}
  throw new Exception("FIXED_ADAPTER_ADMISSION_OPEN");
 }
 public static string FixedOwnership(){
  var request=new M1Request(new string('a',32),new string('b',32),Scenario.READ_PROTECTED_AUTHORIZED,10000);
  var copy=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);
  var manager=new PhaseAIndependentControl(30000);
  var foreign=new PhaseAIndependentControl(30000);
  PhaseAIndependentControl.M8Preparation preparation;
  Need(manager.PrepareM8Guarded(request,out preparation)=="AUTHORITY_NOT_PROVISIONED","PREPARATION_GUARD_CHANGED");
  IPhaseAFixedAcquisitionContext acquisition=preparation;
  try{
   string denial=FixedAdapterDenial(()=>foreign.CreateM8FixedProcessOperations(preparation,request));
   Need(denial=="MANAGER_CONTEXT_INVALID","FIXED_ADAPTER_FOREIGN_OWNER_NOT_CHECKED:"+denial);
   Need(FixedAdapterDenial(()=>manager.CreateM8FixedProcessOperations(preparation,copy))=="MANAGER_CONTEXT_INVALID","FIXED_ADAPTER_COPIED_REQUEST_ACCEPTED");
   long charge=manager.M8ReservedBytes(preparation);
   Need(FixedAdapterDenial(()=>manager.CreateM8FixedProcessOperations(preparation,request))=="ADMISSION_AUTHORITY_UNAVAILABLE","FIXED_ADAPTER_PRODUCTION_GUARD_CHANGED");
   Need(FixedAdapterDenial(()=>manager.CreateM8DisposableFixedProcessOperations(preparation,request))=="MANAGER_CONTEXT_INVALID","GUARDED_PREPARATION_ENTERED_DISPOSABLE_ADAPTER");
   Need(FixedAdapterDenial(()=>acquisition.CreateSuspended(null))=="ADMISSION_AUTHORITY_UNAVAILABLE","FIXED_ACQUISITION_PRODUCTION_GUARD_CHANGED");
   Need(manager.OwnsM8Preparation(preparation,request)&&manager.M8ReservedBytes(preparation)==charge,"FIXED_ADAPTER_CHANGED_PREPARATION_OWNERSHIP");
  }finally{Need(manager.ReconcileM8Preparation(preparation,5000),"FIXED_ADAPTER_RECONCILIATION_FAILED");}
  Need(FixedAdapterDenial(()=>manager.CreateM8FixedProcessOperations(preparation,request))=="MANAGER_CONTEXT_INVALID","FIXED_ADAPTER_RECONCILED_OWNER_ACCEPTED");
  Need(FixedAdapterDenial(()=>acquisition.CreateSuspended(null))=="MANAGER_CONTEXT_INVALID","FIXED_ACQUISITION_RECONCILED_OWNER_ACCEPTED");
  return "PASS AL-01 foreign, copied and reconciled contexts rejected; original reaches mandatory admission denial";
 }
 public static string Run(byte[] profile){
  HandoffTests();
  TokenCaptureDeadline();
  AtomicUncertainClose();
  AtomicWaitOwnership();
  AtomicDeferredClose();
  SuspendCount();
  var fixture=M1OfflineScope.Create();var fixtureRequest=new M1Request(new string('c',32),new string('d',32),Scenario.READ_PROTECTED_AUTHORIZED,10000);var fixtureOwner=new PhaseAIndependentControl(30000);PhaseAIndependentControl.M8Preparation fixturePreparation;
  Need(fixtureOwner.PrepareM8Offline(fixtureRequest,fixture,out fixturePreparation)=="AUTHORITY_NOT_PROVISIONED","MISSING_PROFILE_NOT_DENIED");Need(fixtureOwner.ReconcileM8Preparation(fixturePreparation,5000),"MISSING_PROFILE_NOT_RECONCILED");
  File.WriteAllText(fixture.ProfilePath,"{}");fixtureOwner=new PhaseAIndependentControl(30000);Need(fixtureOwner.PrepareM8Offline(fixtureRequest,fixture,out fixturePreparation)=="PROFILE_INVALID","MALFORMED_PROFILE_ACCEPTED");Need(!fixtureOwner.ValidateM8Bootstrap(fixturePreparation,fixtureRequest),"MALFORMED_PROFILE_CURRENT");Need(fixtureOwner.ReconcileM8Preparation(fixturePreparation,5000),"MALFORMED_PROFILE_NOT_RECONCILED");
  File.WriteAllBytes(fixture.ProfilePath,profile);fixtureOwner=new PhaseAIndependentControl(30000);Need(fixtureOwner.PrepareM8Offline(fixtureRequest,fixture,out fixturePreparation)=="BOOTSTRAP_PARSED_UNVERIFIED","VALID_PROFILE_NOT_PARSED");Need(fixtureOwner.ValidateM8Bootstrap(fixturePreparation,fixtureRequest),"HELD_PROFILE_NOT_CURRENT");Need(fixtureOwner.ValidateM8OriginalToken(fixturePreparation,fixtureRequest),"ORIGINAL_TOKEN_NOT_HELD");Need(!fixtureOwner.ValidateM8OriginalToken(fixturePreparation,new M1Request(new string('c',32),new string('d',32),Scenario.READ_PROTECTED_AUTHORIZED,10000)),"FOREIGN_REQUEST_TOKEN_ACCEPTED");Need(!fixturePreparation.ProductionAuthorityVerified&&!fixturePreparation.SetupPermitIssued,"BOOTSTRAP_PROMOTED");
  string protection=fixtureOwner.CheckM8ManagerProtection(fixturePreparation,fixtureRequest);Need(protection=="MANAGER_MUTATION_ALLOWED"&&fixturePreparation.ManagerProtectionStatus==protection,"MUTATION_RIGHT_NOT_DETECTED:"+protection);
  string descriptor=fixtureOwner.CheckM8BootstrapDescriptor(fixturePreparation,fixtureRequest);Need(descriptor=="BOOTSTRAP_OWNER_UNVERIFIED"||descriptor=="BOOTSTRAP_DACL_UNVERIFIED","PROTECTION_MISMATCH_NOT_DETECTED:"+descriptor);
  var bootstrapField=fixturePreparation.GetType().GetField("bootstrap",BindingFlags.Instance|BindingFlags.NonPublic);var tokenObjects=bootstrapField.GetValue(fixturePreparation);var tokenField=tokenObjects.GetType().GetField("token",BindingFlags.Instance|BindingFlags.NonPublic);var originalToken=(SafeFileHandle)tokenField.GetValue(tokenObjects);IntPtr duplicate;using(var identity=WindowsIdentity.GetCurrent()){Need(DuplicateToken(identity.Token,2,out duplicate),"DUPLICATE_TOKEN_FAILED");}using(var alien=new SafeFileHandle(duplicate,true)){tokenField.SetValue(tokenObjects,alien);Need(!fixtureOwner.ValidateM8OriginalToken(fixturePreparation,fixtureRequest),"FOREIGN_TOKEN_ACCEPTED");tokenField.SetValue(tokenObjects,originalToken);}Need(fixtureOwner.ValidateM8OriginalToken(fixturePreparation,fixtureRequest),"ORIGINAL_TOKEN_NOT_RESTORED");
  var parentHandles=(System.Collections.Generic.List<M1Opened>)tokenObjects.GetType().GetField("held",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(tokenObjects);M1Opened parent=null;foreach(var item in parentHandles)if(item.Directory&&String.Equals(item.Path,fixture.DirectoryPath,StringComparison.OrdinalIgnoreCase))parent=item;var effective=(SafeFileHandle)tokenObjects.GetType().GetField("accessToken",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(tokenObjects);Need(parent!=null&&WindowsAccess.CheckAnyHeld(Convert.FromBase64String(parent.Original.Security),effective.DangerousGetHandle(),0x40),"PARENT_DELETE_CHILD_NOT_DETECTED");
  bool replaced=false;try{File.Move(fixture.ProfilePath,fixture.ProfilePath+".moved");replaced=true;}catch(IOException){}Need(!replaced&&fixtureOwner.ValidateM8Bootstrap(fixturePreparation,fixtureRequest),"PROFILE_SUBSTITUTION_ALLOWED");Need(fixtureOwner.ReconcileM8Preparation(fixturePreparation,5000),"PROFILE_NOT_RECONCILED");Need(!fixtureOwner.ValidateM8Bootstrap(fixturePreparation,fixtureRequest),"CLOSED_PROFILE_CURRENT");
  File.WriteAllBytes(fixture.ProfilePath,new byte[32769]);fixtureOwner=new PhaseAIndependentControl(30000);Need(fixtureOwner.PrepareM8Offline(fixtureRequest,fixture,out fixturePreparation)=="PROFILE_INVALID","OVERSIZED_PROFILE_ACCEPTED");Need(fixtureOwner.ReconcileM8Preparation(fixturePreparation,5000),"OVERSIZED_PROFILE_NOT_RECONCILED");
  File.WriteAllBytes(fixture.ProfilePath,profile);fixtureOwner=new PhaseAIndependentControl(30000);Need(fixtureOwner.PrepareM8Offline(fixtureRequest,fixture,out fixturePreparation)=="BOOTSTRAP_PARSED_UNVERIFIED","UNCERTAIN_FIXTURE_SETUP");
  var objects=fixturePreparation.GetType().GetField("bootstrap",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(fixturePreparation);var handles=(System.Collections.Generic.List<M1Opened>)objects.GetType().GetField("held",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(objects);long actualCharge=fixtureOwner.M8ReservedBytes(fixturePreparation);Need(actualCharge>0&&actualCharge<16L*1048576,"HELD_RESOURCE_CHARGE_INVALID");handles[handles.Count-1].Handle.Dispose();Need(!fixtureOwner.ReconcileM8Preparation(fixturePreparation,5000)&&fixtureOwner.OwnsM8Preparation(fixturePreparation,fixtureRequest)&&fixtureOwner.M8ReservedBytes(fixturePreparation)==actualCharge,"UNCERTAIN_ACTUAL_HANDLE_RELEASED");
  var tokenFixture=M1OfflineScope.Create();File.WriteAllBytes(tokenFixture.ProfilePath,profile);var tokenOwner=new PhaseAIndependentControl(30000);PhaseAIndependentControl.M8Preparation tokenPreparation;Need(tokenOwner.PrepareM8Offline(fixtureRequest,tokenFixture,out tokenPreparation)=="BOOTSTRAP_PARSED_UNVERIFIED","TOKEN_FIXTURE_SETUP");long tokenCharge=tokenOwner.M8ReservedBytes(tokenPreparation);var tokenResource=bootstrapField.GetValue(tokenPreparation);var retainedToken=(SafeFileHandle)tokenField.GetValue(tokenResource);retainedToken.Dispose();Need(!tokenOwner.ValidateM8OriginalToken(tokenPreparation,fixtureRequest)&&!tokenOwner.ReconcileM8Preparation(tokenPreparation,5000)&&tokenOwner.M8ReservedBytes(tokenPreparation)==tokenCharge,"UNCERTAIN_TOKEN_RELEASED");
  var junction=M1OfflineScope.Create();string target=junction.DirectoryPath+"-target";Directory.Move(junction.DirectoryPath,target);var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe","/c mklink /J \""+junction.DirectoryPath+"\" \""+target+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true});process.WaitForExit();Need(process.ExitCode==0,"JUNCTION_FIXTURE_FAILED:"+process.StandardError.ReadToEnd());var junctionOwner=new PhaseAIndependentControl(30000);PhaseAIndependentControl.M8Preparation junctionPreparation;Need(junctionOwner.PrepareM8Offline(fixtureRequest,junction,out junctionPreparation)=="AUTHORITY_OBJECT_INVALID","REPARSE_NOT_REJECTED");Need(junctionOwner.ReconcileM8Preparation(junctionPreparation,5000),"REPARSE_NOT_RECONCILED");
  var q=new M1Request(new string('a',32),new string('b',32),Scenario.READ_PROTECTED_AUTHORIZED,10000);var owner=new PhaseAIndependentControl(30000);var foreign=new PhaseAIndependentControl(30000);object[] args={q,null};
  Need((string)Call(owner,"PrepareM8Guarded",args)=="AUTHORITY_NOT_PROVISIONED","DENIAL_REQUIRED");object p=args[1];Need(p!=null,"PREPARATION_MISSING");
  Need((bool)Call(owner,"OwnsM8Preparation",new object[]{p,q}),"ORIGINAL_NOT_OWNED");Need(!(bool)Call(foreign,"OwnsM8Preparation",new object[]{p,q}),"FOREIGN_ACCEPTED");
  var other=new M1Request(new string('a',32),new string('b',32),Scenario.READ_PROTECTED_AUTHORIZED,10000);Need(!(bool)Call(owner,"OwnsM8Preparation",new object[]{p,other}),"COPIED_REQUEST_ACCEPTED");
  Need((long)Call(owner,"M8ReservedBytes",new object[]{p})==16L*1048576,"RESERVATION_NOT_RETAINED");Need(!(bool)Call(foreign,"ReconcileM8Preparation",new object[]{p,1000}),"FOREIGN_RECONCILED");
  object resourceLock=p.GetType().GetField("resourceGate",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);object managerLock=typeof(PhaseAIndependentControl).GetField("gate",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(owner);var closing=typeof(PhaseAIndependentControl).GetField("m8Closing",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(owner);var closingCount=closing.GetType().GetProperty("Count");bool reconciled=false;var reconcileThread=new Thread(()=>{reconciled=(bool)Call(owner,"ReconcileM8Preparation",new object[]{p,5000});});Monitor.Enter(resourceLock);try{reconcileThread.Start();var watch=System.Diagnostics.Stopwatch.StartNew();int count=0;while(watch.ElapsedMilliseconds<3000){lock(managerLock)count=(int)closingCount.GetValue(closing,null);if(count!=0)break;Thread.Sleep(1);}Need(count==1,"RECONCILIATION_NOT_RESERVED");Need(!(bool)Call(owner,"ReconcileM8Preparation",new object[]{p,5000}),"CONCURRENT_RECONCILIATION_ACCEPTED");}finally{Monitor.Exit(resourceLock);}Need(reconcileThread.Join(5000)&&reconciled,"ORIGINAL_RECONCILE_FAILED");Need(!(bool)Call(owner,"OwnsM8Preparation",new object[]{p,q}),"RECONCILED_STILL_OWNED");
  var handoffOwner=new PhaseAIndependentControl(30000);object[] handoffArgs={q,null};Need((string)Call(handoffOwner,"PrepareM8Guarded",handoffArgs)=="AUTHORITY_NOT_PROVISIONED","HANDOFF_SETUP_FAILED");var held=new Resource();
  Need(!(bool)Call(foreign,"HandOffM8Resource",new object[]{handoffArgs[1],q,held,4096L}),"FOREIGN_MANAGER_HANDOFF");Need(!(bool)Call(handoffOwner,"HandOffM8Resource",new object[]{handoffArgs[1],other,held,4096L}),"FOREIGN_REQUEST_HANDOFF");
  Need(!(bool)Call(handoffOwner,"HandOffM8Resource",new object[]{handoffArgs[1],q,held,4096L}),"MANAGER_DUPLICATE_HANDOFF");
  var handoffPool=(M3OfflineAccounting)typeof(PhaseAIndependentControl).GetField("m8PreparationAccounting",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(handoffOwner);Need(!handoffPool.Snapshot().ParseBusy&&(long)Call(handoffOwner,"M8ReservedBytes",new object[]{handoffArgs[1]})==16L*1048576,"MANAGER_HANDOFF_ACCOUNTING");Need((bool)Call(handoffOwner,"ReconcileM8Preparation",new object[]{handoffArgs[1],5000})&&handoffPool.Snapshot().ChargedBytes==0,"MANAGER_RECONCILE_FAILED");
  var constrained=new PhaseAIndependentControl(30000);var pool=(M3OfflineAccounting)typeof(PhaseAIndependentControl).GetField("m8PreparationAccounting",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(constrained);for(int i=0;i<8;i++)pool.Reserve(new object());object[] blocked={q,null};string blockedStatus=(string)Call(constrained,"PrepareM8Guarded",blocked);Need(blockedStatus=="M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE","CAPACITY_NOT_DENIED:"+blockedStatus);Need((bool)Call(constrained,"ReconcileM8Preparation",new object[]{blocked[1],5000}),"CAPACITY_RECONCILE_FAILED");
  var expired=new PhaseAIndependentControl(1);Thread.Sleep(30);object[] late={q,null};string status=(string)Call(expired,"PrepareM8Guarded",late);Need(status=="AGGREGATE_EXPIRED"||status=="TIMEOUT_UNRESOLVED","EXPIRED_ACCEPTED:"+status);Need((bool)Call(expired,"ReconcileM8Preparation",new object[]{late[1],5000}),"EXPIRED_TOKEN_NOT_RECONCILED");
  var uncertain=new PhaseAIndependentControl(30000);object[] owned={q,null};Need((string)Call(uncertain,"PrepareM8Guarded",owned)=="AUTHORITY_NOT_PROVISIONED","UNCERTAIN_SETUP_FAILED");var marker=owned[1].GetType().GetMethod("MarkOwnedIoUncertain",BindingFlags.NonPublic|BindingFlags.Instance);if(marker==null)throw new Exception("OWNED_IO_GUARD_MISSING");marker.Invoke(owned[1],null);Need(!(bool)Call(uncertain,"ReconcileM8Preparation",new object[]{owned[1],5000}),"UNCERTAIN_RECONCILED");Need((bool)Call(uncertain,"OwnsM8Preparation",new object[]{owned[1],q}),"UNCERTAIN_OWNER_LOST");Need((long)Call(uncertain,"M8ReservedBytes",new object[]{owned[1]})==16L*1048576,"UNCERTAIN_CHARGE_LOST");
  return "PASS manager/request ownership, retained logical budget, foreign rejection, byte-capacity denial, reconciliation, deadline and fail-closed preparation";
 }
}
