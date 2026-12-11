using System;
using System.IO;
using System.Collections;
namespace EtherMemories.PhaseA.M7 {
 public static partial class M7Tests {
  static Context diagnosticContext;static M7OfflinePublication diagnosticPublication;
  public static string[] BeginUntrustedDiagnostic(){diagnosticContext=new Context();diagnosticPublication=diagnosticContext.Manager.OpenM7Offline(diagnosticContext.Final);var r=diagnosticContext.Invocation.OriginalRequest;return new[]{r.Experiment,r.Attempt};}
  public static void AttachUntrustedDiagnostic(string complete,string partial,IDictionary record,IDictionary owner,bool cleanup){diagnosticContext.Manager.AttachM7UntrustedStage2(diagnosticContext.Final,complete,partial,record,owner,cleanup);}
  public static void AttachUntrustedDiagnosticWithFinal(string complete,string partial,IDictionary record,IDictionary owner,IDictionary finalInspection){diagnosticContext.Manager.AttachM7UntrustedStage2WithFinal(diagnosticContext.Final,complete,partial,record,owner,finalInspection,false);}
  public static void PublishUntrustedDiagnostic(){var c=diagnosticContext;c.Run();Need(c.Manager.PublishM7Offline(c.Final,true).ReadbackVerified,"supplied diagnostic pre publication failed");c.Close();}
  public static string[] FinishUntrustedDiagnostic(){var c=diagnosticContext;var p=diagnosticPublication;Need(c.Manager.PublishM7CleanupOffline(c.Final).ReadbackVerified,"supplied diagnostic cleanup publication failed");c.Manager.CloseM7Offline(c.Final);return new[]{p.ScopeRoot,Path.GetFileName(p.ExpectationPath),p.ExpectationPin};}
 }
}
