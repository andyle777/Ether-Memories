using System;
using System.Collections.Generic;

// Standalone state coordination only. This type grants no LIVE provenance.
public sealed class PhaseAEvidenceCoordinator
{
    public sealed class Reservation
    {
        internal readonly string Key;
        internal Reservation(string key) { Key = key; }
    }
    private sealed class Binding
    {
        internal readonly object Owner, Launcher;
        internal readonly string Role, Sid;
        internal Reservation Pending;
        internal Binding(string role, string sid, object owner, object launcher) { Role=role; Sid=sid; Owner=owner; Launcher=launcher; }
    }
    private readonly object gate = new object();
    private readonly Dictionary<string,Binding> active = new Dictionary<string,Binding>(StringComparer.Ordinal);
    private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
    private readonly Dictionary<string,string> completed = new Dictionary<string,string>(StringComparer.Ordinal);
    private readonly int seenLimit, completedLimit;
    private int pending;
    public PhaseAEvidenceCoordinator() : this(128,128) { }
    private PhaseAEvidenceCoordinator(int seenLimit, int completedLimit) { this.seenLimit=seenLimit; this.completedLimit=completedLimit; }
    // Test instances can only reduce, never expand, the production limits.
    public static PhaseAEvidenceCoordinator CreateForTesting(int seenLimit, int completedLimit)
    {
        if(seenLimit<1 || seenLimit>128 || completedLimit<1 || completedLimit>128) throw new ArgumentOutOfRangeException();
        return new PhaseAEvidenceCoordinator(seenLimit,completedLimit);
    }
    private static string Key(string run, string attempt)
    {
        if (String.IsNullOrWhiteSpace(run) || String.IsNullOrWhiteSpace(attempt) || run.IndexOf('\0')>=0 || attempt.IndexOf('\0')>=0) return null;
        return run + "\0" + attempt;
    }
    public int PendingCount { get { lock(gate) return pending; } }
    public int CompletedCount { get { lock(gate) return completed.Count; } }
    public bool RegisterLaunch(string run, string attempt, string role, string sid, object owner, object launcher)
    {
        string key=Key(run,attempt);
        if(key==null || String.IsNullOrWhiteSpace(role) || String.IsNullOrWhiteSpace(sid) || owner==null || launcher==null) return false;
        lock(gate) {
            if(active.Count>=32 || seen.Count>=seenLimit || seen.Contains(key)) return false;
            seen.Add(key); active.Add(key,new Binding(role,sid,owner,launcher)); return true;
        }
    }
    public Reservation ReserveEvidence(string run, string attempt, object owner, object launcher)
    {
        string key=Key(run,attempt); if(key==null) return null;
        lock(gate) {
            Binding binding;
            if(!active.TryGetValue(key,out binding) || !Object.ReferenceEquals(binding.Owner,owner) || !Object.ReferenceEquals(binding.Launcher,launcher) || binding.Pending!=null || completed.Count+pending>=completedLimit) return null;
            var lease=new Reservation(key); binding.Pending=lease; pending++; return lease;
        }
    }
    public bool AbortEvidence(Reservation reservation)
    {
        if(reservation==null) return false;
        lock(gate) {
            Binding binding;
            if(!active.TryGetValue(reservation.Key,out binding) || !Object.ReferenceEquals(binding.Pending,reservation)) return false;
            binding.Pending=null; pending--; active.Remove(reservation.Key); return true;
        }
    }
    public bool PublishEvidence(Reservation reservation, string run, string attempt, object owner, object launcher, string snapshot)
    {
        if(reservation==null || String.IsNullOrEmpty(snapshot) || Key(run,attempt)!=reservation.Key) return false;
        lock(gate) {
            Binding binding;
            if(!active.TryGetValue(reservation.Key,out binding) || !Object.ReferenceEquals(binding.Owner,owner) || !Object.ReferenceEquals(binding.Launcher,launcher) || !Object.ReferenceEquals(binding.Pending,reservation) || completed.ContainsKey(reservation.Key)) return false;
            completed.Add(reservation.Key,snapshot); binding.Pending=null; pending--; active.Remove(reservation.Key); return true;
        }
    }
    public string ReadEvidence(string run, string attempt)
    {
        string key=Key(run,attempt); if(key==null) return null;
        lock(gate) { string snapshot; return completed.TryGetValue(key,out snapshot) ? snapshot : null; }
    }
    public bool CloseBinding(string run, string attempt, object owner, object launcher)
    {
        string key=Key(run,attempt); if(key==null) return false;
        lock(gate) {
            Binding binding;
            if(!active.TryGetValue(key,out binding) || !Object.ReferenceEquals(binding.Owner,owner) || !Object.ReferenceEquals(binding.Launcher,launcher)) return false;
            if(binding.Pending!=null) { binding.Pending=null; pending--; }
            active.Remove(key); return true;
        }
    }
}
