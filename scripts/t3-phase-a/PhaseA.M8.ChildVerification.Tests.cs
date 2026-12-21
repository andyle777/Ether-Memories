using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;

public static class ChildVerificationTests {
 // Test-fixture publication can encounter an external sharing lock after the
 // child's atomic rename. Reads may be reconsidered; authorization is not retried.
 static byte[] ReadPublishedChallenge(string path,long deadline){
  for(;;){
   if(System.Diagnostics.Stopwatch.GetTimestamp()>=deadline-1)throw new TimeoutException("CP05_CHALLENGE_READ_DEADLINE");
   try{
    byte[] bytes=File.ReadAllBytes(path);
    if(bytes.Length!=32)throw new InvalidOperationException("CP05_CHALLENGE_SIZE");
    if(System.Diagnostics.Stopwatch.GetTimestamp()>=deadline-1)throw new TimeoutException("CP05_CHALLENGE_READ_DEADLINE");
    return bytes;
   }catch(IOException error){
    uint hr=unchecked((uint)error.HResult);
    if(hr!=0x80070020U&&hr!=0x80070021U)throw;
    Thread.Sleep(1);
   }
  }
 }
 static void ChallengeReadBoundaries(){
  var scope=M1OfflineScope.Create();string path=Path.Combine(scope.DirectoryPath,"cp05.challenge");File.WriteAllBytes(path,new byte[32]);
  Exception failure=null;byte[] read=null;var started=new ManualResetEvent(false);
  var reader=new Thread(()=>{started.Set();try{read=ReadPublishedChallenge(path,System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency*3);}catch(Exception error){failure=error;}});
  using(var held=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
   reader.Start();Need(started.WaitOne(1000),"CP05_CHALLENGE_READER_START");Thread.Sleep(100);
   Need(read==null&&failure==null,"CP05_SHARING_LOCK_NOT_DEFERRED");
  }
  Need(reader.Join(4000)&&failure==null&&read!=null&&read.Length==32,"CP05_SHARING_READ_NOT_COMPLETED");started.Dispose();
  using(var held=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
   bool expired=false;try{ReadPublishedChallenge(path,System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/20);}catch(TimeoutException){expired=true;}
   Need(expired,"CP05_SHARING_READ_EXTENDED_DEADLINE");
  }
  File.WriteAllBytes(path,new byte[31]);bool malformed=false;
  try{ReadPublishedChallenge(path,System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency);}catch(InvalidOperationException){malformed=true;}
  Need(malformed,"CP05_PARTIAL_CHALLENGE_ACCEPTED");Console.WriteLine("PASS CP-05 sharing-lock deferral, original read deadline and exact challenge length");
 }
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 static readonly System.Collections.Generic.List<object> unresolved=new System.Collections.Generic.List<object>();
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
 static object Call(object owner,string name,params object[] args){
  try{return owner.GetType().GetMethod(name,Hidden).Invoke(owner,args);}catch(TargetInvocationException e){throw e.InnerException;}
 }
 static ReceiptValue Put(ReceiptValue value,string name,ReceiptValue replacement){
  var indices=Enumerable.Range(0,value.Count).ToArray();
  return ReceiptValue.Object(indices.Select(value.Name).ToArray(),indices.Select(i=>value.Name(i)==name?replacement:value.Get(i)).ToArray());
 }
 static byte[] Hex(string s){return Enumerable.Range(0,32).Select(i=>Convert.ToByte(s.Substring(i*2,2),16)).ToArray();}
 static string Digest(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
 static UntrustedAuthorizationHandoff Bind(PhaseAIndependentControl manager,PhaseAIndependentControl.M8Preparation preparation,string imageDigest){
  var request=preparation.Request;
  var native=(ReceiptValue)Call(manager,"ReadM8DisposableAcquisitionEvidence",preparation,request);
  var shape=(ReceiptValue)typeof(AuthorizationHandoffTests).GetMethod("Build",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{(byte)1,(byte)2,(byte)3,'b'});
  var association=shape.Get("association");
  association=Put(association,"experiment",ReceiptValue.String(request.Experiment));
  association=Put(association,"attempt",ReceiptValue.String(request.Attempt));
  association=Put(association,"budgetMs",ReceiptValue.UInt((uint)request.BudgetMs));
  association=Put(association,"workerSha256",ReceiptValue.String(imageDigest));
  association=Put(association,"sourceId",native.Get("sourceId"));association=Put(association,"recordId",native.Get("recordId"));
  byte[] acquisition=Hex(Digest(ReceiptCanonicalJson.Encode(native)));
  association=Put(association,"acquisitionReceiptSha256",ReceiptValue.String(Digest(ReceiptCanonicalJson.Encode(native))));
  byte[] context=OperationProtocolV2.ComputeContextDigest(request.Scenario,association.Get("installation").AsString(),request.Experiment,
   request.Attempt,association.Get("controllerRun").AsString(),(uint)request.BudgetMs,Hex(imageDigest),
   Hex(association.Get("fixtureReceiptSha256").AsString()),acquisition,Convert.FromBase64String(association.Get("nonce").AsString()));
  association=Put(association,"v2ContextDigest",ReceiptValue.String(BitConverter.ToString(context).Replace("-","").ToLowerInvariant()));
  return UntrustedAuthorizationHandoff.FromUntrustedValue(Put(Put(Put(shape,"association",association),"child",native.Get("child")),"clock",
   (ReceiptValue)Call(manager,"ReadM8DisposableAuthorizationClock",preparation,request)));
 }
 public static void Run(byte[] profile,string builtImage,CngKey key,string evidence){
  ChallengeReadBoundaries();
  var cases=new[]{"correct","concurrent","wrong-key","different-child","creation-time","token-id","modified-token","pipe-endpoint",
   "expired","extended","incorrect-context","wrong-request","missing-trust","incomplete","native-unavailable","uncertain-close","fixture-close-uncertain"};
  string imageDigest=Digest(File.ReadAllBytes(builtImage));
  using(var signer=new RSACng(key))
  foreach(var scenario in cases){
   var scope=M1OfflineScope.Create();File.WriteAllBytes(scope.ProfilePath,profile);
   string image=Path.Combine(scope.DirectoryPath,"PhaseA.M8.DisposableVerifier.exe");File.Copy(builtImage,image);
   Need(Digest(File.ReadAllBytes(image))==imageDigest,"CP05_IMAGE_COPY_MISMATCH");
   var manager=new PhaseAIndependentControl(30000);
   var request=new M1Request(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),Scenario.READ_PROTECTED_AUTHORIZED,10000);
   PhaseAIndependentControl.M8Preparation preparation;
   Need(manager.PrepareM8Offline(request,scope,out preparation)=="BOOTSTRAP_PARSED_UNVERIFIED","CP05_PREPARATION");
   bool reportRecorded=false;
   try{
    Need(manager.RetainM8OfflineLaunchToken(preparation,request)=="LAUNCH_TOKEN_RETAINED_DISPOSABLE"&&
     manager.AcquireM8OfflineJobPipes(preparation,request)=="JOB_PIPES_RETAINED_DISPOSABLE","CP05_RESOURCES");
    Need((string)Call(manager,"AcquireM8DisposableVerifier",preparation,request,image)=="SUSPENDED_PROCESS_RETAINED_DISPOSABLE"&&
     manager.AcquireM8OfflineChildToken(preparation,request)=="CHILD_TOKEN_RETAINED_DISPOSABLE","CP05_VERIFIER_ACQUISITION");
    long charged=manager.ReadM8Accounting(preparation,request).PoolBytes;
    var expected=Bind(manager,preparation,imageDigest);
    var references=(long[])Call(manager,"CopyM8DisposableVerifierReferences",preparation,request);
    Need(references!=null&&references.Length==3&&manager.ReadM8Accounting(preparation,request).PoolBytes==charged,"CP05_REFERENCE_ACCOUNTING");
    using(var memory=new MemoryStream())using(var writer=new BinaryWriter(memory)){
     writer.Write(expected.CanonicalBytes.Length);writer.Write(expected.CanonicalBytes);foreach(long handle in references)writer.Write(handle);
     if(scenario!="missing-trust")Call(manager,"HoldM8DisposableVerifierFixture",preparation,request,"cp05.trust",memory.ToArray());
    }
    Call(manager,"HoldM8DisposableVerifierFixture",preparation,request,"cp05.case",Encoding.ASCII.GetBytes(scenario));
    bool writeDenied=false;
    if(scenario!="missing-trust")try{using(var attack=new FileStream(Path.Combine(scope.DirectoryPath,"cp05.trust"),FileMode.Open,FileAccess.Write)){}}
    catch(IOException){writeDenied=true;}
    Need(scenario=="missing-trust"||writeDenied,"CP05_TRUST_SOURCE_NOT_HELD");
    Call(manager,"ResumeM8DisposableVerifier",preparation,request);
    var native=(EtherPhaseAAtomic)preparation.GetType().GetField("suspendedProcess",Hidden).GetValue(preparation);
    if(scenario!="missing-trust"){
     string challengePath=Path.Combine(scope.DirectoryPath,"cp05.challenge");
     Need(SpinWait.SpinUntil(()=>File.Exists(challengePath)&&new FileInfo(challengePath).Length==32,5000),"CP05_CHILD_CHALLENGE");
     long originalDeadline=Int64.Parse(expected.Root.Get("clock").Get("effectiveDeadlineTick").AsString(),System.Globalization.CultureInfo.InvariantCulture);
     var payload=UntrustedAuthorizationHandoff.FromUntrustedValue(Put(expected.Root,"childChallenge",ReceiptValue.String(Convert.ToBase64String(ReadPublishedChallenge(challengePath,originalDeadline)))));
     var publicKey=signer.ExportParameters(false);
     byte[] signature=(byte[])Call(manager,"AuthorizeM8DisposableHandoff",preparation,request,payload,key,publicKey);
     Need(signature!=null,"CP05_ORIGINAL_MANAGER_AUTHORIZATION");
     var changed=payload.Root;var child=changed.Get("child");
     if(scenario=="different-child")changed=Put(changed,"child",Put(child,"pid",ReceiptValue.UInt(child.Get("pid").AsUInt()+1)));
     if(scenario=="creation-time")changed=Put(changed,"child",Put(child,"createdAtUtc",ReceiptValue.String(DateTime.Parse(child.Get("createdAtUtc").AsString()).ToUniversalTime().AddTicks(1).ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'"))));
     if(scenario=="token-id")changed=Put(changed,"child",Put(child,"tokenId",ReceiptValue.String("1111111111111111")));
     if(scenario=="incorrect-context")changed=Put(changed,"association",Put(changed.Get("association"),"claimSha256",ReceiptValue.String(new string('9',64))));
     if(scenario=="extended"){
      var clock=changed.Get("clock");long frequency=Int64.Parse(clock.Get("frequency").AsString());
      clock=Put(clock,"reservationTick",ReceiptValue.String((Int64.Parse(clock.Get("reservationTick").AsString())+frequency).ToString()));
      clock=Put(clock,"effectiveDeadlineTick",ReceiptValue.String((Int64.Parse(clock.Get("effectiveDeadlineTick").AsString())+frequency).ToString()));
      changed=Put(changed,"clock",clock);
     }
     payload=UntrustedAuthorizationHandoff.FromUntrustedValue(changed);
     if(scenario=="wrong-key")using(var wrong=new RSACng(3072))signature=AuthorizationHandoffSignature.SignDisposable(payload,wrong.Key);
     else if(scenario=="different-child"||scenario=="creation-time"||scenario=="token-id"||scenario=="incorrect-context"||scenario=="extended")
      signature=AuthorizationHandoffSignature.SignDisposable(payload,key); // Deliberate valid-signature adversarial fixture, not manager authority.
     byte[] wire=OperationProtocolV2.EncodeRequest(expected.Request);if(scenario=="wrong-request")wire[wire.Length-1]^=1;
     using(var memory=new MemoryStream())using(var writer=new BinaryWriter(memory)){
      writer.Write(payload.CanonicalBytes.Length);writer.Write(payload.CanonicalBytes);writer.Write(signature);writer.Write(wire);
      byte[] bytes=memory.ToArray();if(scenario=="incomplete")bytes=bytes.Take(bytes.Length-1).ToArray();
      Call(manager,"HoldM8DisposableVerifierFixture",preparation,request,"cp05.auth",bytes);
      File.WriteAllText(Path.Combine(scope.DirectoryPath,"cp05.ready"),"fixture published");
     }
    }
    Need(native.Wait(12000)&&native.ExitCode()==0,"CP05_CHILD_COMPLETION_"+scenario);
    string result=File.ReadAllText(Path.Combine(scope.DirectoryPath,"cp05.result"));
    bool success=scenario=="correct"||scenario=="concurrent"||scenario=="fixture-close-uncertain";
    Need(result.Contains("accepted="+success)&&result.Contains("replay=False")&&result.Contains("gates="+(success?1:0))&&
     result.Contains("fixedOperations=0")&&result.Contains("referenceCloseFailures=0"),"CP05_REJECTION_"+scenario+":"+result);
    string reason=success?"CONSUMED:ACCEPTED_DISPOSABLE_BINDING_ONLY":
     scenario=="wrong-key"?"SIGNATURE_REJECTED":
     scenario=="different-child"||scenario=="creation-time"?"CHILD_PROCESS_IDENTITY_MISMATCH":
     scenario=="token-id"||scenario=="modified-token"?"CHILD_PRIMARY_TOKEN_MISMATCH":
     scenario=="pipe-endpoint"?"PIPE_ENDPOINT_IDENTITY_MISMATCH":
     scenario=="expired"?"DEADLINE_EXPIRED_OR_AMBIGUOUS":scenario=="extended"?"DEADLINE_SUBSTITUTED":
     scenario=="incorrect-context"?"EXPECTED_CONTEXT_MISMATCH":scenario=="wrong-request"?"V2_CONTEXT_MISMATCH":
     scenario=="native-unavailable"?"NATIVE_OBJECT_COMPARISON_UNAVAILABLE":scenario=="uncertain-close"?"PRIMARY_TOKEN_CLOSE_UNCERTAIN":
     "MISSING_OR_INCOMPLETE_TRUST_OR_AUTHORIZATION";
    Need(result.Contains(reason),"CP05_WRONG_REJECTION_BOUNDARY_"+scenario+":"+result);
    Call(manager,"RecordM8DisposableChildVerification",preparation,request,Encoding.ASCII.GetBytes(result));
    reportRecorded=true;
    Need(!preparation.ProductionAuthorityVerified&&!preparation.SetupPermitIssued,"CP05_PRODUCTION_PROMOTION");
    Console.WriteLine(scenario+": "+result+"; livePool="+charged);
    File.WriteAllText(Path.Combine(evidence,scenario+".txt"),result+"; scope="+scope.DirectoryPath+"; livePool="+charged+
     "; expectedClock="+Encoding.ASCII.GetString(ReceiptCanonicalJson.Encode(expected.Root.Get("clock"))));
   }finally{
    if(scenario=="fixture-close-uncertain"&&reportRecorded){
     int attempts=0;
     preparation.GetType().GetField("closeVerifierFixtureNative",Hidden).SetValue(preparation,new Func<IntPtr,bool>(handle=>{
      attempts++;return attempts==1?false:CloseHandle(handle);
     }));
     Need(!manager.ReconcileM8Preparation(preparation,5000),"CP05_UNCERTAIN_FIXTURE_RELEASED");
     long held=manager.ReadM8Accounting(preparation,request).PoolBytes;int firstAttempts=attempts;
     Need(!manager.ReconcileM8Preparation(preparation,5000)&&attempts==firstAttempts&&held==manager.ReadM8Accounting(preparation,request).PoolBytes&&
      manager.ReadM8Accounting(preparation,request).ProcessThreadBytes==65536,"CP05_UNCERTAIN_FIXTURE_RETRIED_OR_UNCHARGED");
     unresolved.Add(manager);Console.WriteLine("Uncertain fixture closure retainedPool="+held+" closeCalls="+attempts+" repeatedCalls="+attempts);
    }else{
    Need(manager.ReconcileM8Preparation(preparation,5000),"CP05_RECONCILIATION_"+scenario);
    long retained=manager.ReadM8Accounting(preparation,request).PoolBytes;
    Need(retained==16384&&!manager.ReconcileM8Preparation(preparation,5000)&&manager.ReadM8Accounting(preparation,request).PoolBytes==retained,"CP05_REPEATED_RELEASE");
    var recorded=(byte[])Call(manager,"ReadM8DisposableChildVerification",preparation,request);
    if(reportRecorded)Need(recorded!=null&&recorded.Length<=1024,"CP05_OUTCOME_RETENTION");
    Console.WriteLine("Reconciled "+scenario+"; retainedEvidence="+retained);
    }
   }
  }
  Console.WriteLine("PASS CP-05 separate child, independent pinned key, native process/token/endpoints, original deadline and one-shot rejection");
 }
}
