using System;
using System.Collections.Generic;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M2;
using EtherMemories.PhaseA.M3;
using EtherMemories.PhaseA.M4;
using EtherMemories.PhaseA.M5;
using EtherMemories.PhaseA.R16C3B;

namespace EtherMemories.PhaseA.M5 {
 // Explicitly disposable source association. No production factory, issuer,
 // authorization, native producer or security verdict is created here.
 internal sealed class M5EvidenceView {
  internal readonly string EvidenceClass="OFFLINE_ORIGINAL_SOURCE_ASSOCIATION_NOT_NATIVE",Status,AcquisitionCanonical;
  internal readonly bool AuthenticProductionVerified=false,Aborted;
  internal readonly M2BoundObservation OriginalOperation;
  internal readonly M4Snapshot SubsequentVerification;
  internal M5EvidenceView(string status,bool aborted,string acquisition,M2BoundObservation original,M4Snapshot later){Status=status;Aborted=aborted;AcquisitionCanonical=acquisition;OriginalOperation=original;SubsequentVerification=later;}
 }
 internal sealed class M5OriginalBinding {
  internal readonly PhaseAIndependentControl Manager;internal readonly object Session,Epoch;
  internal readonly PhaseAIndependentControl.M1Reservation AdmissionReservation;
  internal readonly M4Attachment Attachment;internal readonly M2OfflineInvocation Invocation;
  internal readonly M1Request Request;internal readonly OfflineReceipt Fixture,Acquisition;
  internal readonly PhaseAEvidenceCoordinator Coordinator;internal readonly PhaseAEvidenceCoordinator.Reservation Reservation;
  internal readonly object OriginalRecord=new object();internal string AcquisitionCanonical,Status="RESERVED_OFFLINE";internal M2BoundObservation OriginalOperation;internal bool Aborted;
  internal M5OriginalBinding(PhaseAIndependentControl manager,object session,object epoch,PhaseAIndependentControl.M1Reservation admission,M4Attachment attachment,PhaseAEvidenceCoordinator coordinator,PhaseAEvidenceCoordinator.Reservation reservation){Manager=manager;Session=session;Epoch=epoch;AdmissionReservation=admission;Attachment=attachment;Invocation=attachment.Invocation;Request=Invocation.OriginalRequest;Fixture=Invocation.Data.Fixture;Acquisition=Invocation.Data.Acquisition;Coordinator=coordinator;Reservation=reservation;}
 }
}
public sealed partial class PhaseAIndependentControl {
 readonly object m5Epoch=new object();readonly PhaseAEvidenceCoordinator m5Coordinator=new PhaseAEvidenceCoordinator();
 readonly Dictionary<M4Attachment,M5OriginalBinding> m5Bindings=new Dictionary<M4Attachment,M5OriginalBinding>();
 M5OriginalBinding OwnM5(M5OriginalBinding binding){M5OriginalBinding original;if(binding==null||!Object.ReferenceEquals(binding.Manager,this)||!Object.ReferenceEquals(binding.Session,m1Session)||!Object.ReferenceEquals(binding.Epoch,m5Epoch)||!Object.ReferenceEquals(binding.Coordinator,m5Coordinator)||!m5Bindings.TryGetValue(binding.Attachment,out original)||!Object.ReferenceEquals(binding,original))throw new InvalidOperationException("M5_ORIGINAL_OWNER_INVALID");return original;}
 internal M5OriginalBinding AttachM5Offline(M4Attachment attachment){lock(gate){OwnM4(attachment);var owned=OwnM2(attachment.Invocation);if(owned.Phase!="RECEIVING"||!attachment.CanStart||m3Closing.Contains(attachment.Resources)||m5Bindings.ContainsKey(attachment))throw new InvalidOperationException("M5_ATTACH_NOT_ELIGIBLE");
  var q=attachment.Invocation.OriginalRequest;var worker=attachment.Invocation.Configuration.Worker.Worker;
  if(!m5Coordinator.RegisterLaunch(q.Experiment,q.Attempt,q.Scenario.ToString(),"OFFLINE_NOT_PROVISIONED",this,worker))throw new InvalidOperationException("M5_COORDINATOR_CAPACITY_OR_REPLAY");
  var reservation=m5Coordinator.ReserveEvidence(q.Experiment,q.Attempt,this,worker);if(reservation==null){m5Coordinator.CloseBinding(q.Experiment,q.Attempt,this,worker);throw new InvalidOperationException("M5_COORDINATOR_CAPACITY_UNAVAILABLE");}
  var binding=new M5OriginalBinding(this,m1Session,m5Epoch,owned.Original,attachment,m5Coordinator,reservation);m5Bindings.Add(attachment,binding);
  try{if(!m5Coordinator.BindOriginalSource(reservation,this,worker,binding.OriginalRecord))throw new InvalidOperationException("M5_SOURCE_BIND_FAILED");binding.AcquisitionCanonical=attachment.Resources.RetainOriginalEvidenceSource();}
  catch{binding.Aborted=true;binding.Status="SOURCE_RESERVATION_FAILED_RETAINED";m5Coordinator.AbortEvidence(reservation);throw;}return binding;
 }}
 internal M5EvidenceView ReadM5Offline(M5OriginalBinding binding,OfflineReceipt fixture,OfflineReceipt acquisition){lock(gate){OwnM5(binding);if(!Object.ReferenceEquals(binding.Fixture,fixture)||!Object.ReferenceEquals(binding.Acquisition,acquisition))throw new InvalidOperationException("M5_ORIGINAL_RECEIPT_REQUIRED");string snapshot=m5Coordinator.ReadOriginalEvidence(binding.Reservation,this,binding.Invocation.Configuration.Worker.Worker,binding.OriginalRecord);var later=binding.Attachment.View().Verification;return new M5EvidenceView(binding.Status,binding.Aborted,snapshot,binding.OriginalOperation,later);}}
 internal void AbortM5Offline(M5OriginalBinding binding){lock(gate){OwnM5(binding);binding.Aborted=true;binding.Status="ABORTED_EVIDENCE_RETAINED";if(m5Coordinator.IsPending(binding.Reservation)&&!m5Coordinator.AbortEvidence(binding.Reservation))throw new InvalidOperationException("M5_ABORT_UNRESOLVED");}}
 partial void BeforeM4RunForEvidence(M4Attachment attachment,ref bool allow){M5OriginalBinding binding;if(m5Bindings.TryGetValue(attachment,out binding)&&binding.Aborted)allow=false;}
 partial void BeforeM3ResumeForEvidence(M3Composition resources){lock(gate){M4Attachment attachment;M5OriginalBinding binding;if(!m4Attachments.TryGetValue(resources,out attachment)||!m5Bindings.TryGetValue(attachment,out binding))return;OwnM5(binding);var owned=OwnM2(binding.Invocation);binding.Invocation.Preparation.RequireCurrent();if(binding.Aborted||!Object.ReferenceEquals(owned.Original,binding.AdmissionReservation)||!attachment.CanStart||attachment.View().Preflight==null||!attachment.View().Preflight.Complete)throw new InvalidOperationException("M5_PRE_DISPATCH_ASSOCIATION_INVALID");
  // Facts already supplied in the accepted acquisition receipt are untrusted.
  // Nothing here invents native token/Job/endpoint observations or future operation facts.
  if(!m5Coordinator.PublishOriginalEvidence(binding.Reservation,binding.Request.Experiment,binding.Request.Attempt,this,binding.Invocation.Configuration.Worker.Worker,binding.OriginalRecord,binding.AcquisitionCanonical))throw new InvalidOperationException("M5_ACQUISITION_PUBLICATION_FAILED");
  if(m5Coordinator.ReadOriginalEvidence(binding.Reservation,this,binding.Invocation.Configuration.Worker.Worker,binding.OriginalRecord)!=binding.AcquisitionCanonical)throw new InvalidOperationException("M5_ORIGINAL_READBACK_FAILED");binding.Status="PRE_DISPATCH_UNTRUSTED_ACQUISITION_RETAINED";
 }}
 partial void AfterM4OriginalForEvidence(M4Attachment attachment,M2BoundObservation observed){M5OriginalBinding binding;if(!m5Bindings.TryGetValue(attachment,out binding))return;OwnM5(binding);if(binding.OriginalOperation!=null||!Object.ReferenceEquals(observed.Invocation,binding.Invocation)||!Object.ReferenceEquals(attachment.View().Original,observed))throw new InvalidOperationException("M5_ORIGINAL_OPERATION_MISMATCH");binding.OriginalOperation=observed;binding.Status=binding.Aborted?"ABORTED_ORIGINAL_OBSERVATIONS_RETAINED":"ORIGINAL_OPERATION_ASSOCIATED_OFFLINE";}
 partial void AfterM3CleanupForEvidence(M3Composition resources){lock(gate){M4Attachment attachment;M5OriginalBinding binding;if(!m4Attachments.TryGetValue(resources,out attachment)||!m5Bindings.TryGetValue(attachment,out binding))return;OwnM5(binding);if(m5Coordinator.IsPending(binding.Reservation)){if(!m5Coordinator.AbortEvidence(binding.Reservation))throw new InvalidOperationException("M5_CLEANUP_ABORT_UNRESOLVED");binding.Aborted=true;binding.Status="PREPUBLICATION_ABORT_EVIDENCE_RETAINED";}}}
}
