using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using EtherMemories.PhaseA.M3;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;
namespace EtherMemories.PhaseA.M7 {
 public static partial class M7Tests {
  static readonly List<object> measuredOwners=new List<object>();
  static double Milliseconds(long ticks){return 1000.0*ticks/Stopwatch.Frequency;}
  static int Nodes(ReceiptValue value){int count=1;if(value.Kind==ReceiptKind.Array||value.Kind==ReceiptKind.Object)for(int i=0;i<value.Count;i++)count+=Nodes(value.Get(i));return count;}
  public static Dictionary<string,object>[] MeasureResources(){
   AppDomain.MonitoringIsEnabled=true;var records=new List<Dictionary<string,object>>();
   for(int trial=0;trial<3;trial++){
    var c=new Context(trial==1?Scenario.OVERWRITE_PROTECTED_DENIED:Scenario.READ_PROTECTED_AUTHORIZED);measuredOwners.Add(c);
    long initialCharge=c.Pool.Snapshot().ChargedBytes;long openAllocated=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;long start=Stopwatch.GetTimestamp();var p=c.Manager.OpenM7Offline(c.Final);double openMs=Milliseconds(Stopwatch.GetTimestamp()-start);long openBytes=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize-openAllocated;
    c.Run();c.Manager.VerifyM6Offline(c.Final);long heapBefore=GC.GetTotalMemory(true),allocatedBefore=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize,beforeCharge=c.Pool.Snapshot().ChargedBytes;
    var first=c.Manager.PublishM7Offline(c.Final,trial==1);long publicationAllocated=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize-allocatedBefore;Need(p.Ready&&first.ReadbackVerified,"measurement publication failed");
    var snapshot=Field<M7OfflineSnapshot>(p,"firstSnapshot");var lease=Field<M7OfflineSigningLease>(p,"lease");var key=Field<RSACryptoServiceProvider>(lease,"key");string provider=key.CspKeyContainerInfo.ProviderName;int providerType=key.CspKeyContainerInfo.ProviderType,keyBits=key.KeySize;
    start=Stopwatch.GetTimestamp();byte[] canonical=ReceiptCanonicalJson.Encode(snapshot.Payload);double repeatEncodingMs=Milliseconds(Stopwatch.GetTimestamp()-start);
    byte[] artifact=File.ReadAllBytes(p.FirstArtifactPath),preimage=artifact.Take(artifact.Length-384).ToArray();start=Stopwatch.GetTimestamp();byte[] signature=lease.Sign(snapshot,preimage);double repeatSigningMs=Milliseconds(Stopwatch.GetTimestamp()-start);Need(signature.SequenceEqual(artifact.Skip(artifact.Length-384)),"measured authentication differs from original signature");
    long afterFirstCharge=c.Pool.Snapshot().ChargedBytes;c.Close();var post=c.Manager.PublishM7CleanupOffline(c.Final);Need(post.ReadbackVerified&&p.LaterReady,"measurement cleanup publication failed");c.Manager.CloseM7Offline(c.Final);
    var artifacts=Directory.GetFiles(Path.Combine(p.ScopeRoot,"M7Evidence"),"*.m7e");var markers=Directory.GetFiles(Path.Combine(p.ScopeRoot,"M7Authority"),"*.m7trust");long heapAfter=GC.GetTotalMemory(true);var process=Process.GetCurrentProcess();process.Refresh();var account=c.Pool.Snapshot();
    records.Add(new Dictionary<string,object>{
     {"trial",trial+1},{"classification","DISPOSABLE_OFFLINE_MEASUREMENTS_NOT_PRODUCTION_OR_REALTIME_CERTIFICATION"},{"rsaBits",keyBits},{"providerType",providerType},{"providerName",provider},{"openMilliseconds",openMs},{"openManagedAllocatedBytes",openBytes},{"publicationManagedAllocatedBytes",publicationAllocated},{"retainedManagedHeapDelta",heapAfter-heapBefore},{"privateBytes",process.PrivateMemorySize64},{"peakWorkingSetBytes",process.PeakWorkingSet64},
     {"initialLogicalCharge",initialCharge},{"beforePublicationLogicalCharge",beforeCharge},{"modeledPublicationPeakCharge",beforeCharge+6L*1048576},{"afterFirstLogicalCharge",afterFirstCharge},{"finalLogicalCharge",account.ChargedBytes},{"finalActive",account.Active},{"finalSeen",account.Seen},{"finalPendingPlusCompleted",account.PendingAndCompleted},{"candidateLogicalCapacity",M3OfflineAccounting.CapacityBytes},
     {"firstArtifactBytes",p.FirstLength},{"laterArtifactBytes",p.LaterLength},{"payloadBytes",canonical.Length},{"payloadNodes",Nodes(snapshot.Payload)},{"artifactFiles",artifacts.Length},{"artifactDiskBytes",artifacts.Sum(f=>new FileInfo(f).Length)},{"expectationGenerations",markers.Length},{"expectationDiskBytes",markers.Sum(f=>new FileInfo(f).Length)},
     {"captureMilliseconds",Milliseconds(first.CaptureTicks)},{"validateEncodeAndSignMilliseconds",Milliseconds(first.SignTicks)},{"writeMilliseconds",Milliseconds(first.WriteTicks)},{"flushMilliseconds",Milliseconds(first.FlushTicks)},{"independentReopenParseAndVerifyMilliseconds",Milliseconds(first.ReadbackTicks)},{"repeatCanonicalEncodingMilliseconds",repeatEncodingMs},{"repeatRsaSigningMilliseconds",repeatSigningMs},{"postWriteMilliseconds",Milliseconds(post.WriteTicks)},{"postFlushMilliseconds",Milliseconds(post.FlushTicks)},{"postReadbackMilliseconds",Milliseconds(post.ReadbackTicks)},{"rootsClosed",p.RootsClosed},{"productionSecurity","UNVERIFIED"}
    });
   }
   return records.ToArray();
  }
 }
}
