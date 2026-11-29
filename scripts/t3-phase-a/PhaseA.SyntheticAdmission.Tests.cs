using System;
using System.Collections;
public static class PhaseASyntheticAdmissionFixture {
 public static string ProbeUnprovisioned() {
  var q=PhaseAWorkerRequest.Parse(new Hashtable {{"schema","phasea.worker.synthetic.v1"},{"experiment",new string('a',32)},{"attempt",new string('b',32)},{"operation","CONTROLLED_WAIT"},{"budgetMs",500},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});
  return PhaseASyntheticAdmissionStore.Claim(q).Status;
 }
 public static string ProductionStatus() { return PhaseASyntheticAdmissionStore.ProductionStatus(); }
 public static string Provision() { return PhaseASyntheticAdmissionStore.Provision(); }
 public static PhaseAFixedTransportWorker FastWorker(){return new PhaseAFixedTransportWorker(new ConnectedFake());}
 public static string Claim(string experiment,string attempt) {
  var q=PhaseAWorkerRequest.Parse(new Hashtable {{"schema","phasea.worker.synthetic.v1"},{"experiment",experiment},{"attempt",attempt},{"operation","CONTROLLED_WAIT"},{"budgetMs",500},{"role","SYNTHETIC"},{"source","SYNTHETIC"}});
  return PhaseASyntheticAdmissionStore.Claim(q).Status;
 }
 public static string PermitProbe(){
  var fields=new Hashtable {{"schema","phasea.worker.synthetic.v1"},{"experiment",Guid.NewGuid().ToString("N")},{"attempt",Guid.NewGuid().ToString("N")},{"operation","CONTROLLED_WAIT"},{"budgetMs",500},{"role","SYNTHETIC"},{"source","SYNTHETIC"}};
  var q=PhaseAWorkerRequest.Parse(fields);
  var worker=new PhaseAFixedTransportWorker(new ConnectedFake());
  var unowned=PhaseASyntheticAdmissionStore.ClaimForWorker(q,new object(),worker,Guid.NewGuid().ToString("N"));
  if(unowned.Status!="MANAGER_CONTEXT_INVALID"||unowned.Capability!=null)return "UNOWNED_MANAGER_ACCEPTED";
  var manager=PhaseAIndependentControl.CreateConnectedFixtureReservation(q,worker);
  try{
   new PhaseAIndependentControl.FixedReservation(new object(),q,worker);
   return "CALLER_ISSUER_ACCEPTED";
  }catch(InvalidOperationException e){if(e.Message!="MANAGER_CONTEXT_INVALID")throw;}
  if(!DeniedContext(PhaseAWorkerRequest.Parse(fields),manager,worker,manager.RunId))return "COPIED_REQUEST_ACCEPTED";
  var otherWorker=new PhaseAFixedTransportWorker(new ConnectedFake());
  if(!DeniedContext(q,manager,otherWorker,manager.RunId))return "WRONG_WORKER_ACCEPTED";
  if(!DeniedContext(q,manager,worker,new string('1',32)))return "WRONG_RUN_ACCEPTED";
  fields["attempt"]=Guid.NewGuid().ToString("N");
  var modified=PhaseAWorkerRequest.Parse(fields);
  if(!DeniedContext(modified,manager,worker,manager.RunId))return "MODIFIED_ATTEMPT_ACCEPTED";
  fields["operation"]="UNREVIEWED";
  try{PhaseAWorkerRequest.Parse(fields);return "MODIFIED_OPERATION_ACCEPTED";}
  catch(ArgumentException e){if(e.Message!="INVALID_REQUEST")throw;}
  var result=PhaseASyntheticAdmissionStore.ClaimForWorker(q,manager,worker,manager.RunId);
  if(result.Status!="CLAIM_RECORDED_SYNTHETIC_ONLY"||result.Capability==null)return "CLAIM_NOT_ISSUED";
  var used=PhaseASyntheticAdmissionStore.ClaimForWorker(q,manager,worker,manager.RunId);
  if(used.Status!="MANAGER_CONTEXT_INVALID"||used.Capability!=null)return "RESERVATION_REUSED";
  var replay=PhaseAIndependentControl.CreateConnectedFixtureReservation(q,otherWorker);
  var duplicate=PhaseASyntheticAdmissionStore.ClaimForWorker(q,replay,otherWorker,replay.RunId);
  if(duplicate.Status!="ATTEMPT_CONSUMED"||duplicate.Capability!=null)return "NEW_RUN_REPLAY_ACCEPTED";
  var fake=PhaseASyntheticAdmissionStore.Permit.Issue(manager,worker,q,manager.RunId,result.Capability.Installation);
  try{PhaseAEtlPipes.CreateWithRequest(1024,1024,new ConnectedFake(),fake,manager,worker,q);return "FAKE_ACCEPTED";}catch(InvalidOperationException){}
  var otherManager=PhaseAIndependentControl.CreateConnectedFixtureReservation(q,worker);
  try{PhaseAEtlPipes.CreateWithRequest(1024,1024,new ConnectedFake(),result.Capability,otherManager,worker,q);return "WRONG_MANAGER_ACCEPTED";}catch(InvalidOperationException){}
  var pipe=PhaseAEtlPipes.CreateWithRequest(1024,1024,new ConnectedFake(),result.Capability,manager,worker,q);
  try {
   var bytes=PhaseATransportProtocol.EncodeRequest(q);var wrong=(byte[])bytes.Clone();wrong[38]=(byte)(wrong[38]==(byte)'a'?'b':'a');
   try{pipe.StartRequest(wrong,result.Capability);return "WRONG_REQUEST_ACCEPTED";}catch(InvalidOperationException){}
   pipe.StartRequest(bytes,result.Capability);if(pipe.WaitRequest(3000)!="WRITE_COMPLETED"||!pipe.WaitRequestWorker(3000))return "WRITE_UNCONFIRMED";
   try{pipe.StartRequest(bytes,result.Capability);return "DUPLICATE_ACCEPTED";}catch(InvalidOperationException){}
   if(!pipe.TryCloseRequest())return "CLOSE_UNCONFIRMED";pipe.CloseParentWriters();return "PERMIT_PROBE_PASS";
  } finally {
   try{pipe.Dispose();}
   finally{PhaseASyntheticAdmissionStore.Release(result.Capability);}
  }
 }
 static bool DeniedContext(PhaseAWorkerRequest request,object manager,PhaseAFixedTransportWorker worker,string run){
  var result=PhaseASyntheticAdmissionStore.ClaimForWorker(request,manager,worker,run);
  return result.Status=="MANAGER_CONTEXT_INVALID" && result.Capability==null;
 }
}
