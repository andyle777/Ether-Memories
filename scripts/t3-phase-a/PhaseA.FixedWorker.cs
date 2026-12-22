using System;
using System.IO;
using System.Reflection;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M6;
using EtherMemories.PhaseA.R16B;

[assembly:AssemblyVersion("0.8.0.0")]
[assembly:AssemblyFileVersion("0.8.0.0")]
[assembly:AssemblyInformationalVersion("0.8.0-wa-candidate")]

namespace EtherMemories.PhaseA.WA {
 internal static class FixedWorker {
  const int Incomplete=1, Rejected=2, ContextUnavailable=3;

  internal static int Main(string[] arguments){
   if(arguments.Length!=0)return Rejected;
   // The approved protected bootstrap and original cross-process acquisition
   // must supply the entry binding. No command-line, environment or wire
   // value can supply it while production association is unavailable.
   return RunBound(null,null,null);
  }

  // This in-process source path uses the original disposable M6 association
  // until there is an approved production context. The manager owns cleanup.
  internal static int RunBound(M6OfflineContext context,Stream request,Stream response){
   if(context==null)return ContextUnavailable;
   if(request==null||response==null)return Rejected;
   var manager=context.Manager;
   // One exact v2 frame followed by EOF. An extra byte is passed to the
   // manager's existing decoder so excess input makes the request terminal.
   byte[] input=new byte[OperationProtocolV2.RequestBytes+1];
   try{
    manager.FeedM6Offline(context,input,0,0); // Check original ownership before reading.
    int used=0;
    while(used<input.Length){
     int count=request.Read(input,used,input.Length-used);
     if(count==0)break;
     manager.FeedM6Offline(context,input,used,count);
     used+=count;
    }
    if(manager.DispatchM6Offline(context)!="WORKER_COMPLETE_CLEANUP_UNVERIFIED")return Incomplete;
    var original=manager.ReadM2Observation(context.Invocation);
    byte[] frame=original==null||original.Mapped==null?null:original.Mapped.Frame;
    if(frame==null)return Incomplete;
    manager.ConsumeM6Offline(context,original,frame);
    if(context.ElapsedTicks>=context.EffectiveDeadline)return Incomplete;
    response.Write(frame,0,frame.Length);
    response.Flush();
    return context.ElapsedTicks<context.EffectiveDeadline?0:Incomplete;
   }catch(M1Failure){return Rejected;}
   catch(ArgumentException){return Rejected;}
   catch(InvalidOperationException){return Rejected;}
   catch(IOException){return Incomplete;}
  }
 }
}
