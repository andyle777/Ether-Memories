using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16C3B;

public sealed partial class PhaseAIndependentControl {
 internal sealed partial class M8Preparation {
  AcquisitionReferences liveProvenance;
  PhaseAEvidenceCoordinator.Reservation provenanceReservation;
  readonly string provenanceSource=Guid.NewGuid().ToString("N");
  readonly string provenanceRecord=Guid.NewGuid().ToString("N");
  string nativeEvidence;
  bool provenanceRegistered;
  // Bounded observations share the existing native-stage/evidence envelope.
  // They never participate in eligibility or native close-attempt state.
  readonly ProvenanceTrace provenanceTrace=new ProvenanceTrace();
  internal void BeginProvenanceRead(string kind){
   provenanceTrace.Begin(kind+(ExecutionObservation==null?".initialSuspended":ExecutionObservation.BootstrapSuspended?".bootstrapSuspended":".bootstrapPending"));
   // Context facts are not rejecting predicates. Only the existing checks
   // below may attribute a rejection, in their original evaluation order.
   provenanceTrace.NativeOutcome("observed.nonterminal",!terminal,null);
   provenanceTrace.NativeOutcome("observed.deadlineCurrent",clock!=null&&clock.ElapsedTicks<deadline,null);
   provenanceTrace.NativeOutcome("observed.processReserved",suspendedProcessReservation!=null&&!suspendedProcessReservation.Closed,null);
  }
  internal bool ProvenanceCheck(string name,bool ok){return provenanceTrace.Check(name,ok);}
  internal void ProvenanceException(Exception error){provenanceTrace.Exception(error);}
  internal string ProvenanceDiagnostic(){return provenanceTrace.Snapshot();}
  internal sealed class ProvenanceTrace {
   readonly System.Collections.Generic.Queue<string> steps=new System.Collections.Generic.Queue<string>();
   string stage="not-read",kind="not-read",firstFailure="NONE",failure="NONE";uint reads;
   internal void Begin(string value){kind=value;if(reads<UInt32.MaxValue)reads++;steps.Clear();failure="NONE";At(value);}
   internal void At(string value){stage=value;}
   internal void NativeOutcome(string name,bool ok,int? error){Record(name+"="+(ok?"TRUE":"FALSE")+(error.HasValue?";win32="+error.Value.ToString(CultureInfo.InvariantCulture):""));}
   internal bool Check(string name,bool ok,int? error=null){
    At(name);Record(name+"="+(ok?"PASS":"FAIL")+(error.HasValue?";win32="+error.Value.ToString(CultureInfo.InvariantCulture):""));
    if(!ok)Reject(name+"=FAIL"+(error.HasValue?";win32="+error.Value.ToString(CultureInfo.InvariantCulture):""));return ok;
   }
   void Record(string value){if(steps.Count==24)steps.Dequeue();steps.Enqueue(value);}
   void Reject(string value){if(failure=="NONE")failure=value;if(firstFailure=="NONE")firstFailure=value;}
   internal void Exception(Exception error){
    // A finally block can change stage while propagating a failure already
    // attributed at its native boundary. Never relabel it as cleanup failure.
    if(failure!="NONE")return;
    // Exception messages may contain arbitrary inputs; never retain them.
    string kind=error is EntryPointNotFoundException?"EntryPointNotFound":error is DllNotFoundException?"DllNotFound":error is InvalidOperationException?"InvalidOperation":"Other";
    string value=stage+"=UNAVAILABLE;exception="+kind;Record(value);Reject(value);
   }
   internal string Snapshot(){return "read="+reads+" kind="+kind+" first="+firstFailure+" rejected="+failure+" steps="+String.Join(",",steps.ToArray());}
  }

  void RegisterDisposableProvenance(){
   if(!owner.m5Coordinator.RegisterLaunch(Request.Experiment,Request.Attempt,Request.Scenario.ToString(),
      "DISPOSABLE_NATIVE_ACQUISITION",owner,suspendedProcess))
    throw new InvalidOperationException("PROVENANCE_REGISTRATION_UNAVAILABLE");
   provenanceRegistered=true;
   provenanceReservation=owner.m5Coordinator.ReserveEvidence(Request.Experiment,Request.Attempt,owner,suspendedProcess);
   if(provenanceReservation==null||!owner.m5Coordinator.BindOriginalSource(provenanceReservation,owner,suspendedProcess,liveProvenance))
    throw new InvalidOperationException("PROVENANCE_RESERVATION_UNAVAILABLE");
  }
  void AbortPendingProvenance(){
   if(provenanceReservation!=null&&owner.m5Coordinator.IsPending(provenanceReservation))
    owner.m5Coordinator.AbortEvidence(provenanceReservation);
   if(provenanceReservation==null&&provenanceRegistered)
    owner.m5Coordinator.CloseBinding(Request.Experiment,Request.Attempt,owner,suspendedProcess);
  }
  internal ReceiptValue ReadDisposableAcquisitionEvidence(){
   ReceiptValue child=ReadDisposableProvenance();
   if(child==null||!provenanceTrace.Check("m5.reservation",provenanceReservation!=null))return null;
   provenanceTrace.At("m5.record");
   var record=ReceiptValue.Object(new[]{"schema","experiment","attempt","scenario","sourceId","recordId","child","nativeBindingsObserved"},
    ReceiptValue.String("phasea.m8.disposable-native-acquisition.v1"),ReceiptValue.String(Request.Experiment),
    ReceiptValue.String(Request.Attempt),ReceiptValue.String(Request.Scenario.ToString()),ReceiptValue.String(provenanceSource),
    ReceiptValue.String(provenanceRecord),child,ReceiptValue.Bool(true));
   provenanceTrace.At("m5.canonical");string current=Encoding.UTF8.GetString(ReceiptCanonicalJson.Encode(record));
   if(nativeEvidence==null){
    provenanceTrace.At("m5.publish");
    if(!provenanceTrace.Check("m5.publish",owner.m5Coordinator.PublishOriginalEvidence(provenanceReservation,Request.Experiment,Request.Attempt,
       owner,suspendedProcess,liveProvenance,current)))return null;
    nativeEvidence=current;
   }
   provenanceTrace.At("m5.snapshot");
   if(!provenanceTrace.Check("m5.snapshot",current==nativeEvidence))return null;
   provenanceTrace.At("m5.readback");
   return provenanceTrace.Check("m5.readback",owner.m5Coordinator.ReadOriginalEvidence(provenanceReservation,owner,suspendedProcess,liveProvenance)==nativeEvidence)?record:null;
  }

  internal ReceiptValue ReadDisposableProvenance(){
   lock(resourceGate){
    provenanceTrace.At("current.before");RequireCurrent(provenanceTrace);provenanceTrace.Check("current.before",true);
    if(!provenanceTrace.Check("offline.registered",offline!=null&&offline.Registered)||!AcquisitionTokensCurrent(provenanceTrace)||
       !provenanceTrace.Check("references.present",liveProvenance!=null))return null;
    provenanceTrace.At("bootstrap.revalidate");
    if(!provenanceTrace.Check("bootstrap.revalidate",bootstrap.Revalidate(provenanceTrace)))return null;
    ReceiptValue child=null;
    liveProvenance.Diagnostic=provenanceTrace;
    provenanceTrace.At("original.handles.borrow");
    suspendedProcess.UseOriginalAcquisitionHandles((process,thread)=>{
     child=liveProvenance.Observe(process,thread,launchToken.DangerousGetHandle(),
      childPrimaryToken.DangerousGetHandle(),ownedJob);
    });
    provenanceTrace.At("current.after");RequireCurrent(provenanceTrace);provenanceTrace.Check("current.after",true);
    return child;
   }
  }

  // References belong to the existing process-stage reservation. Each slot
  // records a native close attempt before it can be reconsidered by cleanup.
  sealed class AcquisitionReferences {
   [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
   [DllImport("kernel32.dll",SetLastError=true)]static extern bool DuplicateHandle(IntPtr sourceProcess,IntPtr source,
    IntPtr targetProcess,out IntPtr target,uint access,bool inherit,uint options);
   [DllImport("kernelbase.dll")]static extern bool CompareObjectHandles(IntPtr first,IntPtr second);
   [DllImport("kernel32.dll",SetLastError=true)]static extern bool CloseHandle(IntPtr handle);
   [DllImport("kernel32.dll",SetLastError=true)]static extern uint GetProcessId(IntPtr process);
   [DllImport("kernel32.dll",SetLastError=true)]static extern uint GetProcessIdOfThread(IntPtr thread);
   [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetProcessTimes(IntPtr process,out long created,
    out long exited,out long kernel,out long user);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
   [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(IntPtr token,int kind,IntPtr buffer,int size,out int needed);
   // launch, Job, three selected endpoints, process, thread, child token, scratch.
   readonly IntPtr[] handles=new IntPtr[9];
   readonly string[] close=new string[9];
   IntPtr[] selected;
   uint pid;
   long created;
   bool ready;
   readonly Func<IntPtr,bool> closeNative=CloseHandle;
   readonly Func<IntPtr,IntPtr,bool> compare=CompareObjectHandles;
   int? closeError;
   internal bool Closed {get;private set;}
   internal string Failure {get;private set;}
   internal ProvenanceTrace Diagnostic;
   void At(string stage){if(Diagnostic!=null)Diagnostic.At(stage);}
   void Check(string stage,bool ok,int? error=null){if(Diagnostic!=null)Diagnostic.Check(stage,ok,error);Need(ok);}
   void Compare(string stage,IntPtr a,IntPtr b){
    At(stage);bool ok;
    try{ok=compare(a,b);}catch(Exception error){if(Diagnostic!=null)Diagnostic.Exception(error);throw;}
    Check(stage,ok);
   }
   static void Need(bool ok){if(!ok)throw new InvalidOperationException("NATIVE_PROVENANCE_UNVERIFIED");}
   void Copy(int slot,IntPtr fromProcess,IntPtr original,string stage="capture.duplicate"){
    Check(stage+".slot",handles[slot]==IntPtr.Zero&&close[slot]==null);
    At(stage);bool ok=DuplicateHandle(fromProcess,original,GetCurrentProcess(),out handles[slot],0,false,2);
    int? error=ok?(int?)null:Marshal.GetLastWin32Error();Check(stage,ok,error);
   }
   internal void CaptureInputs(IntPtr launch,IntPtr job,IntPtr[] endpoints){
    Copy(0,GetCurrentProcess(),launch);
    Copy(1,GetCurrentProcess(),job);
    if(endpoints==null)return;
    selected=(IntPtr[])endpoints.Clone();
    for(int i=0;i<3;i++)Copy(2+i,GetCurrentProcess(),selected[i]);
   }
   internal void CaptureProcess(IntPtr process,IntPtr thread){
    Copy(5,GetCurrentProcess(),process);
    Copy(6,GetCurrentProcess(),thread);
    long exit,kernel,user;
    pid=GetProcessId(process);
    Need(pid!=0&&GetProcessIdOfThread(thread)==pid&&GetProcessTimes(process,out created,out exit,out kernel,out user));
   }
   internal void CaptureChildToken(IntPtr token){Copy(7,GetCurrentProcess(),token);ready=true;}
   internal IntPtr EndpointReference(int index){
    if(!ready||Closed||index<0||index>2||handles[index+2]==IntPtr.Zero||close[index+2]!=null)
     throw new InvalidOperationException("ORIGINAL_ENDPOINT_REFERENCE_UNAVAILABLE");
    return handles[index+2];
   }
   bool CloseSlot(int slot){
    if(close[slot]!=null)return close[slot]=="CLOSED";
    if(handles[slot]==IntPtr.Zero)return true;
    close[slot]="CLOSE_UNVERIFIED";
    try{
     if(!closeNative(handles[slot])){closeError=Marshal.GetLastWin32Error();Failure="CLOSE_FAILED_"+closeError;return false;}
     handles[slot]=IntPtr.Zero;
     close[slot]="CLOSED";
     return true;
    }catch{Failure="CLOSE_UNVERIFIED";return false;}
   }
   void ReleaseScratch(){
    bool closed=CloseSlot(8);if(Diagnostic!=null)Diagnostic.Check("scratch.close",closed,closed?null:closeError);
    if(!closed)throw new InvalidOperationException("PROVENANCE_CLOSE_UNVERIFIED");
    close[8]=null; // Confirmed closure frees this bounded verification slot.
   }
   internal ReceiptValue Observe(IntPtr process,IntPtr thread,IntPtr launch,IntPtr child,IntPtr job){
    Check("references.ready",ready);Check("references.notClosed",!Closed);Check("endpoints.present",selected!=null);
    Check("references.closeCertain",Failure==null);Check("scratch.empty",handles[8]==IntPtr.Zero);
    Compare("object.process",process,handles[5]);Compare("object.thread",thread,handles[6]);
    Compare("object.launchToken",launch,handles[0]);Compare("object.childToken",child,handles[7]);Compare("object.job",job,handles[1]);
    long birth,exit,kernel,user;
    At("process.pid");uint observed=GetProcessId(process);int? error=observed==0?(int?)Marshal.GetLastWin32Error():null;Check("process.pid",observed==pid,error);
    At("thread.pid");observed=GetProcessIdOfThread(thread);error=observed==0?(int?)Marshal.GetLastWin32Error():null;Check("thread.pid",observed==pid,error);
    At("process.times");bool ok=GetProcessTimes(process,out birth,out exit,out kernel,out user);error=ok?(int?)null:Marshal.GetLastWin32Error();Check("process.times",ok,error);Check("process.creation",birth==created);
    for(int i=0;i<3;i++){
     try{Copy(8,process,selected[i],"endpoint"+i+".duplicate");Compare("endpoint"+i+".object",handles[8],handles[2+i]);}
     catch(Exception failure){if(Diagnostic!=null)Diagnostic.Exception(failure);throw;}
     finally{ReleaseScratch();}
    }
    try{
     At("childToken.open");ok=OpenProcessToken(process,8,out handles[8]);error=ok?(int?)null:Marshal.GetLastWin32Error();Check("childToken.open",ok,error);
     Compare("childToken.originalObject",handles[8],handles[7]);
    }catch(Exception failure){if(Diagnostic!=null)Diagnostic.Exception(failure);throw;}
    finally{ReleaseScratch();}
    // SID is read from the same retained token object, without a PID lookup.
    string sid=ReadSid(child);
    byte[] stats;
    using(var borrowed=new Microsoft.Win32.SafeHandles.SafeFileHandle(child,false))
     {At("childToken.statistics");stats=BootstrapObjects.TokenStatistics(borrowed,Diagnostic,"childToken.statistics");}
    return ReceiptValue.Object(new[]{"pid","createdAtUtc","sid","tokenId","authenticationId","modifiedId"},
     ReceiptValue.UInt(pid),ReceiptValue.String(DateTime.FromFileTimeUtc(created).ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",CultureInfo.InvariantCulture)),
     ReceiptValue.String(sid),ReceiptValue.String(BitConverter.ToUInt64(stats,0).ToString("x16")),
     ReceiptValue.String(BitConverter.ToUInt64(stats,8).ToString("x16")),ReceiptValue.String(BitConverter.ToUInt64(stats,48).ToString("x16")));
   }
   string ReadSid(IntPtr token){
    var buffer=new byte[512];
    var pinned=GCHandle.Alloc(buffer,GCHandleType.Pinned);
    try{
     int needed;
     At("childToken.sid.query");bool ok=GetTokenInformation(token,1,pinned.AddrOfPinnedObject(),buffer.Length,out needed);int? error=ok?(int?)null:Marshal.GetLastWin32Error();
     Check("childToken.sid.query",ok,error);Check("childToken.sid.bound",needed>=IntPtr.Size&&needed<=buffer.Length);
     return new SecurityIdentifier(Marshal.ReadIntPtr(pinned.AddrOfPinnedObject())).Value;
    }finally{pinned.Free();}
   }
   internal bool Close(Stopwatch watch,int milliseconds){
    if(Closed)return true;
    bool confirmed=true;
    for(int i=0;i<handles.Length;i++){
     if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
     if(!CloseSlot(i))confirmed=false;
    }
    Closed=confirmed;
    return confirmed;
   }
  }
 }

 internal ReceiptValue ReadM8DisposableProvenance(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!BeginM8ProvenanceRead(preparation,request,"provenance"))return null;
   try{return preparation.ReadDisposableProvenance();}catch(Exception error){preparation.ProvenanceException(error);return null;}
  }
 }
 internal ReceiptValue ReadM8DisposableAcquisitionEvidence(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!BeginM8ProvenanceRead(preparation,request,"acquisitionEvidence"))return null;
   try{return preparation.ReadDisposableAcquisitionEvidence();}catch(Exception error){preparation.ProvenanceException(error);return null;}
  }
 }
 bool BeginM8ProvenanceRead(M8Preparation preparation,M1Request request,string kind){
  // Foreign callers cannot mutate or read the original owner's diagnostics.
  if(preparation==null||request==null||!preparation.Original(this,request,m8Session)||
     (!m8Preparations.Contains(preparation)&&!m8EvidenceOwners.Contains(preparation)))return false;
  preparation.BeginProvenanceRead(kind);
  return preparation.ProvenanceCheck("manager.active",OwnsM8Preparation(preparation,request))&&
   preparation.ProvenanceCheck("reconciliation.idle",!m8Closing.Contains(preparation))&&
   preparation.ProvenanceCheck("acquisition.idle",!preparation.NativeAcquisitionInProgress);
 }
 internal string ReadM8ProvenanceDiagnostic(M8Preparation preparation,M1Request request){
  lock(gate){
   if(preparation==null||request==null||!preparation.Original(this,request,m8Session)||
      (!m8Preparations.Contains(preparation)&&!m8EvidenceOwners.Contains(preparation)))return null;
   var accounting=preparation.ReadAccounting();
   return preparation.ProvenanceDiagnostic()+" poolLogical="+accounting.PoolBytes+" processLogical="+accounting.ProcessThreadBytes+
    " evidenceLogical="+accounting.RetainedEvidenceBytes+" reconciliationReserved="+m8Closing.Contains(preparation);
  }
 }
 // This composes the disposable signature check with current native custody.
 // Authority/claim/setup/F01/F02 production eligibility still requires its
 // original verified sources. The parsed fields cannot supply those sources.
 internal bool VerifyM8DisposableProvenance(M8Preparation preparation,M1Request request,
  UntrustedAuthorizationHandoff handoff,byte[] signature,RSAParameters expectedKey){
  lock(gate){
   if(!MatchesM8DisposableProvenance(preparation,request,handoff))return false;
   try{
    return AuthorizationHandoffSignature.VerifyUntrusted(handoff,signature,expectedKey)&&
     MatchesM8DisposableProvenance(preparation,request,handoff);
   }catch{return false;}
  }
 }
 internal byte[] SignM8DisposableProvenance(M8Preparation preparation,M1Request request,
  UntrustedAuthorizationHandoff handoff,CngKey disposableKey){
  if(disposableKey==null||!disposableKey.IsEphemeral)throw new InvalidOperationException("DISPOSABLE_KEY_REQUIRED");
  RSAParameters publicKey;
  using(var signer=new RSACng(disposableKey))publicKey=signer.ExportParameters(false);
  byte[] signature=AuthorizeM8DisposableHandoff(preparation,request,handoff,disposableKey,publicKey);
  if(signature==null)throw new InvalidOperationException("ORIGINAL_NATIVE_PROVENANCE_UNVERIFIED");
  return signature;
 }
 bool MatchesM8DisposableProvenance(M8Preparation preparation,M1Request request,UntrustedAuthorizationHandoff handoff){
  lock(gate){
   ReceiptValue evidence=ReadM8DisposableAcquisitionEvidence(preparation,request);
   if(evidence==null||handoff==null||!MatchesM8ExecutionAssociation(preparation,handoff))return false;
   try{
    var association=handoff.Root.Get("association");
    byte[] digest;
    using(var sha=SHA256.Create())digest=sha.ComputeHash(ReceiptCanonicalJson.Encode(evidence));
    if(association.Get("experiment").AsString()!=request.Experiment||association.Get("attempt").AsString()!=request.Attempt||
       association.Get("scenario").AsString()!=request.Scenario.ToString()||
       association.Get("sourceId").AsString()!=evidence.Get("sourceId").AsString()||
       association.Get("recordId").AsString()!=evidence.Get("recordId").AsString()||
       association.Get("acquisitionReceiptSha256").AsString()!=BitConverter.ToString(digest).Replace("-","").ToLowerInvariant())return false;
    byte[] native=ReceiptCanonicalJson.Encode(evidence.Get("child"));
    byte[] supplied=ReceiptCanonicalJson.Encode(handoff.Root.Get("child"));
    if(!System.Linq.Enumerable.SequenceEqual(native,supplied))return false;
    return true;
   }catch{return false;}
  }
 }
}
