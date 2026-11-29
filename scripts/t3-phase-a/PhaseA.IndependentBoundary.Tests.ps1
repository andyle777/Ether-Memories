$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.IndependentControl.cs')
if(-not ('PhaseAWorkerRequest' -as [type])){throw 'TYPED_WORKER_REQUEST_MISSING'}
function NewRequest {
 $fields=@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=[int]200;role='SYNTHETIC';source='SYNTHETIC'}
 return [PhaseAWorkerRequest]::Parse($fields)
}
$request=NewRequest
$script:calls=0;$foreign={ $script:calls++ }
$control=New-Object PhaseAIndependentControl(5000)
if($control.RunRequest($request,$foreign,$true) -cne 'WORKER_TYPE_REJECTED' -or $script:calls -ne 0){throw 'SCRIPTBLOCK_MIGRATION_ACCEPTED'}
$bad=@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=[int]200;role='SYNTHETIC';source='SYNTHETIC';extra='bad'}
$rejected=$false;try{$null=[PhaseAWorkerRequest]::Parse($bad)}catch{$rejected=$true}
if(-not $rejected){throw 'EXTRA_FIELD_ACCEPTED'}
$bad.Remove('extra');$bad.operation='LIVE';$rejected=$false;try{$null=[PhaseAWorkerRequest]::Parse($bad)}catch{$rejected=$true}
if(-not $rejected){throw 'UNSUPPORTED_OPERATION_ACCEPTED'}
'PASS typed request rejects migrated scriptblocks, extra fields and LIVE operation'
if([PhaseAIndependentControl]::MillisecondsToTicks(1,[long]10000000) -ne 10000){throw 'TICK_CONVERSION_INVALID'}
if([PhaseAIndependentControl]::CompletedBeforeDeadline(100,100)){throw 'EQUALITY_ACCEPTED'}
if(-not [PhaseAIndependentControl]::CompletedBeforeDeadline(99,100)){throw 'BEFORE_DEADLINE_REJECTED'}
if([PhaseAIndependentControl]::CompletedBeforeDeadline(101,100)){throw 'AFTER_DEADLINE_ACCEPTED'}
$rejected=$false;try{$null=[PhaseAIndependentControl]::MillisecondsToTicks(60000,[long]::MaxValue)}catch{$rejected=$true};if(-not $rejected){throw 'OVERFLOW_ACCEPTED'}
'PASS deadline conversion, equality and overflow controls'
$powershell=[PowerShell]::Create()
try {
 $null=$powershell.AddScript('{ "untrusted foreign scriptblock" }')
 $produced=@($powershell.Invoke());if($powershell.Streams.Error.Count -ne 0 -or $produced.Count -ne 1){throw 'FOREIGN_BLOCK_CREATION_FAILED'}
 $foreignBlock=if($produced[0] -is [scriptblock]){$produced[0]}else{$produced[0].BaseObject}
 if($foreignBlock -isnot [scriptblock]){throw 'FOREIGN_BLOCK_NOT_SCRIPTBLOCK'}
 $guard=New-Object PhaseAIndependentControl(5000)
 if($guard.RunRequest((NewRequest),$foreignBlock,$true) -cne 'WORKER_TYPE_REJECTED'){throw 'FOREIGN_SCRIPTBLOCK_MIGRATION_ACCEPTED'}
 'PASS foreign-runspace scriptblock rejected without invocation'
} finally {$powershell.Dispose()}
$selected=New-Object PhaseASyntheticWorker;$owned=New-Object PhaseAIndependentControl(5000);$request=NewRequest
try {
 $observed=$owned.RunRequest($request,$selected,$true)
 if($observed -cne 'TIMEOUT_UNRESOLVED' -or -not $selected.Entered.WaitOne(0) -or $selected.Finished.WaitOne(0)){throw 'TYPED_WORKER_TIMEOUT_NOT_ESTABLISHED'}
 if($owned.RunRequest($request,$selected,$true) -cne 'ATTEMPT_REPLAY'){throw 'REPLAY_ACCEPTED'}
 if($owned.TryReleaseCompletedWorker()){throw 'PENDING_WORKER_RELEASED'}
 'PASS typed worker entered, timed out and replay denied'
} finally {
 [void]$selected.Release.Set();if(-not $selected.Finished.WaitOne(4500)){throw 'SELECTED_WORKER_UNCONFIRMED'}
 $stop=[Diagnostics.Stopwatch]::StartNew();while(-not $owned.TryReleaseCompletedWorker()){if($stop.ElapsedMilliseconds -gt 3000){throw 'WORKER_REFERENCE_RELEASE_FAILED'};Start-Sleep -Milliseconds 10}
 $selected.Entered.Dispose();$selected.Release.Dispose();$selected.Finished.Dispose()
}
foreach($case in @('SCHEMA','EXPERIMENT','ATTEMPT','BUDGET_ZERO','BUDGET_NEGATIVE','BUDGET_OVER','ROLE','SOURCE','SCRIPTBLOCK')) {
 $f=@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=[int]200;role='SYNTHETIC';source='SYNTHETIC'}
 switch($case){'SCHEMA'{$f.schema='unknown'} 'EXPERIMENT'{$f.experiment='bad'} 'ATTEMPT'{$f.attempt=('B'*32)} 'BUDGET_ZERO'{$f.budgetMs=[int]0} 'BUDGET_NEGATIVE'{$f.budgetMs=[int]-1} 'BUDGET_OVER'{$f.budgetMs=[int]60001} 'ROLE'{$f.role='LIVE'} 'SOURCE'{$f.source='LIVE'} 'SCRIPTBLOCK'{$f.operation={ 'bad' }}}
 $rejected=$false;try{$null=[PhaseAWorkerRequest]::Parse($f)}catch{$rejected=$true};if(-not $rejected){throw ('INVALID_REQUEST_ACCEPTED_'+$case)}
}
'PASS malformed fields, deadlines, roles, sources and scriptblock values rejected'
if(@([PhaseAIndependentControl].GetMethods() | Where-Object Name -CEQ 'Run').Count -ne 0){throw 'UNTYPED_DISPATCH_PUBLIC'}
'PASS no public dispatch bypasses request validation'
if([PhaseAIndependentControl]::MillisecondsToTicks(60000,[long]10000000) -ne [long]600000000){throw 'MAXIMUM_TICK_CONVERSION_INVALID'}
foreach($ms in @(0,-1,60001)){$invalid=$false;try{$null=[PhaseAIndependentControl]::MillisecondsToTicks($ms,[long]10000000)}catch{$invalid=$true};if(-not $invalid){throw ('INVALID_DURATION_ACCEPTED_'+$ms)}}
foreach($frequency in @([long]0,[long]-1)){$invalid=$false;try{$null=[PhaseAIndependentControl]::MillisecondsToTicks(100,$frequency)}catch{$invalid=$true};if(-not $invalid){throw 'INVALID_FREQUENCY_ACCEPTED'}}
if([PhaseAIndependentControl]::CompletedBeforeDeadline(-1,100) -or [PhaseAIndependentControl]::CompletedBeforeDeadline(0,0)){throw 'INVALID_TIMESTAMP_ACCEPTED'}
'PASS zero, negative, maximum and invalid tick inputs fail closed'
$other=New-Object System.Collections.Specialized.OrderedDictionary
foreach($pair in @(@('schema','phasea.worker.synthetic.v1'),@('experiment',('a'*32)),@('attempt',('b'*32)),@('operation','CONTROLLED_WAIT'),@('budgetMs',[int]200),@('role','SYNTHETIC'),@('source','SYNTHETIC'))){$other.Add($pair[0],$pair[1])}
$rejected=$false;try{$null=[PhaseAWorkerRequest]::Parse($other)}catch{$rejected=$true};if(-not $rejected){throw 'UNALLOWLISTED_DICTIONARY_ACCEPTED'}
'PASS non-allowlisted request container rejected'
$fields=@{schema='phasea.worker.synthetic.v1';experiment=('a'*32);attempt=('b'*32);operation='CONTROLLED_WAIT';budgetMs=[int]200;role='SYNTHETIC';source='SYNTHETIC'}
$detached=[PhaseAWorkerRequest]::Parse($fields);$fields.experiment=('c'*32);$fields.attempt=('d'*32);$fields.budgetMs=[int]999
if($detached.Experiment -cne ('a'*32) -or $detached.Attempt -cne ('b'*32) -or $detached.BudgetMs -ne 200){throw 'REQUEST_ALIASED_CALLER_MAP'}
'PASS request values detached from caller map'