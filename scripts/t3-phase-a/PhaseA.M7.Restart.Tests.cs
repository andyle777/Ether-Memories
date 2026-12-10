using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using EtherMemories.PhaseA.R16B;
namespace EtherMemories.PhaseA.M7 {
 public static partial class M7Tests {
  static readonly List<Context> restartOriginals=new List<Context>();
  public static string[] PrepareRestart(string variant){
   if(!new[]{"success","adverse","partial","cleanup-partial","cleanup-exception","historical-reread","missing-inventory","stale-generation","substitution","tamper","truncated","oversize","missing-record","wrong-pin"}.Contains(variant)||evidence==null)throw new ArgumentException("M7_FIXED_RESTART_FIXTURE_REQUIRED");
   var fault=variant=="partial"?M7OfflineFault.PartialWrite:variant=="cleanup-partial"?M7OfflineFault.CleanupPublicationPartial:variant=="cleanup-exception"?M7OfflineFault.CleanupExceptionOnce:M7OfflineFault.None;
   var c=new Context(variant=="success"?Scenario.READ_PROTECTED_AUTHORIZED:Scenario.OVERWRITE_PROTECTED_DENIED);restartOriginals.Add(c);var p=c.Manager.OpenM7Offline(c.Final,fault);c.Run();var first=c.Manager.PublishM7Offline(c.Final,variant!="success");
   string oldPath=p.ExpectationPath,oldPin=p.ExpectationPin;
   if(variant!="partial"){
    Need(first.ReadbackVerified&&p.Ready,"precleanup actual publication missing");if(variant=="cleanup-exception")Need(!c.Manager.ReconcileM6Offline(c.Final,150),"injected cleanup exception not observed");c.Close();var post=c.Manager.PublishM7CleanupOffline(c.Final);
    if(variant!="cleanup-partial"){Need(post.ReadbackVerified&&p.LaterReady,"postcleanup actual publication missing");c.Manager.CloseM7Offline(c.Final);}
   }
   string name=Path.GetFileName(p.ExpectationPath),pin=p.ExpectationPin;
   if(variant=="historical-reread"){name=Path.GetFileName(oldPath);pin=oldPin;}
   if(variant=="stale-generation")name=Path.GetFileName(oldPath);
   if(variant=="missing-inventory")name=Guid.NewGuid().ToString("N")+"-1-ready.m7trust";
   if(variant=="wrong-pin")pin=new string('0',64);
   if(new[]{"substitution","tamper","truncated","oversize","missing-record"}.Contains(variant)){
    byte[] original=File.ReadAllBytes(p.FirstArtifactPath);string saved=Path.Combine(evidence,variant+"-original.m7e");if(File.Exists(saved))throw new InvalidOperationException("M7_PRESERVE_RAW_EVIDENCE");File.WriteAllBytes(saved,original);
    if(variant=="missing-record"){
     string src=Path.GetFullPath(p.FirstArtifactPath),dst=Path.GetFullPath(Path.Combine(evidence,variant+"-moved.m7e"));if(!src.StartsWith(Path.GetFullPath(Path.Combine(p.ScopeRoot,"M7Evidence"))+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!dst.StartsWith(Path.GetFullPath(evidence)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||File.Exists(dst))throw new InvalidOperationException("M7_TEST_MOVE_BOUNDARY");File.Move(src,dst);
    }else{
     byte[] replacement;
     if(variant=="substitution"){var other=new Context();restartOriginals.Add(other);var b=other.Manager.OpenM7Offline(other.Final);other.Run();other.Manager.PublishM7Offline(other.Final);other.Close();other.Manager.CloseM7Offline(other.Final);replacement=File.ReadAllBytes(b.FirstArtifactPath);}
     else if(variant=="truncated")replacement=original.Take(original.Length-7).ToArray();else if(variant=="oversize")replacement=new byte[1048577];else{replacement=(byte[])original.Clone();replacement[replacement.Length-1]^=1;}
     File.WriteAllBytes(p.FirstArtifactPath,replacement);
    }
   }
   File.AppendAllText(Path.Combine(evidence,"restart-fixtures.tsv"),variant+"\t"+p.ScopeRoot+"\t"+name+"\t"+pin+"\t"+c.Invocation.Binding.ClaimPath+"\n");
   return new[]{p.ScopeRoot,name,pin};
  }
  public static void VerifyRestartOriginals(){foreach(var c in restartOriginals){Need(c.Claim.SequenceEqual(File.ReadAllBytes(c.Invocation.Binding.ClaimPath)),"restart changed consumed claim");int calls=c.Invocation.Configuration.Worker.Worker.OperationCalls;Reject(()=>c.Manager.DispatchM6Offline(c.Final));Need(c.Invocation.Configuration.Worker.Worker.OperationCalls==calls,"historical recovery started another request");}}
 }
}
