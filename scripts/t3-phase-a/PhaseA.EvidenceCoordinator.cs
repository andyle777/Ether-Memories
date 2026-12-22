using System;
using System.Collections.Generic;
using System.Text;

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
        internal object OriginalRecord;
        internal Binding(string role, string sid, object owner, object launcher) { Role=role; Sid=sid; Owner=owner; Launcher=launcher; }
    }
    private readonly object gate = new object();
    private readonly Dictionary<string,Binding> active = new Dictionary<string,Binding>(StringComparer.Ordinal);
    private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
    private readonly Dictionary<string,string> completed = new Dictionary<string,string>(StringComparer.Ordinal);
    private readonly int seenLimit, completedLimit;
    private int pending;
    // Retained original references are association data, not a LIVE capability.
    private sealed class Original {
        internal readonly object Owner,Launcher,Record;internal readonly string Snapshot;
        internal Original(object owner,object launcher,object record,string snapshot){Owner=owner;Launcher=launcher;Record=record;Snapshot=snapshot;}
    }
    private readonly Dictionary<Reservation,Original> originals=new Dictionary<Reservation,Original>();
    public const int MaximumSnapshotBytes=1048576;
    private static bool Bounded(string snapshot){return !String.IsNullOrEmpty(snapshot)&&snapshot.Length<=MaximumSnapshotBytes&&Encoding.UTF8.GetByteCount(snapshot)<=MaximumSnapshotBytes;}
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
    public int ActiveCount { get { lock(gate) return active.Count; } }
    public int SeenCount { get { lock(gate) return seen.Count; } }
    public bool IsPending(Reservation reservation){if(reservation==null)return false;lock(gate){Binding binding;return active.TryGetValue(reservation.Key,out binding)&&Object.ReferenceEquals(binding.Pending,reservation);}}
    public bool BindOriginalSource(Reservation reservation,object owner,object launcher,object record){
        if(reservation==null||record==null)return false;lock(gate){Binding binding;if(!active.TryGetValue(reservation.Key,out binding)||!Object.ReferenceEquals(binding.Pending,reservation)||!Object.ReferenceEquals(binding.Owner,owner)||!Object.ReferenceEquals(binding.Launcher,launcher)||binding.OriginalRecord!=null)return false;binding.OriginalRecord=record;return true;}
    }
    public bool PublishOriginalEvidence(Reservation reservation,string run,string attempt,object owner,object launcher,object record,string snapshot){
        if(reservation==null||record==null||!Bounded(snapshot)||Key(run,attempt)!=reservation.Key)return false;
        lock(gate){Binding binding;if(!active.TryGetValue(reservation.Key,out binding)||!Object.ReferenceEquals(binding.Pending,reservation)||!Object.ReferenceEquals(binding.Owner,owner)||!Object.ReferenceEquals(binding.Launcher,launcher)||!Object.ReferenceEquals(binding.OriginalRecord,record)||completed.ContainsKey(reservation.Key))return false;
            var original=new Original(owner,launcher,record,snapshot);originals.Add(reservation,original);completed.Add(reservation.Key,snapshot);binding.Pending=null;pending--;active.Remove(reservation.Key);return true;}
    }
    public string ReadOriginalEvidence(Reservation reservation,object owner,object launcher,object record){if(reservation==null)return null;lock(gate){Original original;if(!originals.TryGetValue(reservation,out original)||!Object.ReferenceEquals(original.Owner,owner)||!Object.ReferenceEquals(original.Launcher,launcher)||!Object.ReferenceEquals(original.Record,record))return null;return original.Snapshot;}}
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
        if(reservation==null || !Bounded(snapshot) || Key(run,attempt)!=reservation.Key) return false;
        lock(gate) {
            Binding binding;
            if(!active.TryGetValue(reservation.Key,out binding) || !Object.ReferenceEquals(binding.Owner,owner) || !Object.ReferenceEquals(binding.Launcher,launcher) || !Object.ReferenceEquals(binding.Pending,reservation) || binding.OriginalRecord!=null || completed.ContainsKey(reservation.Key)) return false;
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
