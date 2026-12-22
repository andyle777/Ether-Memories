using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Security.AccessControl;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.R16B;

// Test-side observation of the ORIGINAL manager's held objects/tokens. No new
// token handles, impersonation, ACL changes, token preparation or resume.
public static class M8ProtectedClosureTests {
 static readonly List<object> unresolved=new List<object>();
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 [StructLayout(LayoutKind.Sequential)]struct Mapping {internal uint Read,Write,Execute,All;}
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(SafeFileHandle token,int kind,IntPtr data,uint length,out uint needed);
 [DllImport("advapi32.dll",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool LookupPrivilegeName(string system,ref long luid,StringBuilder name,ref int length);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool AccessCheck(byte[] sd,SafeFileHandle token,uint desired,ref Mapping mapping,IntPtr privileges,ref uint size,out uint granted,out bool access);
 static object Field(object value,string name){return value.GetType().GetField(name,Hidden).GetValue(value);}
 static void Need(bool value,string reason){if(!value)throw new Exception(reason);}
 static string Hex(uint value){return "0x"+value.ToString("x8");}
 static string Sid(IntPtr value){return new SecurityIdentifier(value).Value;}
 static void Token(StringBuilder log,string label,SafeFileHandle token){
  foreach(int kind in new[]{1,2,3,10,11}){
   uint needed;GetTokenInformation(token,kind,IntPtr.Zero,0,out needed);
   Need(needed>=4&&needed<=65536,"TRACE_TOKEN_BOUND");IntPtr memory=Marshal.AllocHGlobal((int)needed);
   try{
    uint actual;Need(GetTokenInformation(token,kind,memory,needed,out actual)&&actual<=needed,"TRACE_TOKEN_QUERY");
    if(kind==1)log.AppendLine(label+" user="+Sid(Marshal.ReadIntPtr(memory)));
    else if(kind==10){Need(actual>=56,"TRACE_TOKEN_STATISTICS_SIZE");log.AppendLine(label+" tokenId="+Marshal.ReadInt64(memory).ToString("x16")+" authenticationId="+Marshal.ReadInt64(memory,8).ToString("x16")+" type="+Marshal.ReadInt32(memory,24)+" modifiedId="+Marshal.ReadInt64(memory,48).ToString("x16"));}
    else{
     int count=Marshal.ReadInt32(memory),start=kind==3?4:IntPtr.Size,stride=kind==3?12:IntPtr.Size*2;
     Need(count>=0&&count<=1024&&start+(long)count*stride<=actual,"TRACE_TOKEN_COUNT");
     log.AppendLine(label+" informationClass="+kind+" count="+count);
     for(int i=0;i<count;i++){
      int offset=start+i*stride;uint attributes=unchecked((uint)Marshal.ReadInt32(memory,offset+(kind==3?8:IntPtr.Size)));
      string name;
      if(kind==3){long luid=Marshal.ReadInt64(memory,offset);var text=new StringBuilder(256);int length=text.Capacity;Need(LookupPrivilegeName(null,ref luid,text,ref length),"TRACE_PRIVILEGE_NAME");name=text.ToString();}
      else name=Sid(Marshal.ReadIntPtr(memory,offset));
      log.AppendLine(label+" "+(kind==3?"privilege=":kind==11?"restrictingSid=":"group=")+name+" attributes="+Hex(attributes)+" enabled="+((attributes&2)!=0)+" denyOnly="+(kind!=3&&(attributes&16)!=0)+" owner="+(kind!=3&&(attributes&8)!=0));
     }
    }
   }finally{Marshal.FreeHGlobal(memory);}
  }
 }
 static bool Rights(StringBuilder log,string label,M1Opened item,SafeFileHandle access,uint mask){
  byte[] sd=Convert.FromBase64String(item.Original.Security);bool any=false;
  IntPtr privileges=Marshal.AllocHGlobal(4096);
  try{for(uint bit=1;bit!=0&&bit<=0x00080000U;bit<<=1)if((mask&bit)!=0){
   var mapping=new Mapping{Read=0x00120089,Write=0x00120116,Execute=0x001200a0,All=0x001f01ff};uint size=4096,granted;bool allowed;
   bool api=AccessCheck(sd,access,bit,ref mapping,privileges,ref size,out granted,out allowed);int error=Marshal.GetLastWin32Error();
   log.AppendLine(label+" path="+item.Path+" requested="+Hex(bit)+" api="+api+" lastError="+error+" errorMeaningful="+(!api||!allowed)+" granted="+Hex(granted)+" access="+allowed+" privilegeCount="+(api?Marshal.ReadInt32(privileges):-1));
   Need(api,"TRACE_ACCESS_API_FAILURE");if(allowed&&(granted&bit)==bit)any=true;
  }}finally{Marshal.FreeHGlobal(privileges);}
  return any;
 }
 public static void Trace(byte[] profile,string image,string evidence){
  var log=new StringBuilder();var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,profile);
  log.AppendLine("classification=DISPOSABLE_NATIVE_REPRODUCTION_NOT_PROTECTED_DEPLOYMENT noAclOrTokenChanges=True traceCreatesNoVerificationTokenHandles=True");
  var claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());string copied=Path.Combine(scope.DirectoryPath,"PhaseA.M8.DisposableFixedWorker.exe");File.Copy(image,copied);
  var manager=new PhaseAIndependentControl(60000);var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_PROTECTED_AUTHORIZED,50000);
  PhaseAIndependentControl.M8Preparation preparation;
  Need(manager.PrepareM8DisposableExecution(request,scope,claim,out preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","TRACE_PREPARATION");
  try{
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE","TRACE_LAUNCH_TOKEN");
   Need(manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","TRACE_JOB_PIPES");
   preparation.SelectM8ExecutionImage(copied);var adapter=manager.CreateM8DisposableFixedProcessOperations(preparation,request);
   var worker=new PhaseAFixedTransportWorker(adapter);worker.ProcessLifecycle.AcquireDisposableSuspended();
   string result=manager.CheckM8AcquisitionProtection(preparation,request);
   log.AppendLine("acquisition="+result+" manager="+manager.CheckM8ManagerProtection(preparation,request)+" descriptor="+preparation.DescriptorPolicy()+" adapterAcquisitions="+preparation.FixedAdapterAcquisitions);
   lock(Field(manager,"gate"))lock(Field(preparation,"resourceGate")){
    Need(preparation.BootstrapCurrent(),"TRACE_STALE_BOOTSTRAP");var bootstrap=Field(preparation,"bootstrap");
    var items=(List<M1Opened>)Field(bootstrap,"held");
    foreach(var item in items){
     item.Revalidate();var stamp=M1Native.Stamp(item.Handle,item.Directory);Need(stamp.Same(item.Original),"TRACE_OBJECT_CHANGED");
     var sd=new RawSecurityDescriptor(Convert.FromBase64String(stamp.Security),0);
     log.AppendLine("object="+item.Path+" directory="+item.Directory+" volume="+stamp.Volume+" fileId="+stamp.Index+" owner="+sd.Owner+" flags="+sd.ControlFlags+" sddl="+sd.GetSddlForm(AccessControlSections.All));
     foreach(GenericAce ace in sd.DiscretionaryAcl){var known=ace as KnownAce;if(known!=null)log.AppendLine(" ace="+ace.AceType+" flags="+ace.AceFlags+" mask="+Hex(unchecked((uint)known.AccessMask))+" sid="+known.SecurityIdentifier);}
    }
    bool mutation=false;
    foreach(string label in new[]{"launch","child"}){
     var primary=(SafeFileHandle)Field(preparation,label=="launch"?"launchToken":"childPrimaryToken");
     var policy=(SafeFileHandle)Field(Field(preparation,label+"PolicyToken"),"Token");Token(log,label,primary);
     bool observed=false;
     foreach(var item in items){observed|=Rights(log,label,item,policy,item.Directory?0x000d0150U:0x000d0116U);if(item.Directory)Rights(log,label+"-sibling-create",item,policy,6);}
     bool production= (bool)bootstrap.GetType().GetMethod("TokenCanMutateHeldChain",Hidden).Invoke(bootstrap,new object[]{policy,new Action(()=>Need(preparation.BootstrapCurrent(),"TRACE_ASSOCIATION_CHANGED"))});
     Need(observed==production,"TRACE_ACCESS_IMPLEMENTATION_DISAGREES");mutation|=observed;
     log.AppendLine(label+" nativeMutation="+observed+" implementationMutation="+production+" dangerousPrivilegePresent="+PhaseAIndependentControl.M8Preparation.BootstrapObjects.DangerousPrivilegePresent(primary));
    }
    Need(mutation&&result=="ACQUISITION_MUTATION_ALLOWED","TRACE_ADVERSE_RESULT_NOT_REPRODUCED");
    Need(preparation.BootstrapCurrent(),"TRACE_FINAL_ASSOCIATION_CHANGED");
    Need(manager.CheckM8AcquisitionProtection(preparation,request)==result,"TRACE_FINAL_ACQUISITION_ASSOCIATION_CHANGED");
   }
   log.AppendLine("liveLogicalBytes="+manager.ReadM8Accounting(preparation,request).PoolBytes+" childNeverResumed=True");
  }finally{
   bool closed=manager.ReconcileM8Preparation(preparation,5000);long retained=manager.ReadM8Accounting(preparation,request).PoolBytes;
   log.AppendLine("reconciled="+closed+" retainedLogicalBytes="+retained+" launchClose="+preparation.LaunchTokenCloseResult+" childClose="+preparation.ChildTokenCloseResult+" pipes="+preparation.PipeCloseResult+" job="+preparation.JobCloseResult+" jobSequence="+preparation.JobActiveBeforeTermination+"->"+preparation.JobActiveWithTerminatedProcessHandles+"->"+preparation.JobActiveAfterProcessHandleRelease);
   File.WriteAllText(Path.Combine(evidence,"held-protection-trace.txt"),log.ToString());
   if(!closed)unresolved.Add(manager);
   Need(closed&&retained==16384,"TRACE_RECONCILIATION");
   Need(!manager.ReconcileM8Preparation(preparation,5000)&&manager.ReadM8Accounting(preparation,request).PoolBytes==retained,"TRACE_REPEATED_RELEASE");
  }
  Console.WriteLine("PASS original suspended acquisition reproduced; native AccessCheck agrees for both original tokens; trace="+Path.Combine(evidence,"held-protection-trace.txt"));
 }
}
