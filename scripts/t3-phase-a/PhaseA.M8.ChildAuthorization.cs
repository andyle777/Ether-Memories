using System;
using System.Linq;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;

namespace EtherMemories.PhaseA.M8 {
 // Child-local acceptance only. No installation, claim, setup or operation
 // authority is created here. Production has no approved trust-source loader.
 internal static class ChildAuthorizationVerifier {
  [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
  [DllImport("kernel32.dll")]static extern uint GetCurrentProcessId();
  [DllImport("kernel32.dll")]static extern IntPtr GetStdHandle(int role);
  [DllImport("kernel32.dll")]static extern uint GetFileType(IntPtr handle);
  [DllImport("kernel32.dll")]static extern bool GetProcessTimes(IntPtr process,out long created,out long exited,out long kernel,out long user);
  [DllImport("kernel32.dll")]static extern bool QueryPerformanceCounter(out long value);
  [DllImport("kernel32.dll")]static extern bool QueryPerformanceFrequency(out long value);
  [DllImport("advapi32.dll")]static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
  [DllImport("advapi32.dll")]static extern bool GetTokenInformation(IntPtr token,int kind,IntPtr data,int size,out int needed);
  [DllImport("kernelbase.dll")]static extern bool CompareObjectHandles(IntPtr first,IntPtr second);
  [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
  static readonly object gate=new object();
  static readonly byte[] challenge=CreateChallenge();
  static readonly Func<IntPtr,IntPtr,bool> compareObjects=CompareObjectHandles;
  static readonly Func<IntPtr,bool> closeNative=CloseHandle;
  static string state="AVAILABLE",reason="NOT_ATTEMPTED",tokenClose="NOT_ACQUIRED";
  static int tokenCloseAttempts;
  static uint observedPid;
  static long observedCreated,observedTick,observedFrequency;
  static string observedToken="NONE",observedModified="NONE";
  static int pipeMatches;
  static byte[] CreateChallenge(){var bytes=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);return bytes;}
  internal static byte[] FreshChallenge(){return (byte[])challenge.Clone();}
  internal static string Outcome(){lock(gate)return state+":"+reason+":tokenClose="+tokenClose+":tokenCloseAttempts="+tokenCloseAttempts+
   ":pid="+observedPid+":createdFILETIME="+observedCreated+":token="+observedToken+":modified="+observedModified+
   ":pipeMask="+pipeMatches+":qpc="+observedTick+":frequency="+observedFrequency;}
  internal static void RejectIncomplete(){lock(gate)if(state=="AVAILABLE"){state="REJECTED";reason="MISSING_OR_INCOMPLETE_TRUST_OR_AUTHORIZATION";}}
  static void Need(bool valid,string error){if(!valid)throw new InvalidOperationException(error);}
  static long Tick(ReceiptValue value){return Int64.Parse(value.AsString(),CultureInfo.InvariantCulture);}
  internal static long ReadFixtureDeadline(byte[] expected){return Tick(UntrustedAuthorizationHandoff.Parse(expected).Root.Get("clock").Get("effectiveDeadlineTick"));}
  static long CheckTime(UntrustedAuthorizationHandoff expected,UntrustedAuthorizationHandoff received){
   var clock=received.Root.Get("clock");
   Need(ReceiptCanonicalJson.Encode(clock).SequenceEqual(ReceiptCanonicalJson.Encode(expected.Root.Get("clock"))),"DEADLINE_SUBSTITUTED");
   long frequency=0,now=0;
   Need(QueryPerformanceFrequency(out frequency)&&frequency>0&&frequency==Tick(clock.Get("frequency"))&&
    QueryPerformanceCounter(out now),"CLOCK_UNAVAILABLE");
   observedFrequency=frequency;observedTick=now;
   Need(now>checked(Tick(clock.Get("reservationTick"))+1)&&checked(now+1)<Tick(clock.Get("effectiveDeadlineTick")),"DEADLINE_EXPIRED_OR_AMBIGUOUS");
   return now;
  }
  static byte[] TokenInformation(IntPtr token,int kind,int minimum){
   int size;GetTokenInformation(token,kind,IntPtr.Zero,0,out size);
   Need(size>=minimum&&size<=4096,"TOKEN_INFORMATION_UNAVAILABLE");
   var data=new byte[size];var pin=GCHandle.Alloc(data,GCHandleType.Pinned);
   try{int used;Need(GetTokenInformation(token,kind,pin.AddrOfPinnedObject(),size,out used)&&used==size,"TOKEN_INFORMATION_UNAVAILABLE");}
   finally{pin.Free();}
   return data;
  }
  static string TokenSid(IntPtr token){
   var data=new byte[512];var pin=GCHandle.Alloc(data,GCHandleType.Pinned);
   try{int used;Need(GetTokenInformation(token,1,pin.AddrOfPinnedObject(),data.Length,out used)&&used>=IntPtr.Size&&used<=data.Length,"TOKEN_USER_UNAVAILABLE");
    return new SecurityIdentifier(Marshal.ReadIntPtr(pin.AddrOfPinnedObject())).Value;
   }finally{pin.Free();}
  }
  static void CheckNativeChild(UntrustedAuthorizationHandoff payload,IntPtr[] references){
   var child=payload.Root.Get("child");long created,exited,kernel,user;
   observedPid=GetCurrentProcessId();
   Need(GetProcessTimes(GetCurrentProcess(),out created,out exited,out kernel,out user),"CHILD_PROCESS_TIME_UNAVAILABLE");observedCreated=created;
   Need(observedPid==child.Get("pid").AsUInt()&&
    DateTime.FromFileTimeUtc(created).ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",CultureInfo.InvariantCulture)==child.Get("createdAtUtc").AsString(),"CHILD_PROCESS_IDENTITY_MISMATCH");
   IntPtr token=IntPtr.Zero;
   try{
    Need(OpenProcessToken(GetCurrentProcess(),8,out token)&&token!=IntPtr.Zero,"PRIMARY_TOKEN_UNAVAILABLE");
    tokenClose="NOT_ATTEMPTED";
    var stats=TokenInformation(token,10,56);
    observedToken=BitConverter.ToUInt64(stats,0).ToString("x16");observedModified=BitConverter.ToUInt64(stats,48).ToString("x16");
    string sid=TokenSid(token);
    // TokenId is native object identity, not a claim of policy equivalence.
    Need(BitConverter.ToUInt32(stats,24)==1&&sid==child.Get("sid").AsString()&&
     BitConverter.ToUInt64(stats,0).ToString("x16")==child.Get("tokenId").AsString()&&
     BitConverter.ToUInt64(stats,8).ToString("x16")==child.Get("authenticationId").AsString()&&
     BitConverter.ToUInt64(stats,48).ToString("x16")==child.Get("modifiedId").AsString(),"CHILD_PRIMARY_TOKEN_MISMATCH");
   }finally{
    if(token!=IntPtr.Zero){tokenClose="CLOSE_UNVERIFIED";tokenCloseAttempts++;
     try{if(closeNative(token))tokenClose="CLOSED";}catch{}
    }
   }
   Need(tokenClose=="CLOSED","PRIMARY_TOKEN_CLOSE_UNCERTAIN");
   Need(references!=null&&references.Length==3&&references.Distinct().Count()==3,"PIPE_CUSTODY_MISSING");
   int[] roles={-11,-12,-10};
   for(int i=0;i<3;i++){
    IntPtr actual=GetStdHandle(roles[i]);
    Need(actual!=IntPtr.Zero&&actual!=new IntPtr(-1)&&references[i]!=IntPtr.Zero&&GetFileType(actual)==3&&
     compareObjects(actual,references[i]),"PIPE_ENDPOINT_IDENTITY_MISMATCH");
    pipeMatches|=1<<i;
   }
  }
  // The source of expectedCanonical/key/references must be independently
  // controlled by the bootstrap. They cannot be decoded from payload/request.
  // CP-05 supplies only a separately built, held disposable fixture loader.
  internal static bool TryAccept(byte[] expectedCanonical,RSAParameters independentlyExpectedKey,IntPtr[] retainedEndpointReferences,
   byte[] payload,byte[] signature,byte[] request){
   lock(gate){
    if(state!="AVAILABLE")return false;
    state="RESERVED";
    try{
     var expected=UntrustedAuthorizationHandoff.Parse(expectedCanonical);
     var received=UntrustedAuthorizationHandoff.Parse(payload);
     var references=retainedEndpointReferences==null?null:(IntPtr[])retainedEndpointReferences.Clone();
     Need(AuthorizationHandoffSignature.VerifyUntrusted(received,signature,independentlyExpectedKey),"SIGNATURE_REJECTED");
     long before=CheckTime(expected,received);
     Need(Convert.FromBase64String(received.Root.Get("childChallenge").AsString()).SequenceEqual(challenge),"CHILD_CHALLENGE_MISMATCH");
     CheckNativeChild(received,references);
     foreach(string field in new[]{"association","child"})
      Need(ReceiptCanonicalJson.Encode(received.Root.Get(field)).SequenceEqual(ReceiptCanonicalJson.Encode(expected.Root.Get(field))),"EXPECTED_CONTEXT_MISMATCH");
     Need(request!=null&&request.Length==OperationProtocolV2.RequestBytes&&OperationProtocolV2.EncodeRequest(received.Request).SequenceEqual(request),"V2_CONTEXT_MISMATCH");
     Need(CheckTime(expected,received)>checked(before+1),"CLOCK_ORDER_AMBIGUOUS");
     state="CONSUMED";reason="ACCEPTED_DISPOSABLE_BINDING_ONLY";return true;
    }catch(EntryPointNotFoundException){reason="NATIVE_OBJECT_COMPARISON_UNAVAILABLE";}
    catch(InvalidOperationException error){reason=error.Message;}
    catch{reason="MALFORMED_UNAVAILABLE_OR_INCOMPLETE";}
    state="REJECTED";return false;
   }
  }
 }
}
