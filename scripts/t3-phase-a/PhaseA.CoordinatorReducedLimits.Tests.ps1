$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.EvidenceCoordinator.cs')
$c=[PhaseAEvidenceCoordinator]::CreateForTesting(4,2)
$owner=New-Object object;$child=New-Object object
if(-not $c.RegisterLaunch('r','base','broker','sid',$owner,$child)){throw 'REGISTER_BASE'}
$l=$c.ReserveEvidence('r','base',$owner,$child)
if(-not $c.PublishEvidence($l,'r','base',$owner,$child,'x')){throw 'PUBLISH_BASE'}
foreach($a in @('one','two')){if(-not $c.RegisterLaunch('r',$a,'broker','sid',$owner,$child)){throw 'REGISTER_COMPETITOR'}}
try{[void][PhaseAEvidenceCoordinator]::CreateForTesting(129,2);throw 'SEEN_LIMIT_EXPANDED'}catch{if($_.Exception.GetBaseException().Message -ceq 'SEEN_LIMIT_EXPANDED'){throw}}
try{[void][PhaseAEvidenceCoordinator]::CreateForTesting(4,129);throw 'CAPACITY_EXPANDED'}catch{if($_.Exception.GetBaseException().Message -ceq 'CAPACITY_EXPANDED'){throw}}
'PASS constrained reduced limits create legitimate two-attempt contention fixture'
Add-Type -TypeDefinition @"
using System;
using System.Threading;
using System.Threading.Tasks;
public static class PhaseAReducedLimitRace {
 public static void Run(object c, object owner, object child) {
  var method=c.GetType().GetMethod("ReserveEvidence");object[] results=new object[2];var barrier=new Barrier(2);var tasks=new Task[2];
  for(int i=0;i<2;i++){int n=i;tasks[n]=Task.Run(()=>{if(!barrier.SignalAndWait(5000))throw new TimeoutException();results[n]=method.Invoke(c,new object[]{"r",n==0?"one":"two",owner,child});});}
  if(!Task.WaitAll(tasks,5000))throw new Exception("DEADLOCK");
  if((results[0]==null)==(results[1]==null))throw new Exception("RESERVATION_NOT_EXCLUSIVE");
 }
}
"@
[PhaseAReducedLimitRace]::Run($c,$owner,$child)
if($c.CompletedCount -ne 1 -or $c.PendingCount -ne 1){throw 'CAPACITY_INVARIANT_FAILED'}
'PASS distinct attempts compete for the last slot using the same coordinator'
for($i=1;$i -lt 10;$i++){
 $ci=[PhaseAEvidenceCoordinator]::CreateForTesting(4,2)
 $null=$ci.RegisterLaunch('r','base','broker','sid',$owner,$child)
 $li=$ci.ReserveEvidence('r','base',$owner,$child)
 if(-not $ci.PublishEvidence($li,'r','base',$owner,$child,'x')){throw 'REPEAT_BASE_FAILED'}
 foreach($a in @('one','two')){if(-not $ci.RegisterLaunch('r',$a,'broker','sid',$owner,$child)){throw 'REPEAT_REGISTER_FAILED'}}
 [PhaseAReducedLimitRace]::Run($ci,$owner,$child)
 if($ci.CompletedCount -ne 1 -or $ci.PendingCount -ne 1){throw 'REPEAT_CAPACITY_FAILED'}
}
'PASS distinct-attempt reduced-limit contention; 10 bounded trials'
