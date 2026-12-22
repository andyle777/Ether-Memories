$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Evidence.ps1"
. "$PSScriptRoot/PhaseA.Stage2.ps1"
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.EvidenceCoordinator.cs')
if(-not (Get-Command Start-PhaseAProcessEvidenceReservation -ErrorAction SilentlyContinue)){throw 'PRODUCTION_RESERVATION_HELPER_MISSING'}
$c=New-Object PhaseAEvidenceCoordinator
$owner=@{role='broker';accountSid='S-1-5-21-1'};$token=@{};$child=New-Object object
$record=@{source='LIVE';role='broker';accountSid='S-1-5-21-1';experiment=('a'*32);attempt=('b'*32);launchResult='CREATED'}
$owner.processObservation=$record;$null=$script:PhaseATrustedTokenRecords.Add($owner);$script:PhaseATokenOwners.Add($token,$owner)
$binding=@{owner=$owner;child=$child;token=$token;role='broker';sid=$owner.accountSid;experiment=$record.experiment;attempt=$record.attempt}
$script:PhaseAActiveLaunchBindings.Add($record,$binding)
$script:PhaseAActiveLaunchBindings.Remove($record) | Out-Null
try {Start-PhaseAProcessEvidenceReservation $c $owner $record $child;throw 'MISSING_BINDING_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
$script:PhaseAActiveLaunchBindings.Add($record,$binding)
$binding.attempt=('f'*32)
try {Start-PhaseAProcessEvidenceReservation $c $owner $record $child;throw 'WRONG_ATTEMPT_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
$binding.attempt=$record.attempt
$otherOwner=@{role='broker';accountSid=$owner.accountSid;processObservation=$record}
try {Start-PhaseAProcessEvidenceReservation $c $otherOwner $record $child;throw 'WRONG_OWNER_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
$wrong=New-Object object
try {Start-PhaseAProcessEvidenceReservation $c $owner $record $wrong;throw 'WRONG_CHILD_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
$lease=Start-PhaseAProcessEvidenceReservation $c $owner $record $child
if($null -eq $lease -or $c.PendingCount -ne 1){throw 'RESERVATION_NOT_RETAINED'}
try {Start-PhaseAProcessEvidenceReservation $c $owner $record $child;throw 'DUPLICATE_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
if(-not $c.AbortEvidence($lease) -or $c.AbortEvidence($lease) -or $c.PendingCount -ne 0){throw 'ABORT_ACCOUNTING_FAILED'}
try {Start-PhaseAProcessEvidenceReservation $c $owner $record $child;throw 'REPLAY_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
'PASS production reservation helper rejects wrong launcher, duplicates and replay'
$full=[PhaseAEvidenceCoordinator]::CreateForTesting(2,1)
$o2=New-Object object;$ch2=New-Object object
if(-not $full.RegisterLaunch('f','1','broker','synthetic',$o2,$ch2)){throw 'FILL_REGISTER_FAILED'}
$r2=$full.ReserveEvidence('f','1',$o2,$ch2)
if(-not $full.PublishEvidence($r2,'f','1',$o2,$ch2,'synthetic')){throw 'FILL_PUBLISH_FAILED'}
try {Start-PhaseAProcessEvidenceReservation $full $owner $record $child;throw 'FULL_CAPACITY_ACCEPTED'}catch{if($_.Exception.GetBaseException().Message -cne 'STAGE2_OBSERVATION_REJECTED'){throw}}
if($full.PendingCount -ne 0 -or $full.CompletedCount -ne 1){throw 'FULL_CAPACITY_ACCOUNTING_FAILED'}
$source=Get-Content -Raw "$PSScriptRoot/PhaseA.Stage2.ps1"
$start=$source.IndexOf('$reservation=Start-PhaseAProcessEvidenceReservation $Coordinator $owner $processRecord $child')
$inspect=$source.IndexOf('Invoke-PhaseAProcessTokenPair $child $processRecord $owner', $start)
if($start -lt 0 -or $inspect -le $start){throw 'RESERVATION_NOT_BEFORE_INSPECTION'}
# The original preparation asserted the old unconditional abort literal. M5 must
# abort only pending reservations. Check the actual guarded AST and catch path;
# retain all original owner/replay/capacity/ordering assertions above.
$tokens=$null;$parseErrors=$null;$tree=[Management.Automation.Language.Parser]::ParseInput($source,[ref]$tokens,[ref]$parseErrors)
if($parseErrors.Count -ne 0){throw 'STAGE2_PARSE_FAILED'}
$guards=@($tree.FindAll({param($node) $node -is [Management.Automation.Language.TryStatementAst] -and $node.Body.Extent.Text.Contains('$Coordinator.IsPending($reservation)') -and $node.Body.Extent.Text.Contains('$Coordinator.AbortEvidence($reservation)')},$true))
if($guards.Count -ne 1 -or $guards[0].CatchClauses.Count -ne 1 -or -not $guards[0].CatchClauses[0].Body.Extent.Text.Contains('$cleanupFailed=$true')){throw 'ABORT_EXCEPTION_COULD_BYPASS_CLEANUP'}
'PASS capacity fails closed and reservation precedes inspection'
