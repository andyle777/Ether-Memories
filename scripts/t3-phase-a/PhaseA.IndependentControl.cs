using System;
using System.Diagnostics;
using System.Threading;

// Synthetic control-plane primitive. It is not a native process supervisor,
// does not authenticate a worker, and never claims resource cleanup.
public interface IPhaseAControlledWorker { void Execute(); }
internal interface IPhaseARetainedTransportWorker { }
internal interface IPhaseAControllerDecisionReceiver { void OnControllerDecision(string decision); }
internal interface IPhaseAControllerEntryReceiver { void OnControllerEntry(); }
internal interface IPhaseAProcessDeadlineReceiver { void SetProcessDeadline(Stopwatch clock, long deadline); }

public sealed class PhaseAWorkerRequest
{
    public string Experiment { get; private set; }
    public string Attempt { get; private set; }
    public int BudgetMs { get; private set; }
    private PhaseAWorkerRequest(string experiment, string attempt, int budget)
    { Experiment = experiment; Attempt = attempt; BudgetMs = budget; }
    private static bool Hex32(object value)
    {
        string text = value as string;
        if (text == null || text.Length != 32) return false;
        foreach (char c in text) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
        return true;
    }
    public static PhaseAWorkerRequest Parse(System.Collections.IDictionary fields)
    {
        if (fields == null || fields.GetType() != typeof(System.Collections.Hashtable) || fields.Count != 7) throw new ArgumentException("INVALID_REQUEST");
        var required = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal)
            { "schema", "experiment", "attempt", "operation", "budgetMs", "role", "source" };
        foreach (object key in fields.Keys)
            if (!(key is string) || !required.Remove((string)key)) throw new ArgumentException("INVALID_REQUEST");
        // Read every primitive once before validation; the caller retains its map.
        object schema=fields["schema"], experiment=fields["experiment"], attempt=fields["attempt"];
        object operation=fields["operation"], budget=fields["budgetMs"], role=fields["role"], source=fields["source"];
        if (required.Count != 0 || !(schema is string) || (string)schema != "phasea.worker.synthetic.v1" ||
            !Hex32(experiment) || !Hex32(attempt) ||
            !(operation is string) || (string)operation != "CONTROLLED_WAIT" ||
            !(role is string) || (string)role != "SYNTHETIC" ||
            !(source is string) || (string)source != "SYNTHETIC" ||
            !(budget is int) || (int)budget < 1 || (int)budget > 60000)
            throw new ArgumentException("INVALID_REQUEST");
        return new PhaseAWorkerRequest((string)experiment, (string)attempt, (int)budget);
    }
}

// Only this sealed synthetic worker is eligible for in-process dispatch.
public sealed class PhaseASyntheticWorker : IPhaseAControlledWorker
{
    public readonly ManualResetEvent Entered = new ManualResetEvent(false);
    public readonly ManualResetEvent Release = new ManualResetEvent(false);
    public readonly ManualResetEvent Finished = new ManualResetEvent(false);
    public bool ThrowAfterRelease;
    public void Execute()
    {
        Entered.Set();
        try { if (!Release.WaitOne(4000)) throw new Exception("release timeout"); if (ThrowAfterRelease) throw new Exception("injected"); }
        finally { Finished.Set(); }
    }
}
public sealed partial class PhaseAIndependentControl
{
    private readonly object gate = new object();
    private readonly System.Collections.Generic.HashSet<string> attempts = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
    private readonly Stopwatch aggregate = Stopwatch.StartNew();
    private readonly long budgetTicks;
    private string state = "READY";
    private bool workerStarted;
    private bool threadStartConfirmed;
    private bool retainedReleased;
    private bool decisionCompleted;
    private long reservationTimestamp, creationTimestamp, dispatchTimestamp, decisionTimestamp, deadlineTimestamp;
    private long deadlineUncertaintyTicks;
    private Thread retainedThread;
    private IPhaseAControlledWorker retainedWorker;
    private ManualResetEvent retainedCompletion;

    public static long MillisecondsToTicks(int milliseconds, long frequency)
    {
        if (milliseconds < 1 || milliseconds > 60000 || frequency < 1) throw new ArgumentOutOfRangeException();
        decimal ticks = decimal.Truncate((decimal)milliseconds * frequency / 1000m);
        if (ticks < 1 || ticks > long.MaxValue) throw new OverflowException();
        return (long)ticks;
    }
    public static bool CompletedBeforeDeadline(long completed, long deadline)
    { return completed >= 0 && deadline > 0 && completed < deadline; }
    public static bool EligibleAtPublication(long completed, long observed, long deadline)
    { return CompletedBeforeDeadline(completed, deadline) && observed >= completed && observed < deadline; }
    public static long BoundedAttemptDeadline(long start, long attempt, long aggregateLimit)
    {
        if(start < 0 || attempt < 1 || aggregateLimit < 1) throw new ArgumentOutOfRangeException();
        if(start >= aggregateLimit || attempt >= aggregateLimit - start) return aggregateLimit;
        return start + attempt;
    }
    public PhaseAIndependentControl(int budgetMilliseconds)
    {
        if (budgetMilliseconds < 1 || budgetMilliseconds > 60000)
            throw new ArgumentOutOfRangeException("budgetMilliseconds");
        budgetTicks = MillisecondsToTicks(budgetMilliseconds, Stopwatch.Frequency);
    }

    public long ReservationTimestamp { get { lock(gate) return reservationTimestamp; } }
    public long CreationTimestamp { get { lock(gate) return creationTimestamp; } }
    public long DispatchTimestamp { get { lock(gate) return dispatchTimestamp; } }
    public long DecisionTimestamp { get { lock(gate) return decisionTimestamp; } }
    public long DeadlineTimestamp { get { lock(gate) return deadlineTimestamp; } }
    public long DeadlineUncertaintyTicks { get { lock(gate) return deadlineUncertaintyTicks; } }
    public string State { get { lock (gate) return state; } }
    public bool WorkerStarted { get { lock (gate) return workerStarted; } }

    // Releases only managed references owned by this synthetic controller.
    // It does not assert process, job, I/O or native resource cleanup.
    public bool TryReleaseCompletedWorker()
    {
        lock (gate)
        {
            if (retainedWorker is IPhaseARetainedTransportWorker) return false;
            if (retainedReleased || !threadStartConfirmed || !decisionCompleted || retainedThread == null || retainedThread.IsAlive) return false;
            retainedCompletion.Dispose();
            retainedCompletion = null;
            retainedThread = null;
            retainedWorker = null;
            retainedReleased = true;
            return true;
        }
    }
    public string RunRequest(PhaseAWorkerRequest request, object worker, bool ownershipEstablished)
    {
        if (request == null) return "INVALID_REQUEST";
        if (worker == null || worker.GetType() != typeof(PhaseASyntheticWorker)) return "WORKER_TYPE_REJECTED";
        long attemptStarted;
        lock (gate)
        {
            string key = request.Experiment + ":" + request.Attempt;
            if (attempts.Contains(key)) return "ATTEMPT_REPLAY";
            if (state != "READY") return "RESOURCE_UNRESOLVED";
            attempts.Add(key); reservationTimestamp=Stopwatch.GetTimestamp(); attemptStarted=aggregate.ElapsedTicks;
        }
        return RunWorker((IPhaseAControlledWorker)worker, request.BudgetMs, ownershipEstablished, false, attemptStarted);
    }
    partial void OnWorkerDecision(IPhaseAControlledWorker worker, string decision);
    partial void OnWorkerEntry(IPhaseAControlledWorker worker);
    private string RunWorker(IPhaseAControlledWorker worker, int attemptMilliseconds, bool ownershipEstablished, bool reserved, long attemptStarted)
    {
        if (worker == null) return "WORKER_TYPE_REJECTED";
        if (attemptMilliseconds < 1 || attemptMilliseconds > 60000)
            return "INVALID_ARGUMENT";
        long deadline;
        var completion = new ManualResetEvent(false);
        bool finished = false;
        bool failed = false;
        long finishedAt = 0;
        lock (gate)
        {
            if (state != (reserved ? "RESERVED" : "READY")) { completion.Dispose(); return "RESOURCE_UNRESOLVED"; }
            if (!ownershipEstablished) { state = "OWNERSHIP_UNCONFIRMED"; completion.Dispose(); return state; }
            long now = aggregate.ElapsedTicks;
            if (now < attemptStarted) { state = "CLOCK_UNVERIFIED"; completion.Dispose(); return state; }
            long attemptTicks = MillisecondsToTicks(attemptMilliseconds, Stopwatch.Frequency);
            deadline = BoundedAttemptDeadline(attemptStarted, attemptTicks, budgetTicks);
            // Project the existing Stopwatch deadline onto the timestamp domain.
            // This observation does not change the deadline used for decisions.
            long sampleBefore = Stopwatch.GetTimestamp();
            long elapsedSample = aggregate.ElapsedTicks;
            long sampleAfter = Stopwatch.GetTimestamp();
            deadlineTimestamp = sampleBefore + (deadline - elapsedSample);
            deadlineUncertaintyTicks = sampleAfter - sampleBefore;
            if (now >= deadline) { state = now >= budgetTicks ? "AGGREGATE_EXPIRED" : "TIMEOUT_UNRESOLVED"; decisionTimestamp=Stopwatch.GetTimestamp(); OnWorkerDecision(worker,state); completion.Dispose(); return state; }
            var processWorker = worker as IPhaseAProcessDeadlineReceiver;
            if (processWorker != null) processWorker.SetProcessDeadline(aggregate, deadline);
            state = "RUNNING";
            retainedWorker = worker;
            retainedCompletion = completion;
        }
        Thread thread = new Thread(() =>
        {
            lock (gate) { if (state != "RUNNING" || aggregate.ElapsedTicks >= deadline) { if (state == "RUNNING") state = "TIMEOUT_UNRESOLVED"; completion.Set(); return; } workerStarted = true; OnWorkerEntry(worker); }
            bool error = false;
            try { worker.Execute(); } catch { error = true; }
            lock (gate)
            {
                finishedAt = aggregate.ElapsedTicks;
                failed = error;
                finished = true;
            }
            completion.Set();
        });
        thread.IsBackground = true;
        lock (gate) { retainedThread = thread; creationTimestamp=Stopwatch.GetTimestamp(); dispatchTimestamp=Stopwatch.GetTimestamp(); }
        try { thread.Start(); lock (gate) threadStartConfirmed = true; }
        catch { lock (gate) { state = "START_UNCONFIRMED"; return state; } }

        while (true)
        {
            long left = deadline - aggregate.ElapsedTicks;
            if (left > 0)
            {
                long ms = (long)decimal.Ceiling((decimal)left * 1000m / Stopwatch.Frequency);
                completion.WaitOne((int)Math.Min(ms, 60000));
            }
            lock (gate)
            {
                if (finished)
                {
                    if (!EligibleAtPublication(finishedAt, aggregate.ElapsedTicks, deadline)) state = "TIMEOUT_UNRESOLVED";
                    else state = failed ? "WORKER_FAILED_UNRESOLVED" : "WORKER_COMPLETE_CLEANUP_UNVERIFIED";
                    decisionCompleted = true; decisionTimestamp=Stopwatch.GetTimestamp(); OnWorkerDecision(worker, state); return state;
                }
                if (aggregate.ElapsedTicks >= deadline) { state = "TIMEOUT_UNRESOLVED"; decisionCompleted = true; decisionTimestamp=Stopwatch.GetTimestamp(); OnWorkerDecision(worker, state); return state; }
            }
        }
    }

    // Only the cleanup worker calls this method. Join must stay outside gate.
    internal bool WaitForFixedProcessWorker(IPhaseAControlledWorker worker, int milliseconds)
    {
        return WaitForFixedProcessWorker(worker, milliseconds, null);
    }

    internal bool WaitForFixedProcessWorker(IPhaseAControlledWorker worker, int milliseconds, Stopwatch cleanupClock)
    {
        Thread thread;
        if (cleanupClock == null) Monitor.Enter(gate);
        else if (!Monitor.TryEnter(gate, WorkerJoinTimeLeft(milliseconds, cleanupClock))) return false;
        try
        {
            if (retainedWorker == null) return retainedThread == null;
            if (retainedWorker != worker || !threadStartConfirmed || !decisionCompleted) return false;
            thread = retainedThread;
        }
        finally { Monitor.Exit(gate); }
        int remaining = cleanupClock == null ? milliseconds : WorkerJoinTimeLeft(milliseconds, cleanupClock);
        return thread != null && thread.Join(remaining);
    }
    static int WorkerJoinTimeLeft(int milliseconds, Stopwatch cleanupClock)
    {
        return (int)Math.Max(0, milliseconds - cleanupClock.ElapsedMilliseconds);
    }

    internal void ReleaseFixedProcessWorker(IPhaseAControlledWorker worker)
    {
        lock (gate)
        {
            if (retainedWorker != worker || retainedThread == null || retainedThread.IsAlive) return;
            retainedCompletion.Dispose();
            retainedCompletion = null;
            retainedThread = null;
            retainedWorker = null;
        }
    }
}
// Fixed synthetic adapter: no arbitrary callbacks, process handles, or LIVE authority.
public sealed class PhaseAAggregateSyntheticAdapter
{
    private readonly PhaseAIndependentControl control;
    private readonly PhaseAWorkerRequest request;
    private readonly PhaseASyntheticWorker worker;
    public PhaseAAggregateSyntheticAdapter(int aggregateBudgetMs, PhaseAWorkerRequest request, PhaseASyntheticWorker worker)
    {
        if (request == null || worker == null) throw new ArgumentException("INVALID_SYNTHETIC_ADAPTER");
        this.request = request;
        this.worker = worker;
        control = new PhaseAIndependentControl(aggregateBudgetMs);
    }
    public int AttemptBudgetMs { get { return request.BudgetMs; } }
    public bool WorkerStarted { get { return control.WorkerStarted; } }
    public string State { get { return control.State; } }
    public string Run() { return control.RunRequest(request, worker, true); }
    public bool TryReleaseCompletedWorker() { return control.TryReleaseCompletedWorker(); }
}
