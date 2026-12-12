using System;
using EtherMemories.PhaseA.M3;

// Offline shared-pool integration only. The pool, input and result do not
// establish a protected deployment or issue production authority.
namespace EtherMemories.PhaseA.M8 {
 internal static class AccountedProfile {
  internal static UntrustedProfileEnvelope ReadUntrusted(M3OfflineAccounting pool,byte[] bytes){
   if(pool==null)throw new ArgumentException("PROFILE_ACCOUNTING_OWNER_MISSING");
   using(var work=pool.BeginEvidenceWork(8L*1048576)){
    var result=ProfileSchema.ReadUntrusted(bytes);
    work.Complete(1048576);
    return result;
   }
  }
 }
}
