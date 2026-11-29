using System;
using System.IO;
using System.Threading;
internal sealed class PhaseABlockedSetup : IPhaseAPipeOperations {
 internal readonly ConnectedFake backend=new ConnectedFake();
 internal readonly ManualResetEvent entered=new ManualResetEvent(false), release=new ManualResetEvent(false);
 public void CreatePair(out IntPtr read,out IntPtr write){backend.CreatePair(out read,out write);if(backend.pairs==1){entered.Set();release.WaitOne();}}
 public void MakePrivate(IntPtr h){backend.MakePrivate(h);}
 public bool Close(IntPtr h){return backend.Close(h);}
 public Stream OpenRequest(IntPtr h){return backend.OpenRequest(h);}
}
public static class PhaseAFixedTransportFixture {
 static ConnectedFake backend;
 static ConnectedBlockStream blocked;
 static PhaseABlockedSetup setup;
 public static PhaseAFixedTransportWorker Create(bool stall){
  backend=new ConnectedFake();blocked=stall?new ConnectedBlockStream():null;
  if(stall)backend.request=blocked;
  return new PhaseAFixedTransportWorker(backend);
 }
 public static PhaseAFixedTransportWorker CreatePartialFailure(){backend=new ConnectedFake();backend.request=new ConnectedFailStream();blocked=null;return new PhaseAFixedTransportWorker(backend);}
 public static PhaseAFixedTransportWorker CreateBlockedSetup(){setup=new PhaseABlockedSetup();return new PhaseAFixedTransportWorker(setup);}
 public static bool SetupEntered(){return setup.entered.WaitOne(0);}
 public static void ReleaseSetup(){setup.release.Set();}
 public static bool Entered(){return blocked!=null && blocked.entered.WaitOne(0);}
 public static void Release(){if(blocked!=null)blocked.release.Set();}
 public static int PairCount(){return backend.pairs;}
 public static void FailRequestClose(){backend.failClose=new IntPtr(15);}
 public static int RequestCloseCount(){int n;backend.closes.TryGetValue(new IntPtr(15),out n);return n;}
 public static bool DirectOwnerDenied(PhaseAWorkerRequest q){
  var owner=new PhaseAEtlPipes(1024,1024,true,new ConnectedFake());
  try {owner.StartRequest(PhaseATransportProtocol.EncodeRequest(q));return false;}
  catch(InvalidOperationException e){return e.Message=="ADMISSION_AUTHORITY_UNAVAILABLE";}
  finally {owner.Dispose();}
 }
}
