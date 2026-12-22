using System;
using System.IO;
using System.Linq;
using EtherMemories.PhaseA.R16B;
namespace EtherMemories.PhaseA.M8 {
 internal static class M8DisposableExecutionRules {
  internal static bool Control(Scenario scenario){return scenario==Scenario.READ_CONTROL_PERMISSIVE||scenario==Scenario.CREATE_CONTROL_PROBE||
   scenario==Scenario.OVERWRITE_CONTROL_PERMISSIVE||scenario==Scenario.DELETE_CONTROL_PERMISSIVE||scenario==Scenario.RENAME_CONTROL_PERMISSIVE;}
 }
 // Bootstrap envelope, separate from the unchanged typed operation frames.
 internal sealed class M8BootstrapFrame {
  internal const int MaxBytes=4660;
  internal readonly byte[] Payload,Signature,Request;
  M8BootstrapFrame(byte[] payload,byte[] signature,byte[] request){Payload=payload;Signature=signature;Request=request;}
  internal static byte[] Encode(UntrustedAuthorizationHandoff payload,byte[] signature,byte[] request){
   if(signature==null||signature.Length!=384||request==null||request.Length!=172)throw new ArgumentException("BOOTSTRAP_BOUND");
   var bytes=payload.CanonicalBytes;var frame=new byte[8+bytes.Length+384+172];
   frame[0]=77;frame[1]=56;frame[2]=88;frame[3]=49;
   uint size=(uint)bytes.Length;for(int i=0;i<4;i++)frame[4+i]=(byte)(size>>(24-8*i));
   Buffer.BlockCopy(bytes,0,frame,8,bytes.Length);Buffer.BlockCopy(signature,0,frame,8+bytes.Length,384);
   Buffer.BlockCopy(request,0,frame,8+bytes.Length+384,172);Validate(frame);return frame;
  }
  internal static void Validate(byte[] frame){Decode(frame);}
  internal static M8BootstrapFrame Decode(byte[] frame){
   if(frame==null||frame.Length<565||frame.Length>MaxBytes||frame[0]!=77||frame[1]!=56||frame[2]!=88||frame[3]!=49)
    throw new ArgumentException("BOOTSTRAP_HEADER");
   uint size=0;for(int i=0;i<4;i++)size=(size<<8)|frame[4+i];
   if(size<1||size>4096||frame.Length!=8+size+384+172)throw new ArgumentException("BOOTSTRAP_LENGTH");
   var payload=frame.Skip(8).Take((int)size).ToArray();UntrustedAuthorizationHandoff.Parse(payload);
   return new M8BootstrapFrame(payload,frame.Skip(8+(int)size).Take(384).ToArray(),frame.Skip(8+(int)size+384).ToArray());
  }
  internal static M8BootstrapFrame Read(Stream input){
   var buffer=new byte[MaxBytes+1];int used=0;
   while(used<buffer.Length){int n=input.Read(buffer,used,buffer.Length-used);if(n==0)break;used+=n;}
   return Decode(buffer.Take(used).ToArray()); // Exact frame and EOF, including trailing-byte rejection.
  }
 }
}
