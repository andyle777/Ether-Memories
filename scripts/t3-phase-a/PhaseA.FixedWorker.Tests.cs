using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using EtherMemories.PhaseA.M3;
using EtherMemories.PhaseA.M6;
using EtherMemories.PhaseA.R16B;

namespace EtherMemories.PhaseA.WA {
 public static class FixedWorkerTests {
  const BindingFlags InstanceFields=BindingFlags.Instance|BindingFlags.NonPublic;
  static void Need(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}

  sealed class Fixture:IDisposable {
   readonly object helper;
   internal readonly M6OfflineContext Context;
   internal Fixture(Scenario scenario,int budget=10000) {
    var type=typeof(M6Tests).GetNestedType("Context",BindingFlags.NonPublic);
    helper=Activator.CreateInstance(type,InstanceFields,null,new object[]{scenario,budget,M3OfflineFault.None},null);
    type.GetMethod("Open",InstanceFields).Invoke(helper,null);
    Context=(M6OfflineContext)type.GetField("Final",InstanceFields).GetValue(helper);
   }
   public void Dispose(){helper.GetType().GetMethod("Close",InstanceFields).Invoke(helper,null);}
  }

  static void OriginalScenario(Scenario scenario){
   using(var fixture=new Fixture(scenario)){
    var context=fixture.Context;
    using(var input=new MemoryStream(context.Invocation.RequestFrame,false))
    using(var output=new MemoryStream()){
     Need(FixedWorker.RunBound(context,input,output)==0,"WA_OPERATION_FAILED:"+scenario);
     var result=OperationProtocolV2.DecodeResult(output.ToArray(),context.Invocation.Expected);
     var view=context.Manager.ReadM6Offline(context);
     Need(result.Request.Scenario==scenario&&view.AcceptedResult!=null&&
      Object.ReferenceEquals(view.AcceptedResult.Original,view.Source.OriginalOperation)&&
      view.AcceptedResult.SecurityVerdict=="UNVERIFIED"&&!view.ProductionDispatchEligible&&
      view.AcceptedResult.AcceptedElapsedTicks<context.EffectiveDeadline,
      "WA_ORIGINAL_OBSERVATION_NOT_BOUND:"+scenario);
     Need(context.Invocation.Configuration.Worker.Worker.OperationCalls==1,"WA_OPERATION_COUNT:"+scenario);
     byte[] frame=output.ToArray();
     using(var duplicate=new MemoryStream(context.Invocation.RequestFrame,false))
      Need(FixedWorker.RunBound(context,duplicate,output)!=0&&output.ToArray().SequenceEqual(frame)&&
       context.Invocation.Configuration.Worker.Worker.OperationCalls==1,"WA_OPERATION_REPLAY:"+scenario);
    }
   }
  }

  static void RejectedInput(string name,Func<byte[],byte[]> change,bool copied=false){
   using(var fixture=new Fixture(Scenario.READ_PROTECTED_AUTHORIZED)){
    var original=fixture.Context;
    var context=original;
    if(copied)context=(M6OfflineContext)typeof(object).GetMethod("MemberwiseClone",InstanceFields).Invoke(original,null);
    using(var input=new MemoryStream(change(original.Invocation.RequestFrame),false))
    using(var output=new MemoryStream()){
     Need(FixedWorker.RunBound(context,input,output)!=0&&output.Length==0&&(!copied||input.Position==0)&&
      original.Invocation.Configuration.Worker.Worker.OperationCalls==0&&
      original.Manager.ReadM6Offline(original).Source.OriginalOperation==null,"WA_REJECTED_INPUT_EXECUTED:"+name);
    }
   }
  }

  sealed class FailingResultStream:MemoryStream {
   public override void Write(byte[] buffer,int offset,int count){throw new IOException("INJECTED_OUTPUT_FAILURE");}
  }

  static void FailedOutput(){
   using(var fixture=new Fixture(Scenario.READ_PROTECTED_AUTHORIZED)){
    var context=fixture.Context;
    using(var input=new MemoryStream(context.Invocation.RequestFrame,false))
    using(var output=new FailingResultStream())
     Need(FixedWorker.RunBound(context,input,output)==1&&output.Length==0,"WA_FAILED_OUTPUT_RETURNED_SUCCESS");
    var view=context.Manager.ReadM6Offline(context);
    Need(view.Source.OriginalOperation!=null&&view.Source.OriginalOperation.Stages.ReadDigestReturned&&
     context.Invocation.Configuration.Worker.Worker.OperationCalls==1,"WA_FAILED_OUTPUT_LOST_ORIGINAL_FACTS");
   }
  }

  sealed class LateResultStream:MemoryStream {
   readonly M6OfflineContext context;
   internal LateResultStream(M6OfflineContext context){this.context=context;}
   public override void Flush(){
    long left;
    while((left=context.EffectiveDeadline-context.ElapsedTicks)>0)
     Thread.Sleep(Math.Max(1,(int)(left*1000/Stopwatch.Frequency)));
   }
  }

  static void LateOutput(){
   using(var fixture=new Fixture(Scenario.READ_PROTECTED_AUTHORIZED,5000)){
    var context=fixture.Context;
    using(var input=new MemoryStream(context.Invocation.RequestFrame,false))
    using(var output=new LateResultStream(context)){
     int result=FixedWorker.RunBound(context,input,output);
     Need(output.Length==OperationProtocolV2.ResultBytes&&context.ElapsedTicks>=context.EffectiveDeadline,
      "WA_LATE_OUTPUT_FIXTURE_DID_NOT_REACH_DEADLINE");
     Need(result==1&&context.Manager.ReadM6Offline(context).Source.OriginalOperation!=null,
      "WA_LATE_OUTPUT_REPORTED_TIMELY_COMPLETION");
    }
   }
  }

  public static void Run(){
   var scenarios=(Scenario[])Enum.GetValues(typeof(Scenario));
   foreach(Scenario scenario in scenarios)OriginalScenario(scenario);
   Need(scenarios.Length==15&&new HashSet<Operation>(scenarios.Select(OperationProtocolV2.OperationOf)).Count==5,"WA_SCOPE_CHANGED");
   RejectedInput("truncated",frame=>frame.Take(frame.Length-1).ToArray());
   RejectedInput("trailing",frame=>frame.Concat(new byte[]{0}).ToArray());
   RejectedInput("v1",frame=>{frame[4]=1;return frame;});
   RejectedInput("copied-context",frame=>frame,true);
   RejectedInput("modified-correlation",frame=>{frame[frame.Length-1]^=1;return frame;});
   FailedOutput();
   LateOutput();
   using(var input=new MemoryStream(new byte[]{1},false))
   using(var output=new MemoryStream())
    Need(FixedWorker.RunBound(null,input,output)==3&&input.Position==0&&output.Length==0,"WA_MISSING_BINDING_TOUCHED_TRANSPORT");
   Console.WriteLine("PASS fixed worker original-context entry, 15 scenarios, five operations, invalid input, replay and failed or late output");
  }
 }
}
