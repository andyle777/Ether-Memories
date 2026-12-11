using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using System.Collections;
using System.Text;
using Microsoft.Win32.SafeHandles;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M3;
using EtherMemories.PhaseA.M6;
using EtherMemories.PhaseA.M7;
using EtherMemories.PhaseA.R16C3B;

namespace EtherMemories.PhaseA.M7 {
 // Closed injected failures for disposable tests only; no caller IO delegates.
 internal enum M7OfflineFault {None,PartialWrite,BeforeFlush,CloseFailure,ReadbackFailure,PauseWrite,PendingMarkerFailure,ReadyMarkerFailure,CleanupExceptionOnce,CleanupPublicationPartial}
 internal sealed class M7IOView {
  internal readonly bool Captured,PublicationAttempted,WriteReturned,FlushReturned,CloseReturned,ReadbackVerified,InventoryVerified,Pending,RestartRecoveryVerified=false;
  internal readonly string Error,CloseError;internal readonly long CaptureTicks,SignTicks,WriteTicks,FlushTicks,ReadbackTicks,RetainedCharge;
  internal M7IOView(M7IOState s){Captured=s.Captured;PublicationAttempted=s.PublicationAttempted;WriteReturned=s.WriteReturned;FlushReturned=s.FlushReturned;CloseReturned=s.CloseReturned;ReadbackVerified=s.ReadbackVerified;InventoryVerified=s.InventoryVerified;Pending=s.Pending;Error=s.Error;CloseError=s.CloseError;CaptureTicks=s.CaptureTicks;SignTicks=s.SignTicks;WriteTicks=s.WriteTicks;FlushTicks=s.FlushTicks;ReadbackTicks=s.ReadbackTicks;RetainedCharge=s.RetainedCharge;}
 }
 internal sealed class M7IOState {
  internal readonly object Gate=new object();internal bool Captured,PublicationAttempted,WriteReturned,FlushReturned,CloseReturned,ReadbackVerified,InventoryVerified,Pending;
  internal string Error,CloseError;internal long CaptureTicks,SignTicks,WriteTicks,FlushTicks,ReadbackTicks,RetainedCharge;
  internal M7IOView View(){lock(Gate)return new M7IOView(this);}
 }
 internal sealed class M7RecoveryFailure:InvalidOperationException {
  internal readonly string OfflineAdverse,ProductionSecurity="UNVERIFIED";internal readonly bool RequiredUnresolved=true;
  internal M7RecoveryFailure(string reason,bool floor,Exception cause):base(reason,cause){OfflineAdverse=floor?"OFFLINE_TEST_FAIL":"UNVERIFIED";}
 }
 internal static class M7OwnedPaths {
  internal static string Scope(string root){
   string parent=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"EtherM1-Offline"));string canonical=Path.GetFullPath(root);
   if(canonical!=root||!String.Equals(Path.GetDirectoryName(root),parent,StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(Path.GetFileName(root),"^[0-9a-f]{32}$",RegexOptions.CultureInvariant)||Path.GetFileName(root).All(c=>c=='0'))throw new ArgumentException("M7_FIXED_DISPOSABLE_SCOPE_REQUIRED");
   var drive=new DriveInfo(Path.GetPathRoot(root));if(drive.DriveType!=DriveType.Fixed||drive.DriveFormat!="NTFS")throw new ArgumentException("M7_LOCAL_NTFS_REQUIRED");return canonical;
  }
  internal static byte[] ReadFile(string path,int bound){using(var opened=M1Native.Open(path,false))using(var stream=new FileStream(opened.Handle,FileAccess.Read)){if(stream.Length<1||stream.Length>bound)throw new ArgumentException("M7_READ_BOUND");byte[] header=null;if(bound==M7DurableEvidence.MaximumBytes){if(stream.Length<410)throw new ArgumentException("M7_ARTIFACT_BOUND");header=new byte[25];int at=0;while(at<header.Length){int n=stream.Read(header,at,header.Length-at);if(n==0)throw new ArgumentException("M7_TRUNCATED");at+=n;}if(Encoding.ASCII.GetString(header,0,21)!="PHASEA-M7-EVIDENCE-1\n")throw new ArgumentException("M7_HEADER");uint size=BitConverter.ToUInt32(header,21);if(size<1||size>M7DurableEvidence.MaximumPayload||25L+size+384!=stream.Length)throw new ArgumentException("M7_LENGTH");}var bytes=new byte[(int)stream.Length];if(header==null)M7OfflineSnapshot.ReadExactly(stream,bytes);else{Buffer.BlockCopy(header,0,bytes,0,25);int at=25;while(at<bytes.Length){int n=stream.Read(bytes,at,bytes.Length-at);if(n==0)throw new ArgumentException("M7_TRUNCATED");at+=n;}if(stream.ReadByte()!=-1)throw new ArgumentException("M7_TRAILING_BYTES");}opened.Revalidate();return bytes;}}
  internal static void Current(List<M1Opened> roots){foreach(var root in roots)root.Revalidate();}
 }
 internal sealed class M7OfflinePublication {
  readonly M6OfflineContext context;readonly M7OfflineSigningLease lease;readonly M3OfflineAccounting accounting;
  readonly List<M1Opened> roots=new List<M1Opened>();readonly M1Opened evidenceRoot,authorityRoot;
  readonly M7OfflineFault fault;readonly M7IOState first=new M7IOState(),later=new M7IOState();
  M7OfflineSnapshot firstSnapshot,laterSnapshot;M7OfflineRecoveryExpectation firstExpectation;byte[] firstBytes,laterBytes;bool attempted,laterAttempted,closed,cleanupExceptionSeen,cleanupAttemptObserved;int currentRequired;
  M7UntrustedStage2 stage2,laterStage2;string expectationPath,expectationPin;
  internal readonly ManualResetEvent WriteEntered=new ManualResetEvent(false),WriteRelease;
  internal readonly string ScopeRoot;internal string ExpectationPath{get{RequireCurrentExpectation();return expectationPath;}}internal string ExpectationPin{get{RequireCurrentExpectation();return expectationPin;}}internal string FirstArtifactPath{get;private set;}
  internal string LastVerifiedExpectationPath{get;private set;}internal string LastVerifiedExpectationPin{get;private set;}
  void RequireCurrentExpectation(){if(expectationPath==null||!Path.GetFileName(expectationPath).Contains("-"+currentRequired+"-"))throw new InvalidOperationException("M7_CURRENT_REQUIRED_EXPECTATION_UNAVAILABLE");}
  internal string FirstArtifactSha256{get{return firstBytes==null?null:M7Values.Hash(firstBytes);}}internal int FirstLength{get{return firstBytes==null?0:firstBytes.Length;}}
  internal int LaterLength{get{return laterBytes==null?0:laterBytes.Length;}}internal bool LaterCaptureRetained{get{return laterSnapshot!=null;}}
  internal bool RootsClosed{get{return closed;}}internal bool Ready{get{var v=first.View();return v.ReadbackVerified&&v.InventoryVerified&&v.Error==null;}}internal bool Busy{get{return first.View().Pending||later.View().Pending;}}
  internal bool LaterAttempted{get{return laterAttempted;}}internal bool LaterReady{get{var v=later.View();return v.ReadbackVerified&&v.InventoryVerified&&v.Error==null;}}
  internal M7OfflinePublication(M6OfflineContext original,M7OfflineFault fault){
   context=original;accounting=original.Resources.EvidenceAccounting;this.fault=fault;ScopeRoot=M7OwnedPaths.Scope(Path.GetDirectoryName(original.Invocation.Binding.Lease.RootPath));WriteRelease=new ManualResetEvent(fault!=M7OfflineFault.PauseWrite);
   lock(accounting.Gate)accounting.Charge(196608); // Four bounded public fixture generations, including UTF16/parser metadata.
   lease=M7OfflineSigningLease.Create(original);roots.AddRange(M1Native.Chain(ScopeRoot));
   // Fixed children selected by the original manager, never a supplied path.
   foreach(string name in new[]{"M7Evidence","M7Authority"}){string p=Path.Combine(ScopeRoot,name);if(Directory.Exists(p)||File.Exists(p))throw new InvalidOperationException("M7_DISPOSABLE_NAMESPACE_ALREADY_EXISTS");using(var created=M1Native.CreateRelative(roots[roots.Count-1].Handle,name,true)){} }
   evidenceRoot=M1Native.Open(Path.Combine(ScopeRoot,"M7Evidence"),true);authorityRoot=M1Native.Open(Path.Combine(ScopeRoot,"M7Authority"),true);roots.Add(evidenceRoot);roots.Add(authorityRoot);
  }
  internal M7IOView FirstView(){return first.View();}internal M7IOView LaterView(){return later.View();}
  internal void NoteCleanupAttempt(){cleanupAttemptObserved=true;if(fault==M7OfflineFault.CleanupExceptionOnce&&!cleanupExceptionSeen){cleanupExceptionSeen=true;throw new InvalidOperationException("M7_INJECTED_CLEANUP_EXCEPTION");}}
  internal void AttachUntrustedStage2(string complete,string partial,IDictionary record,IDictionary owner,IDictionary finalInspection,bool cleanup){
   if(closed||Busy||(!cleanup&&(attempted||stage2!=null))||(cleanup&&(!cleanupAttemptObserved||laterAttempted||laterStage2!=null)))throw new InvalidOperationException("M7_STAGE2_CAPTURE_PHASE");
   using(var work=accounting.BeginEvidenceWork(8L*1048576)){try{var data=new M7UntrustedStage2(context,complete,partial,record,owner,finalInspection);long retained=1048576L+2L*(M7Values.Null(data.Completed)?0:data.Completed.AsString().Length)+2L*(M7Values.Null(data.Partial)?0:data.Partial.AsString().Length);work.Complete(retained);if(cleanup)laterStage2=data;else stage2=data;}catch(OutOfMemoryException){throw;}catch{work.Complete(0);throw;}}
  }
  internal M7IOView Publish(bool cleanup,bool adverse){
   if(closed||Busy||(cleanup?laterAttempted:attempted)||cleanup&&(!Ready||!cleanupAttemptObserved))throw new InvalidOperationException("M7_CREATE_ONCE_OR_ORIGINAL_BARRIER");if(cleanup){laterAttempted=true;currentRequired=1;}else attempted=true;
   var state=cleanup?later:first;lock(state.Gate)state.Pending=true;
   M3EvidenceWork work=null;byte[] artifact=null;M7OfflineSnapshot snapshot=null;
   try{
    work=accounting.BeginEvidenceWork(6L*1048576);M7OwnedPaths.Current(roots);long t=Stopwatch.GetTimestamp();snapshot=cleanup?M7OfflineSnapshot.CaptureCleanup(firstSnapshot,cleanupAttemptObserved,cleanupExceptionSeen?(bool?)true:null).Link(firstBytes).WithUntrustedStage2(laterStage2):M7OfflineSnapshot.Capture(context,lease,adverse).WithUntrustedStage2(stage2);
    if(cleanup)laterSnapshot=snapshot;else firstSnapshot=snapshot;lock(state.Gate){state.Captured=true;state.CaptureTicks=Stopwatch.GetTimestamp()-t;}
    var pending=lease.Expect(snapshot,null,adverse,cleanup?firstExpectation:null);expectationPath=Path.Combine(ScopeRoot,"M7Authority",lease.RecordId+"-"+currentRequired+"-pending.m7trust");expectationPin=pending.Pin;WriteExpectation(pending,cleanup,false);
    t=Stopwatch.GetTimestamp();artifact=M7DurableEvidence.EncodeSigned(snapshot,lease);lock(state.Gate)state.SignTicks=Stopwatch.GetTimestamp()-t;
    if(cleanup)laterBytes=artifact;else firstBytes=artifact;string hash=M7Values.Hash(artifact);string path=Path.Combine(ScopeRoot,"M7Evidence",hash+".m7e");if(!cleanup)FirstArtifactPath=path;
    // Pending inventory is persisted before the artifact starts. The fixture
    // hash pin belongs to this test manager, not to the artifact directory.
    if(fault==M7OfflineFault.PauseWrite&&!cleanup){WriteEntered.Set();WriteRelease.WaitOne();}
    M7OwnedPaths.Current(roots);lock(state.Gate)state.PublicationAttempted=true;
    FileStream stream=null;string originalError=null;
    try{
     SafeFileHandle handle=M1Native.CreateRelative(evidenceRoot.Handle,hash+".m7e",false);
     try{stream=fault==M7OfflineFault.CloseFailure?new M7CloseFaultStream(handle):new FileStream(handle,FileAccess.ReadWrite);}catch{handle.Dispose();throw;}
     t=Stopwatch.GetTimestamp();if((!cleanup&&fault==M7OfflineFault.PartialWrite)||(cleanup&&fault==M7OfflineFault.CleanupPublicationPartial)){stream.Write(artifact,0,artifact.Length/2);throw new IOException("M7_INJECTED_PARTIAL_WRITE");}
     stream.Write(artifact,0,artifact.Length);lock(state.Gate){state.WriteReturned=true;state.WriteTicks=Stopwatch.GetTimestamp()-t;}
     if(fault==M7OfflineFault.BeforeFlush)throw new IOException("M7_INJECTED_BEFORE_FLUSH");t=Stopwatch.GetTimestamp();stream.Flush(true);lock(state.Gate){state.FlushReturned=true;state.FlushTicks=Stopwatch.GetTimestamp()-t;}
    }catch(Exception error){originalError=Classify(error);}
    finally{if(stream!=null){try{stream.Dispose();lock(state.Gate)state.CloseReturned=true;}catch(Exception error){lock(state.Gate)state.CloseError=Classify(error);if(originalError==null)originalError="M7_STREAM_CLOSE_UNRESOLVED";}}}
    if(originalError!=null)throw new InvalidOperationException(originalError);M7OwnedPaths.Current(roots);
    t=Stopwatch.GetTimestamp();if(fault==M7OfflineFault.ReadbackFailure)throw new IOException("M7_INJECTED_READBACK_FAILURE");byte[] disk=M7OwnedPaths.ReadFile(path,M7DurableEvidence.MaximumBytes);if(!M7Values.Equal(disk,artifact))throw new ArgumentException("M7_INDEPENDENT_READBACK_BYTES");
    var ready=lease.Expect(snapshot,artifact,adverse,cleanup?firstExpectation:null);M7DurableEvidence.VerifyHistorical(disk,ready);lock(state.Gate){state.ReadbackVerified=true;state.ReadbackTicks=Stopwatch.GetTimestamp()-t;}
    // This generation is installed only after the actual distinct readback.
    WriteExpectation(ready,cleanup,true);if(!cleanup)firstExpectation=ready;lock(state.Gate)state.InventoryVerified=true;
    M7OwnedPaths.Current(roots);long retained=3L*artifact.Length+524288;work.Complete(retained);lock(state.Gate)state.RetainedCharge=retained;
   }catch(Exception error){lock(state.Gate)state.Error=Classify(error); // Preserve earlier actual IO facts; readiness is separate.
    if(work!=null&&artifact!=null){long retained=3L*artifact.Length+524288;work.Complete(retained);lock(state.Gate)state.RetainedCharge=retained;}
   }finally{if(work!=null)work.Dispose();lock(state.Gate)state.Pending=false;}
   return state.View();
  }
  void WriteExpectation(M7OfflineRecoveryExpectation value,bool cleanup,bool ready){
   string name=lease.RecordId+"-"+(cleanup?"1":"0")+"-"+(ready?"ready":"pending")+".m7trust";string path=Path.Combine(ScopeRoot,"M7Authority",name);byte[] bytes=value.CanonicalBytes;
   M7OwnedPaths.Current(roots);using(var h=M1Native.CreateRelative(authorityRoot.Handle,name,false))using(var s=new FileStream(h,FileAccess.ReadWrite)){if((!ready&&fault==M7OfflineFault.PendingMarkerFailure)||(ready&&fault==M7OfflineFault.ReadyMarkerFailure)){s.Write(bytes,0,bytes.Length/2);throw new IOException("M7_INJECTED_EXPECTATION_INTERRUPTION");}s.Write(bytes,0,bytes.Length);s.Flush(true);}
   if(!M7Values.Equal(M7OwnedPaths.ReadFile(path,16384),bytes))throw new ArgumentException("M7_EXPECTATION_READBACK");M7OwnedPaths.Current(roots);LastVerifiedExpectationPath=path;LastVerifiedExpectationPin=value.Pin;expectationPath=path;expectationPin=value.Pin;
  }
  internal void Close(){if(closed)return;if(Busy||!Ready||laterAttempted&&!LaterReady)throw new InvalidOperationException("M7_OWNERSHIP_UNRESOLVED");M7OwnedPaths.Current(roots);M1Native.Close(roots);lease.Dispose();WriteEntered.Dispose();WriteRelease.Dispose();closed=true;}
  static string Classify(Exception e){if(e.Message.StartsWith("M7_",StringComparison.Ordinal))return e.Message;return e is M1Failure?"M7_FILESYSTEM_IDENTITY_UNRESOLVED":e is ArgumentException?"M7_REPRESENTATION_UNRESOLVED":e is IOException?"M7_IO_UNRESOLVED":"M7_PUBLICATION_UNRESOLVED";}
  sealed class M7CloseFaultStream:FileStream {internal M7CloseFaultStream(SafeFileHandle h):base(h,FileAccess.ReadWrite){}protected override void Dispose(bool disposing){base.Dispose(disposing);if(disposing)throw new IOException("M7_INJECTED_MANAGED_DISPOSE_FAILURE");}}
 }
 internal static class M7OfflineReader {
  static readonly M3OfflineAccounting recoveryAccounting=new M3OfflineAccounting();
  static readonly object readGate=new object();
  static readonly Dictionary<string,M7HistoricalView> verifiedViews=new Dictionary<string,M7HistoricalView>(StringComparer.Ordinal);
  static M7OfflineReader(){lock(recoveryAccounting.Gate)recoveryAccounting.Charge(1048576);} // Fixed bounded authority/diagnostic workspace, retained.
  internal static M7HistoricalView Read(string scope,string expectationName,string pin){
   lock(readGate)return ReadOwned(scope,expectationName,pin);
  }
  static M7HistoricalView ReadOwned(string scope,string expectationName,string pin){
   bool floor=false;var roots=new List<M1Opened>();M3EvidenceWork work=null;M7HistoricalView result=null,cached=null;Exception failure=null;string cacheKey=null;long retained=0;
   try{
    scope=M7OwnedPaths.Scope(scope);if(!Regex.IsMatch(expectationName??"","^[0-9a-f]{32}-[01]-(pending|ready)\\.m7trust$",RegexOptions.CultureInvariant)||pin==null||!Regex.IsMatch(pin,"^[0-9a-f]{64}$",RegexOptions.CultureInvariant))throw new ArgumentException("M7_RECOVERY_FIXED_INPUT");
    roots.AddRange(M1Native.Chain(scope));roots.Add(M1Native.Open(Path.Combine(scope,"M7Authority"),true));roots.Add(M1Native.Open(Path.Combine(scope,"M7Evidence"),true));
    byte[] fixture=M7OwnedPaths.ReadFile(Path.Combine(scope,"M7Authority",expectationName),16384);var expected=M7OfflineRecoveryExpectation.ParsePinned(fixture,pin);floor=expected.Root.Get("adverseFloor").AsString()=="OFFLINE_TEST_FAIL";
    cacheKey=scope.ToUpperInvariant()+"\0"+pin;verifiedViews.TryGetValue(cacheKey,out cached);if(cached==null&&verifiedViews.Count>=128)throw new InvalidOperationException("M7_HISTORY_CAPACITY_UNAVAILABLE");
    work=recoveryAccounting.BeginEvidenceWork(8L*1048576);
    var required=expected.Root.Get("required");M7HistoricalView first=null,last=null;long bytes=fixture.Length;
    if(!expectationName.StartsWith(expected.Root.Get("association").Get("recordId").AsString()+"-",StringComparison.Ordinal))throw new ArgumentException("M7_EXPECTATION_NAME_SCOPE");
    for(int i=0;i<required.Count;i++){
     var r=required.Get(i);if(r.Get("state").AsString()!="READBACK_VERIFIED")throw new InvalidOperationException("M7_PENDING_REQUIRED_INVENTORY");string hash=r.Get("artifactSha256").AsString();byte[] artifact=M7OwnedPaths.ReadFile(Path.Combine(scope,"M7Evidence",hash+".m7e"),M7DurableEvidence.MaximumBytes);bytes+=artifact.Length;last=M7DurableEvidence.VerifyHistorical(artifact,expected);floor|=last.OfflineAdverse=="OFFLINE_TEST_FAIL";if(last.Payload.Get("sequence").AsUInt()!=(uint)i)throw new ArgumentException("M7_REQUIRED_SEQUENCE_MISMATCH");if(i==0)first=last;else Compare(first,last);
    }
    var expectedNames=new HashSet<string>(Enumerable.Range(0,required.Count).Select(i=>required.Get(i).Get("artifactSha256").AsString()+".m7e"),StringComparer.Ordinal);var seenRequired=new HashSet<string>(StringComparer.Ordinal);int entries=0;
    foreach(string path in Directory.EnumerateFileSystemEntries(Path.Combine(scope,"M7Evidence"))){if(++entries>2)throw new ArgumentException("M7_UNREGISTERED_EVIDENCE");string name=Path.GetFileName(path);if(expectedNames.Contains(name)){if(!seenRequired.Add(name))throw new ArgumentException("M7_DUPLICATE_EVIDENCE");continue;}if(required.Count!=1||!Regex.IsMatch(name,"^[0-9a-f]{64}\\.m7e$",RegexOptions.CultureInvariant))throw new ArgumentException("M7_UNREGISTERED_EVIDENCE");byte[] extra=M7OwnedPaths.ReadFile(path,M7DurableEvidence.MaximumBytes);if(name!=M7Values.Hash(extra)+".m7e")throw new ArgumentException("M7_UNREGISTERED_EVIDENCE");var future=M7DurableEvidence.VerifyHistorical(extra,expected.ForHistoricalExtension(extra));if(future.Payload.Get("sequence").AsUInt()!=1)throw new ArgumentException("M7_DUPLICATE_EVIDENCE");Compare(first,future);}
    if(!seenRequired.SetEquals(expectedNames))throw new ArgumentException("M7_REQUIRED_INVENTORY_INCOMPLETE");
    M7OwnedPaths.Current(roots);retained=cached==null?3L*bytes+524288:0;if(cached==null&&recoveryAccounting.Snapshot().ChargedBytes>M3OfflineAccounting.CapacityBytes-retained)throw new InvalidOperationException("M7_HISTORY_REVALIDATION_HEADROOM_UNAVAILABLE");result=cached??new M7HistoricalView(last.Payload,floor,first.Payload);
   }catch(Exception error){failure=error;}
   finally{try{M1Native.Close(roots);}catch(Exception error){if(failure==null)failure=error;}try{if(work!=null){if(!(failure is OutOfMemoryException))work.Complete(failure==null?retained:0);work.Dispose();}}catch(Exception error){if(failure==null)failure=error;}}
   if(failure!=null)throw new M7RecoveryFailure("M7_REQUIRED_RECOVERY_UNRESOLVED",floor,failure);if(cached==null)verifiedViews.Add(cacheKey,result);return result;
  }
  static void Compare(M7HistoricalView first,M7HistoricalView later){
   if(!M7Values.Equal(ReceiptCanonicalJson.Encode(first.Payload.Get("assessment")),ReceiptCanonicalJson.Encode(later.Payload.Get("assessment"))))throw new ArgumentException("M7_SECURITY_ASSESSMENT_REPLACED");
   foreach(string name in new[]{"exceptionObserved","budgetExpired"}){var old=first.Payload.Get("cleanup").Get(name);var current=later.Payload.Get("cleanup").Get(name);if(!M7Values.Null(old)&&old.AsBool()&&(M7Values.Null(current)||!current.AsBool()))throw new ArgumentException("M7_ADVERSE_CLEANUP_FACT_REPLACED");}
  }
 }
}

public sealed partial class PhaseAIndependentControl {
 sealed class M7Owned {
  internal readonly M6OfflineContext Context;internal M7OfflinePublication Publication;internal bool Busy=true,Failed;
  internal M7Owned(M6OfflineContext context){Context=context;}
 }
 readonly Dictionary<M6OfflineContext,M7Owned> m7Contexts=new Dictionary<M6OfflineContext,M7Owned>();
 internal M7OfflinePublication OpenM7Offline(M6OfflineContext context){return OpenM7Offline(context,M7OfflineFault.None);}
 internal M7OfflinePublication OpenM7Offline(M6OfflineContext context,M7OfflineFault fault){
  M7Owned owned;M6Owned original;lock(gate){original=OwnM6(context);if(!Enum.IsDefined(typeof(M7OfflineFault),fault)||original.Dispatched||original.Access!=null||original.Closing||original.Reconciled||m7Contexts.ContainsKey(context))throw new InvalidOperationException("M7_ORIGINAL_OPEN_REQUIRED");owned=new M7Owned(context);m7Contexts.Add(context,owned);original.Access="M7_PROVISIONING";original.AccessThread=Thread.CurrentThread.ManagedThreadId;}
  try{var publication=new M7OfflinePublication(context,fault);lock(gate)owned.Publication=publication;return publication;}catch{lock(gate)owned.Failed=true;throw;}finally{lock(gate){owned.Busy=false;ExitM6(original);}}
 }
 M7Owned OwnM7(M6OfflineContext context){OwnM6(context);M7Owned value;if(!m7Contexts.TryGetValue(context,out value)||!Object.ReferenceEquals(value.Context,context)||value.Publication==null||value.Failed)throw new InvalidOperationException("M7_ORIGINAL_PUBLICATION_REQUIRED");return value;}
 internal M7IOView PublishM7Offline(M6OfflineContext context){return PublishM7Offline(context,false);}
 internal M7IOView PublishM7Offline(M6OfflineContext context,bool adverseTest){return PublishM7(context,false,adverseTest);}
 internal M7IOView PublishM7CleanupOffline(M6OfflineContext context){return PublishM7(context,true,false);}
 M7IOView PublishM7(M6OfflineContext context,bool cleanup,bool adverse){M7Owned owned;M6Owned original;lock(gate){owned=OwnM7(context);original=OwnM6(context);if(owned.Busy||original.Access!=null||cleanup&&!owned.Publication.Ready||!cleanup&&original.Reconciled)throw new InvalidOperationException("M7_ORIGINAL_ACCESS_BUSY_OR_TERMINAL");owned.Busy=true;original.Closing=true;original.Access="M7_PUBLICATION";original.AccessThread=Thread.CurrentThread.ManagedThreadId;}
  try{return owned.Publication.Publish(cleanup,adverse);}finally{lock(gate){owned.Busy=false;ExitM6(original);}}
 }
 internal void CloseM7Offline(M6OfflineContext context){M7Owned owned;lock(gate){owned=OwnM7(context);if(owned.Busy||!OwnM6(context).Reconciled)throw new InvalidOperationException("M7_RESOURCES_UNRECONCILED");owned.Busy=true;}try{owned.Publication.Close();}finally{lock(gate)owned.Busy=false;}}
 internal void AttachM7UntrustedStage2(M6OfflineContext context,string complete,string partial,IDictionary record,IDictionary owner,bool cleanup){AttachM7UntrustedStage2WithFinal(context,complete,partial,record,owner,null,cleanup);}
 internal void AttachM7UntrustedStage2WithFinal(M6OfflineContext context,string complete,string partial,IDictionary record,IDictionary owner,IDictionary finalInspection,bool cleanup){lock(gate){var state=OwnM7(context);if(state.Busy||OwnM6(context).Access!=null)throw new InvalidOperationException("M7_STAGE2_OWNER_BUSY");state.Publication.AttachUntrustedStage2(complete,partial,record,owner,finalInspection,cleanup);}}
 partial void BeforeM6EvidenceCleanup(M6OfflineContext context,ref bool allow){M7Owned owned;if(!m7Contexts.TryGetValue(context,out owned))return;if(owned.Failed||owned.Busy||owned.Publication==null||owned.Publication.Busy||!owned.Publication.Ready||owned.Publication.LaterAttempted&&!owned.Publication.LaterReady){allow=false;return;}if(!OwnM6(context).Reconciled)owned.Publication.NoteCleanupAttempt();}
}
