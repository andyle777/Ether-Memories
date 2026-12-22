using System;
using System.Text;
using System.Threading;
using System.Collections.Generic;
public static class M5SourceTests {
 static int count;
 static void Need(bool value,string name){if(!value)throw new Exception(name);count++;}
 public static int Run(){
  var c=new PhaseAEvidenceCoordinator();var owner=new object();var child=new object();var record=new object();
  Need(c.RegisterLaunch("E","T","broker","untrusted-offline-sid",owner,child),"register");
  var r=c.ReserveEvidence("E","T",owner,child);Need(r!=null,"reserve");
  Need(c.BindOriginalSource(r,owner,child,record),"bind-original");
  Need(!c.BindOriginalSource(r,owner,child,new object()),"rebind-denied");
  Need(!c.PublishEvidence(r,"E","T",owner,child,"copied"),"generic-cannot-publish-original");
  Need(!c.PublishOriginalEvidence(r,"E","T",owner,child,new object(),"x"),"copied-record-denied");
  Need(!c.PublishOriginalEvidence(r,"E","T",new object(),child,record,"x"),"wrong-owner-denied");
  Need(!c.PublishOriginalEvidence(r,"E","other",owner,child,record,"x"),"wrong-attempt-denied");
  Need(c.PublishOriginalEvidence(r,"E","T",owner,child,record,"partial/adverse/offline"),"publish");
  Need(c.ReadOriginalEvidence(r,owner,child,record)=="partial/adverse/offline","read-original");
  Need(c.ReadOriginalEvidence(r,owner,child,new object())==null,"reconstruction-denied");
  Need(new PhaseAEvidenceCoordinator().ReadOriginalEvidence(r,owner,child,record)==null,"other-coordinator-denied");
  Need(!c.PublishOriginalEvidence(r,"E","T",owner,child,record,"overwritten"),"duplicate-denied");
  Need(!c.IsPending(r)&&!c.AbortEvidence(r),"published-not-pending");
  Need(c.ReadOriginalEvidence(r,owner,child,record)=="partial/adverse/offline","abort-keeps-adverse");
  Need(!c.RegisterLaunch("E","T","broker","sid",owner,child),"replay-denied");
  var abort=new PhaseAEvidenceCoordinator();Need(abort.RegisterLaunch("E","A","broker","sid",owner,child),"abort-register");var ar=abort.ReserveEvidence("E","A",owner,child);Need(abort.AbortEvidence(ar),"abort");Need(!abort.RegisterLaunch("E","A","broker","sid",owner,child),"abort-no-seen-refund");
  var size=new PhaseAEvidenceCoordinator();Need(size.RegisterLaunch("E","size","broker","sid",owner,child),"size-register");var sr=size.ReserveEvidence("E","size",owner,child);Need(!size.PublishEvidence(sr,"E","size",owner,child,new string('x',1048577)),"oversize-rejected");Need(size.IsPending(sr),"oversize-retains-reservation");Need(!size.PublishEvidence(sr,"E","size",owner,child,new string('\u20ac',400000)),"utf8-oversize-rejected");Need(size.AbortEvidence(sr),"size-abort");
  var concurrent=PhaseAEvidenceCoordinator.CreateForTesting(128,8);int published=0;var threads=new List<Thread>();
  for(int i=0;i<64;i++){int n=i;var thread=new Thread(()=>{var o=new object();var l=new object();if(!concurrent.RegisterLaunch("CE",n.ToString(),"role","sid",o,l))return;var lease=concurrent.ReserveEvidence("CE",n.ToString(),o,l);if(lease!=null){if(concurrent.PublishEvidence(lease,"CE",n.ToString(),o,l,"offline"))Interlocked.Increment(ref published);else throw new Exception("reserved-publication-failed");}else concurrent.CloseBinding("CE",n.ToString(),o,l);});threads.Add(thread);thread.Start();}
  foreach(var t in threads)t.Join();Need(published==8&&concurrent.CompletedCount==8&&concurrent.PendingCount==0,"atomic-capacity");Need(concurrent.SeenCount<=128&&concurrent.ActiveCount==0,"limits-retained");
  Console.WriteLine("M5_SOURCE_ASSERTIONS="+count+" FAILURES=0 EVIDENCE=UNTRUSTED_OFFLINE_STATE_NOT_NATIVE");return count;
 }
}
