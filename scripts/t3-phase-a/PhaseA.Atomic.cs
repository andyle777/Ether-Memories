using System;
using System.Text;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.IO;
using System.Threading;
using System.Collections.Generic;
using Microsoft.Win32.SafeHandles;
internal interface IPhaseAPipeOperations {
  void CreatePair(out IntPtr read,out IntPtr write);
  void MakePrivate(IntPtr handle);
  bool Close(IntPtr handle);
  Stream OpenRequest(IntPtr handle);
}
internal interface IPhaseAFixedAcquisitionContext {
  void RequireOriginalOwner();
  IPhaseAFixedProcess CreateSuspended(IntPtr[] childHandles);
}
internal interface IPhaseAFixedDisposableAcquisitionContext : IPhaseAFixedAcquisitionContext {
  IntPtr[] GetDisposableChildHandles();
  IPhaseAFixedProcess CreateDisposableSuspended(IntPtr[] childHandles);
  bool ReconcileDisposable(System.Diagnostics.Stopwatch clock,int milliseconds);
}
internal interface IPhaseADisposableOperationAuthorization {
  bool ValidateOriginalAcquisition(EtherPhaseAAtomic process);
}

// The adapter borrows the manager's acquisition context. It cannot establish
// a second process or job owner.
internal sealed class PhaseAAtomicFixedProcessOperations : IPhaseAFixedProcessOperations {
  readonly PhaseAEtlPipes.NativeOperations pipes = new PhaseAEtlPipes.NativeOperations();
  readonly IPhaseAFixedAcquisitionContext acquisition;
  readonly IPhaseAFixedDisposableAcquisitionContext disposable;
  internal PhaseAAtomicFixedProcessOperations(IPhaseAFixedAcquisitionContext acquisition) {
    if(acquisition!=null)acquisition.RequireOriginalOwner();
    PhaseAFixedAdmission.RequireAuthoritativeClaim();
    if(acquisition==null)throw new ArgumentNullException("acquisition");
    this.acquisition=acquisition;
  }
  private PhaseAAtomicFixedProcessOperations(IPhaseAFixedDisposableAcquisitionContext disposable) {
    disposable.GetDisposableChildHandles();
    this.disposable=disposable;
    acquisition=disposable;
  }
  internal static PhaseAAtomicFixedProcessOperations BindDisposable(IPhaseAFixedDisposableAcquisitionContext owner) {
    return new PhaseAAtomicFixedProcessOperations(owner);
  }
  internal bool IsDisposable{get{return disposable!=null;}}
  internal IntPtr[] GetDisposableChildHandles(){return disposable.GetDisposableChildHandles();}
  internal bool ReconcileDisposable(System.Diagnostics.Stopwatch clock,int milliseconds){return disposable.ReconcileDisposable(clock,milliseconds);}
  void RequireTransportPipeAccess(){if(IsDisposable)throw new InvalidOperationException("M8_MANAGER_PIPE_OWNER_REQUIRED");}
  public void CreatePair(out IntPtr read,out IntPtr write){RequireTransportPipeAccess();pipes.CreatePair(out read,out write);}
  public void MakePrivate(IntPtr handle){RequireTransportPipeAccess();pipes.MakePrivate(handle);}
  public bool Close(IntPtr handle){RequireTransportPipeAccess();return pipes.Close(handle);}
  public Stream OpenRequest(IntPtr handle){RequireTransportPipeAccess();return pipes.OpenRequest(handle);}
  public Stream OpenRead(IntPtr handle){RequireTransportPipeAccess();return new FileStream(new SafeFileHandle(handle,true),FileAccess.Read,4096,false);}
  public IPhaseAFixedProcess CreateSuspended(IntPtr[] handles){
    acquisition.RequireOriginalOwner();
    if(IsDisposable)return disposable.CreateDisposableSuspended(handles);
    PhaseAFixedAdmission.RequireAuthoritativeClaim();
    return acquisition.CreateSuspended(handles);
  }
}
public sealed class PhaseAEtlPipes : IDisposable {
  [StructLayout(LayoutKind.Sequential)] struct SecurityAttributes { public int length; public IntPtr descriptor; public int inherit; }
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool CreatePipe(out IntPtr read,out IntPtr write,ref SecurityAttributes attributes,uint size);
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool SetHandleInformation(IntPtr handle,uint mask,uint flags);
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool CloseHandle(IntPtr handle);
  IntPtr stdoutRead,stdoutWrite,stderrRead,stderrWrite,requestRead,requestWrite;
  readonly IPhaseAPipeOperations operations;
  readonly object requestGate=new object();
  readonly Dictionary<string,string> endpointStates=new Dictionary<string,string>();
  readonly HashSet<IntPtr> closeAttempted=new HashSet<IntPtr>();
  readonly bool requestEnabled;
  readonly bool checkedEndpointOwnership;
  readonly object originalAcquisitionOwner;
  PhaseARequestWriter requestWriter;
  Stream requestEndpoint;
  bool requestOpenUnconfirmed,requestCloseUncertain;
  string initializationStatus="INITIALIZING";
  bool cleanupFailed;
  Stream stdoutStream,stderrStream;
  readonly MemoryStream stdout=new MemoryStream(),stderr=new MemoryStream();
  readonly int stdoutLimit,stderrLimit;
  Thread stdoutThread,stderrThread;
  static readonly byte[] readyMarker=Encoding.ASCII.GetBytes("PHASEA_READY\n");
  byte[] operationPrefix;
  ManualResetEvent startupAcknowledged;
  long startupAcknowledgedAt;
  long operationEnteredAt;
  volatile bool overflow,readFailed;
  bool writersClosed,disposed,initializationAttempted,closingOwned;
  public IntPtr StdoutWrite {get{return stdoutWrite;}}
  public IntPtr StderrWrite {get{return stderrWrite;}}
  public bool Overflow {get{return overflow;}}
  public bool ReadFailed {get{return readFailed;}}
  public string InitializationStatus {get{return initializationStatus;}}
  static void Require(bool ok){if(!ok)throw new Win32Exception(Marshal.GetLastWin32Error());}
  internal sealed class NativeOperations : IPhaseAPipeOperations {
    public void CreatePair(out IntPtr read,out IntPtr write){var sa=new SecurityAttributes{length=Marshal.SizeOf(typeof(SecurityAttributes)),inherit=1};Require(CreatePipe(out read,out write,ref sa,0));}
    public void MakePrivate(IntPtr h){Require(SetHandleInformation(h,1,0));}
    public bool Close(IntPtr h){return CloseHandle(h);}
    public Stream OpenRequest(IntPtr h){return new FileStream(new SafeFileHandle(h,false),FileAccess.Write,1,false);}
  }
  public PhaseAEtlPipes(int maxOut,int maxErr) : this(maxOut,maxErr,false,new NativeOperations()) {
    if(initializationStatus!="READY") {
      try { Dispose(); } catch { }
      var error=new InvalidOperationException("PIPE_INITIALIZATION_FAILED");error.Data["PipeOwner"]=this;throw error;
    }
  }
  public static PhaseAEtlPipes CreateWithRequest(int maxOut,int maxErr){return CreateWithRequest(maxOut,maxErr,new NativeOperations());}
  internal static PhaseAEtlPipes CreateWithRequest(int maxOut,int maxErr,IPhaseAPipeOperations backend){PhaseAFixedAdmission.RequireAuthoritativeClaim();return new PhaseAEtlPipes(maxOut,maxErr,true,backend);}
  internal static PhaseAEtlPipes CreateWithRequest(int maxOut,int maxErr,IPhaseAPipeOperations backend,PhaseASyntheticAdmissionStore.Permit permit,object manager,PhaseAFixedTransportWorker worker,PhaseAWorkerRequest request){
    if(!PhaseASyntheticAdmissionStore.AuthorizeFactory(permit,manager,worker,request))throw new InvalidOperationException("ADMISSION_PERMIT_INVALID");
    var pipe=new PhaseAEtlPipes(maxOut,maxErr,true,backend);
    if(!PhaseASyntheticAdmissionStore.BindPipe(permit,pipe))throw new InvalidOperationException("ADMISSION_PERMIT_INVALID");
    return pipe;
  }
  internal PhaseAEtlPipes(int maxOut,int maxErr,bool request,IPhaseAPipeOperations backend) : this(maxOut,maxErr,request,backend,false) {}
  internal PhaseAEtlPipes(int maxOut,int maxErr,bool request,IPhaseAPipeOperations backend,bool deferInitialization,bool checkedEndpointOwnership=false,object originalOwner=null) {
    if(maxOut<1 || maxErr<1)throw new ArgumentOutOfRangeException();
    if(backend==null)throw new ArgumentNullException("backend");
    stdoutLimit=maxOut;stderrLimit=maxErr;requestEnabled=request;operations=backend;this.checkedEndpointOwnership=checkedEndpointOwnership;originalAcquisitionOwner=originalOwner;
    if(!deferInitialization)InitializeOwnedEndpoints();
  }
  internal void InitializeOwnedEndpoints() {
    lock(requestGate){
    if(disposed||initializationAttempted)throw new InvalidOperationException("PIPE_INITIALIZATION_ALREADY_ATTEMPTED");
    initializationAttempted=true;
    try {
      operations.CreatePair(out stdoutRead,out stdoutWrite);operations.MakePrivate(stdoutRead);
      operations.CreatePair(out stderrRead,out stderrWrite);operations.MakePrivate(stderrRead);
      if(requestEnabled){operations.CreatePair(out requestRead,out requestWrite);operations.MakePrivate(requestWrite);}
      var handles=new HashSet<IntPtr>();
      foreach(IntPtr h in requestEnabled?new IntPtr[]{stdoutRead,stdoutWrite,stderrRead,stderrWrite,requestRead,requestWrite}:new IntPtr[]{stdoutRead,stdoutWrite,stderrRead,stderrWrite})
        if(h==IntPtr.Zero || !handles.Add(h))throw new InvalidOperationException("PIPE_INVALID_HANDLES");
      initializationStatus="READY";
    } catch {initializationStatus="INITIALIZATION_FAILED";}
    }
  }
  public IntPtr[] ChildHandles(){
    lock(requestGate){
    if(initializationStatus!="READY" || disposed || writersClosed)throw new InvalidOperationException("PIPE_NOT_READY");
    return requestEnabled?new IntPtr[]{stdoutWrite,stderrWrite,requestRead}:new IntPtr[]{stdoutWrite,stderrWrite};
    }
  }
  public string EndpointStatus(string name){
    lock(requestGate){
      string state;if(endpointStates.TryGetValue(name,out state))return state;
      switch(name){
        case "stdoutRead":return stdoutRead!=IntPtr.Zero?"OWNED":(stdoutStream!=null?"MANAGED_STREAM":"NOT_ACQUIRED");
        case "stdoutWrite":return stdoutWrite!=IntPtr.Zero?"OWNED":"NOT_ACQUIRED";
        case "stderrRead":return stderrRead!=IntPtr.Zero?"OWNED":(stderrStream!=null?"MANAGED_STREAM":"NOT_ACQUIRED");
        case "stderrWrite":return stderrWrite!=IntPtr.Zero?"OWNED":"NOT_ACQUIRED";
        case "requestRead":return requestRead!=IntPtr.Zero?"OWNED":"NOT_ACQUIRED";
        case "requestWrite":return requestWrite!=IntPtr.Zero?"OWNED":"NOT_ACQUIRED";
        default:throw new ArgumentException("PIPE_ROLE_INVALID");
      }
    }
  }
  bool CloseEndpoint(ref IntPtr handle,string name){
    if(handle==IntPtr.Zero)return true;
    IntPtr owned=handle;handle=IntPtr.Zero;bool ok=false;
    if(!closeAttempted.Add(owned)){endpointStates[name]="FAILED_UNKNOWN";cleanupFailed=true;return false;}
    try {ok=operations.Close(owned);} catch {ok=false;}
    endpointStates[name]=ok?"CLOSED":"FAILED_UNKNOWN";if(!ok)cleanupFailed=true;return ok;
  }
  public void StartRequest(byte[] frame){
    PhaseAFixedAdmission.RequireAuthoritativeClaim();
  }
  internal void StartRequest(byte[] frame,PhaseASyntheticAdmissionStore.Permit permit){
    StartRequestCore(frame,permit,null);
  }
  internal bool StartProcessRequest(byte[] frame,PhaseASyntheticAdmissionStore.Permit permit,Func<bool> beforeDeadline){
    return StartRequestCore(frame,permit,beforeDeadline);
  }
  bool StartRequestCore(byte[] frame,PhaseASyntheticAdmissionStore.Permit permit,Func<bool> beforeDeadline){
    lock(requestGate){
      if(!PhaseASyntheticAdmissionStore.AuthorizeWriter(permit,this,frame))throw new InvalidOperationException("ADMISSION_PERMIT_INVALID");
      if(!requestEnabled || initializationStatus!="READY" || requestWrite==IntPtr.Zero || requestWriter!=null || requestOpenUnconfirmed || disposed || closingOwned)throw new InvalidOperationException("PIPE_REQUEST_UNAVAILABLE");
      PhaseATransportProtocol.DecodeRequest(frame);
      requestOpenUnconfirmed=true;
      requestEndpoint=operations.OpenRequest(requestWrite);
      if(beforeDeadline!=null && !beforeDeadline()){
        requestOpenUnconfirmed=false;
        return false;
      }
      requestWriter=new PhaseARequestWriter(requestEndpoint,frame,beforeDeadline);requestWriter.Start();
      requestOpenUnconfirmed=false;
      return true;
    }
  }
  public string WaitRequest(int ms){PhaseARequestWriter writer;lock(requestGate){writer=requestWriter;}if(writer==null)throw new InvalidOperationException("PIPE_REQUEST_NOT_STARTED");return writer.WaitDecision(ms);}
  internal void StartOwnedBoundedRequest(byte[] frame,IPhaseAFixedDisposableAcquisitionContext owner,Func<bool> current,Action<byte[]> validate){
    if(!checkedEndpointOwnership||owner==null||!Object.ReferenceEquals(owner,originalAcquisitionOwner))throw new InvalidOperationException("ORIGINAL_PIPE_OWNER_REQUIRED");
    owner.RequireOriginalOwner();
    lock(requestGate){
      if(frame==null||frame.Length>8192||!requestEnabled||initializationStatus!="READY"||requestWrite==IntPtr.Zero||requestWriter!=null||requestOpenUnconfirmed||disposed||closingOwned)
        throw new InvalidOperationException("PIPE_REQUEST_UNAVAILABLE");
      validate(frame);requestOpenUnconfirmed=true;requestEndpoint=operations.OpenRequest(requestWrite);
      requestWriter=new PhaseARequestWriter(requestEndpoint,frame,current,validate);requestWriter.Start();requestOpenUnconfirmed=false;
    }
  }
  internal byte[] DiagnosticSnapshot(){lock(stderr)return stderr.ToArray();}
  internal byte[] OwnedResponseBytes(){if(!WaitReaders(0)||Overflow||ReadFailed)throw new InvalidOperationException("PIPE_READ_PENDING_OR_ADVERSE");lock(stdout)return stdout.ToArray();}
  public string RequestState {get{lock(requestGate){return requestWriter==null?"NOT_STARTED":requestWriter.State;}}}
  public bool WaitRequestWorker(int ms){PhaseARequestWriter writer;lock(requestGate){writer=requestWriter;}if(writer==null)throw new InvalidOperationException("PIPE_REQUEST_NOT_STARTED");return writer.WaitWorker(ms);}
  public bool TryCloseRequest(){
    lock(requestGate){
      if(requestWriter==null)throw new InvalidOperationException("PIPE_REQUEST_NOT_STARTED");
      if(requestOpenUnconfirmed || !requestWriter.TryClose())return false;
      if(!CloseEndpoint(ref requestWrite,"requestWrite"))return false;
      string state;return !endpointStates.TryGetValue("requestWrite",out state) || state=="CLOSED";
    }
  }
  public void CloseParentWriters(){
    lock(requestGate){
    if(writersClosed)throw new InvalidOperationException("PIPE_WRITERS_ALREADY_CLOSED");
    writersClosed=true;
    bool ok1=CloseEndpoint(ref stdoutWrite,"stdoutWrite"),ok2=CloseEndpoint(ref stderrWrite,"stderrWrite");
    bool ok3=CloseEndpoint(ref requestRead,"requestRead");
    if(!ok1||!ok2||!ok3)throw new InvalidOperationException("PIPE_WRITER_CLOSE_FAILED");
    }
  }
  void Drain(Stream input,MemoryStream output,int limit){
    byte[] b=new byte[4096];
    try {
      while(true){
        int count=startupAcknowledged==null?b.Length:Math.Min(b.Length,limit-(int)output.Length+1);
        int n=input.Read(b,0,count);if(n==0)break;
        int allowed=Math.Max(0,limit-(int)output.Length);
        if(n>allowed)overflow=true;
        if(allowed>0)lock(output)output.Write(b,0,Math.Min(n,allowed));
        if(startupAcknowledged!=null){
          if(output==stderr && Interlocked.Read(ref startupAcknowledgedAt)==0 && MatchesPrefix(output,readyMarker)){
            Interlocked.Exchange(ref startupAcknowledgedAt,System.Diagnostics.Stopwatch.GetTimestamp());
            startupAcknowledged.Set();
          }
          if(output==stdout && Interlocked.Read(ref operationEnteredAt)==0 && MatchesPrefix(output,operationPrefix))
            Interlocked.Exchange(ref operationEnteredAt,System.Diagnostics.Stopwatch.GetTimestamp());
          if(n>allowed)break;
        }
      }
    } catch {readFailed=true;}
  }
  static bool MatchesPrefix(MemoryStream output,byte[] prefix){
    if(output.Length<prefix.Length)return false;
    byte[] captured=output.GetBuffer();
    for(int i=0;i<prefix.Length;i++)if(captured[i]!=prefix[i])return false;
    return true;
  }
  internal static void WriteStartupMarker(Stream diagnostic){
    diagnostic.Write(readyMarker,0,readyMarker.Length);
    diagnostic.Flush();
  }
  public void StartReaders(){
    StartReadersCore(null);
  }
  internal void StartProcessReaders(PhaseAWorkerRequest request,IPhaseAFixedProcessOperations backend){
    byte[] frame=PhaseATransportProtocol.EncodeSyntheticResponse(request,true);
    operationPrefix=new byte[frame.Length-1];
    Array.Copy(frame,operationPrefix,operationPrefix.Length);
    startupAcknowledged=new ManualResetEvent(false);
    StartReadersCore(backend);
  }
  void StartReadersCore(IPhaseAFixedProcessOperations backend){
    lock(requestGate){
    if(disposed||closingOwned)throw new InvalidOperationException("PIPE_READERS_UNAVAILABLE");
    if(stdoutThread!=null)throw new InvalidOperationException("PIPE_READERS_ALREADY_STARTED");
    stdoutStream=OpenReader(stdoutRead,backend);
    if(!checkedEndpointOwnership)stdoutRead=IntPtr.Zero;
    stderrStream=OpenReader(stderrRead,backend);
    if(!checkedEndpointOwnership)stderrRead=IntPtr.Zero;
    stdoutThread=new Thread(()=>Drain(stdoutStream,stdout,stdoutLimit)){IsBackground=true};
    stderrThread=new Thread(()=>Drain(stderrStream,stderr,stderrLimit)){IsBackground=true};
    stdoutThread.Start();stderrThread.Start();
    }
  }
  Stream OpenReader(IntPtr handle,IPhaseAFixedProcessOperations backend){
    if(checkedEndpointOwnership&&backend!=null)throw new InvalidOperationException("PIPE_READER_OWNERSHIP_UNVERIFIED");
    if(backend==null)return new FileStream(new SafeFileHandle(handle,!checkedEndpointOwnership),FileAccess.Read,4096,false);
    Stream reader=backend.OpenRead(handle);
    if(reader==null)throw new InvalidOperationException("PIPE_READER_UNAVAILABLE");
    return reader;
  }
  internal long StartupAcknowledgedAt{get{return Interlocked.Read(ref startupAcknowledgedAt);}}
  internal long OperationEnteredAt{get{return Interlocked.Read(ref operationEnteredAt);}}
  internal bool WaitStartup(int milliseconds){return startupAcknowledged.WaitOne(milliseconds);}
  internal string CompleteProcessResponse(PhaseAWorkerRequest request){
    if(!WaitReaders(0) || Overflow || ReadFailed)throw new InvalidOperationException("PROCESS_RESPONSE_UNVERIFIED");
    byte[] frame=stdout.ToArray();
    var decoder=new PhaseAResponseDecoder(request);
    decoder.Feed(frame,0,frame.Length);
    return decoder.CompleteInput();
  }
  public bool WaitReaders(int ms){
    if(ms<0)throw new ArgumentOutOfRangeException("ms");
    Thread stdoutReader=stdoutThread,stderrReader=stderrThread;
    if(stdoutReader==null && stderrReader==null)return true;
    if(stdoutReader==null || stderrReader==null)return false;
    var sw=System.Diagnostics.Stopwatch.StartNew();
    try {
      if(!stdoutReader.Join(ms))return false;
      return stderrReader.Join(Math.Max(0,ms-(int)sw.ElapsedMilliseconds));
    } catch(ThreadStateException) { return false; }
  }
  public string StdoutText(){if(!WaitReaders(0))throw new InvalidOperationException("PIPE_READ_PENDING");return Encoding.UTF8.GetString(stdout.ToArray());}
  public string StderrText(){if(!WaitReaders(0))throw new InvalidOperationException("PIPE_READ_PENDING");return Encoding.UTF8.GetString(stderr.ToArray());}
  internal bool WaitOwnedIo(System.Diagnostics.Stopwatch watch,int milliseconds){
    int remaining=PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds);
    if(remaining==0||!Monitor.TryEnter(requestGate,remaining))return false;
    PhaseARequestWriter writer;
    try{
      closingOwned=true;
      if(requestOpenUnconfirmed)return false;
      writer=requestWriter;
    }finally{Monitor.Exit(requestGate);}
    return (writer==null||writer.WaitWorker(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)))&&
      WaitReaders(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds));
  }
  internal bool CloseUnusedChildEndpoints(System.Diagnostics.Stopwatch watch,int milliseconds){
    Func<bool> beforeClose=()=>PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)>0;
    if(!Monitor.TryEnter(requestGate,PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)))return false;
    try{
      closingOwned=true;
      writersClosed=true;
      // Parent copies can prevent a reader or writer from completing. These
      // three endpoints are independent of the managed I/O on parent endpoints.
      return CloseBeforeDeadline(ref stdoutWrite,"stdoutWrite",beforeClose)&&
        CloseBeforeDeadline(ref stderrWrite,"stderrWrite",beforeClose)&&
        CloseBeforeDeadline(ref requestRead,"requestRead",beforeClose);
    }finally{Monitor.Exit(requestGate);}
  }
  internal bool CloseOwnedAfterIo(System.Diagnostics.Stopwatch watch,int milliseconds){
    return DisposeCore(()=>PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)>0);
  }
  public void Dispose(){DisposeCore(()=>true);}
  bool DisposeCore(Func<bool> beforeClose){
    if(!WaitReaders(0))throw new InvalidOperationException("PIPE_READ_PENDING");
    lock(requestGate){
    if(disposed){if(cleanupFailed)throw new InvalidOperationException("PIPE_CLOSE_FAILED");return true;}
    if(!WaitReaders(0))throw new InvalidOperationException("PIPE_READ_PENDING");
    if(requestOpenUnconfirmed)throw new InvalidOperationException("PIPE_REQUEST_OWNERSHIP_UNCONFIRMED");
    if(!beforeClose())return false;
    if(requestWriter!=null&&!requestCloseUncertain&&!TryCloseRequest()){
      if(!checkedEndpointOwnership)throw new InvalidOperationException("PIPE_REQUEST_PENDING_OR_FAILED");
      requestCloseUncertain=true;
      cleanupFailed=true;
    }
    if(requestWriter==null&&requestEndpoint!=null&&!requestCloseUncertain){
      try{requestEndpoint.Dispose();requestEndpoint=null;}
      catch{
        cleanupFailed=true;
        if(!checkedEndpointOwnership){disposed=true;throw;}
        requestCloseUncertain=true;
      }
    }
    writersClosed=true;
    if(!CloseBeforeDeadline(ref stdoutWrite,"stdoutWrite",beforeClose)||
       !CloseBeforeDeadline(ref stderrWrite,"stderrWrite",beforeClose)||
       !CloseBeforeDeadline(ref requestRead,"requestRead",beforeClose)||
       (!requestCloseUncertain&&!CloseBeforeDeadline(ref requestWrite,"requestWrite",beforeClose))||
       !CloseReader(ref stdoutStream,ref stdoutRead,"stdoutRead",beforeClose)||
       !CloseReader(ref stderrStream,ref stderrRead,"stderrRead",beforeClose))return false;
    disposed=true;
    try{stdout.Dispose();}catch{cleanupFailed=true;}
    try{stderr.Dispose();}catch{cleanupFailed=true;}
    if(startupAcknowledged!=null)startupAcknowledged.Dispose();
    if(cleanupFailed)throw new InvalidOperationException("PIPE_CLOSE_FAILED");
    return true;
    }
  }
  bool CloseBeforeDeadline(ref IntPtr handle,string role,Func<bool> beforeClose){
    if(handle==IntPtr.Zero)return true;
    if(!beforeClose())return false;
    CloseEndpoint(ref handle,role); // Failure stays recorded even when another endpoint can close.
    return true;
  }
  bool CloseReader(ref Stream stream,ref IntPtr handle,string role,Func<bool> beforeClose){
    if(stream!=null){
      string state;
      if(checkedEndpointOwnership&&endpointStates.TryGetValue(role,out state)&&state=="FAILED_UNKNOWN")return true;
      if(!beforeClose())return false;
      try{stream.Dispose();stream=null;if(!checkedEndpointOwnership)endpointStates[role]="MANAGED_DISPOSE_RETURNED";}
      catch{
        endpointStates[role]="FAILED_UNKNOWN";cleanupFailed=true;
        if(checkedEndpointOwnership)return true;
      }
    }
    return CloseBeforeDeadline(ref handle,role,beforeClose);
  }
}
public sealed class PhaseAHandleCloseResult {
  public string ThreadClose { get; private set; }
  public string ThreadError { get; private set; }
  public string ProcessClose { get; private set; }
  public string ProcessError { get; private set; }
  internal PhaseAHandleCloseResult(string ts,string te,string ps,string pe) { ThreadClose=ts; ThreadError=te; ProcessClose=ps; ProcessError=pe; }
}
public sealed class PhaseAHandleCloseState : IDisposable {
  readonly Func<string,int> close;
  string threadStatus="NOT_ATTEMPTED",threadError="NONE",processStatus="NOT_ATTEMPTED",processError="NONE";
  internal PhaseAHandleCloseState(Func<string,int> callback) { if(callback==null) throw new ArgumentNullException("callback"); close=callback; }
  public static PhaseAHandleCloseState CreateInjected(Func<string,int> callback) { return new PhaseAHandleCloseState(callback); }
  static string Category(int code) { return code==5 ? "WIN32_ACCESS_DENIED" : code==6 ? "WIN32_INVALID_HANDLE" : "WIN32_OTHER"; }
  void CloseOne(string role, out string status, out string error) {
    try { int code=close(role); status=code==0 ? "CLOSED" : code==Int32.MinValue ? "DEFERRED" : "FAILED"; error=code==0 ? "NONE" : code==Int32.MinValue ? "ACTIVE_USE" : Category(code); }
    catch { status="FAILED"; error="CLOSE_EXCEPTION"; }
  }
  public PhaseAHandleCloseResult CloseObserved() {return CloseObserved(()=>true);}
  internal PhaseAHandleCloseResult CloseObserved(Func<bool> beforeClose) {
    lock(this) {
      if((threadStatus=="NOT_ATTEMPTED"||threadStatus=="DEFERRED")&&beforeClose())CloseOne("thread",out threadStatus,out threadError);
      if((processStatus=="NOT_ATTEMPTED"||processStatus=="DEFERRED")&&beforeClose())CloseOne("process",out processStatus,out processError);
      return new PhaseAHandleCloseResult(threadStatus,threadError,processStatus,processError);
    }
  }
  public void Dispose() { PhaseAHandleCloseResult r=CloseObserved(); if(r.ThreadClose!="CLOSED" || r.ProcessClose!="CLOSED") throw new InvalidOperationException("ATOMIC_HANDLE_CLOSE_FAILED"); }
}
public sealed class EtherPhaseAAtomic : IDisposable {
  [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
  struct StartupInfo {
    public int cb; public string reserved, desktop, title;
    public int x,y,xSize,ySize,xCount,yCount,fill,flags;
    public short showWindow, reserved2; public IntPtr reservedPtr, stdIn, stdOut, stdErr;
  }
  [StructLayout(LayoutKind.Sequential)] struct StartupInfoEx { public StartupInfo startup; public IntPtr attributes; }
  [StructLayout(LayoutKind.Sequential)] struct ProcessInfo { public IntPtr process, thread; public int pid, tid; }
  [DllImport("kernel32.dll", SetLastError=true)] static extern IntPtr GetCurrentProcess();
  [DllImport("advapi32.dll", SetLastError=true)] static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
  [DllImport("advapi32.dll", EntryPoint="OpenProcessToken", SetLastError=true)]
  static extern bool OpenProcessTokenForInspection(IntPtr process,uint access,out SafeFileHandle token);
  [DllImport("kernel32.dll", SetLastError=true)] static extern bool InitializeProcThreadAttributeList(IntPtr list, int count, int flags, ref IntPtr size);
  [DllImport("kernel32.dll", SetLastError=true)] static extern bool UpdateProcThreadAttribute(IntPtr list, uint flags, IntPtr attribute, IntPtr value, IntPtr size, IntPtr previous, IntPtr returned);
  [DllImport("kernel32.dll")] static extern void DeleteProcThreadAttributeList(IntPtr list);
  [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
  static extern bool CreateProcessAsUserW(IntPtr token, string app, StringBuilder command, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref StartupInfoEx startup, out ProcessInfo info);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
  static extern bool CreateProcessW(string app, StringBuilder command, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref StartupInfoEx startup, out ProcessInfo info);
  [DllImport("kernel32.dll", SetLastError=true)] static extern bool IsProcessInJob(IntPtr process, IntPtr job, out bool result);
  [DllImport("kernel32.dll", SetLastError=true)] static extern uint ResumeThread(IntPtr thread);
  [DllImport("kernel32.dll", SetLastError=true)] static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
  [DllImport("kernel32.dll", SetLastError=true)] static extern bool GetExitCodeProcess(IntPtr process, out uint code);
  [DllImport("kernel32.dll", SetLastError=true)] static extern bool TerminateProcess(IntPtr process, uint code);
  [DllImport("kernel32.dll", SetLastError=true)] static extern bool CloseHandle(IntPtr handle);
  readonly IntPtr job; IntPtr process, thread; volatile bool processCloseAttempted,threadCloseAttempted; int activeProcessWaits; readonly PhaseAHandleCloseState closeState;
  readonly object processLock = new object();
  readonly IPhaseAFixedAcquisitionContext originalAcquisitionOwner;
  ProcessInfo creation;
  bool acquisitionStarted, creationEntered, creationReturned, creationSucceeded, terminationRequested, disposableNeverResume;
  bool disposableVerifierOnly,disposableVerifierResumed,disposableFixedExecutionOnly,disposableOperationResumed;
  string originalDisposableDesktop;
  internal static readonly object UserEnvironmentGate=new object();
  static int userEnvironmentUncertain;
  internal static void MarkUserEnvironmentUncertain(){System.Threading.Interlocked.Exchange(ref userEnvironmentUncertain,1);}
  internal static void RequireVerifiedUserEnvironment(){if(System.Threading.Interlocked.CompareExchange(ref userEnvironmentUncertain,0,0)!=0)throw new InvalidOperationException("PROCESS_USER_ENVIRONMENT_UNRESOLVED");}
  Action originalAcquisitionCurrent;
  internal void BindOriginalAcquisitionDeadline(IPhaseAFixedAcquisitionContext owner,Action current){
    lock(processLock){if(acquisitionStarted||owner==null||!Object.ReferenceEquals(owner,originalAcquisitionOwner)||current==null||originalAcquisitionCurrent!=null)throw new InvalidOperationException("ORIGINAL_ACQUISITION_DEADLINE_REQUIRED");originalAcquisitionCurrent=current;}
  }
  uint ResumeOriginalThread(){
    while(!System.Threading.Monitor.TryEnter(UserEnvironmentGate,1)){if(originalAcquisitionCurrent!=null)originalAcquisitionCurrent();}
    try{RequireVerifiedUserEnvironment();if(originalAcquisitionCurrent!=null)originalAcquisitionCurrent();return ResumeThread(thread);}
    finally{System.Threading.Monitor.Exit(UserEnvironmentGate);}
  }
  internal void BindOriginalDisposableDesktop(IPhaseAFixedAcquisitionContext owner,string desktop){
    lock(processLock){
      if(acquisitionStarted||owner==null||!Object.ReferenceEquals(owner,originalAcquisitionOwner)||
         desktop==null||!desktop.StartsWith("EM8CP06-e2609d77f8c14949b591fe4018951e86-",StringComparison.Ordinal)||
         !desktop.EndsWith("\\ProtectedWorker",StringComparison.Ordinal)||originalDisposableDesktop!=null)
        throw new InvalidOperationException("ORIGINAL_DISPOSABLE_DESKTOP_REQUIRED");
      originalDisposableDesktop=desktop;
    }
  }
  internal bool TerminationObserved {get;private set;}
  internal int TerminationRequestError {get;private set;}
  internal int TerminationWaitError {get;private set;}
  internal PhaseAHandleCloseResult AcquiredCloseResult {get;private set;}
  public int Pid { get; private set; }
  internal EtherPhaseAAtomic(IntPtr job):this(job,null) {}
  internal EtherPhaseAAtomic(IntPtr job,IPhaseAFixedAcquisitionContext originalOwner) {
    this.job=job;
    originalAcquisitionOwner=originalOwner;
    closeState=new PhaseAHandleCloseState(CloseOwned);
  }
  int CloseOwned(string role) {
    lock(processLock) {
    IntPtr handle;
    if(role=="thread") { handle=thread; }
    else if(role=="process") { handle=process; }
    else throw new ArgumentException("role");
    if(handle==IntPtr.Zero) return -1;
    if(role=="process"&&activeProcessWaits!=0)return Int32.MinValue; // No native close was attempted.
    if(role=="thread")threadCloseAttempted=true;else processCloseAttempted=true;
    if(CloseHandle(handle)) { if(role=="thread")thread=IntPtr.Zero;else process=IntPtr.Zero;return 0; }
    int error=Marshal.GetLastWin32Error(); return error==0 ? -1 : error;
    }
  }
  public object InspectRetainedProcessToken() {
    lock(processLock) {
      if(process==IntPtr.Zero||processCloseAttempted) throw new InvalidOperationException("PROCESS_HANDLE_INVALID");
      if(Exited()) throw new InvalidOperationException("Process exited");
      Type inspector=null;
      foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
        Type candidate=assembly.GetType("EtherPhaseANative",false);
        if(candidate!=null) { if(inspector!=null && inspector!=candidate) throw new InvalidOperationException("PROCESS_INSPECTOR_AMBIGUOUS"); inspector=candidate; }
      }
      if(inspector==null) throw new InvalidOperationException("PROCESS_INSPECTOR_UNAVAILABLE");
      var method=inspector.GetMethod("InspectRetainedHandle",new Type[]{typeof(IntPtr),typeof(int)});
      if(method==null) throw new InvalidOperationException("PROCESS_INSPECTOR_UNAVAILABLE");
      try {
        object result=method.Invoke(null,new object[]{process,Pid});
        if(Exited()) throw new InvalidOperationException("Process exited");
        return result;
      }
      catch(System.Reflection.TargetInvocationException ex) {
        if(ex.InnerException!=null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
        throw;
      }
    }
  }
  static void Require(bool success) { if (!success) throw new Win32Exception(Marshal.GetLastWin32Error()); }
  public static EtherPhaseAAtomic CreateCurrentUser(IntPtr job, string app, string command) {
    RequireVerifiedUserEnvironment();
    IntPtr token=IntPtr.Zero;
    try {
      Require(OpenProcessToken(GetCurrentProcess(), 0x000b, out token));
      return CreateWithToken(token,job,app,command);
    } finally { if(token!=IntPtr.Zero) CloseHandle(token); }
  }
  public static EtherPhaseAAtomic CreateWithToken(IntPtr token, IntPtr job, string app, string command) {
    return CreateWithTokenInDirectory(token,job,app,command,System.IO.Path.GetTempPath());
  }
  public static EtherPhaseAAtomic CreateWithTokenInDirectory(IntPtr token, IntPtr job, string app, string command, string tempPath) {
    return CreateCore(token,job,app,command,tempPath,false,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
  }
  public static EtherPhaseAAtomic CreateSelfInDirectory(IntPtr job, string app, string command, string tempPath) {
    return CreateCore(IntPtr.Zero,job,app,command,tempPath,true,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
  }
  public static EtherPhaseAAtomic CreateSelfWithPipes(IntPtr job,string app,string command,string tempPath,IntPtr stdoutWrite,IntPtr stderrWrite) {
    if(stdoutWrite==IntPtr.Zero||stderrWrite==IntPtr.Zero||stdoutWrite==stderrWrite)throw new ArgumentException("pipes");
    return CreateCore(IntPtr.Zero,job,app,command,tempPath,true,IntPtr.Zero,stdoutWrite,stderrWrite);
  }
  // Assembly-private: reserved for a future fixed worker, not a general dispatch API.
  internal static EtherPhaseAAtomic CreateSelfWithRequestPipes(IntPtr job,string app,string command,string tempPath,IntPtr stdinRead,IntPtr stdoutWrite,IntPtr stderrWrite) {
    if(stdinRead==IntPtr.Zero || stdoutWrite==IntPtr.Zero || stderrWrite==IntPtr.Zero || stdinRead==stdoutWrite || stdinRead==stderrWrite || stdoutWrite==stderrWrite) throw new ArgumentException("pipes");
    return CreateCore(IntPtr.Zero,job,app,command,tempPath,true,stdinRead,stdoutWrite,stderrWrite);
  }
  internal static IntPtr[] PipeHandlesForInheritance(IntPtr stdinRead,IntPtr stdoutWrite,IntPtr stderrWrite) {
    if(stdoutWrite==IntPtr.Zero || stderrWrite==IntPtr.Zero || stdoutWrite==stderrWrite || (stdinRead!=IntPtr.Zero && (stdinRead==stdoutWrite || stdinRead==stderrWrite)))throw new ArgumentException("pipes");
    return stdinRead==IntPtr.Zero?new IntPtr[]{stdoutWrite,stderrWrite}:new IntPtr[]{stdoutWrite,stderrWrite,stdinRead};
  }
  static EtherPhaseAAtomic CreateCore(IntPtr token, IntPtr job, string app, string command, string tempPath, bool useSelf,IntPtr stdinRead,IntPtr stdoutWrite,IntPtr stderrWrite) {
    var child=new EtherPhaseAAtomic(job);
    child.AcquireCore(token,app,command,tempPath,useSelf,stdinRead,stdoutWrite,stderrWrite);
    return child;
  }
  // The manager registers this same owner before an explicit-token launch.
  // The fixed disposable image never runs. It inherits only the specified
  // three request, result and diagnostic endpoints when they are supplied.
  internal void AcquireDisposableSuspended(IntPtr token,IntPtr[] childHandles=null) {
    string image=Path.Combine(Environment.SystemDirectory,"cmd.exe");
    lock(processLock) {
      if(acquisitionStarted)throw new InvalidOperationException("ATOMIC_ACQUISITION_ALREADY_ATTEMPTED");
      disposableNeverResume=true;
      if(childHandles==null){
        AcquireCore(token,image,"\""+image+"\" /d /c exit 0",Path.GetTempPath(),false,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
      }else{
        if(childHandles.Length!=3||childHandles[2]==IntPtr.Zero)throw new ArgumentException("PIPE_CHILD_SELECTION_INVALID");
        PipeHandlesForInheritance(childHandles[2],childHandles[0],childHandles[1]);
        AcquireCore(token,image,"\""+image+"\" /d /c exit 0",Path.GetTempPath(),false,childHandles[2],childHandles[0],childHandles[1]);
      }
    }
  }
  // CP-05's separately built verifier has no operation core. Ordinary
  // disposable owners and the production Resume entry keep their guards.
  internal void AcquireDisposableVerifierSuspended(IntPtr token,string image,IntPtr[] childHandles){
    lock(processLock){
      if(acquisitionStarted||(Path.GetFileName(image)!="PhaseA.M8.DisposableVerifier.exe"&&Path.GetFileName(image)!="PhaseA.M8.DisposableFixedWorker.exe")||childHandles==null||childHandles.Length!=3)
        throw new InvalidOperationException("DISPOSABLE_VERIFIER_IMAGE_INVALID");
      disposableNeverResume=true;disposableVerifierOnly=true;
      disposableFixedExecutionOnly=Path.GetFileName(image)=="PhaseA.M8.DisposableFixedWorker.exe";
      AcquireCore(token,image,"\""+image+"\"",Path.GetDirectoryName(image),false,childHandles[2],childHandles[0],childHandles[1]);
    }
  }
  internal void ResumeDisposableVerifierOnly(){
    lock(processLock){
      if(!disposableVerifierOnly||disposableVerifierResumed||threadCloseAttempted||processCloseAttempted||!InJob())
        throw new InvalidOperationException("DISPOSABLE_VERIFIER_RESUME_DENIED");
      disposableVerifierResumed=true;
      uint previous=ResumeOriginalThread();
      if(!ResumeReleased(previous))throw new InvalidOperationException("THREAD_SUSPEND_COUNT_UNVERIFIED");
    }
  }
  [DllImport("kernel32.dll",SetLastError=true)]static extern uint SuspendThread(IntPtr thread);
  [DllImport("kernel32.dll")]static extern uint GetThreadId(IntPtr thread);
  internal uint OriginalThreadId(){lock(processLock){if(threadCloseAttempted||thread==IntPtr.Zero)throw new InvalidOperationException("THREAD_HANDLE_INVALID");return GetThreadId(thread);}}
  internal bool ObserveDisposableBootstrapSuspended(){
    lock(processLock){
      if(!disposableFixedExecutionOnly||!disposableVerifierResumed||disposableOperationResumed||threadCloseAttempted||processCloseAttempted)
        throw new InvalidOperationException("DISPOSABLE_BOOTSTRAP_STATE_INVALID");
      uint previous=SuspendThread(thread);
      if(previous==0xffffffff)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
      uint undo=ResumeOriginalThread();
      if(previous>1||undo!=previous+1)throw new InvalidOperationException("BOOTSTRAP_SUSPEND_COUNT_UNVERIFIED");
      return previous==1;
    }
  }
  internal void ResumeAuthorizedDisposableOperation(IPhaseADisposableOperationAuthorization owner){
    if(owner==null||!Object.ReferenceEquals(owner,originalAcquisitionOwner)||!owner.ValidateOriginalAcquisition(this))
      throw new InvalidOperationException("ORIGINAL_CONSUMED_AUTHORIZATION_REQUIRED");
    lock(processLock){
      if(!disposableFixedExecutionOnly||!disposableVerifierResumed||disposableOperationResumed||threadCloseAttempted||processCloseAttempted||!InJob())
        throw new InvalidOperationException("DISPOSABLE_OPERATION_RESUME_DENIED");
      disposableOperationResumed=true;
      if(!ResumeReleased(ResumeOriginalThread()))throw new InvalidOperationException("THREAD_SUSPEND_COUNT_UNVERIFIED");
    }
  }
  void AcquireCore(IntPtr token,string app,string command,string tempPath,bool useSelf,IntPtr stdinRead,IntPtr stdoutWrite,IntPtr stderrWrite) {
    lock(processLock) {
      if(acquisitionStarted||processCloseAttempted||threadCloseAttempted)
        throw new InvalidOperationException("ATOMIC_ACQUISITION_ALREADY_ATTEMPTED");
      acquisitionStarted=true;
      CreateIntoOwner(token,app,command,tempPath,useSelf,stdinRead,stdoutWrite,stderrWrite);
    }
  }
  void CreateIntoOwner(IntPtr token,string app,string command,string tempPath,bool useSelf,IntPtr stdinRead,IntPtr stdoutWrite,IntPtr stderrWrite) {
    while(!System.Threading.Monitor.TryEnter(UserEnvironmentGate,1)){if(originalAcquisitionCurrent!=null)originalAcquisitionCurrent();}
    try{RequireVerifiedUserEnvironment();if(originalAcquisitionCurrent!=null)originalAcquisitionCurrent();CreateIntoOwnerWithinEnvironment(token,app,command,tempPath,useSelf,stdinRead,stdoutWrite,stderrWrite);}
    finally{System.Threading.Monitor.Exit(UserEnvironmentGate);}
  }
  void CreateIntoOwnerWithinEnvironment(IntPtr token,string app,string command,string tempPath,bool useSelf,IntPtr stdinRead,IntPtr stdoutWrite,IntPtr stderrWrite) {
    if ((!useSelf && token == IntPtr.Zero) || job == IntPtr.Zero || String.IsNullOrEmpty(app) || String.IsNullOrEmpty(command)) throw new ArgumentException();
    if (String.IsNullOrWhiteSpace(tempPath) || tempPath.IndexOf('\0')>=0 || tempPath.IndexOf('=')>=0) throw new ArgumentException();
    IntPtr list=IntPtr.Zero, value=IntPtr.Zero, inherited=IntPtr.Zero, env=IntPtr.Zero, size=IntPtr.Zero;
    bool withPipes=stdoutWrite!=IntPtr.Zero && stderrWrite!=IntPtr.Zero;
    bool initialized=false;
    try {
      InitializeProcThreadAttributeList(IntPtr.Zero, withPipes?2:1, 0, ref size);
      if (size == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
      list=Marshal.AllocHGlobal(size); Require(InitializeProcThreadAttributeList(list,withPipes?2:1,0,ref size)); initialized=true;
      value=Marshal.AllocHGlobal(IntPtr.Size); Marshal.WriteIntPtr(value,job);
      Require(UpdateProcThreadAttribute(list,0,new IntPtr(0x2000d),value,new IntPtr(IntPtr.Size),IntPtr.Zero,IntPtr.Zero));
      StartupInfoEx start=new StartupInfoEx(); start.startup.cb=Marshal.SizeOf(typeof(StartupInfoEx)); start.attributes=list;
      if(originalDisposableDesktop!=null){if(!disposableVerifierOnly)throw new InvalidOperationException("DISPOSABLE_DESKTOP_ONLY");start.startup.desktop=originalDisposableDesktop;}
      if(withPipes) {
        IntPtr[] selected=PipeHandlesForInheritance(stdinRead,stdoutWrite,stderrWrite);int count=selected.Length;
        inherited=Marshal.AllocHGlobal(count*IntPtr.Size);for(int i=0;i<count;i++)Marshal.WriteIntPtr(inherited,i*IntPtr.Size,selected[i]);
        Require(UpdateProcThreadAttribute(list,0,new IntPtr(0x20002),inherited,new IntPtr(count*IntPtr.Size),IntPtr.Zero,IntPtr.Zero));
        start.startup.flags=0x100;start.startup.stdOut=stdoutWrite;start.startup.stdErr=stderrWrite;start.startup.stdIn=stdinRead;
      }
      string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
      if (String.IsNullOrEmpty(windows)) throw new InvalidOperationException("Windows directory unavailable");
      string system=System.IO.Path.Combine(windows,"System32");
      string temp=System.IO.Path.GetFullPath(tempPath).TrimEnd('\\');
      string environment="PATH=" + system + "\0SystemRoot=" + windows + "\0TEMP=" + temp + "\0TMP=" + temp + "\0WINDIR=" + windows + "\0\0";
      byte[] envBytes=Encoding.Unicode.GetBytes(environment);
      env=Marshal.AllocHGlobal(envBytes.Length); Marshal.Copy(envBytes,0,env,envBytes.Length);
      var commandBuffer=new StringBuilder(command);
      creationEntered=true;
      try {
        creationSucceeded=useSelf
          ? CreateProcessW(app,commandBuffer,IntPtr.Zero,IntPtr.Zero,withPipes,0x00080404,env,temp,ref start,out creation)
          : CreateProcessAsUserW(token,app,commandBuffer,IntPtr.Zero,IntPtr.Zero,withPipes,0x00080404,env,temp,ref start,out creation);
        int error=Marshal.GetLastWin32Error();
        creationReturned=true;
        if(!creationSucceeded)throw new Win32Exception(error);
      } finally {
        process=creation.process;
        thread=creation.thread;
        Pid=creation.pid;
        creation=new ProcessInfo();
      }
    } finally {
      if(initialized) DeleteProcThreadAttributeList(list);
      if(list!=IntPtr.Zero) Marshal.FreeHGlobal(list);
      if(value!=IntPtr.Zero) Marshal.FreeHGlobal(value);
      if(inherited!=IntPtr.Zero) Marshal.FreeHGlobal(inherited);
      if(env!=IntPtr.Zero) Marshal.FreeHGlobal(env);
    }
  }
  internal bool HasOriginalSuspendedHandles {
    get { lock(processLock) return creationSucceeded&&process!=IntPtr.Zero&&thread!=IntPtr.Zero&&process!=thread; }
  }
  internal void UseOriginalAcquisitionHandles(Action<IntPtr,IntPtr> inspect){
    lock(processLock){
      if(!HasOriginalSuspendedHandles||processCloseAttempted||threadCloseAttempted||Wait(0))
        throw new InvalidOperationException("ORIGINAL_ACQUISITION_UNAVAILABLE");
      inspect(process,thread);
    }
  }
  internal int OpenDisposableChildPrimaryToken(out SafeFileHandle token,ref bool openEntered) {
    token=null;
    lock(processLock) {
      if(!disposableNeverResume||!creationReturned||!HasOriginalSuspendedHandles||
         processCloseAttempted||threadCloseAttempted||Wait(0))
        throw new InvalidOperationException("CHILD_TOKEN_ORIGINAL_PROCESS_UNAVAILABLE");
      // CloseOwned holds the same lock. The output goes directly into the
      // preparation's reserved token slot while the original handle is held.
      const uint tokenQueryAndDuplicate=0x000a; // AccessCheck needs an impersonation duplicate.
      openEntered=true;
      if(OpenProcessTokenForInspection(process,tokenQueryAndDuplicate,out token))return 0;
      int error=Marshal.GetLastWin32Error();
      return error==0?-1:error;
    }
  }
  internal bool ReconcileAcquiredProcess(System.Diagnostics.Stopwatch watch,int milliseconds,Action observeTerminated=null) {
    if(AcquiredCloseResult!=null&&AcquiredCloseResult.ProcessClose=="CLOSED"&&AcquiredCloseResult.ThreadClose=="CLOSED")
      return true;
    lock(processLock) {
      if(!creationEntered||(creationReturned&&!creationSucceeded))
        return process==IntPtr.Zero&&thread==IntPtr.Zero;
      if(!creationReturned||!creationSucceeded||process==thread||
         (process==IntPtr.Zero&&!processCloseAttempted)||(thread==IntPtr.Zero&&!threadCloseAttempted))
        return false;
    }
    if(!TerminationObserved) {
      bool signalled=WaitForTermination(0);
      if(!signalled) {
        if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
        if(!terminationRequested) {
          terminationRequested=true;
          try { Terminate(); }
          catch(Win32Exception error) {
            TerminationRequestError=error.NativeErrorCode;
            signalled=WaitForTermination(0);
            if(!signalled)return false;
          }
        }
        if(!signalled&&!WaitForTermination((uint)PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)))return false;
      }
      TerminationObserved=true;
    }
    if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
    if(observeTerminated!=null)observeTerminated();
    if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
    AcquiredCloseResult=closeState.CloseObserved(()=>PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)>0);
    return AcquiredCloseResult.ProcessClose=="CLOSED"&&AcquiredCloseResult.ThreadClose=="CLOSED";
  }
  bool WaitForTermination(uint milliseconds){
    try{return Wait(milliseconds);}
    catch(Win32Exception error){
      if(TerminationWaitError==0)TerminationWaitError=error.NativeErrorCode;
      throw;
    }
  }
  public bool InJob() { lock(processLock){if(processCloseAttempted)throw new InvalidOperationException("PROCESS_HANDLE_INVALID");bool yes; Require(IsProcessInJob(process,job,out yes)); return yes;} }
  internal static bool ResumeReleased(uint previousSuspendCount){return previousSuspendCount==1;}
  public void Resume() { lock(processLock){if(disposableNeverResume)throw new InvalidOperationException("DISPOSABLE_PROCESS_RESUME_DENIED");if(threadCloseAttempted)throw new InvalidOperationException("THREAD_HANDLE_INVALID");if (!InJob()) throw new InvalidOperationException("Child is not in job");uint previous=ResumeOriginalThread();if(previous==0xffffffff)throw new Win32Exception(Marshal.GetLastWin32Error());if(!ResumeReleased(previous))throw new InvalidOperationException("THREAD_SUSPEND_COUNT_UNVERIFIED");} }
  public bool Wait(uint ms) { IntPtr held;lock(processLock){if(processCloseAttempted||process==IntPtr.Zero)throw new InvalidOperationException("PROCESS_HANDLE_INVALID");activeProcessWaits++;held=process;}try{uint r=WaitForSingleObject(held,ms);if(r==0xffffffff)throw new Win32Exception(Marshal.GetLastWin32Error());return r==0;}finally{lock(processLock)activeProcessWaits--;} }
  public bool Exited() { return Wait(0); }
  public int ExitCode() { lock(processLock){if(processCloseAttempted)throw new InvalidOperationException("PROCESS_HANDLE_INVALID");uint code; Require(GetExitCodeProcess(process,out code)); if (code==259) throw new InvalidOperationException("Process is still active"); return unchecked((int)code);} }
  public void Terminate() { lock(processLock){if(processCloseAttempted)throw new InvalidOperationException("PROCESS_HANDLE_INVALID");uint state=WaitForSingleObject(process,0);if(state==0)return;if(state==0xffffffff)throw new Win32Exception(Marshal.GetLastWin32Error());if(state!=258)throw new InvalidOperationException("PROCESS_STATE_UNVERIFIED");Require(TerminateProcess(process,1));} }
  public PhaseAHandleCloseResult CloseObserved() { return closeState.CloseObserved(); }
  public void Dispose() { closeState.Dispose(); }
}
