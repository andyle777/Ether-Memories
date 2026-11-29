$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.EvidenceCoordinator.cs')
Add-Type -TypeDefinition @"
using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
public static class PhaseACoordinatorConcurrencyTests {
 static object Call(object c,string name,params object[] args) { return c.GetType().GetMethod(name).Invoke(c,args); }
 static void Need(bool ok,string message) { if(!ok) throw new Exception(message); }
 public static string Run(object c) {
  object owner=new object(), child=new object();
  for(int i=0;i<126;i++) { string a="a"+i; Need((bool)Call(c,"RegisterLaunch","r",a,"broker","sid",owner,child),"fill register"); object l=Call(c,"ReserveEvidence","r",a,owner,child); Need(l!=null && (bool)Call(c,"PublishEvidence",l,"r",a,owner,child,"v"),"fill publish"); }
  Need((bool)Call(c,"RegisterLaunch","r","p","broker","sid",owner,child),"register p");
  Need((bool)Call(c,"RegisterLaunch","r","last","broker","sid",owner,child),"register last");
  object prior=Call(c,"ReserveEvidence","r","p",owner,child);
  Need(prior!=null && (bool)Call(c,"PublishEvidence",prior,"r","p",owner,child,"v"),"publish 127");
  object[] leases=new object[2]; var barrier=new Barrier(2); Task[] tasks=new Task[2];
  for(int i=0;i<2;i++){int n=i;tasks[n]=Task.Run(()=>{if(!barrier.SignalAndWait(5000))throw new TimeoutException();leases[n]=Call(c,"ReserveEvidence","r","last",owner,child);});}
  Need(Task.WaitAll(tasks,5000),"reserve deadlock");Need((leases[0]==null)!=(leases[1]==null),"duplicate reservation accepted");
  object lease=leases[0]??leases[1];bool[] outcomes=new bool[2];barrier=new Barrier(2);
  tasks[0]=Task.Run(()=>{if(!barrier.SignalAndWait(5000))throw new TimeoutException();outcomes[0]=(bool)Call(c,"PublishEvidence",lease,"r","last",owner,child,"whole");});
  tasks[1]=Task.Run(()=>{if(!barrier.SignalAndWait(5000))throw new TimeoutException();outcomes[1]=(bool)Call(c,"AbortEvidence",lease);});
  Need(Task.WaitAll(tasks,5000),"publish abort deadlock");Need(outcomes[0]!=outcomes[1],"publish abort not exclusive");
  int complete=(int)c.GetType().GetProperty("CompletedCount").GetValue(c,null), pending=(int)c.GetType().GetProperty("PendingCount").GetValue(c,null);
  Need(complete+pending<=128 && pending==0,"capacity exceeded");
  object found=Call(c,"ReadEvidence","r","last");Need(outcomes[0] ? (string)found=="whole" : found==null,"partial publish");
  return "PASS production coordinator: last-slot duplicate reservation and publish-vs-abort";
 }
}
"@
for($i=0;$i -lt 10;$i++){ $c=New-Object PhaseAEvidenceCoordinator; $result=[PhaseACoordinatorConcurrencyTests]::Run($c) }
"$result; 10 bounded trials"
Add-Type -TypeDefinition @"
using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
public static class PhaseACoordinatorReaderTests {
 static object Call(object c,string name,params object[] args) { return c.GetType().GetMethod(name).Invoke(c,args); }
 static void Need(bool ok,string message) { if(!ok) throw new Exception(message); }
 public static string Run(object c) {
  object owner=new object(),child=new object();bool[] reg=new bool[2];var barrier=new Barrier(2);Task[] ts=new Task[2];
  for(int i=0;i<2;i++){int n=i;ts[n]=Task.Run(()=>{if(!barrier.SignalAndWait(5000))throw new TimeoutException();reg[n]=(bool)Call(c,"RegisterLaunch","run","same","broker","sid",owner,child);});}
  Need(Task.WaitAll(ts,5000),"register deadlock");Need(reg[0]!=reg[1],"duplicate registration");
  object lease=Call(c,"ReserveEvidence","run","same",owner,child);Need(lease!=null,"reserve");
  string[] reads=new string[2000];barrier=new Barrier(3);ts=new Task[3];
  for(int i=0;i<2;i++){int n=i;ts[n]=Task.Run(()=>{if(!barrier.SignalAndWait(5000))throw new TimeoutException();for(int j=0;j<1000;j++)reads[n*1000+j]=(string)Call(c,"ReadEvidence","run","same");});}
  ts[2]=Task.Run(()=>{if(!barrier.SignalAndWait(5000))throw new TimeoutException();Need((bool)Call(c,"PublishEvidence",lease,"run","same",owner,child,"complete"),"publish");});
  Need(Task.WaitAll(ts,5000),"reader deadlock");foreach(string s in reads)Need(s==null || s=="complete","partial read");
  Need((string)Call(c,"ReadEvidence","run","same")=="complete","missing publication");return "PASS shared duplicate registration and concurrent readers";
 }
}
"@
for($i=0;$i -lt 10;$i++){ $c=New-Object PhaseAEvidenceCoordinator; $result=[PhaseACoordinatorReaderTests]::Run($c) }
"$result; 10 bounded trials"
Add-Type -TypeDefinition @"
using System;
using System.Threading;
using System.Threading.Tasks;
public static class PhaseADuplicatePublishTests {
 static object Call(object c,string n,params object[] args){return c.GetType().GetMethod(n).Invoke(c,args);}
 public static void Run(object c){object owner=new object(),child=new object();if(!(bool)Call(c,"RegisterLaunch","r","a","broker","sid",owner,child))throw new Exception("register");object lease=Call(c,"ReserveEvidence","r","a",owner,child);bool[] ok=new bool[2];var b=new Barrier(2);Task[] t=new Task[2];for(int i=0;i<2;i++){int n=i;t[n]=Task.Run(()=>{if(!b.SignalAndWait(5000))throw new TimeoutException();ok[n]=(bool)Call(c,"PublishEvidence",lease,"r","a",owner,child,"value"+n);});}if(!Task.WaitAll(t,5000))throw new Exception("deadlock");if(ok[0]==ok[1])throw new Exception("duplicate publication");string value=(string)Call(c,"ReadEvidence","r","a");if(value!=(ok[0]?"value0":"value1"))throw new Exception("publication overwritten");}
}
"@
for($i=0;$i -lt 10;$i++){[PhaseADuplicatePublishTests]::Run((New-Object PhaseAEvidenceCoordinator))}
'PASS competing duplicate publications; 10 bounded trials'
