using System;
using System.Reflection;
using EtherMemories.PhaseA.M3;
public static class M8AccountedProfileTests {
 static MethodInfo Method(){var t=typeof(M8AccountedProfileTests).Assembly.GetType("EtherMemories.PhaseA.M8.AccountedProfile");if(t==null)throw new Exception("ACCOUNTED_PROFILE_MISSING");return t.GetMethod("ReadUntrusted",BindingFlags.NonPublic|BindingFlags.Static);}
 static object Read(M3OfflineAccounting pool,byte[] bytes){try{return Method().Invoke(null,new object[]{pool,bytes});}catch(TargetInvocationException e){throw e.InnerException;}}
 public static string Run(byte[] bytes){
  var pool=new M3OfflineAccounting();var view=Read(pool,bytes);if(view==null||pool.Snapshot().ParseBusy||pool.Snapshot().ChargedBytes<bytes.Length)throw new Exception("RESERVATION_OR_RETENTION_FAILED");
  var full=new M3OfflineAccounting();using(var hold=full.BeginEvidenceWork(M3OfflineAccounting.CapacityBytes)){try{Read(full,bytes);throw new Exception("CAPACITY_NOT_ENFORCED");}catch(InvalidOperationException){}hold.Complete(0);}
  var invalid=new M3OfflineAccounting();try{Read(invalid,new byte[]{1});throw new Exception("INVALID_PROFILE_ACCEPTED");}catch(ArgumentException){}if(invalid.Snapshot().ChargedBytes==0||invalid.Snapshot().ParseBusy)throw new Exception("UNCERTAINTY_NOT_RETAINED");
  return "PASS offline shared-pool reserve, retention, capacity denial and uncertain failure; no authority";
 }
}
