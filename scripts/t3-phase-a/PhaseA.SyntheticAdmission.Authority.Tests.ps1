param(
 [Parameter(Mandatory)][string]$Source,
 [Parameter(Mandatory)][string]$Evidence,
 [ValidateSet('parent','partial','flush','readback','replay','invalid-acl','missing','bad-id','reparse','volume','positive','manager','installation-swap','authority-absent','authority-root')]
 [string]$Mode='parent',
 [string]$Fixture,[string]$Experiment,[string]$Attempt,
 [string[]]$Cases=@('installation-swap','manager','positive','authority-absent','authority-root','partial','flush','readback','invalid-acl','missing','bad-id','reparse','volume')
)
$ErrorActionPreference='Stop'
function Need($condition,$message){if(-not $condition){throw $message}}
function Replace-One([string]$body,[string]$old,[string]$new){
 $i=$body.IndexOf($old,[StringComparison]::Ordinal)
 Need ($i -ge 0 -and $i -eq $body.LastIndexOf($old,[StringComparison]::Ordinal)) "INSTRUMENTATION_ANCHOR_MISMATCH: $old"
 $body.Substring(0,$i)+$new+$body.Substring($i+$old.Length)
}
if($Mode -eq 'parent'){
 $run=Join-Path $Evidence ('f'+[Guid]::NewGuid().ToString('N').Substring(0,6))
 [void][IO.Directory]::CreateDirectory($run)
 foreach($test in $Cases){
  $dir=Join-Path $run $test
  [void][IO.Directory]::CreateDirectory($dir)
  $exp=[Guid]::NewGuid().ToString('N')
  $att=[Guid]::NewGuid().ToString('N')
  $modes=@($test)
  if($test -in @('partial','flush','readback')){$modes+=,'replay'}
  foreach($m in $modes){
   $log=Join-Path $dir "$m.log"
   $argsList=@('-NoProfile','-NonInteractive','-File',$PSCommandPath,'-Source',$Source,'-Evidence',$Evidence,'-Mode',$m,'-Fixture',$dir,'-Experiment',$exp,'-Attempt',$att)
   ('RUN powershell.exe '+ (($argsList | ForEach-Object { '"'+$_+'"' }) -join ' ')) | Tee-Object -FilePath $log
   $ErrorActionPreference='Continue'
   & powershell.exe @argsList 2>&1 | Tee-Object -FilePath $log -Append
   $result=$LASTEXITCODE
   $ErrorActionPreference='Stop'
   "EXIT $result" | Tee-Object -FilePath $log -Append
   Need ($result -eq 0) "CHILD_FAILED_$m"
  }
 }
 "PASS admission fault matrix: $run"
 return
}

# This build is disposable. All transforms are anchored to a single production
# statement and only inject failures, observations, or fixture path isolation.
Need ((Split-Path -Parent (Split-Path -Parent $Fixture)) -ceq $Evidence) 'FIXTURE_OUTSIDE_EVIDENCE'
Need (([IO.Path]::GetFullPath($Fixture)) -ceq $Fixture) 'FIXTURE_NOT_CANONICAL'
$scratch=Join-Path $Fixture "compile-$Mode"
[void][IO.Directory]::CreateDirectory($scratch)
$names=@('PhaseA.Atomic.cs','PhaseA.IndependentControl.cs','PhaseA.TransportProtocol.cs','PhaseA.SyntheticOwnership.cs','PhaseA.RequestChannel.cs','PhaseA.FixedTransport.cs','PhaseA.CanonicalBinding.cs','PhaseA.ConnectedRequest.Tests.cs','PhaseA.FixedTransport.Tests.cs','PhaseA.SyntheticAdmission.Tests.cs')
$local=Join-Path $Fixture 'local'
$readLocal=if($Mode -eq 'reparse'){Join-Path $Fixture 'junction'}else{$local}
$root=Join-Path $readLocal 'EtherMemories\T3\FIX_005\Admission-Test'
[void][IO.Directory]::CreateDirectory($local)
foreach($name in $names){
 $body=[IO.File]::ReadAllText((Join-Path $Source $name))
 if($name -ceq 'PhaseA.FixedTransport.cs'){
  $body=Replace-One $body 'System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),' ('System.IO.Path.Combine(@"'+$readLocal+'",')
  $body=Replace-One $body 'System.IO.Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))' ('System.IO.Path.GetFullPath(@"'+$local+'")')
  $body=Replace-One $body ' } catch {return new Result("STORE_OR_CLAIM_UNVERIFIED");}' ' } catch (Exception error){FaultObserver.Error = error.GetType().Name + ":" + error.Message;return new Result("STORE_OR_CLAIM_UNVERIFIED");}'
  if($Mode -in @('partial','flush')){
   $failure=if($Mode -eq 'partial'){'FaultObserver.Partial(stream,bytes);'}else{'stream.Write(bytes,0,bytes.Length);FaultObserver.FlushError(stream);'}
   $body=Replace-One $body 'stream.Write(bytes,0,bytes.Length);stream.Flush(true);' $failure
  }
  if($Mode -eq 'readback'){$body=Replace-One $body 'if(count!=bytes.Length)throw' 'read[0] ^= 1; if(count!=bytes.Length)throw'}
  if($Mode -eq 'volume'){$body=Replace-One $body 'volume.DriveFormat!="NTFS")throw' 'FaultObserver.NonNtfs(volume.DriveFormat)!="NTFS")throw'}
  if($Mode -eq 'positive'){
   $body=Replace-One $body 'PhaseAEtlPipes p=PhaseAEtlPipes.CreateWithRequest' 'FaultObserver.CheckFactory(admission.Capability,managerContext,this,q); PhaseAEtlPipes p=PhaseAEtlPipes.CreateWithRequest'
   $body=Replace-One $body 'p.StartRequest(frame,admission.Capability);' 'FaultObserver.CheckWriter(p,frame,admission.Capability); p.StartRequest(frame,admission.Capability);'
  }
 }elseif($name -ceq 'PhaseA.Atomic.cs'){
  $body=Replace-One $body 'if(!PhaseASyntheticAdmissionStore.AuthorizeFactory' 'FaultObserver.FactoryEntries++; if(!PhaseASyntheticAdmissionStore.AuthorizeFactory'
  $body=Replace-One $body 'if(!PhaseASyntheticAdmissionStore.AuthorizeWriter' 'FaultObserver.WriterEntries++; if(!PhaseASyntheticAdmissionStore.AuthorizeWriter'
 }
 [IO.File]::WriteAllText((Join-Path $scratch $name),$body)
}
$cs=@'
using System;
using System.Collections;
using System.IO;
public static class FaultObserver {
 public static string Error = "";
 public static int FactoryEntries, WriterEntries;
 public static long Position;
 public static void Partial(FileStream stream, byte[] bytes) {
  stream.Write(bytes,0,7);
  Position = stream.Position;
  throw new IOException("INJECTED_PARTIAL_WRITE");
 }
 public static void FlushError(FileStream stream) {
  Position = stream.Position;
  throw new IOException("INJECTED_FLUSH_EXCEPTION");
 }
 public static string NonNtfs(string actual) { return "InjectedExFAT"; }
 public static bool HasPermitFromUnownedContext(PhaseAWorkerRequest request, PhaseAFixedTransportWorker worker) {
  return PhaseASyntheticAdmissionStore.ClaimForWorker(request,new object(),worker,System.Guid.NewGuid().ToString("N")).Capability != null;
 }
 public static int SubstitutionsDenied;
 internal static void CheckFactory(PhaseASyntheticAdmissionStore.Permit issued,object manager,PhaseAFixedTransportWorker worker,PhaseAWorkerRequest request) {
  var copy = PhaseASyntheticAdmissionStore.Permit.Issue(manager,worker,request,issued.RunId,issued.Installation);
  CheckIdentityLease();
  var otherInstall = PhaseASyntheticAdmissionStore.Permit.Issue(manager,worker,request,issued.RunId,Guid.NewGuid().ToString("N"));
  var otherRequest = PhaseAWorkerRequest.Parse(new Hashtable {
   {"schema","phasea.worker.synthetic.v1"},{"experiment",request.Experiment},
   {"attempt",Guid.NewGuid().ToString("N")},{"operation","CONTROLLED_WAIT"},
   {"budgetMs",request.BudgetMs},{"role","SYNTHETIC"},{"source","SYNTHETIC"}
  });
  MustDenyFactory(copy,manager,worker,request);
  MustDenyFactory(otherInstall,manager,worker,request);
  MustDenyFactory(issued,new object(),worker,request);
  MustDenyFactory(issued,manager,worker,otherRequest);
 }
 static void MustDenyFactory(PhaseASyntheticAdmissionStore.Permit permit,object manager,PhaseAFixedTransportWorker worker,PhaseAWorkerRequest request) {
  try { using (PhaseAEtlPipes.CreateWithRequest(1024,1024,new ConnectedFake(),permit,manager,worker,request)) { } }
  catch (InvalidOperationException e) { if (e.Message == "ADMISSION_PERMIT_INVALID") { SubstitutionsDenied++; return; } throw; }
  throw new InvalidOperationException("FACTORY_SUBSTITUTION_ACCEPTED");
 }
 static void CheckIdentityLease() {
  foreach (string path in new string[] { @"__STORE__\installation.id", @"__STORE__-Authority\installation.expected" }) {
   byte[] before=File.ReadAllBytes(path);
   bool denied=false;
   try { using(var file=new FileStream(path,FileMode.Open,FileAccess.Write,FileShare.None)) { file.WriteByte(0); } }
   catch(IOException) { denied=true; }
   if(!denied || !System.Linq.Enumerable.SequenceEqual(before,File.ReadAllBytes(path)))throw new InvalidOperationException("IDENTITY_LEASE_FAILED");
   SubstitutionsDenied++;
  }
 }
 internal static void CheckWriter(PhaseAEtlPipes pipe,byte[] frame,PhaseASyntheticAdmissionStore.Permit issued) {
  byte[] wrong = (byte[])frame.Clone();
  wrong[5] = 255;
  MustDenyWriter(pipe,wrong,issued);
  wrong = (byte[])frame.Clone();
  wrong[6] = (byte)(wrong[6]=='a'?'b':'a');
  MustDenyWriter(pipe,wrong,issued);
 }
 static void MustDenyWriter(PhaseAEtlPipes pipe,byte[] frame,PhaseASyntheticAdmissionStore.Permit permit) {
  try { pipe.StartRequest(frame,permit); }
  catch (InvalidOperationException e) { if (e.Message == "ADMISSION_PERMIT_INVALID") { SubstitutionsDenied++; return; } throw; }
  throw new InvalidOperationException("WRITER_SUBSTITUTION_ACCEPTED");
 }
}
'@
$cs=$cs.Replace('__STORE__',$root)
$observer=Join-Path $scratch 'FaultObserver.cs'
[IO.File]::WriteAllText($observer,$cs)
Add-Type -Path @(@($names | ForEach-Object {Join-Path $scratch $_})+$observer)
if($Mode -notin @('missing','replay')){
 $status=[PhaseASyntheticAdmissionFixture]::Provision()
 Need ($status -ceq 'SYNTHETIC_STORE_PROVISIONED') "FIXTURE_PROVISION_$status"
}
if($Mode -eq 'reparse'){
 $null=New-Item -ItemType Junction -Path $readLocal -Target $local
}elseif($Mode -eq 'invalid-acl'){
 $acl=[IO.Directory]::GetAccessControl($root,[Security.AccessControl.AccessControlSections]::Access)
 $sid=[Security.Principal.SecurityIdentifier]::new('S-1-5-32-545')
 $acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid,'Read','Allow'))
 [IO.Directory]::SetAccessControl($root,$acl)
}elseif($Mode -eq 'bad-id'){
 [IO.File]::WriteAllText((Join-Path $root 'installation.id'),"invalid-installation`n")
}elseif($Mode -eq 'authority-absent'){
 [IO.Directory]::Move(($root+'-Authority'),($root+'-Authority-saved'))
}elseif($Mode -eq 'authority-root'){
 $authorityFile=Join-Path ($root+'-Authority') 'installation.expected'
 $record=[IO.File]::ReadAllText($authorityFile)
 Need ($record.Contains($root)) 'AUTHORITY_ROOT_NOT_RECORDED'
 [IO.File]::WriteAllText($authorityFile,$record.Replace($root,$root+'-different'))
}
$worker=[PhaseAFixedTransportFixture]::Create($Mode -eq 'positive')
$control=[PhaseAIndependentControl]::new(10000)
$q=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=$Experiment;attempt=$Attempt;operation='CONTROLLED_WAIT';budgetMs=3000;role='SYNTHETIC';source='SYNTHETIC'})
if($Mode -eq 'manager'){
 Need (-not [FaultObserver]::HasPermitFromUnownedContext($q,$worker)) 'UNOWNED_MANAGER_CONTEXT_GRANTED_PERMIT'
 Need (@(Get-ChildItem -LiteralPath $root -Filter 'claim-*.v1').Count -eq 0) 'UNOWNED_MANAGER_CONTEXT_CONSUMED_ATTEMPT'
 'PASS unowned manager context denied before claim'
 return
}
if($Mode -eq 'installation-swap'){
 $original=[IO.File]::ReadAllText((Join-Path $root 'installation.id'))
 $firstDecision=$control.RunFixedTransport($q,$worker)
 Need ($worker.RequestStarted -and $worker.AdmissionStatus -ceq 'CLAIM_RECORDED_SYNTHETIC_ONLY') "FIRST_DISPATCH_MISSING_$firstDecision"
 Need ($worker.WaitWriter(3000) -and $worker.TryCloseRequest()) 'FIRST_WRITER_TEARDOWN_UNCONFIRMED'
 $originalClaim=@(Get-ChildItem -LiteralPath $root -Filter 'claim-*.v1')
 Need ($originalClaim.Count -eq 1) 'FIRST_CLAIM_MISSING'
 $originalClaimHash=(Get-FileHash -Algorithm SHA256 -LiteralPath $originalClaim[0].FullName).Hash
 $worker=[PhaseAFixedTransportFixture]::Create($false)
 $control=[PhaseAIndependentControl]::new(10000)
 [FaultObserver]::FactoryEntries=0;[FaultObserver]::WriterEntries=0
 [IO.File]::WriteAllText((Join-Path $root 'installation.id'),([Guid]::NewGuid().ToString('N')+"`n"))
}
try{
 if($Mode -eq 'installation-swap'){
  . (Join-Path $Source 'PhaseA.AggregateSupervisor.ps1')
  $clock={ [long]([Diagnostics.Stopwatch]::GetTimestamp() * (10000000.0 / [Diagnostics.Stopwatch]::Frequency)) }
  $session=New-PhaseAAggregateSession 10000 @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$q;Worker=$worker} $clock
  $result=Invoke-PhaseAAggregateAttempt $session $q.BudgetMs 100 NORMAL
  Need ($result.classification -ceq 'UNVERIFIED') 'MISMATCH_CLASSIFICATION_CHANGED'
  Need ($result.operationReason -ceq 'INSTALLATION_IDENTITY_MISMATCH') "MISMATCH_DIAGNOSTIC_MISSING_$($result.operationReason)"
  $decision=$result.reason
  . (Join-Path $Source 'PhaseA.StateOnlyAdmission.ps1')
  $stateDirectory=Join-Path $Fixture 'state-only'
  [void][IO.Directory]::CreateDirectory($stateDirectory)
  $stateWorker=[PhaseAFixedTransportFixture]::Create($false)
  $stateResult=Invoke-PhaseAStateOnlyAttempt $stateDirectory ([Guid]::NewGuid().ToString('N')) $q.BudgetMs @{ExecutionMode='FIXED_INJECTED_TRANSPORT';Request=$q;Worker=$stateWorker} $clock
  Need ($stateResult.reason -ceq 'INSTALLATION_IDENTITY_MISMATCH' -and $stateResult.status -ceq 'UNVERIFIED' -and $stateResult.record -ceq 'NOT_PUBLISHED') "STATE_ONLY_DIAGNOSTIC_MISSING_$($stateResult.reason)"
  Need (-not $stateWorker.RequestStarted -and -not $stateWorker.OwnerCreated) 'STATE_ONLY_MISMATCH_DISPATCHED'
 }else{
  $decision=$control.RunFixedTransport($q,$worker)
 }
 $files=@(Get-ChildItem -LiteralPath $root -Filter 'claim-*.v1' -ErrorAction SilentlyContinue)
 if($Mode -eq 'positive'){
  Need ($decision -ceq 'TIMEOUT_UNRESOLVED' -and $worker.RequestStarted -and [PhaseAFixedTransportFixture]::Entered() -and $worker.OwnershipRetained) 'POSITIVE_DISPATCH_MISSING'
  Need ($files.Count -eq 1) 'POSITIVE_CLAIM_MISSING'
  Need ([FaultObserver]::SubstitutionsDenied -eq 8) 'SUBSTITUTION_MATRIX_INCOMPLETE'
  $rejected=$false
  try{
   $null=[PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=$Experiment;attempt='../outside';operation='CONTROLLED_WAIT';budgetMs=500;role='SYNTHETIC';source='SYNTHETIC'})
  }catch{$rejected=$_.Exception.GetBaseException().Message -ceq 'INVALID_REQUEST'}
  Need $rejected 'PATH_IDENTIFIER_ACCEPTED'
  Need ([PhaseASyntheticAdmissionFixture]::ProductionStatus() -ceq 'AUTHORITY_NOT_PROVISIONED') 'PRODUCTION_AUTHORITY_AVAILABLE'
 }else{
  $status=switch($Mode){'missing'{'STORE_NOT_PROVISIONED'} 'authority-absent'{'AUTHORITY_NOT_PROVISIONED'} 'replay'{'ATTEMPT_CONSUMED'} 'installation-swap'{'INSTALLATION_IDENTITY_MISMATCH'} default{'STORE_OR_CLAIM_UNVERIFIED'}}
  Need ($decision -ceq 'WORKER_FAILED_UNRESOLVED' -and $worker.AdmissionStatus -ceq $status) "DENIAL_EXPECTED mode=$Mode decision=$decision status=$($worker.AdmissionStatus) started=$($worker.RequestStarted)"
  Need (-not $worker.RequestStarted -and -not $worker.OwnerCreated -and [PhaseAFixedTransportFixture]::PairCount() -eq 0) 'DENIED_WORKER_TOUCHED_TRANSPORT'
  Need ([FaultObserver]::FactoryEntries -eq 0 -and [FaultObserver]::WriterEntries -eq 0) 'DENIED_REQUEST_ENTERED_FACTORY_OR_WRITER'
  $detail=switch($Mode){
   'partial'{'IOException:INJECTED_PARTIAL_WRITE'}
   'flush'{'IOException:INJECTED_FLUSH_EXCEPTION'}
   'readback'{'InvalidOperationException:CLAIM_VERIFY_FAILED'}
   'invalid-acl'{'InvalidOperationException:STORE_ACL_INVALID'}
   'bad-id'{'InvalidOperationException:STORE_INSTALLATION_INVALID'}
   'authority-root'{'InvalidOperationException:STORE_AUTHORITY_INVALID'}
   'reparse'{'InvalidOperationException:STORE_PATH_INVALID'}
   'volume'{'InvalidOperationException:STORE_VOLUME_INVALID'}
   default{''}
  }
  Need ([FaultObserver]::Error -ceq $detail) "UNEXPECTED_BOUNDARY_$([FaultObserver]::Error)"
  if($Mode -in @('partial','flush','readback','replay')){
   Need ($files.Count -eq 1) 'RESERVED_CLAIM_NOT_RETAINED'
   $digest=(Get-FileHash -LiteralPath $files[0].FullName).Hash
   $hashfile=Join-Path $Fixture 'record.sha256'
   if($Mode -eq 'replay'){
    Need ($digest -ceq [IO.File]::ReadAllText($hashfile)) 'REPLAY_CHANGED_RECORD'
   }else{
    if($Mode -eq 'partial'){Need ($files[0].Length -eq 7 -and [FaultObserver]::Position -eq 7) 'PARTIAL_BYTES_NOT_OBSERVED'}
    else{Need ([IO.File]::ReadAllText($files[0].FullName).EndsWith("|CLAIMED_UNRESOLVED`n")) 'UNRESOLVED_RECORD_MISSING'}
    if($Mode -eq 'flush'){Need ([FaultObserver]::Position -eq $files[0].Length) 'FLUSH_EXCEPTION_PRECEDED_WRITE'}
    [IO.File]::WriteAllText($hashfile,$digest)
   }
  }elseif($Mode -eq 'installation-swap'){
   Need ($files.Count -eq 1) 'SWAP_CHANGED_CLAIM_COUNT'
   [IO.File]::WriteAllText((Join-Path $root 'installation.id'),$original)
   Need ([PhaseASyntheticAdmissionFixture]::Claim($Experiment,$Attempt) -ceq 'ATTEMPT_CONSUMED') 'RESTORED_IDENTITY_REUSED_CLAIM'
   Need ((Get-FileHash -Algorithm SHA256 -LiteralPath $files[0].FullName).Hash -ceq $originalClaimHash) 'RESTORED_CLAIM_CHANGED'
  }else{Need ($files.Count -eq 0) 'DENIED_ATTEMPT_CREATED_CLAIM'}
 }
 "PASS $Mode decision=$decision admission=$($worker.AdmissionStatus) detail=$([FaultObserver]::Error)"
}finally{
 [PhaseAFixedTransportFixture]::Release()
 if($worker.RequestStarted){Need ($worker.WaitWriter(3000) -and $worker.TryCloseRequest()) 'WRITER_TEARDOWN_UNCONFIRMED'}
 if($Mode -eq 'reparse'){[IO.Directory]::Delete($readLocal)}
}
