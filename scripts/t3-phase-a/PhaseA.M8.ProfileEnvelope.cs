using System;
using EtherMemories.PhaseA.R16C3B;

// Diagnostic canonical envelope only. It does not validate the complete
// profile schema, inspect protected objects, or issue an authority capability.
namespace EtherMemories.PhaseA.M8 {
 internal sealed class UntrustedProfileEnvelope {
  readonly byte[] raw;
  internal readonly bool AuthorizationVerified=false, ProtectionVerified=false;
  internal UntrustedProfileEnvelope(byte[] value){raw=(byte[])value.Clone();}
  internal byte[] RawBytes {get{return (byte[])raw.Clone();}}
 }
 internal static class ProfileEnvelope {
  internal static UntrustedProfileEnvelope ReadUntrusted(byte[] input){
   if(input==null||input.Length==0||input.Length>32768)throw new ArgumentException("PROFILE_ENVELOPE_SIZE");
   byte[] owned=(byte[])input.Clone();int nodes;var root=ReceiptCanonicalJson.DecodeOwned(owned,out nodes);
   if(root.Kind!=ReceiptKind.Object||root.Count<2||root.Name(0)!="schema"||root.Name(1)!="deploymentScope"||root.Get(0).AsString()!="phasea.protected-machine-profile.v1"||root.Get(1).AsString()!="SINGLE_HOST_LOCAL_WINDOWS")throw new ArgumentException("PROFILE_ENVELOPE_HEADER");
   byte[] canonical=ReceiptCanonicalJson.Encode(root);if(canonical.Length!=owned.Length)throw new ArgumentException("PROFILE_ENVELOPE_CANONICAL");
   for(int i=0;i<owned.Length;i++)if(owned[i]!=canonical[i])throw new ArgumentException("PROFILE_ENVELOPE_CANONICAL");
   return new UntrustedProfileEnvelope(owned);
  }
 }
}
