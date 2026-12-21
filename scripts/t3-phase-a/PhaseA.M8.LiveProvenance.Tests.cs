using System;
using System.Reflection;
using System.Security.Cryptography;
using System.Linq;
using System.Text;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16C3B;

public static class LiveProvenanceTests {
 const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
 const BindingFlags Static=BindingFlags.NonPublic|BindingFlags.Static;
 static void Need(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static object Call(object target,string name,params object[] args){
  try{return target.GetType().GetMethod(name,Hidden).Invoke(target,args);}
  catch(TargetInvocationException e){throw e.InnerException;}
 }
 static ReceiptValue Put(ReceiptValue value,string name,ReceiptValue replacement){
  var indexes=Enumerable.Range(0,value.Count).ToArray();
  return ReceiptValue.Object(indexes.Select(value.Name).ToArray(),indexes.Select(i=>value.Name(i)==name?replacement:value.Get(i)).ToArray());
 }
 static byte[] Hex(string value){return Enumerable.Range(0,32).Select(i=>Convert.ToByte(value.Substring(i*2,2),16)).ToArray();}
 public static void BootstrapBoundary(byte[] profile){
  var fixture=(Tuple<PhaseAIndependentControl,PhaseAIndependentControl.M8Preparation>)typeof(M8ManagerPreparationTests)
   .GetMethod("PrepareLaunchTokenFixture",Static).Invoke(null,new object[]{profile});
  var manager=fixture.Item1;var preparation=fixture.Item2;var request=preparation.Request;
  try{
   Need(manager.GetType().GetMethod("ObserveM8BeforeBootstrap",Hidden)!=null,"CP06_PRE_BOOTSTRAP_NATIVE_OBSERVATION_MISSING");
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineSuspendedProcess(preparation,request,null)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","CP06_BOUNDARY_FIXTURE_FAILED");
   var observation=new PhaseAIndependentControl.M8ExecutionObservation();
   Call(manager,"ObserveM8BeforeBootstrap",preparation,observation);
   var raw=(string)observation.GetType().GetField("BeforeBootstrapNative",Hidden).GetValue(observation);
   Need(raw!=null&&Encoding.UTF8.GetByteCount(raw)<=512,"CP06_PRE_BOOTSTRAP_NATIVE_BOUND");
   Need(preparation.GetType().GetField("nativeEvidence",Hidden).GetValue(preparation)==null,"CP06_PRE_BOOTSTRAP_PUBLISHED_IMMUTABLE_EVIDENCE");
   Need(Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request)!=null,"CP06_POST_OBSERVATION_EVIDENCE_FAILED");
   Need(!observation.BootstrapSuspended&&!observation.FinalResumed&&!preparation.ProductionAuthorityVerified&&!preparation.SetupPermitIssued,"CP06_OBSERVATION_PROMOTED_AUTHORITY");
   Console.WriteLine("PASS pre-bootstrap live observation without M5 publication or child resume: "+raw);
  }finally{Need(manager.ReconcileM8Preparation(preparation,5000),"CP06_BOUNDARY_CLEANUP_FAILED");}
  Need(manager.ReadM8Accounting(preparation,request).PoolBytes==16384,"CP06_BOUNDARY_ACCOUNTING_CHANGED");
 }
 static string Diagnostic(PhaseAIndependentControl manager,PhaseAIndependentControl.M8Preparation preparation,M1Request request){
  var method=manager.GetType().GetMethod("ReadM8ProvenanceDiagnostic",Hidden);
  Need(method!=null,"CP06_PREDICATE_DIAGNOSTIC_MISSING");
  return (string)method.Invoke(manager,new object[]{preparation,request});
 }
 public static void Diagnostics(byte[] profile){
  var fixture=(Tuple<PhaseAIndependentControl,PhaseAIndependentControl.M8Preparation>)typeof(M8ManagerPreparationTests)
   .GetMethod("PrepareLaunchTokenFixture",Static).Invoke(null,new object[]{profile});
  var manager=fixture.Item1;var preparation=fixture.Item2;var request=preparation.Request;
  try{
   Need(Diagnostic(manager,preparation,request)!=null,"CP06_ORIGINAL_DIAGNOSTIC_UNAVAILABLE");
   Need(Diagnostic(new PhaseAIndependentControl(30000),preparation,request)==null,"CP06_FOREIGN_DIAGNOSTIC_EXPOSED");
   Need(Diagnostic(manager,preparation,new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs))==null,"CP06_COPIED_DIAGNOSTIC_EXPOSED");
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineSuspendedProcess(preparation,request,null)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","CP06_DIAGNOSTIC_FIXTURE_FAILED");
   Need(Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request)!=null,"CP06_DIAGNOSTIC_ORIGINAL_FAILED");
   Need(Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request)!=null,"CP06_DIAGNOSTIC_READBACK_FAILED");
   Need(Diagnostic(manager,preparation,request).Contains("m5.readback=PASS"),"CP06_PUBLICATION_DIAGNOSTIC_MISSING");
   var statistics=preparation.GetType().GetField("childPrimaryStatistics",Hidden);var savedStatistics=(byte[])statistics.GetValue(preparation);
   var changed=(byte[])savedStatistics.Clone();changed[48]^=1;statistics.SetValue(preparation,changed);
   try{
    Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP06_CHANGED_STATISTICS_ACCEPTED");
    string diagnostic=Diagnostic(manager,preparation,request);
    Need(diagnostic.Contains("child.statistics=FAIL")&&diagnostic.Contains("child.statistics.modifiedId=FAIL")&&!diagnostic.Contains("object.process"),"CP06_STATISTICS_COMPONENT_UNATTRIBUTED");
   }finally{statistics.SetValue(preparation,savedStatistics);}
   var evidenceField=preparation.GetType().GetField("nativeEvidence",Hidden);object savedEvidence=evidenceField.GetValue(preparation);evidenceField.SetValue(preparation,"substituted");
   try{
    Need(Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request)==null&&Diagnostic(manager,preparation,request).Contains("m5.snapshot=FAIL"),"CP06_SNAPSHOT_MISMATCH_UNATTRIBUTED");
   }finally{evidenceField.SetValue(preparation,savedEvidence);}
   var references=preparation.GetType().GetField("liveProvenance",Hidden).GetValue(preparation);
   var selected=(IntPtr[])references.GetType().GetField("selected",Hidden).GetValue(references);
   IntPtr endpoint=selected[0];selected[0]=new IntPtr(-12345);
   try{
    Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP06_BAD_ENDPOINT_ACCEPTED");
    string diagnostic=Diagnostic(manager,preparation,request);
    Need(diagnostic.Contains("endpoint0.duplicate=FAIL;win32=6"),"CP06_NATIVE_ERROR_BOUNDARY_LOST:"+diagnostic);
    Need(!diagnostic.Contains("scratch.close=UNAVAILABLE"),"CP06_SUCCESSFUL_CLEANUP_MISATTRIBUTED:"+diagnostic);
    Need(!diagnostic.Contains("endpoint1.duplicate"),"CP06_FAILED_CHECK_DID_NOT_SHORT_CIRCUIT");
   }finally{selected[0]=endpoint;}
   var compare=references.GetType().GetField("compare",Hidden);object original=compare.GetValue(references);
   compare.SetValue(references,new Func<IntPtr,IntPtr,bool>((a,b)=>false));
   try{
    Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP06_MISMATCH_ACCEPTED");
    Need(Diagnostic(manager,preparation,request).Contains("object.process=FAIL"),"CP06_COMPARISON_UNATTRIBUTED");
   }finally{compare.SetValue(references,original);}
   compare.SetValue(references,new Func<IntPtr,IntPtr,bool>((a,b)=>{throw new EntryPointNotFoundException("secret handle password");}));
   try{
    for(int i=0;i<100;i++)Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP06_UNAVAILABLE_ACCEPTED");
    string diagnostic=Diagnostic(manager,preparation,request);
    Need(diagnostic.Contains("object.process=UNAVAILABLE")&&!diagnostic.Contains("secret"),"CP06_EXCEPTION_NOT_SANITIZED");
    Need(Encoding.UTF8.GetByteCount(diagnostic)<=3072,"CP06_DIAGNOSTIC_UNBOUNDED");
    Console.WriteLine("Injected unavailable comparison: "+diagnostic);
   }finally{compare.SetValue(references,original);}
   Need(Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request)!=null,"CP06_DIAGNOSTIC_CHANGED_ELIGIBILITY");
   var closing=(System.Collections.Generic.HashSet<PhaseAIndependentControl.M8Preparation>)manager.GetType().GetField("m8Closing",Hidden).GetValue(manager);closing.Add(preparation);
   try{Need(Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request)==null&&Diagnostic(manager,preparation,request).Contains("reconciliation.idle=FAIL"),"CP06_RECONCILIATION_UNATTRIBUTED");}
   finally{closing.Remove(preparation);}
   var cutoff=preparation.GetType().GetField("deadline",Hidden);object savedCutoff=cutoff.GetValue(preparation);cutoff.SetValue(preparation,0L);
   try{Need(Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request)==null&&Diagnostic(manager,preparation,request).Contains("deadline.current=FAIL"),"CP06_EXPIRY_UNATTRIBUTED");}
   finally{cutoff.SetValue(preparation,savedCutoff);}
   Need(Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request)!=null,"CP06_DIAGNOSTIC_RECOVERY_FAILED");
  }finally{Need(manager.ReconcileM8Preparation(preparation,5000),"CP06_DIAGNOSTIC_CLEANUP_FAILED");}
  Need(Diagnostic(manager,preparation,request)!=null,"CP06_DIAGNOSTIC_NOT_RETAINED");
  var accounting=manager.ReadM8Accounting(preparation,request);
  Need(accounting.PoolBytes==16384&&accounting.RetainedEvidenceBytes==16384,"CP06_DIAGNOSTIC_DUPLICATE_ACCOUNTING");
  Console.WriteLine("PASS CP06 predicate attribution; child never resumed; retained logical bytes={0}",accounting.PoolBytes);
 }
 public static void Run(byte[] profile){
  var fixture=(Tuple<PhaseAIndependentControl,PhaseAIndependentControl.M8Preparation>)
   typeof(M8ManagerPreparationTests).GetMethod("PrepareLaunchTokenFixture",Static).Invoke(null,new object[]{profile});
  var manager=fixture.Item1;
  var preparation=fixture.Item2;
  var request=preparation.Request;
  try{
   Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineSuspendedProcess(preparation,request,null)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&
    manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","CP03_FIXTURE_FAILED");
   var child=(ReceiptValue)Call(manager,"ReadM8DisposableProvenance",preparation,request);
   Need(child.Get("pid").AsUInt()>0,"CP03_NO_NATIVE_PID");
   Console.WriteLine("Native child pid={0} createdAtUtc={1}",child.Get("pid").AsUInt(),child.Get("createdAtUtc").AsString());
   var shape=(ReceiptValue)typeof(AuthorizationHandoffTests).GetMethod("Build",Static).Invoke(null,new object[]{(byte)1,(byte)2,(byte)3,'b'});
   var replace=typeof(AuthorizationHandoffTests).GetMethod("Replace",Static);
   var evidence=(ReceiptValue)Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request);
   Need(evidence!=null,"CP03_NATIVE_PRODUCER_NOT_REGISTERED");
   byte[] digest;
   using(var sha=SHA256.Create())digest=sha.ComputeHash(ReceiptCanonicalJson.Encode(evidence));
   var association=shape.Get("association");
   association=Put(association,"experiment",ReceiptValue.String(request.Experiment));
   association=Put(association,"attempt",ReceiptValue.String(request.Attempt));
   association=Put(association,"scenario",ReceiptValue.String(request.Scenario.ToString()));
   association=Put(association,"budgetMs",ReceiptValue.UInt((uint)request.BudgetMs));
   association=Put(association,"sourceId",evidence.Get("sourceId"));
   association=Put(association,"recordId",evidence.Get("recordId"));
   association=Put(association,"acquisitionReceiptSha256",ReceiptValue.String(BitConverter.ToString(digest).Replace("-","").ToLowerInvariant()));
   var context=OperationProtocolV2.ComputeContextDigest(request.Scenario,association.Get("installation").AsString(),
    request.Experiment,request.Attempt,association.Get("controllerRun").AsString(),association.Get("budgetMs").AsUInt(),
    Hex(association.Get("workerSha256").AsString()),Hex(association.Get("fixtureReceiptSha256").AsString()),
    digest,Convert.FromBase64String(association.Get("nonce").AsString()));
   association=Put(association,"v2ContextDigest",ReceiptValue.String(BitConverter.ToString(context).Replace("-","").ToLowerInvariant()));
   var bound=Put(Put(Put(shape,"child",child),"association",association),"clock",
    (ReceiptValue)Call(manager,"ReadM8DisposableAuthorizationClock",preparation,request));
   var payload=UntrustedAuthorizationHandoff.FromUntrustedValue(bound);
   using(var signer=new RSACng(3072)){
    var signature=(byte[])Call(manager,"SignM8DisposableProvenance",preparation,request,payload,signer.Key);
    var key=signer.ExportParameters(false);
    Need((bool)Call(manager,"VerifyM8DisposableProvenance",preparation,request,payload,signature,key),"CP03_CORRECT_ACQUISITION_REJECTED");
    var fake=UntrustedAuthorizationHandoff.FromUntrustedValue(shape);
    var forged=AuthorizationHandoffSignature.SignDisposable(fake,signer.Key);
    Need(!(bool)Call(manager,"VerifyM8DisposableProvenance",preparation,request,fake,forged,key),"CP03_SIGNED_SUBSTITUTION_ACCEPTED");
    bool rejected=false;
    try{Call(manager,"SignM8DisposableProvenance",preparation,request,fake,signer.Key);}
    catch(InvalidOperationException){rejected=true;}
    Need(rejected,"CP03_MANAGER_SIGNED_FABRICATED_PROVENANCE");
    Need(!(bool)Call(new PhaseAIndependentControl(30000),"VerifyM8DisposableProvenance",preparation,request,payload,signature,key),"CP03_FOREIGN_MANAGER_ACCEPTED");
    var copy=new M1Request(request.Experiment,request.Attempt,request.Scenario,request.BudgetMs);
    Need(!(bool)Call(manager,"VerifyM8DisposableProvenance",preparation,copy,payload,signature,key),"CP03_COPIED_REQUEST_ACCEPTED");
    var fakeSource=UntrustedAuthorizationHandoff.FromUntrustedValue(Put(bound,"association",Put(association,"sourceId",ReceiptValue.String(new string('9',32)))));
    Need(!(bool)Call(manager,"VerifyM8DisposableProvenance",preparation,request,fakeSource,
     AuthorizationHandoffSignature.SignDisposable(fakeSource,signer.Key),key),"CP03_FABRICATED_F01_ACCEPTED");
    byte[] fabricatedAcquisition=Enumerable.Repeat((byte)17,32).ToArray();
    var fakeAssociation=Put(association,"acquisitionReceiptSha256",ReceiptValue.String(BitConverter.ToString(fabricatedAcquisition).Replace("-","").ToLowerInvariant()));
    var fakeContext=OperationProtocolV2.ComputeContextDigest(request.Scenario,association.Get("installation").AsString(),
     request.Experiment,request.Attempt,association.Get("controllerRun").AsString(),association.Get("budgetMs").AsUInt(),
     Hex(association.Get("workerSha256").AsString()),Hex(association.Get("fixtureReceiptSha256").AsString()),
     fabricatedAcquisition,Convert.FromBase64String(association.Get("nonce").AsString()));
    fakeAssociation=Put(fakeAssociation,"v2ContextDigest",ReceiptValue.String(BitConverter.ToString(fakeContext).Replace("-","").ToLowerInvariant()));
    var fakeReceipt=UntrustedAuthorizationHandoff.FromUntrustedValue(Put(bound,"association",fakeAssociation));
    Need(!(bool)Call(manager,"VerifyM8DisposableProvenance",preparation,request,fakeReceipt,
     AuthorizationHandoffSignature.SignDisposable(fakeReceipt,signer.Key),key),"CP03_FABRICATED_F02_ACCEPTED");
    var native=preparation.GetType().GetField("suspendedProcess",Hidden).GetValue(preparation);
    var handleField=native.GetType().GetField("process",Hidden);
    IntPtr original=(IntPtr)handleField.GetValue(native);
    using(var current=System.Diagnostics.Process.GetCurrentProcess()){
     handleField.SetValue(native,current.Handle);
     try{Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_PROCESS_SUBSTITUTION_ACCEPTED");}
     finally{handleField.SetValue(native,original);}
    }
    var references=preparation.GetType().GetField("liveProvenance",Hidden).GetValue(preparation);
    var selected=(IntPtr[])references.GetType().GetField("selected",Hidden).GetValue(references);
    IntPtr endpoint=selected[0];
    selected[0]=selected[1];
    try{Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_ENDPOINT_SUBSTITUTION_ACCEPTED");}
    finally{selected[0]=endpoint;}
    var tokenField=preparation.GetType().GetField("childPrimaryToken",Hidden);
    object actual=tokenField.GetValue(preparation);
    tokenField.SetValue(preparation,preparation.GetType().GetField("launchToken",Hidden).GetValue(preparation));
    try{Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_TOKEN_SUBSTITUTION_ACCEPTED");}
    finally{tokenField.SetValue(preparation,actual);}
    var launchField=preparation.GetType().GetField("launchToken",Hidden);
    object intended=launchField.GetValue(preparation);
    launchField.SetValue(preparation,actual);
    try{Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_LAUNCH_TOKEN_SUBSTITUTION_ACCEPTED");}
    finally{launchField.SetValue(preparation,intended);}
    var jobField=preparation.GetType().GetField("ownedJob",Hidden);
    object job=jobField.GetValue(preparation);
    jobField.SetValue(preparation,original);
    try{Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_JOB_SUBSTITUTION_ACCEPTED");}
    finally{jobField.SetValue(preparation,job);}
    var compare=references.GetType().GetField("compare",Hidden);
    object compareOriginal=compare.GetValue(references);
    compare.SetValue(references,new Func<IntPtr,IntPtr,bool>((a,b)=>{throw new EntryPointNotFoundException();}));
    try{Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_UNAVAILABLE_NATIVE_VERIFICATION_ACCEPTED");}
    finally{compare.SetValue(references,compareOriginal);}
    var terminal=preparation.GetType().GetField("terminal",Hidden);
    terminal.SetValue(preparation,true);
    try{Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_TERMINAL_PREPARATION_ACCEPTED");}
    finally{terminal.SetValue(preparation,false);}
    var deadline=preparation.GetType().GetField("deadline",Hidden);
    object originalDeadline=deadline.GetValue(preparation);
    deadline.SetValue(preparation,0L);
    try{Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_EXPIRED_PREPARATION_ACCEPTED");}
    finally{deadline.SetValue(preparation,originalDeadline);}
    Need((bool)Call(manager,"VerifyM8DisposableProvenance",preparation,request,payload,signature,key),"CP03_ORIGINAL_REVALIDATION_FAILED");
   }
  }finally{Need(manager.ReconcileM8Preparation(preparation,5000),"CP03_CLEANUP_FAILED");}
  Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null,"CP03_RECONCILED_PREPARATION_ACCEPTED");
  var final=manager.ReadM8Accounting(preparation,request);
  Need(final.PoolBytes==16384&&final.RetainedEvidenceBytes==16384,"CP03_ACCOUNTING_NOT_CONSERVED");
  Console.WriteLine("Confirmed cleanup pool={0} retained evidence={1}",final.PoolBytes,final.RetainedEvidenceBytes);
  Console.WriteLine("PASS CP-03 original held acquisition and signed substituted-child rejection");
  UncertainCleanup(profile);
 }
 static void UncertainCleanup(byte[] profile){
  var fixture=(Tuple<PhaseAIndependentControl,PhaseAIndependentControl.M8Preparation>)
   typeof(M8ManagerPreparationTests).GetMethod("PrepareLaunchTokenFixture",Static).Invoke(null,new object[]{profile});
  var manager=fixture.Item1;var preparation=fixture.Item2;var request=preparation.Request;
  Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
   manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE"&&
   manager.AcquireM8OfflineSuspendedProcess(preparation,request,null)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&
   manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","CP03_UNCERTAIN_FIXTURE_FAILED");
  var references=preparation.GetType().GetField("liveProvenance",Hidden).GetValue(preparation);
  var close=references.GetType().GetField("closeNative",Hidden);
  object original=close.GetValue(references);
  int failures=0;
  close.SetValue(references,new Func<IntPtr,bool>(handle=>{failures++;return false;}));
  Need(Call(manager,"ReadM8DisposableProvenance",preparation,request)==null&&failures==1,"CP03_AMBIGUOUS_CLOSE_ACCEPTED");
  Need(Diagnostic(manager,preparation,request).Contains("scratch.close=FAIL"),"CP06_UNCERTAIN_CLOSE_UNATTRIBUTED");
  close.SetValue(references,original);
  for(int i=0;i<2;i++){
   Need(!manager.ReconcileM8Preparation(preparation,5000)&&manager.OwnsM8Preparation(preparation,request)&&
    failures==1,"CP03_UNCERTAIN_CLOSE_RETRIED_OR_RELEASED");
   var accounting=manager.ReadM8Accounting(preparation,request);
   Need(accounting.ProcessThreadBytes==65536&&accounting.JobPipeBytes==65536&&accounting.RetainedEvidenceBytes==8192,
    "CP03_UNCERTAIN_REFERENCE_CHARGE_RELEASED");
   Console.WriteLine("Uncertain verification close pool={0} process={1} job-pipes={2} evidence={3}",
    accounting.PoolBytes,accounting.ProcessThreadBytes,accounting.JobPipeBytes,accounting.RetainedEvidenceBytes);
  }
 }
}
