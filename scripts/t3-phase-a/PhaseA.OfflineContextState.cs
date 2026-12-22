using System;
using EtherMemories.PhaseA.R16B;

// Pure validation of supplied offline model states. No state here describes a
// real acquisition, held lease, claim write, authentic evidence or dispatch.
namespace EtherMemories.PhaseA.R16C2 {
 internal enum OfflineContextStage {Reserved,AuthorityAssociated,ClaimRecordedForModel,SuspendedSetupForModel,EvidenceReservedForModel,AcquisitionAssociatedForModel,FinalContextModeled,TerminalRetained,ReconciledForModel}
 internal sealed class OfflineContextBinding {
  internal readonly OfflineValidatedAuthorityData AuthorityData;
  internal readonly object Manager,Session,Request,Reservation,Worker,Permit,FixtureModel,AcquisitionModel;
  internal readonly Scenario Scenario;
  internal readonly string Experiment,Attempt,Run;
  internal readonly uint BudgetMs;
  readonly byte[] nonce;
  internal byte[] ReservationNonce {get{return (byte[])nonce.Clone();}}
  internal OfflineContextBinding(OfflineValidatedAuthorityData data,object manager,object session,object request,object reservation,object worker,object permit,object fixtureModel,object acquisitionModel,Scenario scenario,string experiment,string attempt,string run,uint budget,byte[] reservationNonce){
   if(data==null||manager==null||session==null||request==null||reservation==null||worker==null||permit==null||fixtureModel==null||acquisitionModel==null)throw new ArgumentException("OFFLINE_ASSOCIATION_MISSING");
   OperationProtocolV2.ValidateIdentity(scenario,data.ExpectedInstallationId,experiment,attempt,run,budget);
   nonce=OperationProtocolV2.CopyDigest(reservationNonce,true);
   AuthorityData=data;Manager=manager;Session=session;Request=request;Reservation=reservation;Worker=worker;Permit=permit;FixtureModel=fixtureModel;AcquisitionModel=acquisitionModel;Scenario=scenario;Experiment=experiment;Attempt=attempt;Run=run;BudgetMs=budget;
  }
 }
 internal sealed class OfflineContextState {
  internal readonly string EvidenceClass="OFFLINE_CONTEXT_MODEL_UNTRUSTED";
  internal readonly bool CanDispatch=false,AuthorizationVerified=false;
  internal readonly OfflineContextStage Stage;
  internal readonly OfflineContextBinding Binding;
  internal readonly bool ConsumedForModel,OwnershipRetainedForModel;
  internal OfflineContextState(OfflineContextBinding binding,OfflineContextStage stage,bool consumed,bool retained){Binding=binding;Stage=stage;ConsumedForModel=consumed;OwnershipRetainedForModel=retained;}
 }
 internal static class OfflineContextStateValidator {
  internal static string ProductionDisposition {get{return "PRODUCTION_CONTEXT_ISSUER_NOT_IMPLEMENTED";}}
  internal static string MissingAuthenticDependencies {get{return "Protected authority/bootstrap/lease and claim-body compatibility; authentic fixture receipt and F01/F02 original acquisition producer/publication/reader; approved typed production consumers";}}
  internal static OfflineContextState Start(OfflineContextBinding binding){if(binding==null)throw new ArgumentException("OFFLINE_ASSOCIATION_MISSING");return new OfflineContextState(binding,OfflineContextStage.Reserved,false,false);}
  // Re-evaluating the same immutable values is permitted for analysis; this is
  // not a one-shot capability registry. Actual replay denial remains admission's
  // responsibility and cannot be established by an offline state validator.
  internal static OfflineContextState Advance(OfflineContextState previous,OfflineContextStage next,OfflineContextBinding original){
   if(previous==null||original==null||!Object.ReferenceEquals(previous.Binding,original))throw new ArgumentException("OFFLINE_ORIGINAL_CONTEXT_MISMATCH");
   if(previous.Stage<OfflineContextStage.Reserved||previous.Stage>OfflineContextStage.ReconciledForModel)throw new ArgumentException("OFFLINE_PREDECESSOR_INVALID");
   bool beforeClaim=previous.Stage<=OfflineContextStage.AuthorityAssociated;
   bool activeConsumed=previous.Stage>=OfflineContextStage.ClaimRecordedForModel&&previous.Stage<=OfflineContextStage.FinalContextModeled;
   bool mustRetain=previous.Stage>=OfflineContextStage.SuspendedSetupForModel&&previous.Stage<=OfflineContextStage.TerminalRetained;
   if((beforeClaim&&previous.ConsumedForModel)||(activeConsumed&&!previous.ConsumedForModel)||previous.OwnershipRetainedForModel!=mustRetain)throw new ArgumentException("OFFLINE_PREDECESSOR_INCONSISTENT");
   bool terminal=next==OfflineContextStage.TerminalRetained;
   if(terminal){if(previous.Stage==OfflineContextStage.TerminalRetained||previous.Stage==OfflineContextStage.ReconciledForModel)throw new ArgumentException("OFFLINE_TERMINAL_REPLAY");return new OfflineContextState(original,next,previous.ConsumedForModel,true);}
   if((int)next!=(int)previous.Stage+1||next==OfflineContextStage.Reserved||next>OfflineContextStage.ReconciledForModel)throw new ArgumentException("OFFLINE_STATE_ORDER_INVALID");
   bool consumed=previous.ConsumedForModel||next==OfflineContextStage.ClaimRecordedForModel;
   if(next>=OfflineContextStage.SuspendedSetupForModel&&next<=OfflineContextStage.FinalContextModeled&&!consumed)throw new ArgumentException("OFFLINE_ATTEMPT_NOT_CONSUMED");
   bool retained=next>=OfflineContextStage.SuspendedSetupForModel&&next!=OfflineContextStage.ReconciledForModel;
   return new OfflineContextState(original,next,consumed,retained);
  }
 }
}
