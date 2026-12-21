using System;
using System.IO;
using System.Threading;

// Internal transport primitive only. It supplies no launcher or LIVE authority.
internal sealed class PhaseARequestWriter {
    private readonly object gate = new object();
    private readonly ManualResetEvent completed = new ManualResetEvent(false);
    private readonly Stream endpoint;
    private readonly Func<bool> beforeDeadline;
    private byte[] request;
    private Thread worker;
    private string result = "REQUEST_RESERVED", decision;
    private bool closed, streamClosed;
    internal string State { get { lock(gate) { return decision ?? result; } } }
    internal PhaseARequestWriter(Stream endpoint, byte[] request) : this(endpoint,request,null) {}
    internal PhaseARequestWriter(Stream endpoint, byte[] request, Func<bool> beforeDeadline)
      : this(endpoint,request,beforeDeadline,bytes=>PhaseATransportProtocol.DecodeRequest(bytes)) {}
    internal PhaseARequestWriter(Stream endpoint,byte[] request,Func<bool> beforeDeadline,Action<byte[]> validate) {
        if (endpoint == null || !endpoint.CanWrite || request == null) throw new ArgumentException("REQUEST_INVALID");
        byte[] detached = (byte[])request.Clone();
        if(detached.Length>8192||validate==null)throw new ArgumentException("REQUEST_BOUND_INVALID");
        validate(detached);
        this.endpoint = endpoint;
        this.request = detached;
        this.beforeDeadline = beforeDeadline;
    }
    internal void Start() {
        lock (gate) {
            if (worker != null || closed) throw new InvalidOperationException("REQUEST_ALREADY_STARTED");
            worker = new Thread(WriteRequest); worker.IsBackground = true;
            result = "WRITE_STARTED";
            try { worker.Start(); } catch { result = "WRITE_FAILED"; completed.Set(); throw; }
        }
    }
    private void WriteRequest() {
        string outcome = "WRITE_COMPLETED";
        try {
            // Stream.Write is all-or-throw; one-byte writes also exercise bounded chunks.
            for (int i = 0; i < request.Length; i++) {
                if(beforeDeadline!=null && !beforeDeadline())throw new TimeoutException("PROCESS_DEADLINE_EXPIRED");
                endpoint.Write(request, i, 1);
            }
            if(beforeDeadline!=null && !beforeDeadline())throw new TimeoutException("PROCESS_DEADLINE_EXPIRED");
            endpoint.Flush();
        } catch { outcome = "WRITE_FAILED"; }
        try { endpoint.Dispose(); streamClosed = true; } catch { outcome = "WRITE_FAILED"; }
        lock (gate) { result = outcome; }
        completed.Set();
    }
    internal string WaitDecision(int milliseconds) {
        if (milliseconds < 0) throw new ArgumentOutOfRangeException("milliseconds");
        lock (gate) { if (worker == null) throw new InvalidOperationException("REQUEST_NOT_STARTED"); if (decision != null) return decision; }
        bool signalled = completed.WaitOne(milliseconds);
        lock (gate) {
            if (decision == null) decision = signalled ? result : "WRITE_UNRESOLVED";
            return decision;
        }
    }
    internal bool WaitWorker(int milliseconds) {
        if (milliseconds < 0) throw new ArgumentOutOfRangeException("milliseconds");
        Thread thread; lock (gate) { thread = worker; }
        return thread != null && thread.Join(milliseconds);
    }
    internal bool TryClose() {
        lock (gate) {
            if (closed) return true;
            if (worker == null || worker.IsAlive || !completed.WaitOne(0) || !streamClosed) return false;
            request = null; closed = true; return true;
        }
    }
}
