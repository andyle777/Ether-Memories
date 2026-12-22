using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using EtherMemories.PhaseA.M6;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;
namespace EtherMemories.PhaseA.M7 {
 public static partial class M7Tests {
  static M6OfflineContext freezeContext;
  public static void CancelDuringCapture(){var c=freezeContext;freezeContext=null;if(c!=null)c.Manager.CancelM6Offline(c);}
  public static void RunFreezeRace(){var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);c.Run();freezeContext=c.Final;Need(c.Manager.PublishM7Offline(c.Final).ReadbackVerified,"race publication failed");var o=Field<M7OfflineSnapshot>(p,"firstSnapshot").Payload.Get("observations");Need(o.Get("sourceStatus").AsString()=="ORIGINAL_OPERATION_ASSOCIATED_OFFLINE"&&!o.Get("sourceAborted").AsBool(),"signed source pair never existed under original gate");Need(c.Final.Source.Aborted,"cancellation injection missing");c.Close();c.Manager.PublishM7CleanupOffline(c.Final);c.Manager.CloseM7Offline(c.Final);Console.WriteLine("PASS actual copied-source cancellation between view and export; frozen source pair preserved");}
  public static int RunReview(){
   Test("no-unobserved-cleanup-attempt",()=>{var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);c.Run();c.Manager.PublishM7Offline(c.Final);Reject(()=>c.Manager.PublishM7CleanupOffline(c.Final));c.Close();Need(c.Manager.PublishM7CleanupOffline(c.Final).ReadbackVerified,"early rejection consumed slot");c.Manager.CloseM7Offline(c.Final);});
   Test("original-consumed-claim-digest-retained",()=>{var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);c.Run();if(evidence!=null)File.WriteAllBytes(Path.Combine(evidence,"original-consumed-claim.v1"),c.Claim);File.WriteAllText(c.Invocation.Binding.ClaimPath,"different nonempty bytes");var v=c.Manager.PublishM7Offline(c.Final);Need(!p.Ready&&!v.PublicationAttempted&&v.Error!=null,"changed claim signed as original");Need(!c.Manager.ReconcileM6Offline(c.Final,150),"changed claim released ownership");});
   Test("unregistered-evidence-rejected",()=>{var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);c.Run();c.Manager.PublishM7Offline(c.Final);c.Close();c.Manager.CloseM7Offline(c.Final);File.WriteAllText(Path.Combine(p.ScopeRoot,"M7Evidence","unregistered.txt"),"untrusted");Reject(()=>M7OfflineReader.Read(p.ScopeRoot,Path.GetFileName(p.ExpectationPath),p.ExpectationPin));});
   Test("later-required-signing-failure-not-old-current",()=>{var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);c.Run();c.Manager.PublishM7Offline(c.Final,true);string oldName=Path.GetFileName(p.ExpectationPath),oldPin=p.ExpectationPin;c.Close();Field<M7OfflineSigningLease>(p,"lease").Dispose();var v=c.Manager.PublishM7CleanupOffline(c.Final);Need(!p.LaterReady&&v.Error!=null,"signing failure absent");Reject(()=>M7OfflineReader.Read(p.ScopeRoot,Path.GetFileName(p.ExpectationPath),p.ExpectationPin));Need(M7OfflineReader.Read(p.ScopeRoot,oldName,oldPin).OfflineAdverse=="OFFLINE_TEST_FAIL","explicit historical inspection lost");});
   Test("owned-stage2-path-exists",()=>{var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);var m=typeof(PhaseAIndependentControl).GetMethod("AttachM7UntrustedStage2",BindingFlags.Instance|BindingFlags.NonPublic);Need(m!=null,"isolated Stage2 mapper has no owned durable attachment path");});
   Test("stage2-attachment-reserves-and-cannot-replace",()=>{var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);var r=c.Invocation.OriginalRequest;var record=new Hashtable{{"experiment",r.Experiment},{"attempt",r.Attempt}};c.Manager.AttachM7UntrustedStage2(c.Final,null,null,record,null,false);Reject(()=>c.Manager.AttachM7UntrustedStage2(c.Final,null,null,record,null,false));var d=new Context();d.Manager.OpenM7Offline(d.Final);lock(d.Pool.Gate)d.Pool.Charge(EtherMemories.PhaseA.M3.M3OfflineAccounting.CapacityBytes-d.Pool.Snapshot().ChargedBytes-5L*1048576);var q=d.Invocation.OriginalRequest;Reject(()=>d.Manager.AttachM7UntrustedStage2(d.Final,null,null,new Hashtable{{"experiment",q.Experiment},{"attempt",q.Attempt}},null,false));Need(d.Pool.Snapshot().Active==1,"attachment failure released ownership");});
   Test("repeat-history-is-not-new-retention",()=>{var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);c.Run();c.Manager.PublishM7Offline(c.Final);c.Close();c.Manager.CloseM7Offline(c.Final);for(int i=0;i<40;i++)Need(M7OfflineReader.Read(p.ScopeRoot,Path.GetFileName(p.ExpectationPath),p.ExpectationPin).SignatureVerified,"unchanged history rejected");});
   Test("header-checked-before-full-artifact-read",()=>{var c=new Context();var p=c.Manager.OpenM7Offline(c.Final);string path=Path.Combine(p.ScopeRoot,"M7Evidence","bad-header.m7e");File.WriteAllBytes(path,new byte[1048576]);Reject(()=>M7OwnedPaths.ReadFile(path,1048576));});
   Console.WriteLine("M7_REVIEW_GROUPS="+passed+" ASSERTIONS="+assertions+" FAILURES="+failed);return failed;
  }
 }
}
