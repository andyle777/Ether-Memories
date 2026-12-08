param([string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'PhaseA.Evidence.ps1')
. (Join-Path $PSScriptRoot 'PhaseA.Stage2.ps1')
# Exercise the actual finalizer body in a test-only copy with only its native
# child parameter type removed. All original-ref checks and publication/reader
# code stay unchanged. A fake retained inspector is NOT authentic acquisition.
$path=Join-Path $PSScriptRoot 'PhaseA.Stage2.ps1'
$before=(Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($path,[ref]$tokens,[ref]$errors)
$node=$ast.Find({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -ceq 'Complete-PhaseAActorProcessEvidence'},$true)
$copy=$node.Extent.Text.Replace('Complete-PhaseAActorProcessEvidence(','Invoke-M5OfflineFinalizerCopy(').Replace('[EtherPhaseAAtomic]$Child','$Child')
. ([scriptblock]::Create($copy))
$assertions=0
function Need($value,[string]$why){$script:assertions++;if(-not $value){throw $why}}
function New-M5OfflineSource([bool]$Adverse=$false) {
 $sid='S-1-5-21-1-2-3-1001';$e=[guid]::NewGuid().ToString('N');$t=[guid]::NewGuid().ToString('N')
 $first=@{pid=[int]123;createdAt='2026-01-01T00:00:00.0000000Z';sid=$sid;primary=$true;admin=$Adverse;elevated=$false;standard=$true;tokenId=('1'*16);authenticationId=('2'*16);modifiedId=('3'*16)}
 $owner=@{role='broker';accountSid=$sid;first=$first.Clone()};$token=@{classification='EXPLICIT_UNTRUSTED_OFFLINE_TOKEN'}
 $record=New-PhaseAActorProcessRecord $owner @{role='broker';sid=$sid} $e $t 'LIVE'
 $record.launchAttempted=$true;$record.launchResult='CREATED';$record.inspectionAttempted=$true;$record.inspectionResult='OBSERVED';$record.pid=[int]123;$record.createdAt=$first.createdAt;$record.contained=$true;$record.first=$first;$record.second=$first.Clone()
 foreach($prefix in @('launch','post')){foreach($key in @('TokenId','AuthenticationId','ModifiedId')){$record[$prefix+$key]=$first[$key.Substring(0,1).ToLowerInvariant()+$key.Substring(1)]}}
 $child=New-Object PSObject -Property @{Pid=[int]123;final=$first.Clone();calls=0}
 $child|Add-Member ScriptMethod InspectRetainedProcessToken {$this.calls++;return $this.final}
 $null=$script:PhaseATrustedTokenRecords.Add($owner);$script:PhaseATokenOwners.Add($token,$owner)
 $script:PhaseAActiveLaunchBindings.Add($record,@{owner=$owner;token=$token;child=$child;role='broker';sid=$sid;experiment=$e;attempt=$t;tokenId=$first.tokenId;authenticationId=$first.authenticationId;modifiedId=$first.modifiedId})
 $coordinator=New-Object PhaseAEvidenceCoordinator
 $reservation=Start-PhaseAProcessEvidenceReservation $coordinator $owner $record $child
 return @{owner=$owner;record=$record;child=$child;coordinator=$coordinator;reservation=$reservation}
}
$s=New-M5OfflineSource $true
Need ($s.coordinator.IsPending($s.reservation)) 'RESERVATION_NOT_ORIGINAL'
Invoke-M5OfflineFinalizerCopy $s.owner $s.record $s.child
Need ($s.child.calls -eq 1) 'RETAINED_INSPECTOR_NOT_CALLED'
$frozen=Read-PhaseAOriginalProcessEvidence $s.owner $s.record $s.coordinator
Need (-not [string]::IsNullOrEmpty($frozen)) 'ORIGINAL_READER_MISSING'
Need ((Get-PhaseAProcessTokenObservation $s.owner $s.record 'LIVE' $s.coordinator) -ceq 'FAIL') 'ADVERSE_PROPERTY_NOT_RETAINED'
$s.record.first.admin=$false;$s.record.cleanup='RESOURCE_FAILED';$s.record.lifecycle.cleanupDependency='RETAIN'
Need ((Read-PhaseAOriginalProcessEvidence $s.owner $s.record $s.coordinator) -ceq $frozen) 'MUTABLE_BUILDER_CHANGED_FROZEN_FACTS'
Need ((Get-PhaseAProcessTokenObservation $s.owner $s.record 'LIVE' $s.coordinator) -ceq 'FAIL') 'LATER_CLEANUP_ERASED_ADVERSE'
Need ($null -eq (Read-PhaseAOriginalProcessEvidence $s.owner $s.record.Clone() $s.coordinator)) 'COPIED_RECORD_ACCEPTED'
Need ($null -eq (Read-PhaseAOriginalProcessEvidence $s.owner $s.record (New-Object PhaseAEvidenceCoordinator))) 'WRONG_MANAGER_COORDINATOR_ACCEPTED'
Need (-not $s.coordinator.IsPending($s.reservation)) 'PUBLISHED_STILL_PENDING'
Need (-not $s.coordinator.AbortEvidence($s.reservation)) 'PUBLISHED_ABORTED'
$duplicate=$false;try{Invoke-M5OfflineFinalizerCopy $s.owner $s.record $s.child}catch{$duplicate=$true};Need $duplicate 'DUPLICATE_PUBLICATION_ACCEPTED'
$partial=New-M5OfflineSource
$partial.record.Remove('second');$partial.record.inspectionResult='FAILED'
$denied=$false;try{Invoke-M5OfflineFinalizerCopy $partial.owner $partial.record $partial.child}catch{$denied=$true};Need $denied 'PARTIAL_TREATED_COMPLETE'
Save-PhaseAReservedProcessDiagnostic $partial.coordinator $partial.owner $partial.record $partial.child $partial.reservation
$diagnostic=$partial.coordinator.ReadOriginalEvidence($partial.reservation,$partial.owner,$partial.child,$partial.record)
Need ($diagnostic -match 'PARTIAL_PRE_DISPATCH_ACQUISITION_NOT_CORROBORATED') 'PARTIAL_DIAGNOSTIC_LOST'
Need ($diagnostic -match '"first"' -and $diagnostic -notmatch '"second"') 'MISSING_OBSERVATION_FABRICATED'
Need ($null -eq (Read-PhaseAOriginalProcessEvidence $partial.owner $partial.record $partial.coordinator)) 'PARTIAL_DIAGNOSTIC_PROMOTED_TO_NATIVE'
$mismatch=New-M5OfflineSource
$mismatch.record.second.sid='S-1-5-21-1-2-3-1002'
$denied=$false;try{Invoke-M5OfflineFinalizerCopy $mismatch.owner $mismatch.record $mismatch.child}catch{$denied=$true};Need $denied 'MISMATCH_TREATED_COMPLETE'
Save-PhaseAReservedProcessDiagnostic $mismatch.coordinator $mismatch.owner $mismatch.record $mismatch.child $mismatch.reservation
$raw=$mismatch.coordinator.ReadOriginalEvidence($mismatch.reservation,$mismatch.owner,$mismatch.child,$mismatch.record)
Need ($raw -match '1001' -and $raw -match '1002') 'MISMATCH_FACTS_ERASED'
$third=New-M5OfflineSource
$third.child.final.admin=$true
$denied=$false;try{Invoke-M5OfflineFinalizerCopy $third.owner $third.record $third.child}catch{$denied=$true};Need $denied 'THIRD_ONLY_ADVERSE_TREATED_CORROBORATED'
Save-PhaseAReservedProcessDiagnostic $third.coordinator $third.owner $third.record $third.child $third.reservation
$thirdRaw=$third.coordinator.ReadOriginalEvidence($third.reservation,$third.owner,$third.child,$third.record)
$thirdParsed=ConvertFrom-Json -InputObject $thirdRaw
Need ($thirdParsed.facts.PSObject.Properties.Name -ccontains 'final') 'M5_RED_THIRD_OBSERVATION_DROPPED'
Need (-not $thirdParsed.facts.first.admin -and -not $thirdParsed.facts.second.admin -and $thirdParsed.facts.final.admin) 'THIRD_ADVERSE_FACT_REPLACED_EARLIER_OBSERVATIONS'
Need ($null -eq (Read-PhaseAOriginalProcessEvidence $third.owner $third.record $third.coordinator)) 'THIRD_MISMATCH_PROMOTED_TO_NATIVE'
Need ((Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash -ceq $before) 'PRODUCT_SOURCE_CHANGED'
"PASS M5 copied-finalizer algorithm assertions=$assertions; genuine native evidence UNVERIFIED; no native launches/acquisition; product bytes unchanged"
if($EvidenceDirectory){[IO.Directory]::CreateDirectory($EvidenceDirectory)|Out-Null;$copy|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'offline-finalizer-copy.ps1') -Encoding UTF8;@{assertions=$assertions;failures=0;classification='TEST_ONLY_COPIED_FINALIZER_WITH_UNTRUSTED_INSPECTOR';productSha256=$before;nativeEvidence='UNVERIFIED';nativeLaunches=0;privilegedAcquisitions=0}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'FINALIZER-RESULT.json') -Encoding UTF8;$frozen|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'untrusted-adverse-snapshot.json') -Encoding UTF8;$diagnostic|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'partial-diagnostic.json') -Encoding UTF8;$raw|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'mismatched-diagnostic.json') -Encoding UTF8;$thirdRaw|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'third-only-adverse-diagnostic.json') -Encoding UTF8}
