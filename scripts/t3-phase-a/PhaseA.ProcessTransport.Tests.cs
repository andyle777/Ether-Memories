using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

public sealed class PhaseATimingLoadFixture : IDisposable {
    readonly ManualResetEvent stopped = new ManualResetEvent(false);
    readonly Thread[] threads;
    public PhaseATimingLoadFixture(int count) {
        threads = new Thread[count];
        for(int i=0;i<count;i++) {
            threads[i] = new Thread(() => {
                while(!stopped.WaitOne(0)) {
                    var clock=Stopwatch.StartNew();
                    while(clock.ElapsedMilliseconds<2)Thread.SpinWait(100);
                    stopped.WaitOne(8);
                }
            }) { IsBackground=true };
            threads[i].Start();
        }
    }
    public void Dispose() {
        stopped.Set();
        foreach(var thread in threads)thread.Join();
        stopped.Dispose();
    }
}

public sealed class PhaseAProcessFixture {
    readonly TestOperations operations;
    public PhaseAFixedTransportWorker Worker { get; private set; }

    public static string Provision() { return PhaseASyntheticAdmissionStore.Provision(); }
    public static bool NativeDenied() {
        try { new PhaseAAtomicFixedProcessOperations(null); return false; }
        catch(InvalidOperationException error) { return error.Message=="ADMISSION_AUTHORITY_UNAVAILABLE"; }
    }
    public PhaseAProcessFixture(PhaseAWorkerRequest request,string mode,string image) {
        operations=new TestOperations(request,mode,image);
        Worker=new PhaseAFixedTransportWorker(operations);
    }
    public bool LaunchEntered {get{return operations.LaunchEntered.IsSet;}}
    public bool ChildEntered {get{return operations.Resumed.IsSet;}}
    public bool WriteEntered {get{return operations.WriteEntered.IsSet;}}
    public bool OpenEntered {get{return operations.OpenEntered.IsSet;}}
    public bool ReadPending {get{return operations.ReadPending.IsSet;}}
    public int LaunchCount {get{return operations.LaunchCount;}}
    public int CloseCount {get{return operations.CloseCount;}}
    public int ProcessPid {get{return operations.ProcessPid;}}
    public bool Released {get{return operations.Release.IsSet;}}
    public void Unblock(){operations.Release.Set();}

    sealed class TestOperations : IPhaseAFixedProcessOperations, IPhaseAFixedProcess {
        readonly byte[] response;
        readonly string mode, image;
        internal readonly ManualResetEventSlim LaunchEntered=new ManualResetEventSlim(false);
        internal readonly ManualResetEventSlim Resumed=new ManualResetEventSlim(false);
        internal readonly ManualResetEventSlim ReadPending=new ManualResetEventSlim(false);
        internal readonly ManualResetEventSlim WriteEntered=new ManualResetEventSlim(false);
        internal readonly ManualResetEventSlim RequestReceived=new ManualResetEventSlim(false);
        internal readonly ManualResetEventSlim OpenEntered=new ManualResetEventSlim(false);
        internal readonly ManualResetEventSlim Release=new ManualResetEventSlim(false);
        internal int LaunchCount,CloseCount,ProcessPid;
        int handle,lastWait;
        volatile bool terminated;
        Process real;
        internal TestOperations(PhaseAWorkerRequest request,string mode,string image) {
            response=PhaseATransportProtocol.EncodeSyntheticResponse(request,true);
            if(mode=="Oversize")Array.Resize(ref response,response.Length+1);
            this.mode=mode;this.image=image;
        }
        public void CreatePair(out IntPtr read,out IntPtr write) {
            read=new IntPtr(++handle);write=new IntPtr(++handle);
        }
        public void MakePrivate(IntPtr h) {}
        public bool Close(IntPtr h){return true;}
        public IPhaseAFixedProcess CreateSuspended(IntPtr[] handles) {
            if(handles.Length!=3 || handles[0].ToInt32()!=2 ||
               handles[1].ToInt32()!=4 || handles[2].ToInt32()!=5)
                throw new Exception("WRONG_INHERITED_HANDLES");
            Interlocked.Increment(ref LaunchCount);
            LaunchEntered.Set();
            if(mode=="DelayedStartup")AwaitRelease();
            if(mode=="Real"){
                var start=new ProcessStartInfo(image);
                start.UseShellExecute=false;
                start.CreateNoWindow=true;
                start.RedirectStandardInput=true;
                start.RedirectStandardOutput=true;
                start.RedirectStandardError=true;
                real=Process.Start(start);
                if(real==null)throw new Exception("FIXTURE_START_FAILED");
                ProcessPid=real.Id;
            }
            return this;
        }
        public Stream OpenRead(IntPtr h){
            if(real!=null)return h.ToInt32()==1?real.StandardOutput.BaseStream:real.StandardError.BaseStream;
            if(h.ToInt32()==3)return new ReadyStream(this);
            return new ResponseStream(this);
        }
        public Stream OpenRequest(IntPtr h){
            if(h.ToInt32()!=6)throw new Exception("WRONG_REQUEST_HANDLE");
            OpenEntered.Set();
            if(mode=="DelayedOpen")AwaitRelease();
            return real!=null?real.StandardInput.BaseStream:new RequestStream(this);
        }
        public void Resume(){Resumed.Set();}
        public bool Wait(int ms){
            if(real!=null)return real.WaitForExit(ms);
            if(mode=="DelayedOpen")return terminated;
            if(mode=="LateException" && ms>0 && Interlocked.Increment(ref lastWait)==1){
                AwaitRelease();
                throw new IOException("INJECTED_LATE_EXCEPTION");
            }
            if(mode=="Blocked" || mode=="LateException" || mode=="CleanupFailed" || mode=="LateAck")
                return Release.Wait(ms);
            return true;
        }
        public int ExitCode(){return real==null?0:real.ExitCode;}
        public void Terminate(){
            if(real!=null && !real.HasExited)real.Kill();
            terminated=true;
            if(mode=="DelayedOpen")RequestReceived.Set();
        }
        public bool JobEmpty(){return mode!="JobPending" || Release.IsSet;}
        public void Close(){
            Interlocked.Increment(ref CloseCount);
            if(mode=="CleanupFailed")throw new IOException("INJECTED_CLOSE_FAILURE");
            if(real!=null)real.Dispose();
        }
        void AwaitRelease(){if(!Release.Wait(10000))throw new IOException("FIXTURE_RELEASE_MISSING");}

        sealed class RequestStream : MemoryStream {
            readonly TestOperations test;
            internal RequestStream(TestOperations test){this.test=test;}
            public override void Write(byte[] buffer,int offset,int count){
                test.WriteEntered.Set();
                if(test.mode=="PendingWrite")test.AwaitRelease();
                base.Write(buffer,offset,count);
            }
            protected override void Dispose(bool disposing){
                if(disposing)test.RequestReceived.Set();
                base.Dispose(disposing);
            }
        }
        sealed class ReadyStream : MemoryStream {
            readonly TestOperations test;
            internal ReadyStream(TestOperations test){this.test=test;PhaseAEtlPipes.WriteStartupMarker(this);Position=0;}
            public override int Read(byte[] buffer,int offset,int count){
                if(!test.Resumed.Wait(10000))throw new IOException("FIXTURE_RESUME_MISSING");
                if(Position==0 && test.mode=="LateAck")Thread.Sleep(450);
                return base.Read(buffer,offset,count);
            }
        }
        sealed class ResponseStream : MemoryStream {
            readonly TestOperations test;
            internal ResponseStream(TestOperations test) : base(test.response,false){this.test=test;}
            public override int Read(byte[] buffer,int offset,int count){
                if(!test.RequestReceived.Wait(10000))throw new IOException("FIXTURE_REQUEST_MISSING");
                if(test.mode=="DelayedOpen" && test.terminated)return 0;
                int prefix=PhaseATransportProtocol.MaxResponseBytes-1;
                if(Position<prefix)count=Math.Min(count,prefix-(int)Position);
                else if(test.mode=="Blocked" || test.mode=="PendingRead" || test.mode=="CleanupFailed" || test.mode=="LateAck"){
                    test.ReadPending.Set();
                    test.AwaitRelease();
                }
                return base.Read(buffer,offset,count);
            }
        }
    }
}
