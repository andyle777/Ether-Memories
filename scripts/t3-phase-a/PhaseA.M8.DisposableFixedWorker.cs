using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16A;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C1;
using EtherMemories.PhaseA.R16C3B;

// Separate disposable image only. The frozen designated worker is unchanged.
internal static class M8DisposableFixedWorker {
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("kernel32.dll")]static extern uint SuspendThread(IntPtr thread);
 [DllImport("kernel32.dll")]static extern IntPtr GetStdHandle(int role);
 [DllImport("kernel32.dll")]static extern bool SetStdHandle(int role,IntPtr value);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 [DllImport("kernelbase.dll")]static extern bool CompareObjectHandles(IntPtr first,IntPtr second);
 static byte[] ReadFixture(string path,int bound){
  using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
   if(file.Length<1||file.Length>bound)throw new InvalidOperationException("FIXTURE_BOUND");
   var bytes=new byte[(int)file.Length];int used=0;
   while(used<bytes.Length){int n=file.Read(bytes,used,bytes.Length-used);if(n==0)throw new EndOfStreamException();used+=n;}return bytes;
  }
 }
 static bool Current(long deadline){long now=Stopwatch.GetTimestamp();return deadline>1&&now>=0&&now<deadline-1;}
 internal static int Main(){
  string root=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
  int calls=0;string state="INCOMPLETE",cleanup="NOT_CREATED";bool replay=false;
  FixedOperationCore core=null;M8FixtureMetadata fixture=null;var refs=new IntPtr[3];Stream diagnostic=null;
  try{
   diagnostic=Console.OpenStandardError();
   string[] bootstrap=Encoding.ASCII.GetString(ReadFixture(Path.Combine(root,"cp05.case"),256)).Split('|');
   if(bootstrap.Length!=3)throw new InvalidOperationException("BOOTSTRAP_EXPECTATION_MISSING");
   long deadline=Int64.Parse(bootstrap[0]);string fault=bootstrap[1];
   Guid setup;if(bootstrap[2].Length!=32||!Guid.TryParseExact(bootstrap[2],"N",out setup)||setup==Guid.Empty)throw new InvalidOperationException("ORIGINAL_SETUP_REQUIRED");
   if(!Current(deadline))throw new TimeoutException();
   fixture=new M8FixtureMetadata();
   if(fixture.Open(Path.Combine(root,"profile.json"),null,true))core=fixture.Borrow();
   else{
    if(!fixture.Reconcile(Stopwatch.StartNew(),5000))throw new InvalidOperationException("FIXTURE_SELECTION_CLOSE_UNCERTAIN");
    fixture=null;core=FixedOperationCore.CreateDisposable();
   }
   byte[] snapshot=fixture==null?ReceiptCanonicalJson.Encode(core.CaptureM8DisposableSetup()):fixture.SetupBytes();byte[] fixtureDigest;
   using(var sha=SHA256.Create())fixtureDigest=sha.ComputeHash(snapshot);
   var prefix=new byte[72];prefix[0]=77;prefix[1]=56;prefix[2]=67;prefix[3]=49;
   Buffer.BlockCopy(ChildAuthorizationVerifier.FreshChallenge(),0,prefix,4,32);
   Buffer.BlockCopy(BitConverter.GetBytes(GetCurrentThreadId()),0,prefix,36,4);Buffer.BlockCopy(fixtureDigest,0,prefix,40,32);
   diagnostic.Write(prefix,0,prefix.Length);diagnostic.Flush();
   // The controller observes this exact original primary thread suspended,
   // spends CP-04 authorization, then performs the checked final resume.
   if(SuspendThread(GetCurrentThread())!=0)throw new InvalidOperationException("SELF_SUSPEND_UNVERIFIED");
   if(!Current(deadline))throw new TimeoutException();
   var trust=ReadFixture(Path.Combine(root,"cp05.trust"),4124);byte[] expected;
   using(var reader=new BinaryReader(new MemoryStream(trust))){
    int size=reader.ReadInt32();if(size<1||size>4096)throw new InvalidOperationException("TRUST_LENGTH");
    expected=reader.ReadBytes(size);for(int i=0;i<3;i++)refs[i]=new IntPtr(reader.ReadInt64());
    if(expected.Length!=size||reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidOperationException("TRUST_INCOMPLETE");
   }
   if(ChildAuthorizationVerifier.ReadFixtureDeadline(expected)!=deadline)throw new InvalidOperationException("BOOTSTRAP_DEADLINE_CHANGED");
   if(fault=="blocked-io")Thread.Sleep(Timeout.Infinite);
   M8BootstrapFrame frame=M8BootstrapFrame.Read(Console.OpenStandardInput());
   if(fault=="worker-failure")throw new InvalidOperationException("INJECTED_WORKER_FAILURE");
   if(fault=="pipe-substitution"&&!SetStdHandle(-12,GetStdHandle(-11)))throw new InvalidOperationException("SUBSTITUTION_FAILED");
   if(fault=="verification-timeout")typeof(ChildAuthorizationVerifier).GetField("compareObjects",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,
    new Func<IntPtr,IntPtr,bool>((first,second)=>{while(Current(deadline))Thread.Sleep(1);return CompareObjectHandles(first,second);}));
   var key=new RSAParameters{Modulus=Convert.FromBase64String(DisposableVerifierPin.Modulus),Exponent=new byte[]{1,0,1}};
   if(!ChildAuthorizationVerifier.TryAccept(expected,key,refs,frame.Payload,frame.Signature,frame.Request)){
    state=ChildAuthorizationVerifier.Outcome();return 2;
   }
   if(!Current(deadline))throw new TimeoutException();
   var authorized=UntrustedAuthorizationHandoff.Parse(expected);
   if(authorized.Root.Get("association").Get("setupPermitRef").AsString()!=bootstrap[2])
    throw new InvalidOperationException("ORIGINAL_DISPOSABLE_SETUP_SCOPE_MISMATCH");
   if(fault=="fixture-substitution")File.WriteAllText(Path.Combine(core.Root,"control","original.bin"),"substituted");
   if(!M8DisposableExecutionRules.Control(authorized.Request.Scenario)&&fixture==null)throw new InvalidOperationException("ORIGINAL_PROTECTED_FIXTURE_REQUIRED");
   if(fixture!=null)fixture.RequireSignedBinding(authorized.Root.Get("association").Get("profileSha256").AsString(),authorized.Root.Get("association").Get("fixtureReceiptSha256").AsString());
   byte[] currentFixture;
   using(var sha=SHA256.Create())currentFixture=sha.ComputeHash(fixture==null?ReceiptCanonicalJson.Encode(core.CaptureM8DisposableSetup()):fixture.SetupBytes());
   if(!fixtureDigest.SequenceEqual(currentFixture)||authorized.Root.Get("association").Get("fixtureReceiptSha256").AsString()!=BitConverter.ToString(fixtureDigest).Replace("-","").ToLowerInvariant())
    throw new InvalidOperationException("ORIGINAL_FIXTURE_BINDING_CHANGED");
   if(!Current(deadline))throw new TimeoutException();
   var decoder=new RequestDecoder(authorized.Request);decoder.Feed(frame.Request,0,frame.Request.Length);var request=decoder.CompleteInput();
   calls++;CoreResult original=core.Execute(request.Scenario.ToString());
   var mapped=OfflineCoreResultAdapter.Map(original,new ResponseExpectation(request,4096,false),core.FixtureId);
   replay=ChildAuthorizationVerifier.TryAccept(expected,key,refs,frame.Payload,frame.Signature,frame.Request);
   if(replay)throw new InvalidOperationException("CHILD_REPLAY_ACCEPTED");
   state=ChildAuthorizationVerifier.Outcome()+":coreObserved="+original.Observed+":coreError="+original.Error;
   if(mapped.Frame==null)throw new InvalidOperationException("ORIGINAL_RESULT_UNMAPPED");
   if(fault=="late-response")while(Current(deadline))Thread.Sleep(1);
   // A late frame is adverse evidence, never timely acceptance. Ordinary
   // execution refuses late output; this fixture fault tests controller denial.
   if(!Current(deadline)&&fault!="late-response")throw new TimeoutException();
   var output=Console.OpenStandardOutput();byte[] result=mapped.Frame;output.Write(result,0,result.Length);output.Flush();
   return Current(deadline)?0:3;
  }catch(Exception error){state=error.GetType().Name+":"+error.Message;return 4;}
  finally{
   var cleanupClock=Stopwatch.StartNew();
   int uncertain=0;foreach(IntPtr handle in refs)if(handle!=IntPtr.Zero&&(PhaseAFixedProcessLifecycle.CleanupLeft(cleanupClock,5000)==0||!CloseHandle(handle)))uncertain++;
   if(core!=null)cleanup=core.TryCleanup().Status;
   if(fixture!=null&&!fixture.Reconcile(cleanupClock,5000))uncertain++;
   if(diagnostic!=null){
    byte[] text=Encoding.ASCII.GetBytes("\nCP06 calls="+calls+" replay="+replay+" cleanup="+cleanup+" closeUncertain="+uncertain+" state="+state+"\n");
    try{diagnostic.Write(text,0,text.Length);diagnostic.Flush();}catch{}
   }
  }
 }
}

namespace EtherMemories.PhaseA.R16A {
 public sealed partial class FixedOperationCore {
  internal ReceiptValue CaptureM8DisposableSetup(){
   lock(gate){CheckRoot();var snapshot=Capture();if(!snapshot.Complete)throw new InvalidOperationException("FIXTURE_OBSERVATION_INCOMPLETE");
    return ReceiptValue.Object(new[]{"class","fixture","files"},ReceiptValue.String("DISPOSABLE_ORIGINAL_CHILD_FIXTURE"),
     ReceiptValue.String(FixtureId),ReceiptValue.Array(snapshot.Files.Select(file=>ReceiptValue.Object(new[]{"path","present","length","digest","createdTicks"},
      ReceiptValue.String(file.Relative),ReceiptValue.Bool(file.Exists),ReceiptValue.UInt(checked((uint)Math.Max(0,file.Length))),
      ReceiptValue.String(file.Digest??""),ReceiptValue.String(file.CreationTimeUtcTicks.ToString(System.Globalization.CultureInfo.InvariantCulture)))).ToArray()));
   }
  }
 }
}
