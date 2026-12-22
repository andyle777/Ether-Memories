// Disposable verifier executable only. No fixed operation core is linked.
using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using System.Security.Cryptography;
using System.Runtime.InteropServices;

internal static class ChildVerificationProcessTests {
 const BindingFlags Hidden=BindingFlags.Static|BindingFlags.NonPublic;
 [DllImport("kernel32.dll")]static extern IntPtr GetStdHandle(int role);
 [DllImport("kernel32.dll")]static extern bool SetStdHandle(int role,IntPtr value);
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
 [DllImport("advapi32.dll")]static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
 [DllImport("advapi32.dll")]static extern bool AdjustTokenPrivileges(IntPtr token,bool all,IntPtr state,int length,IntPtr old,IntPtr needed);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 static byte[] Read(string path,int limit){
  using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
   if(stream.Length<1||stream.Length>limit)throw new Exception("FIXTURE_SIZE");
   var bytes=new byte[(int)stream.Length];int used=0;
   while(used<bytes.Length){int count=stream.Read(bytes,used,bytes.Length-used);if(count==0)throw new Exception("FIXTURE_TRUNCATED");used+=count;}
   return bytes;
  }
 }
 static object Call(Type type,string name,params object[] args){return type.GetMethod(name,Hidden).Invoke(null,args);}
 internal static int Main(){
  var type=typeof(ChildVerificationProcessTests).Assembly.GetType("EtherMemories.PhaseA.M8.ChildAuthorizationVerifier");
  if(type==null){Console.Error.WriteLine("CP05_CHILD_VERIFIER_MISSING");return 71;}
  string root=Path.GetDirectoryName(typeof(ChildVerificationProcessTests).Assembly.Location);
  string report=Path.Combine(root,"cp05.result");
  string outcome="INCOMPLETE";bool accepted=false,replay=false;int gateInvocations=0;
  byte[] expected=null;var references=new IntPtr[3];
  var key=new RSAParameters{Modulus=Convert.FromBase64String(DisposableVerifierPin.Modulus),Exponent=new byte[]{1,0,1}};
  try{
   // This fixed adjacent fixture is held read-only by the test controller.
   // Neither the authentication file nor the ordinary v2 request supplies it.
   var trust=Read(Path.Combine(root,"cp05.trust"),4124);
   using(var reader=new BinaryReader(new MemoryStream(trust))){
    int size=reader.ReadInt32();if(size<1||size>4096)throw new Exception("TRUST_SIZE");
    expected=reader.ReadBytes(size);if(expected.Length!=size)throw new Exception("TRUST_TRUNCATED");
    for(int i=0;i<3;i++)references[i]=new IntPtr(reader.ReadInt64());
    if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new Exception("TRUST_TRAILING");
   }
   string scenario=Encoding.ASCII.GetString(Read(Path.Combine(root,"cp05.case"),64));
   byte[] challenge=(byte[])Call(type,"FreshChallenge");
   File.WriteAllBytes(Path.Combine(root,"cp05.challenge.tmp"),challenge);
   File.Move(Path.Combine(root,"cp05.challenge.tmp"),Path.Combine(root,"cp05.challenge"));
   var deadline=(long)Call(type,"ReadFixtureDeadline",expected);
   while(!File.Exists(Path.Combine(root,"cp05.ready"))&&Stopwatch.GetTimestamp()+1<deadline)Thread.Sleep(1);
   var auth=Read(Path.Combine(root,"cp05.auth"),4660);
   byte[] payload,signature,request;
   using(var reader=new BinaryReader(new MemoryStream(auth))){
    int size=reader.ReadInt32();if(size<1||size>4096)throw new Exception("AUTH_SIZE");
    payload=reader.ReadBytes(size);signature=reader.ReadBytes(384);request=reader.ReadBytes(172);
    if(payload.Length!=size||signature.Length!=384||request.Length!=172||reader.BaseStream.Position!=reader.BaseStream.Length)throw new Exception("AUTH_INCOMPLETE");
   }
   if(scenario=="pipe-endpoint"&&!SetStdHandle(-12,GetStdHandle(-11)))throw new Exception("SUBSTITUTION_FAILED");
   if(scenario=="modified-token"){
    IntPtr token;
    if(!OpenProcessToken(GetCurrentProcess(),0x28,out token))throw new Exception("MUTATION_OPEN_FAILED");
    bool changed=false,closed=false;
    try{changed=AdjustTokenPrivileges(token,true,IntPtr.Zero,0,IntPtr.Zero,IntPtr.Zero);}finally{closed=CloseHandle(token);}
    if(!changed||!closed)throw new Exception("MUTATION_FAILED");
   }
   if(scenario=="expired")while(Stopwatch.GetTimestamp()<=deadline+2)Thread.Sleep(1);
   if(scenario=="native-unavailable")type.GetField("compareObjects",Hidden).SetValue(null,new Func<IntPtr,IntPtr,bool>((a,b)=>{throw new EntryPointNotFoundException();}));
   if(scenario=="uncertain-close")type.GetField("closeNative",Hidden).SetValue(null,new Func<IntPtr,bool>(h=>false));
   if(scenario=="concurrent"){
    bool left=false,right=false;
    using(var start=new ManualResetEvent(false)){
     var a=new Thread(()=>{start.WaitOne();left=(bool)Call(type,"TryAccept",expected,key,references,payload,signature,request);});
     var b=new Thread(()=>{start.WaitOne();right=(bool)Call(type,"TryAccept",expected,key,references,payload,signature,request);});
     a.Start();b.Start();start.Set();
     if(!a.Join(5000)||!b.Join(5000)||left==right)throw new Exception("CONCURRENT_ACCEPTANCE_FAILED");
     accepted=left||right;
    }
   }else accepted=(bool)Call(type,"TryAccept",expected,key,references,payload,signature,request);
   if(accepted)gateInvocations++; // Authorization gate probe; no operation dispatch.
   replay=(bool)Call(type,"TryAccept",expected,key,references,payload,signature,request);
   outcome=(string)Call(type,"Outcome");
  }catch{
   Call(type,"RejectIncomplete");outcome=(string)Call(type,"Outcome");
  }
  // Remotely duplicated references remain enclosed by the original process
  // owner. Checked child close results are observations, not manager authority.
  int referenceCloseFailures=0;
  foreach(var handle in references)if(handle!=IntPtr.Zero&&!CloseHandle(handle))referenceCloseFailures++;
  File.WriteAllText(report,"accepted="+accepted+";replay="+replay+";gates="+gateInvocations+
   ";fixedOperations=0;outcome="+outcome+";referenceCloseFailures="+referenceCloseFailures,Encoding.ASCII);
  return replay||referenceCloseFailures!=0?72:0;
 }
}
