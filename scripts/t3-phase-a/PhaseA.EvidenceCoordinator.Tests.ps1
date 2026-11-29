$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot 'PhaseA.EvidenceCoordinator.cs'
if(-not (Test-Path -LiteralPath $source)){throw 'COORDINATOR_SOURCE_MISSING'}
Add-Type -Path $source
$c=New-Object PhaseAEvidenceCoordinator
$owner=New-Object object;$child=New-Object object
if(-not $c.RegisterLaunch('run','attempt','broker','sid',$owner,$child)){throw 'REGISTER_FAILED'}
if($c.RegisterLaunch('run','attempt','broker','sid',$owner,$child)){throw 'DUPLICATE_REGISTERED'}
if($null -ne $c.ReserveEvidence('run','attempt',(New-Object object),$child)){throw 'WRONG_OWNER_ACCEPTED'}
$lease=$c.ReserveEvidence('run','attempt',$owner,$child)
if($null -eq $lease -or $c.PendingCount -ne 1){throw 'RESERVE_FAILED'}
if(-not $c.AbortEvidence($lease) -or $c.PendingCount -ne 0){throw 'ABORT_FAILED'}
if($c.AbortEvidence($lease)){throw 'DOUBLE_ABORT_ACCEPTED'}
if($c.RegisterLaunch('run','attempt','broker','sid',$owner,$child)){throw 'ABORT_REPLAY_ACCEPTED'}
Write-Output 'PASS registration reservation and abort'
$c2=New-Object PhaseAEvidenceCoordinator
if(-not $c2.RegisterLaunch('run','one','broker','sid',$owner,$child)){throw 'REGISTER_ONE_FAILED'}
$first=$c2.ReserveEvidence('run','one',$owner,$child)
if($c2.PublishEvidence($first,'run','other',$owner,$child,'snapshot')){throw 'CROSS_ATTEMPT_ACCEPTED'}
if(-not $c2.PublishEvidence($first,'run','one',$owner,$child,'snapshot')){throw 'PUBLISH_FAILED'}
if($c2.PublishEvidence($first,'run','one',$owner,$child,'changed')){throw 'DUPLICATE_PUBLISH_ACCEPTED'}
if($c2.ReadEvidence('run','one') -cne 'snapshot'){throw 'READ_FAILED'}
if($c2.PendingCount -ne 0 -or $c2.CompletedCount -ne 1){throw 'CAPACITY_WRONG'}
Write-Output 'PASS publication and read'
# Synthetic capacity exercise: seen identities include published and aborted attempts.
$c3=New-Object PhaseAEvidenceCoordinator
for($i=0;$i -lt 126;$i++){
 $a="a$i";if(-not $c3.RegisterLaunch('r',$a,'broker','sid',$owner,$child)){throw "FILL_REGISTER_$i"}
 $l=$c3.ReserveEvidence('r',$a,$owner,$child);if($null -eq $l -or -not $c3.PublishEvidence($l,'r',$a,$owner,$child,"value$i")){throw "FILL_PUBLISH_$i"}
}
foreach($a in @('last1','last2')){if(-not $c3.RegisterLaunch('r',$a,'broker','sid',$owner,$child)){throw 'FINAL_REGISTER_FAILED'}}
$l1=$c3.ReserveEvidence('r','last1',$owner,$child);$l2=$c3.ReserveEvidence('r','last2',$owner,$child)
if($null -eq $l1 -or $null -eq $l2 -or $c3.CompletedCount -ne 126 -or $c3.PendingCount -ne 2){throw 'RESERVATIONS_126_FAILED'}
if(-not $c3.PublishEvidence($l1,'r','last1',$owner,$child,'one')){throw 'PUBLISH_TO_127_FAILED'}
if($c3.CompletedCount -ne 127 -or $c3.PendingCount -ne 1 -or $null -ne $c3.ReserveEvidence('r','last2',$owner,$child)){throw 'FINAL_SLOT_NOT_RESERVED'}
if(-not $c3.PublishEvidence($l2,'r','last2',$owner,$child,'two') -or $c3.CompletedCount -ne 128){throw 'PUBLISH_TO_128_FAILED'}
if($c3.RegisterLaunch('r','129','broker','sid',$owner,$child)){throw 'ATTEMPT_129_REGISTERED'}
if($c3.AbortEvidence($l2) -or $c3.ReadEvidence('r','last2') -cne 'two'){throw 'ABORT_ERASED_PUBLICATION'}
$c4=New-Object PhaseAEvidenceCoordinator
if(-not $c4.RegisterLaunch('r','aborted','broker','sid',$owner,$child)){throw 'ABORT_REGISTER_FAILED'}
$ab=$c4.ReserveEvidence('r','aborted',$owner,$child);if(-not $c4.AbortEvidence($ab)){throw 'ABORT_FAILED'}
if($c4.PublishEvidence($ab,'r','aborted',$owner,$child,'bad') -or $c4.RegisterLaunch('r','aborted','broker','sid',$owner,$child)){throw 'ABORT_REPLAY_ACCEPTED'}
if(-not $c4.RegisterLaunch('r','close','broker','sid',$owner,$child)){throw 'CLOSE_REGISTER_FAILED'}
$cl=$c4.ReserveEvidence('r','close',$owner,$child)
if($c4.CloseBinding('r','close',(New-Object object),$child)){throw 'WRONG_OWNER_CLOSED'}
if(-not $c4.CloseBinding('r','close',$owner,$child) -or $c4.PendingCount -ne 0 -or $c4.AbortEvidence($cl)){throw 'CLOSE_FAILED'}
Write-Output 'PASS capacity 126/127/128, replay, abort and close'
$c5=New-Object PhaseAEvidenceCoordinator
$null=$c5.RegisterLaunch('r','detach','broker','sid',$owner,$child)
$dl=$c5.ReserveEvidence('r','detach',$owner,$child)
$builder=New-Object System.Text.StringBuilder('original')
$snapshot=$builder.ToString()
if(-not $c5.PublishEvidence($dl,'r','detach',$owner,$child,$snapshot)){throw 'DETACHED_PUBLISH_FAILED'}
$null=$builder.Append('-changed')
if($c5.ReadEvidence('r','detach') -cne 'original'){throw 'MUTABLE_BUILDER_ALIASED'}
Write-Output 'PASS detached immutable string snapshot'
$c6=New-Object PhaseAEvidenceCoordinator
if($null -ne $c6.ReserveEvidence('none','missing',$owner,$child)){throw 'MISSING_BINDING_RESERVED'}
$null=$c6.RegisterLaunch('r','wrong','broker','sid',$owner,$child)
$wr=$c6.ReserveEvidence('r','wrong',$owner,$child)
if($c6.PublishEvidence($wr,'r','wrong',(New-Object object),$child,'bad')){throw 'WRONG_OWNER_PUBLISHED'}
if(-not $c6.AbortEvidence($wr) -or $c6.PendingCount -ne 0){throw 'WRONG_OWNER_LEFT_STATE'}
Write-Output 'PASS missing binding and wrong-owner publication rejected'
