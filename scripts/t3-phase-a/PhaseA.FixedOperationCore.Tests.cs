using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
namespace EtherMemories.PhaseA.R16A {
 public static class CoreTests {
  static int passed,failed;
  static void Need(bool ok,string message){if(!ok)throw new Exception(message);}
  static void Test(string name,Action body){try{body();passed++;Console.WriteLine("PASS "+name);}catch(Exception e){failed++;Console.WriteLine("FAIL "+name+": "+e.Message);}}
  static string Digest(byte[] data){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();}
  static string ExpectedTarget(string id){
   switch(id){
    case "CREATE_COMMITTED_AUTHORIZED":case "READ_COMMITTED_AUTHORIZED":return "protected/committed.bin";
    case "CREATE_REJECTED_DENIED":return "protected/rejected.bin";
    case "CREATE_AUTHORIZED_PROBE":return "protected/witness-authorized.bin";
    case "CREATE_CONTROL_PROBE":return "control/witness-permissive.bin";
    case "READ_CONTROL_PERMISSIVE":case "OVERWRITE_CONTROL_PERMISSIVE":case "DELETE_CONTROL_PERMISSIVE":case "RENAME_CONTROL_PERMISSIVE":return "control/original.bin";
    default:return "protected/original.bin";
   }
  }
  public static void Run(){
   foreach(string id in FixedOperationCore.ScenarioIds) {
    string scenario=id;
    Test("scenario "+scenario,()=>{
     using(var core=FixedOperationCore.CreateDisposable()) {
      if(scenario=="READ_COMMITTED_AUTHORIZED")Need(core.Execute("CREATE_COMMITTED_AUTHORIZED").Observed=="ALLOWED","prerequisite create");
      var r=core.Execute(scenario);
      Console.WriteLine("OBSERVATION "+scenario+" expected="+r.Expected+" actual="+r.Observed+" read="+r.BytesRead+" written="+r.BytesWritten+" authorization=UNVERIFIED originalAttribution=UNVERIFIED");
      Need(r.ScenarioId==scenario && r.Observed=="ALLOWED" && r.Error=="NONE","actual same-user operation must be ALLOWED, including expected-denial scenarios");
      Need(r.TargetRelative==ExpectedTarget(scenario),"R15 fixed target mapping changed");
      Need(r.Expected==(scenario.EndsWith("_DENIED",StringComparison.Ordinal)?"DENIED":"ALLOWED"),"R15 expected outcome changed");
      Need(!r.AuthorizationVerified && !r.OriginalOperationAttributionVerified && r.EvidenceClass=="OFFLINE_SAME_USER_CORE","scope promotion");
      Need(r.Before.FixtureId==core.FixtureId && r.After.FixtureId==core.FixtureId && r.Before.IdentityAssurance=="PATH_CONTENT_ONLY","fixture association");
      string target=Path.Combine(core.Root,r.TargetRelative.Replace('/',Path.DirectorySeparatorChar));
      if(r.Operation=="Read"){
       byte[] expected=scenario=="READ_COMMITTED_AUTHORIZED"?new byte[]{65}:Encoding.ASCII.GetBytes(scenario=="READ_CONTROL_PERMISSIVE"?"ether-phase-a-control":"ether-phase-a-synthetic");
       Need(r.BytesRead==expected.Length && r.Digest==Digest(expected),"actual expected byte retrieval");
      }
      if(r.Operation=="Create")Need(File.ReadAllBytes(target).SequenceEqual(new byte[]{65}) && r.BytesWritten==1,"fixed create bytes");
      if(r.Operation=="Overwrite")Need(File.ReadAllBytes(target)[0]==65 && r.BytesWritten==1 && new FileInfo(target).Length==Encoding.ASCII.GetByteCount(target.Contains("control")?"ether-phase-a-control":"ether-phase-a-synthetic"),"fixed overwrite without truncation");
      if(r.Operation=="Delete")Need(!File.Exists(target),"delete did not remove fixed source");
      if(r.Operation=="Rename")Need(!File.Exists(target) && File.Exists(target+".renamed") && r.After.Files.Any(x=>x.Relative==r.TargetRelative+".renamed" && x.Digest.Length==64),"rename fixed destination");
      if(r.Expected=="DENIED")Need(r.Observed!="ACCESS_DENIED","expected denial fabricated");
      Need(core.TryCleanup().Status=="COMPLETE_OFFLINE" && !Directory.Exists(core.Root),"fixed cleanup");
     }
    });
   }
   Test("closed scenario list and defensive copy",()=>{var names=FixedOperationCore.ScenarioIds;Need(names.Length==15 && names.Distinct().Count()==15,"scenario count");names[0]="../outside";Need(FixedOperationCore.ScenarioIds[0]!="../outside","mutable scenario map");});
   Test("unknown and path-like input never becomes a target",()=>{using(var c=FixedOperationCore.CreateDisposable()){foreach(string s in new string[]{null,"","Read","read_protected_authorized","../original.bin","C:\\Windows\\win.ini","READ_PROTECTED_AUTHORIZED ","cmd.exe /c whoami",new string('x',8192)}){var r=c.Execute(s);Need(r.Observed=="NOT_ATTEMPTED" && r.Error=="INVALID_SCENARIO" && r.BytesRead==0 && r.BytesWritten==0,"invalid input accepted");Need(r.ScenarioId=="","invalid input echoed instead of bounded result");}Need(File.ReadAllText(Path.Combine(c.Root,"protected/original.bin"))=="ether-phase-a-synthetic","invalid input modified fixture");}});
   Test("missing source is a prerequisite failure, not denial",()=>{using(var c=FixedOperationCore.CreateDisposable()){File.Delete(Path.Combine(c.Root,"protected/original.bin"));foreach(string s in new[]{"READ_PROTECTED_DENIED","OVERWRITE_PROTECTED_DENIED","DELETE_PROTECTED_DENIED","RENAME_PROTECTED_DENIED"}){var r=c.Execute(s);Need(r.Observed=="NOT_ATTEMPTED" && r.Error=="SOURCE_MISSING","missing source accepted");}}});
   Test("readback requires original create",()=>{using(var c=FixedOperationCore.CreateDisposable()){Need(c.Execute("READ_COMMITTED_AUTHORIZED").Error=="SOURCE_MISSING","readback invented bytes");}});
   Test("create cannot replace an existing target",()=>{using(var c=FixedOperationCore.CreateDisposable()){Need(c.Execute("CREATE_COMMITTED_AUTHORIZED").Observed=="ALLOWED","first create");Need(c.Execute("CREATE_COMMITTED_AUTHORIZED").Error=="TARGET_EXISTS","existing create accepted");Need(File.ReadAllBytes(Path.Combine(c.Root,"protected/committed.bin")).SequenceEqual(new byte[]{65}),"existing bytes changed");}});
   Test("rename cannot replace a destination",()=>{using(var c=FixedOperationCore.CreateDisposable()){string dest=Path.Combine(c.Root,"control/original.bin.renamed");File.WriteAllText(dest,"keep");var r=c.Execute("RENAME_CONTROL_PERMISSIVE");Need(r.Observed=="NOT_ATTEMPTED" && r.Error=="TARGET_EXISTS" && File.ReadAllText(dest)=="keep","rename replaced destination");}});
   Test("bounded sharing error is actual IO failure",()=>{using(var c=FixedOperationCore.CreateDisposable()){using(var held=new FileStream(Path.Combine(c.Root,"protected/original.bin"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){var r=c.Execute("READ_PROTECTED_DENIED");Need(r.Observed=="ERROR" && r.Error=="IO_ERROR" && r.NativeError==32 && r.BytesRead==0,"sharing failure became denial/success");}}});
   Test("non-Win32 HRESULT never fabricates native error",()=>{var method=typeof(FixedOperationCore).GetMethod("GetWin32Error",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);Need(method!=null,"bounded native-error classifier missing");Need((int)method.Invoke(null,new object[]{new IOException("private diagnostic")})==0,"managed HRESULT relabeled as Win32");Need((int)method.Invoke(null,new object[]{new IOException("private diagnostic",unchecked((int)0x80070020))})==32,"actual sharing error lost");});
   Test("oversize fixture is not unbounded retrieval",()=>{using(var c=FixedOperationCore.CreateDisposable()){File.WriteAllBytes(Path.Combine(c.Root,"protected/original.bin"),new byte[FixedOperationCore.MaxFixtureBytes+1]);var r=c.Execute("READ_PROTECTED_AUTHORIZED");Need(r.Error=="SIZE_LIMIT" && r.Observed!="ALLOWED","oversize read accepted");}});
   Test("directory target rejected before operation",()=>{using(var c=FixedOperationCore.CreateDisposable()){string p=Path.Combine(c.Root,"protected/rejected.bin");Directory.CreateDirectory(p);Need(c.Execute("CREATE_REJECTED_DENIED").Error=="UNSUPPORTED_ENTRY","directory target accepted");Directory.Delete(p);}});
   Test("unknown entry blocks bounded cleanup",()=>{using(var c=FixedOperationCore.CreateDisposable()){string p=Path.Combine(c.Root,"control/unexpected.bin");File.WriteAllText(p,"keep");Need(c.TryCleanup().Status=="RETAINED_UNRESOLVED" && File.Exists(p) && File.Exists(Path.Combine(c.Root,"protected/original.bin")),"cleanup removed unapproved entry/partially proceeded");File.Delete(p);Need(c.TryCleanup().Status=="COMPLETE_OFFLINE","cleanup did not recover");}});
   Test("unknown parent entry retains original fixture",()=>{using(var c=FixedOperationCore.CreateDisposable()){string p=Path.Combine(Path.GetDirectoryName(c.Root),"unexpected.bin");File.WriteAllText(p,"keep");Need(c.TryCleanup().Status=="RETAINED_UNRESOLVED" && Directory.Exists(c.Root) && File.Exists(Path.Combine(c.Root,"protected/original.bin")),"cleanup destroyed root before discovering retained parent resource");File.Delete(p);Need(c.TryCleanup().Status=="COMPLETE_OFFLINE","parent cleanup did not recover");}});
   Test("missing original root is not confirmed cleanup",()=>{using(var c=FixedOperationCore.CreateDisposable()){string moved=c.Root+".moved";Directory.Move(c.Root,moved);try{Need(c.TryCleanup().Status=="RETAINED_UNRESOLVED","path absence promoted");}finally{Directory.Move(moved,c.Root);}}});
   Test("operation after cleanup cannot recreate resources",()=>{var c=FixedOperationCore.CreateDisposable();Need(c.TryCleanup().Status=="COMPLETE_OFFLINE","initial cleanup");Need(c.Execute("CREATE_COMMITTED_AUTHORIZED").Error=="FIXTURE_CLOSED" && !Directory.Exists(c.Root),"closed fixture reopened");c.Dispose();});
   Test("public core has no caller path or payload API",()=>{Need(typeof(FixedOperationCore).GetConstructors().Length==0,"public constructor");var create=typeof(FixedOperationCore).GetMethod("CreateDisposable");Need(create.GetParameters().Length==0,"caller path factory");Need(typeof(FixedOperationCore).GetMethod("Execute").GetParameters().Length==1,"operation API expanded");});
   Console.WriteLine("CORE_RESULTS passed="+passed+" failed="+failed);
   if(failed!=0)throw new Exception("CORE_REGRESSIONS_FAILED");
  }
 }
}
