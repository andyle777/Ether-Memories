using System;
using System.Collections;
public static class PhaseASyntheticOwnershipTests {
 static void Need(bool b,string s){if(!b)throw new Exception(s);}
 static PhaseAWorkerRequest Request(){return PhaseAWorkerRequest.Parse(new Hashtable {{"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",new string('b',32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",200},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});}
 public static void Run(){
  var owner=new PhaseASyntheticOwnership();var res=new PhaseASyntheticProcessResource();var alien=new PhaseASyntheticProcessResource();var q=Request();
  Need(!owner.BeginStartup(res),"NO_RESERVATION");Need(owner.Reserve(q,res),"RESERVATION");Need(!owner.Reserve(q,res),"DUPLICATE");Need(!owner.BeginStartup(alien),"SUBSTITUTION");
  Need(owner.BeginStartup(res),"START");Need(owner.MarkTimeout(),"TIMEOUT");Need(!owner.TryRelease(res),"UNRESOLVED_STARTUP_RELEASE");
  Need(!owner.Reserve(q,alien),"RETRY");Need(owner.Acquire(res),"LATE_OWNERSHIP");Need(owner.IsRetained,"LATE_NOT_RETAINED");Need(owner.TerminalReason=="TIMEOUT_UNRESOLVED","TIMEOUT_LOST");
  Need(owner.RecordExit(res),"EXIT");Need(owner.RecordJobAccounting(res),"JOB");Need(!owner.TryRelease(res),"PENDING_IO_RELEASE");
  Need(owner.RecordIoComplete(res,"REQUEST"),"REQUEST_IO");Need(owner.RecordIoComplete(res,"RESPONSE"),"RESPONSE_IO");Need(owner.RecordIoComplete(res,"DIAGNOSTIC"),"DIAGNOSTIC_IO");
  Need(!owner.TryRelease(res),"HANDLES_UNCONFIRMED");Need(owner.RecordHandlesClosed(res),"HANDLE_CLOSE");Need(owner.TryRelease(res),"RECONCILE");Need(!owner.TryRelease(res),"DOUBLE_RELEASE");
  var race=new PhaseASyntheticOwnership();var rr=new PhaseASyntheticProcessResource();Need(race.Reserve(q,rr)&&race.BeginStartup(rr)&&race.Acquire(rr),"RACE_SETUP");Need(race.RecordExit(rr)&&race.RecordJobAccounting(rr),"RACE_OBSERVATIONS");Need(race.RecordIoComplete(rr,"REQUEST")&&race.RecordIoComplete(rr,"RESPONSE")&&race.RecordIoComplete(rr,"DIAGNOSTIC")&&race.RecordHandlesClosed(rr),"RACE_CLEANUP");int winners=0;var t1=new System.Threading.Thread(()=>{if(race.TryRelease(rr))System.Threading.Interlocked.Increment(ref winners);});var t2=new System.Threading.Thread(()=>{if(race.TryRelease(rr))System.Threading.Interlocked.Increment(ref winners);});t1.Start();t2.Start();t1.Join();t2.Join();Need(winners==1,"RACE_DOUBLE_RELEASE");Console.WriteLine("PASS concurrent release has one winner");
  Need(owner.TerminalReason=="TIMEOUT_UNRESOLVED","CLEANUP_OVERWROTE_TIMEOUT");Need(!owner.Reserve(q,res),"REPLAY");Console.WriteLine("PASS synthetic reservation, late ownership, I/O and release controls");
 }
}
