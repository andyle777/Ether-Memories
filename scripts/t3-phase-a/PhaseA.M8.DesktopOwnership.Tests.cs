using System;
using System.Reflection;
using System.Threading;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.R16B;
public static class M8DesktopOwnershipTests {
 public static void Run(byte[] profile){
  var scope=M1OfflineScope.Create();System.IO.File.WriteAllBytes(scope.ProfilePath,profile);
  var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_CONTROL_PERMISSIVE,60000);
  var manager=new PhaseAIndependentControl(60000);var foreign=new PhaseAIndependentControl(60000);
  var flags=BindingFlags.NonPublic|BindingFlags.Instance;object[] args={request,scope,null};
  var prepared=(string)typeof(PhaseAIndependentControl).GetMethod("PrepareM8Offline",flags).Invoke(manager,args);
  if(prepared!="BOOTSTRAP_PARSED_UNVERIFIED")throw new Exception(prepared);object original=args[2];
  try{
   var attach=typeof(PhaseAIndependentControl).GetMethod("AttachM8DisposableDesktop",flags);
   if(attach==null)throw new Exception("ORIGINAL_MANAGER_DESKTOP_OWNERSHIP_CONNECTION_MISSING");
   var copy=(M1Request)typeof(object).GetMethod("MemberwiseClone",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(request,null);
   foreach(var pair in new[]{new object[]{foreign,request},new object[]{manager,copy}}){
    string status=(string)attach.Invoke(pair[0],new object[]{original,pair[1],"EM8CP06Broker","S-1-5-18"});
    if(status!="MANAGER_CONTEXT_INVALID")throw new Exception("FOREIGN_OR_COPIED_DESKTOP_ASSOCIATION_ACCEPTED_"+status);
   }
   var signal=new object();bool held=false,release=false;
   var attachment=new Thread(()=>{lock(EtherPhaseAAtomic.UserEnvironmentGate){lock(signal){held=true;Monitor.PulseAll(signal);while(!release)Monitor.Wait(signal);}}});
   attachment.Start();
   try{
    lock(signal){if(!held&&!Monitor.Wait(signal,5000))throw new Exception("TEST_ATTACHMENT_GATE_NOT_ENTERED");}
    var atomic=new EtherPhaseAAtomic(IntPtr.Zero,(IPhaseAFixedAcquisitionContext)original);
    atomic.BindOriginalAcquisitionDeadline((IPhaseAFixedAcquisitionContext)original,()=>{throw new InvalidOperationException("ORIGINAL_DEADLINE_EXPIRED_BEFORE_NATIVE_CALL");});
    bool denied=false;try{typeof(EtherPhaseAAtomic).GetMethod("CreateIntoOwner",flags).Invoke(atomic,new object[]{IntPtr.Zero,"unused","unused","unused",false,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero});}catch(TargetInvocationException error){denied=error.InnerException.Message=="ORIGINAL_DEADLINE_EXPIRED_BEFORE_NATIVE_CALL";}
    if(!denied)throw new Exception("ATOMIC_ACQUISITION_RACED_ATTACHMENT_OR_RESTARTED_DEADLINE");
   }finally{lock(signal){release=true;Monitor.PulseAll(signal);}if(!attachment.Join(5000))throw new Exception("TEST_ATTACHMENT_THREAD_NOT_JOINED");}
   Console.WriteLine("PASS actual Atomic factory waits on shared USER gate and respects original deadline before native acquisition");
   if(!(bool)typeof(PhaseAIndependentControl).GetMethod("ReconcileM8Preparation",flags).Invoke(manager,new object[]{original,5000}))throw new Exception("ORIGINAL_CLEANUP_FAILED");
   if((string)attach.Invoke(manager,new object[]{original,request,"EM8CP06Broker","S-1-5-18"})!="MANAGER_CONTEXT_INVALID")throw new Exception("RECONCILED_DESKTOP_ASSOCIATION_ACCEPTED");
   Console.WriteLine("PASS original manager rejects foreign manager, copied request and reconciled desktop attachment before USER acquisition");
   EtherPhaseAAtomic.MarkUserEnvironmentUncertain();var deniedAtomic=new EtherPhaseAAtomic(IntPtr.Zero);
   foreach(string method in new[]{"CreateIntoOwner","ResumeOriginalThread"}){
    bool denied=false;try{typeof(EtherPhaseAAtomic).GetMethod(method,flags).Invoke(deniedAtomic,method=="CreateIntoOwner"?new object[]{IntPtr.Zero,"unused","unused","unused",false,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero}:null);}catch(TargetInvocationException error){denied=error.InnerException.Message=="PROCESS_USER_ENVIRONMENT_UNRESOLVED";}
    if(!denied)throw new Exception("RESTORATION_UNCERTAINTY_DID_NOT_BLOCK_ATOMIC_"+method);
   }
   Console.WriteLine("PASS injected process-wide restoration uncertainty blocks actual creation and resume routes; no native process acquired");
  }finally{typeof(PhaseAIndependentControl).GetMethod("ReconcileM8Preparation",flags).Invoke(manager,new object[]{original,5000});}
 }
}
