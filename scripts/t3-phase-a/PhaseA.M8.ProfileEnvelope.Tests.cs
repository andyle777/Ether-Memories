using System;
using System.Text;
using EtherMemories.PhaseA.M8;
public static class M8ProfileEnvelopeTests {
 static int count;
 static void Reject(byte[] input) { try { ProfileEnvelope.ReadUntrusted(input); throw new Exception("accepted invalid input"); } catch(ArgumentException) { count++; } }
 public static string Run() {
  var bytes=Encoding.UTF8.GetBytes("{\"schema\":\"phasea.protected-machine-profile.v1\",\"deploymentScope\":\"SINGLE_HOST_LOCAL_WINDOWS\"}\n");
  var r=ProfileEnvelope.ReadUntrusted(bytes); if(r.AuthorizationVerified || r.ProtectionVerified) throw new Exception("untrusted input became authority");
  bytes[0]=0; if(r.RawBytes[0]!=123)throw new Exception("input mutation"); var copy=r.RawBytes;copy[0]=0;if(r.RawBytes[0]!=123)throw new Exception("output mutation");
  Reject(new byte[0]);Reject(new byte[32769]);Reject(Encoding.UTF8.GetBytes("{}"));Reject(new byte[]{0xef,0xbb,0xbf,123,125,10});Reject(new byte[]{0xff,10});
  Reject(Encoding.UTF8.GetBytes("{\"deploymentScope\":\"SINGLE_HOST_LOCAL_WINDOWS\",\"schema\":\"phasea.protected-machine-profile.v1\"}\n"));
  Reject(Encoding.UTF8.GetBytes("{\"schema\":\"phasea.protected-machine-profile.v1\",\"schema\":\"phasea.protected-machine-profile.v1\",\"deploymentScope\":\"SINGLE_HOST_LOCAL_WINDOWS\"}\n"));
  Reject(Encoding.UTF8.GetBytes("{ \"schema\":\"phasea.protected-machine-profile.v1\",\"deploymentScope\":\"SINGLE_HOST_LOCAL_WINDOWS\"}\n"));
  return "PASS immutable untrusted canonical envelope; 8 invalid inputs rejected";
 }
 public static void ReviewVector(byte[] value) { var r=ProfileEnvelope.ReadUntrusted(value); if(r.AuthorizationVerified||r.ProtectionVerified)throw new Exception("vector became authority"); }
}
