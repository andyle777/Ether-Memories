using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using EtherMemories.PhaseA.M3;
using EtherMemories.PhaseA.R16C3B;
namespace EtherMemories.PhaseA.M7 {
 public static partial class M7Tests {
  static bool dropRequired;
  public static void DropAfterVerifiedRead(string scope){if(!dropRequired)return;dropRequired=false;foreach(var path in Directory.GetFiles(Path.Combine(scope,"M7Evidence"),"*.m7e"))File.Delete(path);}
  static Hashtable DiagnosticRecord(Context c,Hashtable final){var r=c.Invocation.OriginalRequest;var d=new Hashtable{{"experiment",r.Experiment},{"attempt",r.Attempt}};if(final!=null)d["final"]=final;return d;}
  static void Separate(Context c,Hashtable record,Hashtable final){var method=typeof(PhaseAIndependentControl).GetMethod("AttachM7UntrustedStage2WithFinal",BindingFlags.NonPublic|BindingFlags.Instance);Need(method!=null,"separate final-inspection input missing");try{method.Invoke(c.Manager,new object[]{c.Final,null,null,record,null,final,false});}catch(TargetInvocationException error){throw error.InnerException;}}
  static void FinalInspection(){
   var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);var token=new Hashtable{{"pid",123},{"admin",true}};
   c.Manager.AttachM7UntrustedStage2(c.Final,null,null,DiagnosticRecord(c,token),null,false);c.Run();Need(c.Manager.PublishM7Offline(c.Final).ReadbackVerified,"legacy capture failed");var o=Field<M7OfflineSnapshot>(p,"firstSnapshot").Payload.Get("observations");Need(M7Values.Null(o.Get("stage2FinalInspection")),"snapshot.final manufactured a separate inspection");Need(o.Get("stage2Snapshot").Get("final").Get("admin").AsBool(),"original snapshot final lost");
   var d=new Context();var q=d.Manager.OpenM7Offline(d.Final);var actual=new Hashtable{{"pid",456},{"admin",true}};Separate(d,DiagnosticRecord(d,null),actual);actual["admin"]=false;d.Run();Need(d.Manager.PublishM7Offline(d.Final).ReadbackVerified,"separate-only capture failed");var view=Field<M7OfflineSnapshot>(q,"firstSnapshot").Payload.Get("observations");Need(view.Get("stage2FinalInspection").Get("admin").AsBool()&&M7Values.Null(view.Get("stage2Snapshot").Get("final")),"separate result lost/aliased or snapshot final invented");
   var e=new Context();e.Manager.OpenM7Offline(e.Final);bool mismatch=false;try{Separate(e,DiagnosticRecord(e,new Hashtable{{"pid",789},{"admin",true}}),new Hashtable{{"pid",789},{"admin",false}});}catch(ArgumentException error){mismatch=error.Message=="M7_FINAL_INSPECTION_MISMATCH";}Need(mismatch,"inconsistent simultaneous observations accepted or wrong rejection");
   var f=new Context();var z=f.Manager.OpenM7Offline(f.Final);var same=new Hashtable{{"pid",42},{"admin",true}};Separate(f,DiagnosticRecord(f,same),same);f.Run();Need(f.Manager.PublishM7Offline(f.Final).ReadbackVerified,"matching separate/snapshot final rejected");
  }
  static void CacheHeadroom(){
   var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);c.Run();c.Manager.PublishM7Offline(c.Final);c.Close();c.Manager.CloseM7Offline(c.Final);
   Need(M7OfflineReader.Read(p.ScopeRoot,Path.GetFileName(p.ExpectationPath),p.ExpectationPin).SignatureVerified,"initial history failed");
   var pool=(M3OfflineAccounting)typeof(M7OfflineReader).GetField("recoveryAccounting",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);long target=M3OfflineAccounting.CapacityBytes-8L*1048576-16384;lock(pool.Gate)pool.Charge(target-pool.Snapshot().ChargedBytes);
   var d=new Context();var q=d.Manager.OpenM7Offline(d.Final);d.Run();d.Manager.PublishM7Offline(d.Final);d.Close();d.Manager.CloseM7Offline(d.Final);
   Reject(()=>M7OfflineReader.Read(q.ScopeRoot,Path.GetFileName(q.ExpectationPath),q.ExpectationPin));Need(pool.Snapshot().ChargedBytes==target,"new cache refusal leaked/evicted retained bytes");Need(M7OfflineReader.Read(p.ScopeRoot,Path.GetFileName(p.ExpectationPath),p.ExpectationPin).SignatureVerified,"new cache admission stranded old verified history");
  }
  static void MissingDuringEnumeration(){
   var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);c.Run();c.Manager.PublishM7Offline(c.Final,true);c.Close();c.Manager.CloseM7Offline(c.Final);File.Copy(p.FirstArtifactPath,Path.Combine(evidence,"original-before-disappearance.m7e"));dropRequired=true;bool rejected=false;
   try{M7OfflineReader.Read(p.ScopeRoot,Path.GetFileName(p.ExpectationPath),p.ExpectationPin);}catch(M7RecoveryFailure failure){rejected=true;Need(failure.OfflineAdverse=="OFFLINE_TEST_FAIL","missing required entry erased adverse floor");}
   Need(!dropRequired,"copied-source disappearance hook absent");Need(rejected,"empty enumerated required inventory was accepted");
  }
  public static int RunDelta(string mode){if(mode=="final")Test("separate-final-inspection-preserves-absence-and-independence",FinalInspection);else if(mode=="cache")Test("cache-admission-preserves-future-verification-headroom",CacheHeadroom);else if(mode=="disappearance")Test("required-entry-missing-during-enumeration-rejects",MissingDuringEnumeration);else throw new ArgumentException("DELTA_MODE_INVALID");Console.WriteLine("M8A_DELTA_GROUPS="+passed+" ASSERTIONS="+assertions+" FAILURES="+failed);return failed;}
 }
}
