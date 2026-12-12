using System;
using System.Reflection;
using System.Threading;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.M3;
public static class M8ManagerPreparationTests {
 static MethodInfo Get(string name){var m=typeof(PhaseAIndependentControl).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance);if(m==null)throw new Exception("MANAGER_PREPARATION_MISSING:"+name);return m;}
 static object Call(PhaseAIndependentControl owner,string name,object[] args){try{return Get(name).Invoke(owner,args);}catch(TargetInvocationException e){throw e.InnerException;}}
 static void Need(bool b,string s){if(!b)throw new Exception(s);}
 public static string Run(){
  var q=new M1Request(new string('a',32),new string('b',32),Scenario.READ_PROTECTED_AUTHORIZED,10000);var owner=new PhaseAIndependentControl(30000);var foreign=new PhaseAIndependentControl(30000);object[] args={q,null};
  Need((string)Call(owner,"PrepareM8Guarded",args)=="AUTHORITY_NOT_PROVISIONED","DENIAL_REQUIRED");object p=args[1];Need(p!=null,"PREPARATION_MISSING");
  Need((bool)Call(owner,"OwnsM8Preparation",new object[]{p,q}),"ORIGINAL_NOT_OWNED");Need(!(bool)Call(foreign,"OwnsM8Preparation",new object[]{p,q}),"FOREIGN_ACCEPTED");
  var other=new M1Request(new string('a',32),new string('b',32),Scenario.READ_PROTECTED_AUTHORIZED,10000);Need(!(bool)Call(owner,"OwnsM8Preparation",new object[]{p,other}),"COPIED_REQUEST_ACCEPTED");
  Need((long)Call(owner,"M8ReservedBytes",new object[]{p})==8L*1048576,"RESERVATION_NOT_RETAINED");Need(!(bool)Call(foreign,"ReconcileM8Preparation",new object[]{p,1000}),"FOREIGN_RECONCILED");
  Need((bool)Call(owner,"ReconcileM8Preparation",new object[]{p,5000}),"ORIGINAL_RECONCILE_FAILED");Need(!(bool)Call(owner,"OwnsM8Preparation",new object[]{p,q}),"RECONCILED_STILL_OWNED");
  var constrained=new PhaseAIndependentControl(30000);var pool=(M3OfflineAccounting)typeof(PhaseAIndependentControl).GetField("m8PreparationAccounting",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(constrained);for(int i=0;i<8;i++)pool.Reserve(new object());object[] blocked={q,null};string blockedStatus=(string)Call(constrained,"PrepareM8Guarded",blocked);Need(blockedStatus=="M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE","CAPACITY_NOT_DENIED:"+blockedStatus);Need((bool)Call(constrained,"ReconcileM8Preparation",new object[]{blocked[1],5000}),"CAPACITY_RECONCILE_FAILED");
  var expired=new PhaseAIndependentControl(1);Thread.Sleep(30);object[] late={q,null};string status=(string)Call(expired,"PrepareM8Guarded",late);Need(status=="AGGREGATE_EXPIRED"||status=="TIMEOUT_UNRESOLVED","EXPIRED_ACCEPTED:"+status);
  return "PASS manager/request ownership, retained logical budget, foreign rejection, byte-capacity denial, reconciliation, deadline and fail-closed preparation";
 }
}
