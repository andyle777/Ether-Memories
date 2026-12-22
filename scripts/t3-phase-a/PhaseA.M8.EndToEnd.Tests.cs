using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;
public static class M8EndToEndTests {
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Need(bool ok,string reason){if(!ok)throw new Exception(reason);}
 public static void Red(byte[] profile){
  var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,profile);
  var manager=new PhaseAIndependentControl(30000);
  var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_PROTECTED_AUTHORIZED,10000);
  PhaseAIndependentControl.M8Preparation preparation;
  Need(manager.PrepareM8Offline(request,scope,out preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","CP06_BASELINE_BOOTSTRAP");
  try{Need(manager.GetType().GetMethod("RunM8DisposableFixedWorker",Hidden)!=null,"CP06_MANAGER_FIXED_EXECUTION_MISSING");}
  finally{Need(manager.ReconcileM8Preparation(preparation,5000),"CP06_BASELINE_CLEANUP");}
 }
 static object Call(object owner,string method,params object[] args){try{return owner.GetType().GetMethod(method,Hidden).Invoke(owner,args);}catch(TargetInvocationException e){throw e.InnerException;}}
 static ReceiptValue Put(ReceiptValue value,string key,ReceiptValue replacement){var indices=Enumerable.Range(0,value.Count).ToArray();return ReceiptValue.Object(indices.Select(value.Name).ToArray(),indices.Select(i=>value.Name(i)==key?replacement:value.Get(i)).ToArray());}
 static readonly System.Collections.Generic.List<object> unresolved=new System.Collections.Generic.List<object>();
 // Entry for the confirmed guest's ORIGINAL fixture manager. Inputs are live
 // prepared objects, never a reconstructed capability/profile-path option.
 internal static PhaseAIndependentControl.M8ExecutionObservation RunPreparedFixture(PhaseAIndependentControl manager,PhaseAIndependentControl.M8Preparation preparation,M1Request request,string image,CngKey signer,RSAParameters independentPin,Action<PhaseAIndependentControl.M8ExecutionObservation> record=null){
  Need(manager.OwnsM8Preparation(preparation,request)&&preparation.executionFixture!=null,"CP06_ORIGINAL_PREPARED_FIXTURE_REQUIRED");
  Need(!preparation.ProductionAuthorityVerified&&!preparation.SetupPermitIssued&&!preparation.executionSetup.Claim.CanCreateChild,"CP06_PRODUCTION_AUTHORITY_PROMOTED");
  var observed=manager.RunM8DisposableFixedWorker(preparation,request,image,signer,independentPin,"none");
  if(record!=null)record(observed);
  Need(preparation.FixedAdapterAcquisitions==1,"CP06_PREPARED_CASE_USED_COMPETING_OWNER");
  Need(observed.Timely&&observed.Reconciled&&observed.Result!=null&&observed.Frame.Length==220&&observed.BootstrapSuspended&&observed.FinalResumed,"CP06_PREPARED_CASE_EXECUTION_UNVERIFIED_"+observed.Decision);
  long expectedEvidence=preparation.HasDisposableDesktop?20480:16384;
  Need(preparation.ExecutionFixtureOutcome=="COMPLETE_ORIGINAL_FIXTURE_VERIFIED"&&observed.RetainedBytes==expectedEvidence,"CP06_PREPARED_FIXTURE_OR_ACCOUNTING_UNRESOLVED");
  bool allowed=EtherMemories.PhaseA.R16A.FixedOperationCore.FixtureExpectedAllowed(request.Scenario.ToString());
  Need(observed.Result.Outcome==(allowed?Outcome.ALLOWED:Outcome.ACCESS_DENIED),"CP06_PREPARED_SCENARIO_EXPECTATION_FAILED");
  Need(!manager.ReconcileM8Preparation(preparation,5000)&&manager.ReadM8Accounting(preparation,request).PoolBytes==expectedEvidence,"CP06_PREPARED_CASE_DOUBLE_RELEASE");
  return observed;
 }
 static void ProtectedDisposition(bool verified,bool timely,bool resumed,string decision,bool requireProtected){
  if(verified)Need(timely&&resumed&&decision=="CHILD_EXIT_OBSERVED","CP06_VERIFIED_PROTECTED_EXECUTION_INCOMPLETE");
  else Need(!timely&&!resumed&&decision=="PROTECTED_OPERATION_DENIED_ACQUISITION_MUTATION_ALLOWED","CP06_ADVERSE_PROTECTION_BYPASSED");
  if(requireProtected)Need(verified&&timely,"CP06_PROTECTED_EXECUTION_PREREQUISITE");
 }
 public static void ProtectedAssertionBoundaries(){
  // Modeled assertion logic only; these booleans create no context or authority.
  ProtectedDisposition(false,false,false,"PROTECTED_OPERATION_DENIED_ACQUISITION_MUTATION_ALLOWED",false);
  ProtectedDisposition(true,true,true,"CHILD_EXIT_OBSERVED",true);
  foreach(var bad in new[]{new[]{false,true,true},new[]{true,false,true},new[]{true,true,false}}){
   bool rejected=false;try{ProtectedDisposition(bad[0],bad[1],bad[2],"CHILD_EXIT_OBSERVED",true);}catch(Exception){rejected=true;}
   Need(rejected,"CP06_INVALID_PROTECTED_ASSERTION_ACCEPTED");
  }
  bool prerequisite=false;try{ProtectedDisposition(false,false,false,"PROTECTED_OPERATION_DENIED_ACQUISITION_MUTATION_ALLOWED",true);}catch(Exception){prerequisite=true;}
  Need(prerequisite,"CP06_PROTECTED_PREREQUISITE_NOT_REQUIRED");Console.WriteLine("PASS modeled protected acceptance assertions; no native protection established");
 }
 public static void ResumeGate(byte[] profile,string image){
  var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,profile);
  string copied=Path.Combine(scope.DirectoryPath,"PhaseA.M8.DisposableFixedWorker.exe");File.Copy(image,copied);
  var claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());var manager=new PhaseAIndependentControl(30000);
  var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_CONTROL_PERMISSIVE,20000);
  PhaseAIndependentControl.M8Preparation preparation;
  Need(manager.PrepareM8DisposableExecution(request,scope,claim,out preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","RESUME_GATE_PREPARATION");
  bool bodyComplete=false;
  try{
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE"&&
    manager.AcquireM8DisposableVerifier(preparation,request,copied)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","RESUME_GATE_ACQUISITION");
   manager.CopyM8DisposableVerifierReferences(preparation,request);
   var clock=manager.ReadM8DisposableAuthorizationClock(preparation,request);
   manager.HoldM8DisposableVerifierFixture(preparation,request,"cp05.case",Encoding.ASCII.GetBytes(clock.Get("effectiveDeadlineTick").AsString()+"|none|"+preparation.ExecutionSetupId));
   var pipes=preparation.ExecutionPipes;pipes.StartReaders();manager.ResumeM8DisposableVerifier(preparation,request);
   Need(System.Threading.SpinWait.SpinUntil(()=>pipes.DiagnosticSnapshot().Length>=72,5000),"RESUME_GATE_BOOTSTRAP");
   Need(System.Threading.SpinWait.SpinUntil(()=>preparation.ExecutionProcess.ObserveDisposableBootstrapSuspended(),5000),"RESUME_GATE_SUSPENSION");
   preparation.ExecutionControllerBusy=true;preparation.ExecutionAttempted=true;
   bool denied=false;var method=typeof(EtherPhaseAAtomic).GetMethod("ResumeAuthorizedDisposableOperation",Hidden);
   try{method.Invoke(preparation.ExecutionProcess,method.GetParameters().Length==0?new object[0]:new object[]{preparation});}
   catch(TargetInvocationException error){denied=error.InnerException is InvalidOperationException;}
   Need(denied,"CP06_NATIVE_RESUME_WITHOUT_OWNER_AUTHORIZATION");
   bodyComplete=true;
   Console.WriteLine("PASS original native resume rejected before CP-04 owner authorization");
  }catch(Exception error){Console.WriteLine("FIRST_RESUME_INVARIANT="+error.Message);throw;}
  finally{
   preparation.ExecutionControllerBusy=false;
   bool closed=manager.ReconcileM8Preparation(preparation,5000);
   if(!closed){Console.WriteLine("Resume gate cleanup pending pool="+manager.ReadM8Accounting(preparation,request).PoolBytes+
    " exited="+preparation.SuspendedProcessExited+" io="+preparation.PendingIoCompleted+" job="+preparation.JobCloseResult+" pipes="+preparation.PipeCloseResult+" budget="+preparation.CleanupDeadlineExpired);unresolved.Add(manager);}
   if(bodyComplete)Need(closed,"RESUME_GATE_RECONCILIATION");
  }
 }
 static void FrameBoundaries(byte[] frame){
  Action<byte[]> reject=bytes=>{bool denied=false;try{M8BootstrapFrame.Decode(bytes);}catch(ArgumentException){denied=true;}Need(denied,"CP06_BOOTSTRAP_ACCEPTED_INVALID_FRAME");};
  reject(null);reject(new byte[0]);reject(new byte[M8BootstrapFrame.MaxBytes+1]);reject(frame.Concat(new byte[]{0}).ToArray());reject(frame.Concat(frame).ToArray());
  for(int n=0;n<frame.Length;n++)reject(frame.Take(n).ToArray());
  var bad=(byte[])frame.Clone();bad[0]^=1;reject(bad);
  bad=(byte[])frame.Clone();for(int i=4;i<8;i++)bad[i]=255;reject(bad);
  bad=(byte[])frame.Clone();for(int i=4;i<8;i++)bad[i]=0;reject(bad);
  bool trailing=false;try{using(var stream=new MemoryStream(frame.Concat(new byte[]{0}).ToArray()))M8BootstrapFrame.Read(stream);}catch(ArgumentException){trailing=true;}
  Need(trailing,"CP06_BOOTSTRAP_EOF_NOT_EXACT");Console.WriteLine("PASS bounded bootstrap frame, every truncation, trailing/duplicate frames and overflowing length");
 }
 public static void AdmissionFault(byte[] profile){
  var bootstrap=M1OfflineScope.Create();File.WriteAllBytes(bootstrap.ProfilePath,profile);
  var claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());File.WriteAllText(claim.AuthorityPath,"{}");
  var manager=new PhaseAIndependentControl(30000);PhaseAIndependentControl.M8Preparation preparation;
  var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_CONTROL_PERMISSIVE,10000);
  string result=manager.PrepareM8DisposableExecution(request,bootstrap,claim,out preparation);
  Need(result!="BOOTSTRAP_PARSED_UNVERIFIED"&&preparation.executionSetup==null,"CP06_INVALID_CLAIM_PERMITTED_SETUP");
  long held=manager.ReadM8Accounting(preparation,request).PoolBytes;
  Need(!manager.ReconcileM8Preparation(preparation,5000)&&manager.ReadM8Accounting(preparation,request).PoolBytes==held,
   "CP06_UNCONFIRMED_CLAIM_LOAD_UNCHARGED");
  Need(!manager.ReconcileM8Preparation(preparation,5000)&&manager.ReadM8Accounting(preparation,request).PoolBytes==held,"CP06_CLAIM_FAILURE_RETRIED");
  unresolved.Add(manager);Console.WriteLine("PASS failed original claim load retained "+held+" logical bytes; setup unavailable; decision="+result);
 }
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 public static void Run(byte[] profile,string built,CngKey key,string evidence,bool smoke,bool requireProtected,bool controlsOnly=false){
  ProtectedAssertionBoundaries();
  string[] matrix=controlsOnly?new[]{"READ_CONTROL_PERMISSIVE","OVERWRITE_CONTROL_PERMISSIVE","CREATE_CONTROL_PROBE","DELETE_CONTROL_PERMISSIVE","RENAME_CONTROL_PERMISSIVE"}:smoke?new[]{"READ_CONTROL_PERMISSIVE"}:Enum.GetNames(typeof(Scenario));
  var scenarios=matrix.Select(name=>Tuple.Create((Scenario)Enum.Parse(typeof(Scenario),name),"none")).ToList();
  if(!smoke&&!controlsOnly)foreach(string fault in new[]{"bad-signature","child-substitution","token-substitution","context-substitution","fixture-substitution","pipe-substitution","verification-timeout","late-response","blocked-io","worker-failure","uncertain-close"})
   scenarios.Add(Tuple.Create(Scenario.READ_CONTROL_PERMISSIVE,fault));
  foreach(var test in scenarios){
   var bootstrap=M1OfflineScope.Create();File.WriteAllBytes(bootstrap.ProfilePath,profile);
   var claim=M1OfflineScope.Reopen(M1Tests.NewProcessFixture());
   string image=Path.Combine(bootstrap.DirectoryPath,"PhaseA.M8.DisposableFixedWorker.exe");File.Copy(built,image);
   var manager=new PhaseAIndependentControl(60000);
   var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),test.Item1,test.Item2=="verification-timeout"||test.Item2=="late-response"||test.Item2=="blocked-io"?4000:20000);
   PhaseAIndependentControl.M8Preparation preparation;
   Need(manager.PrepareM8DisposableExecution(request,bootstrap,claim,out preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","CP06_ORIGINAL_CLAIM_PREPARATION");
   var binding=preparation.executionSetup.Claim;
   Need(binding!=null&&Object.ReferenceEquals(binding.Request,request)&&File.Exists(binding.ClaimPath)&&
    Directory.GetFiles(claim.StorePath,"claim-*.v1").Length==1&&
    manager.RequireM1Setup(binding,request,preparation.executionClaim,binding.RunId)=="AUTHENTIC_DEPENDENCY_UNAVAILABLE"&&
    !binding.CanCreateChild&&!preparation.SetupPermitIssued&&!preparation.ProductionAuthorityVerified,"CP06_OFFLINE_CLAIM_PROMOTED");
   if(test.Item2=="bad-signature"||test.Item2=="child-substitution"||test.Item2=="token-substitution"||test.Item2=="context-substitution"){
    preparation.GetType().GetField("TransformM8DisposableFrame",Hidden).SetValue(preparation,new Func<byte[],byte[]>(frame=>{
     var decoded=M8BootstrapFrame.Decode(frame);var payload=UntrustedAuthorizationHandoff.Parse(decoded.Payload);byte[] signature=decoded.Signature;
     if(test.Item2=="bad-signature")signature[0]^=1;
     else{
      var root=payload.Root;
      if(test.Item2=="child-substitution")root=Put(root,"child",Put(root.Get("child"),"pid",ReceiptValue.UInt(root.Get("child").Get("pid").AsUInt()+1)));
      if(test.Item2=="token-substitution")root=Put(root,"child",Put(root.Get("child"),"tokenId",ReceiptValue.String("1111111111111111")));
      if(test.Item2=="context-substitution")root=Put(root,"association",Put(root.Get("association"),"claimSha256",ReceiptValue.String(new string('9',64))));
      payload=UntrustedAuthorizationHandoff.FromUntrustedValue(root);signature=AuthorizationHandoffSignature.SignDisposable(payload,key);
     }
     return M8BootstrapFrame.Encode(payload,signature,decoded.Request);
    }));
   }
   int closeCalls=0;
   if(test.Item2=="none"&&test.Item1==Scenario.READ_CONTROL_PERMISSIVE)
    preparation.GetType().GetField("TransformM8DisposableFrame",Hidden).SetValue(preparation,new Func<byte[],byte[]>(frame=>{FrameBoundaries(frame);return frame;}));
   if(test.Item2=="uncertain-close")preparation.GetType().GetField("closeVerifierFixtureNative",Hidden).SetValue(preparation,new Func<IntPtr,bool>(handle=>{closeCalls++;return closeCalls==1?false:CloseHandle(handle);}));
   PhaseAIndependentControl.M8ExecutionObservation observed;
   using(var signer=new RSACng(key))observed=manager.RunM8DisposableFixedWorker(preparation,request,image,key,signer.ExportParameters(false),test.Item2);
   bool control=test.Item1==Scenario.READ_CONTROL_PERMISSIVE||test.Item1==Scenario.CREATE_CONTROL_PROBE||test.Item1==Scenario.OVERWRITE_CONTROL_PERMISSIVE||test.Item1==Scenario.DELETE_CONTROL_PERMISSIVE||test.Item1==Scenario.RENAME_CONTROL_PERMISSIVE;
   Console.WriteLine(test.Item1+"/"+test.Item2+" timely="+observed.Timely+" decision="+observed.Decision+" protection="+observed.Protection+" live="+observed.LiveBytes+" retained="+observed.RetainedBytes+" joined="+preparation.ManagedWorkerJoined+" exited="+preparation.SuspendedProcessExited+" io="+preparation.PendingIoCompleted);
   Console.WriteLine(observed.Diagnostic);
   byte[] bootstrapTrace=preparation.ExecutionPipes.DiagnosticSnapshot();var closedHandles=preparation.SuspendedProcessClose;
   string record="timely="+observed.Timely+" decision="+observed.Decision+" protection="+observed.Protection+" live="+observed.LiveBytes+" retained="+observed.RetainedBytes+
    " fixedAdapterAcquisitions="+preparation.FixedAdapterAcquisitions+" scope="+bootstrap.DirectoryPath+
    " primaryThreadId="+(bootstrapTrace.Length>=40?BitConverter.ToUInt32(bootstrapTrace,36):0)+
    " intendedPrimaryToken="+preparation.LaunchPrimaryTokenId.ToString("x16")+" actualChildToken="+preparation.ChildPrimaryTokenId.ToString("x16")+
    " processClose="+(closedHandles==null?"NONE":closedHandles.ProcessClose)+" threadClose="+(closedHandles==null?"NONE":closedHandles.ThreadClose)+
    " launchClose="+preparation.LaunchTokenCloseResult+" childTokenClose="+preparation.ChildTokenCloseResult+" pipeClose="+preparation.PipeCloseResult+" jobClose="+preparation.JobCloseResult+
    " bootstrapSuspended="+observed.BootstrapSuspended+" finalResumed="+observed.FinalResumed+" claim="+binding.OriginalClaimSha256+" setup="+preparation.ExecutionSetupId+
    " pendingIoBeforeCleanup="+observed.PendingIoBeforeCleanup+" bytesBeforeCleanup="+observed.BeforeCleanupBytes+" acceptedQpc="+observed.AcceptedQpc+" originalDeadline="+observed.OriginalDeadlineQpc+
    " job="+preparation.JobActiveBeforeTermination+"->"+preparation.JobActiveWithTerminatedProcessHandles+"->"+preparation.JobActiveAfterProcessHandleRelease+"\n"+observed.Diagnostic;
   File.WriteAllText(Path.Combine(evidence,test.Item1+"-"+test.Item2+".txt"),record);
   Need(preparation.FixedAdapterAcquisitions==1,"CP06_FIXED_WORKER_ADAPTER_NOT_USED");
   if(!control){
    bool verified=observed.Protection=="DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED";
    ProtectedDisposition(verified,observed.Timely,observed.FinalResumed,observed.Decision,false);
    if(verified){
     bool denied=test.Item1==Scenario.READ_PROTECTED_DENIED||test.Item1==Scenario.OVERWRITE_PROTECTED_DENIED||test.Item1==Scenario.CREATE_REJECTED_DENIED||test.Item1==Scenario.DELETE_PROTECTED_DENIED||test.Item1==Scenario.RENAME_PROTECTED_DENIED;
     Need(observed.Result!=null&&observed.Frame.Length==220&&observed.BootstrapSuspended&&observed.Diagnostic.Contains("calls=1 replay=False")&&
      observed.Result.Outcome==(denied?Outcome.ACCESS_DENIED:Outcome.ALLOWED),"CP06_PROTECTED_SCENARIO_EXPECTATION_FAILED");
    }
   }
   else if(test.Item2=="none")Need(observed.Timely&&observed.Result!=null&&observed.Frame.Length==220&&observed.BootstrapSuspended&&observed.FinalResumed&&
    observed.Diagnostic.Contains("calls=1 replay=False"),"CP06_CONTROL_EXECUTION_NOT_CONNECTED");
   else if(test.Item2=="late-response")Need(!observed.Timely&&observed.Result!=null&&observed.Frame.Length==220&&observed.AcceptedQpc>=observed.OriginalDeadlineQpc&&observed.Diagnostic.Contains("calls=1 replay=False"),"CP06_LATE_RESPONSE_ACCEPTED_OR_NOT_EXECUTED");
   else if(test.Item2=="uncertain-close"){
    Need(!observed.Timely&&!observed.Reconciled&&observed.RetainedBytes>16384,"CP06_UNCERTAIN_CLOSE_RELEASED");
    int calls=closeCalls;long held=observed.RetainedBytes;Need(!manager.ReconcileM8Preparation(preparation,5000)&&closeCalls==calls&&manager.ReadM8Accounting(preparation,request).PoolBytes==held,"CP06_UNCERTAIN_CLOSE_RETRIED");unresolved.Add(manager);
   }
   else if(test.Item2=="blocked-io")Need(!observed.Timely&&observed.PendingIoBeforeCleanup&&observed.BeforeCleanupBytes==observed.LiveBytes&&preparation.ManagedWorkerJoined&&preparation.SuspendedProcessExited,"CP06_BLOCKED_IO_UNSAFE");
   else Need(!observed.Timely&&observed.Diagnostic.Contains("calls=0"),"CP06_INVALID_AUTHORIZATION_EXECUTED");
   if(test.Item2!="uncertain-close")Need(observed.Reconciled&&observed.RetainedBytes==16384&&!manager.ReconcileM8Preparation(preparation,5000)&&manager.ReadM8Accounting(preparation,request).PoolBytes==16384,"CP06_RESOURCE_RELEASE_NOT_VERIFIED");
   if(observed.Reconciled)Need(preparation.ExecutionOriginalClaimSha256==binding.OriginalClaimSha256&&preparation.ExecutionOriginalRunId==binding.RunId&&
    preparation.executionClaim==null&&preparation.executionSetup==null,"CP06_ORIGINAL_EVIDENCE_LOST_OR_LIVE_AUTHORITY_RETAINED");
   bool replayDenied=false;try{using(var signer=new RSACng(key))manager.RunM8DisposableFixedWorker(preparation,request,image,key,signer.ExportParameters(false),"none");}catch(InvalidOperationException){replayDenied=true;}
   Need(replayDenied,"CP06_MANAGER_EXECUTION_REPLAY");
   Need(Directory.GetFiles(claim.StorePath,"claim-*.v1").Length==1,"CP06_CLAIM_REISSUED_OR_REFUNDED");
   if(requireProtected&&!control)Need(observed.Timely&&observed.Diagnostic.Contains("calls=1 replay=False"),"CP06_PROTECTED_EXECUTION_PREREQUISITE_"+observed.Protection);
  }
  if(!smoke){AdmissionFault(profile);ResumeGate(profile,built);}
  Console.WriteLine("PASS CP-06 original claim/setup/native owner, authenticated child core, typed v2, deadlines and checked reconciliation");
 }
}
