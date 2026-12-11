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
internal interface IPhaseAFixedJobOwner {
  IntPtr Handle { get; }
  bool IsEmpty();
  void Close();
}

// The approved job owner and fixed image are production provisioning inputs.
// The authority check remains closed in this tranche.
internal sealed class PhaseAAtomicFixedProcessOperations : IPhaseAFixedProcessOperations {
  readonly PhaseAEtlPipes.NativeOperations pipes = new PhaseAEtlPipes.NativeOperations();
  readonly IPhaseAFixedJobOwner job;
  internal PhaseAAtomicFixedProcessOperations(IPhaseAFixedJobOwner job) {
    PhaseAFixedAdmission.RequireAuthoritativeClaim();
    if(job==null)throw new ArgumentNullException("job");
    this.job=job;
  }
  public void CreatePair(out IntPtr read,out IntPtr write){pipes.CreatePair(out read,out write);}
  public void MakePrivate(IntPtr handle){pipes.MakePrivate(handle);}
  public bool Close(IntPtr handle){return pipes.Close(handle);}
  public Stream OpenRequest(IntPtr handle){return pipes.OpenRequest(handle);}
  public Stream OpenRead(IntPtr handle){return new FileStream(new SafeFileHandle(handle,true),FileAccess.Read,4096,false);}
  public IPhaseAFixedProcess CreateSuspended(IntPtr[] handles){
    PhaseAFixedAdmission.RequireAuthoritativeClaim();
    string image=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PhaseA.FixedWorker.exe");
    var process=EtherPhaseAAtomic.CreateSelfWithRequestPipes(job.Handle,image,"\""+image+"\"",Path.GetTempPath(),handles[2],handles[0],handles[1]);
    return new OwnedProcess(process,job);
  }
  sealed class OwnedProcess : IPhaseAFixedProcess {
    readonly EtherPhaseAAtomic process;
    readonly IPhaseAFixedJobOwner job;
    internal OwnedProcess(EtherPhaseAAtomic process,IPhaseAFixedJobOwner job){this.process=process;this.job=job;}
    public void Resume(){process.Resume();}
    public bool Wait(int milliseconds){return process.Wait((uint)milliseconds);}
    public int ExitCode(){return process.ExitCode();}
    public void Terminate(){process.Terminate();}
    public bool JobEmpty(){return job.IsEmpty();}
    public void Close(){process.Dispose();job.Close();}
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
  PhaseARequestWriter requestWriter;
  Stream requestEndpoint;
  bool requestOpenUnconfirmed;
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
  bool writersClosed,disposed;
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
  internal PhaseAEtlPipes(int maxOut,int maxErr,bool request,IPhaseAPipeOperations backend) {
    if(maxOut<1 || maxErr<1)throw new ArgumentOutOfRangeException();
    if(backend==null)throw new ArgumentNullException("backend");
    stdoutLimit=maxOut;stderrLimit=maxErr;requestEnabled=request;operations=backend;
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
      if(!requestEnabled || initializationStatus!="READY" || requestWrite==IntPtr.Zero || requestWriter!=null || requestOpenUnconfirmed || disposed)throw new InvalidOperationException("PIPE_REQUEST_UNAVAILABLE");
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
        if(allowed>0)output.Write(b,0,Math.Min(n,allowed));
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
    if(stdoutThread!=null)throw new InvalidOperationException("PIPE_READERS_ALREADY_STARTED");
    stdoutStream=OpenReader(stdoutRead,backend);stdoutRead=IntPtr.Zero;
    stderrStream=OpenReader(stderrRead,backend);stderrRead=IntPtr.Zero;
    stdoutThread=new Thread(()=>Drain(stdoutStream,stdout,stdoutLimit)){IsBackground=true};
    stderrThread=new Thread(()=>Drain(stderrStream,stderr,stderrLimit)){IsBackground=true};
    stdoutThread.Start();stderrThread.Start();
  }
  Stream OpenReader(IntPtr handle,IPhaseAFixedProcessOperations backend){
    if(backend==null)return new FileStream(new SafeFileHandle(handle,true),FileAccess.Read,4096,false);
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
  public void Dispose(){
    if(!WaitReaders(0))throw new InvalidOperationException("PIPE_READ_PENDING");
    lock(requestGate){
    if(disposed){if(cleanupFailed)throw new InvalidOperationException("PIPE_CLOSE_FAILED");return;}
    if(!WaitReaders(0))throw new InvalidOperationException("PIPE_READ_PENDING");
    if(requestOpenUnconfirmed)throw new InvalidOperationException("PIPE_REQUEST_OWNERSHIP_UNCONFIRMED");
    if(requestWriter!=null && !TryCloseRequest())throw new InvalidOperationException("PIPE_REQUEST_PENDING_OR_FAILED");
    disposed=true;
    if(requestWriter==null && requestEndpoint!=null){
      try{requestEndpoint.Dispose();}catch{cleanupFailed=true;throw;}
    }
    if(!writersClosed){writersClosed=true;CloseEndpoint(ref stdoutWrite,"stdoutWrite");CloseEndpoint(ref stderrWrite,"stderrWrite");CloseEndpoint(ref requestRead,"requestRead");}
    CloseEndpoint(ref requestWrite,"requestWrite");
    if(stdoutStream!=null){try{stdoutStream.Dispose();endpointStates["stdoutRead"]="MANAGED_DISPOSE_RETURNED";}catch{endpointStates["stdoutRead"]="FAILED_UNKNOWN";cleanupFailed=true;}}else CloseEndpoint(ref stdoutRead,"stdoutRead");
    if(stderrStream!=null){try{stderrStream.Dispose();endpointStates["stderrRead"]="MANAGED_DISPOSE_RETURNED";}catch{endpointStates["stderrRead"]="FAILED_UNKNOWN";cleanupFailed=true;}}else CloseEndpoint(ref stderrRead,"stderrRead");
    try{stdout.Dispose();}catch{cleanupFailed=true;}
    try{stderr.Dispose();}catch{cleanupFailed=true;}
    if(startupAcknowledged!=null)startupAcknowledged.Dispose();
    if(cleanupFailed)throw new InvalidOperationException("PIPE_CLOSE_FAILED");
    }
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
  bool attempted;
  string threadStatus="NOT_ATTEMPTED",threadError="NONE",processStatus="NOT_ATTEMPTED",processError="NONE";
  internal PhaseAHandleCloseState(Func<string,int> callback) { if(callback==null) throw new ArgumentNullException("callback"); close=callback; }
  public static PhaseAHandleCloseState CreateInjected(Func<string,int> callback) { return new PhaseAHandleCloseState(callback); }
  static string Category(int code) { return code==5 ? "WIN32_ACCESS_DENIED" : code==6 ? "WIN32_INVALID_HANDLE" : "WIN32_OTHER"; }
  void CloseOne(string role, out string status, out string error) {
    try { int code=close(role); status=code==0 ? "CLOSED" : "FAILED"; error=code==0 ? "NONE" : Category(code); }
    catch { status="FAILED"; error="CLOSE_EXCEPTION"; }
  }
  public PhaseAHandleCloseResult CloseObserved() {
    lock(this) {
      if(!attempted) { attempted=true; CloseOne("thread",out threadStatus,out threadError); CloseOne("process",out processStatus,out processError); }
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
  readonly IntPtr job; IntPtr process, thread; readonly PhaseAHandleCloseState closeState;
  readonly object processLock = new object();
  public int Pid { get; private set; }
  EtherPhaseAAtomic(IntPtr j, ProcessInfo p) { job=j; process=p.process; thread=p.thread; Pid=p.pid; closeState=new PhaseAHandleCloseState(CloseOwned); }
  int CloseOwned(string role) {
    lock(processLock) {
    IntPtr handle;
    if(role=="thread") { handle=thread; thread=IntPtr.Zero; }
    else if(role=="process") { handle=process; process=IntPtr.Zero; }
    else throw new ArgumentException("role");
    if(handle==IntPtr.Zero) return -1;
    if(CloseHandle(handle)) return 0;
    int error=Marshal.GetLastWin32Error(); return error==0 ? -1 : error;
    }
  }
  public object InspectRetainedProcessToken() {
    lock(processLock) {
      if(process==IntPtr.Zero) throw new InvalidOperationException("PROCESS_HANDLE_INVALID");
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
      ProcessInfo info;
      if (useSelf) Require(CreateProcessW(app,new StringBuilder(command),IntPtr.Zero,IntPtr.Zero,withPipes,0x00080404,env,temp,ref start,out info));
      else Require(CreateProcessAsUserW(token,app,new StringBuilder(command),IntPtr.Zero,IntPtr.Zero,withPipes,0x00080404,env,temp,ref start,out info));
      return new EtherPhaseAAtomic(job,info);
    } finally {
      if(initialized) DeleteProcThreadAttributeList(list);
      if(list!=IntPtr.Zero) Marshal.FreeHGlobal(list);
      if(value!=IntPtr.Zero) Marshal.FreeHGlobal(value);
      if(inherited!=IntPtr.Zero) Marshal.FreeHGlobal(inherited);
      if(env!=IntPtr.Zero) Marshal.FreeHGlobal(env);
    }
  }
  public bool InJob() { bool yes; Require(IsProcessInJob(process,job,out yes)); return yes; }
  public void Resume() { if (!InJob()) throw new InvalidOperationException("Child is not in job"); if (ResumeThread(thread)==0xffffffff) throw new Win32Exception(Marshal.GetLastWin32Error()); }
  public bool Wait(uint ms) { uint r=WaitForSingleObject(process,ms); if(r==0xffffffff) throw new Win32Exception(Marshal.GetLastWin32Error()); return r==0; }
  public bool Exited() { return Wait(0); }
  public int ExitCode() { uint code; Require(GetExitCodeProcess(process,out code)); if (code==259) throw new InvalidOperationException("Process is still active"); return unchecked((int)code); }
  public void Terminate() { Require(TerminateProcess(process,1)); }
  public PhaseAHandleCloseResult CloseObserved() { return closeState.CloseObserved(); }
  public void Dispose() { closeState.Dispose(); }
}
