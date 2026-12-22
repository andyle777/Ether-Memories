using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using EtherMemories.PhaseA.M1;

public sealed partial class PhaseAIndependentControl {
 internal sealed partial class M8Preparation {
  string disposableVerifierImage;
  readonly IntPtr[] disposableVerifierReferences=new IntPtr[3],disposableVerifierFixtureFiles=new IntPtr[3];
  readonly bool[] disposableVerifierFixtureCloseAttempted=new bool[3];
  internal byte[] disposableChildVerification;
  bool disposableReferencesAttempted;
  readonly Func<IntPtr,bool> closeVerifierFixtureNative=BootstrapObjects.CloseHandle;
  [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool DuplicateHandle(IntPtr fromProcess,IntPtr source,IntPtr toProcess,out IntPtr target,uint access,bool inherit,uint options);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateFileW(string path,uint access,uint share,IntPtr attributes,uint disposition,uint flags,IntPtr template);
  [DllImport("kernel32.dll")]static extern bool WriteFile(IntPtr handle,byte[] data,uint count,out uint written,IntPtr overlap);
  [DllImport("kernel32.dll")]static extern bool FlushFileBuffers(IntPtr handle);
  void RequireDisposableVerifierImage(string image){
   string name=Path.GetFileName(image);
   if(name!="PhaseA.M8.DisposableVerifier.exe"&&name!="PhaseA.M8.DisposableFixedWorker.exe")throw new InvalidOperationException("DISPOSABLE_VERIFIER_IMAGE_INVALID");
   string expected=Path.Combine(offline.DirectoryPath,name);
   if(!offline.Registered||!String.Equals(Path.GetFullPath(image),expected,StringComparison.OrdinalIgnoreCase)||!File.Exists(expected))
    throw new InvalidOperationException("DISPOSABLE_VERIFIER_IMAGE_INVALID");
   disposableVerifierImage=expected;
   if(name=="PhaseA.M8.DisposableFixedWorker.exe"){
    if(executionSetup==null)throw new InvalidOperationException("ORIGINAL_DISPOSABLE_SETUP_REQUIRED");
    OpenM8ExecutionImage(expected);
   }
  }
  internal long[] CopyDisposableVerifierReferences(){
   lock(resourceGate){
    RequireCurrent();
    if(disposableVerifierImage==null||disposableReferencesAttempted||liveProvenance==null||!ChildTokenFromOriginalProcess)
     throw new InvalidOperationException("DISPOSABLE_VERIFIER_REFERENCES_INVALID");
    disposableReferencesAttempted=true;
    suspendedProcess.UseOriginalAcquisitionHandles((process,thread)=>{
     // CP-03 retained originals survive checked closure of parent child-end
     // copies. These are duplicates of the same three objects, not new roles.
     for(int i=0;i<3;i++)if(!DuplicateHandle(GetCurrentProcess(),liveProvenance.EndpointReference(i),process,
      out disposableVerifierReferences[i],0,false,2))throw new InvalidOperationException("ENDPOINT_REFERENCE_DUPLICATION_FAILED");
    });
    return Array.ConvertAll(disposableVerifierReferences,h=>h.ToInt64());
   }
  }
  internal void HoldDisposableVerifierFixture(string name,byte[] bytes){
   lock(resourceGate){
    RequireCurrent();
    string[] names={"cp05.trust","cp05.case","cp05.auth"};int slot=Array.IndexOf(names,name);
    if(disposableVerifierImage==null||slot<0||bytes==null||bytes.Length<1||bytes.Length>4660||
       suspendedProcessReservation==null||suspendedProcessReservation.Closed||disposableVerifierFixtureFiles[slot]!=IntPtr.Zero)
     throw new InvalidOperationException("DISPOSABLE_FIXTURE_INVALID");
    // The fixed slot and original 64 KiB stage exist before CreateFile.
    disposableVerifierFixtureFiles[slot]=CreateFileW(Path.Combine(offline.DirectoryPath,name),0xc0000000,1,IntPtr.Zero,1,0x80,IntPtr.Zero);
    if(disposableVerifierFixtureFiles[slot]==new IntPtr(-1)){
     disposableVerifierFixtureFiles[slot]=IntPtr.Zero;throw new InvalidOperationException("DISPOSABLE_FIXTURE_CREATE_FAILED");
    }
    uint written;
    if(!WriteFile(disposableVerifierFixtureFiles[slot],bytes,(uint)bytes.Length,out written,IntPtr.Zero)||written!=bytes.Length||
     !FlushFileBuffers(disposableVerifierFixtureFiles[slot]))throw new InvalidOperationException("DISPOSABLE_FIXTURE_WRITE_UNVERIFIED");
    RequireCurrent();
   }
  }
  bool CloseDisposableVerifierFixtures(Stopwatch watch,int milliseconds){
   bool closed=true;
   for(int i=0;i<3;i++){
    if(disposableVerifierFixtureFiles[i]==IntPtr.Zero)continue;
    if(disposableVerifierFixtureCloseAttempted[i]){closed=false;continue;}
    if(PhaseAFixedProcessLifecycle.CleanupLeft(watch,milliseconds)==0)return false;
    disposableVerifierFixtureCloseAttempted[i]=true;
    try{if(closeVerifierFixtureNative(disposableVerifierFixtureFiles[i]))disposableVerifierFixtureFiles[i]=IntPtr.Zero;else closed=false;}
    catch{closed=false;}
   }
   return CloseM8ExecutionImage()&&closed;
  }
  internal void ResumeDisposableVerifier(){
   lock(resourceGate){
    RequireCurrent();
    if(disposableVerifierImage==null||!disposableReferencesAttempted)throw new InvalidOperationException("DISPOSABLE_VERIFIER_NOT_BOUND");
    suspendedProcess.ResumeDisposableVerifierOnly();
   }
  }
 }
 internal string AcquireM8DisposableVerifier(M8Preparation preparation,M1Request request,string image){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.NativeAcquisitionInProgress||preparation.PreparationInProgress)
    return "MANAGER_CONTEXT_INVALID";
   preparation.SuspendedProcessAcquiring=true;
  }
  try{return preparation.AcquireOfflineSuspendedProcess(null,null,false,image);}
  finally{lock(gate)preparation.SuspendedProcessAcquiring=false;}
 }
 void RequireM8DisposableVerifier(M8Preparation preparation,M1Request request){
  if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.NativeAcquisitionInProgress||preparation.PreparationInProgress)
   throw new InvalidOperationException("MANAGER_CONTEXT_INVALID");
 }
 internal long[] CopyM8DisposableVerifierReferences(M8Preparation preparation,M1Request request){
  lock(gate){RequireM8DisposableVerifier(preparation,request);return preparation.CopyDisposableVerifierReferences();}
 }
 internal void HoldM8DisposableVerifierFixture(M8Preparation preparation,M1Request request,string name,byte[] bytes){
  lock(gate){RequireM8DisposableVerifier(preparation,request);preparation.HoldDisposableVerifierFixture(name,bytes);}
 }
 internal void ResumeM8DisposableVerifier(M8Preparation preparation,M1Request request){
  lock(gate){
   RequireM8DisposableVerifier(preparation,request);
   preparation.ResumeDisposableVerifier();
  }
 }
 internal void RecordM8DisposableChildVerification(M8Preparation preparation,M1Request request,byte[] report){
  lock(gate){RequireM8DisposableVerifier(preparation,request);
   if(report==null||report.Length<1||report.Length>1024||preparation.disposableChildVerification!=null)
    throw new InvalidOperationException("CHILD_REPORT_INVALID_OR_REPLAYED");
   preparation.disposableChildVerification=(byte[])report.Clone(); // Untrusted evidence, never authority.
  }
 }
 internal byte[] ReadM8DisposableChildVerification(M8Preparation preparation,M1Request request){
  lock(gate){
   if(preparation==null||!preparation.Original(this,request,m8Session)||
    (!m8Preparations.Contains(preparation)&&!m8EvidenceOwners.Contains(preparation)))return null;
   return preparation.disposableChildVerification==null?null:(byte[])preparation.disposableChildVerification.Clone();
  }
 }
}
