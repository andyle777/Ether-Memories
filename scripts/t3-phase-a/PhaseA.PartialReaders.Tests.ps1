$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Atomic.ps1"
Add-Type -TypeDefinition @"
using System;
using System.Threading;
public static class PhaseAPartialReaderFixture {
 static void Done(){}
 public static Thread Stopped(){var t=new Thread(Done);t.Start();if(!t.Join(2000))throw new Exception("TEST_THREAD_STUCK");return t;}
 public static Thread Unstarted(){return new Thread(Done);}
}
"@
$p=[Runtime.Serialization.FormatterServices]::GetUninitializedObject([PhaseAEtlPipes])
$flags=[Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::NonPublic
[PhaseAEtlPipes].GetField('stdoutThread',$flags).SetValue($p,[PhaseAPartialReaderFixture]::Stopped())
[PhaseAEtlPipes].GetField('stderrThread',$flags).SetValue($p,[PhaseAPartialReaderFixture]::Unstarted())
try {$result=$p.WaitReaders(0)}catch{throw ('PARTIAL_READER_WAIT_THREW_'+$_.Exception.GetBaseException().GetType().Name)}
if($result){throw 'PARTIAL_READER_FALSE_COMPLETE'}
'PASS partial reader startup remains unconfirmed without an exception'
try {$p.Dispose();throw 'PARTIAL_READER_DISPOSED'}catch {if($_.Exception.GetBaseException().Message -cne 'PIPE_READ_PENDING'){throw}}
'PASS partial reader prevents disposal while lifecycle is unresolved'
$empty=[Runtime.Serialization.FormatterServices]::GetUninitializedObject([PhaseAEtlPipes])
if(-not $empty.WaitReaders(0)){throw 'NO_READERS_REJECTED'}
$done=[Runtime.Serialization.FormatterServices]::GetUninitializedObject([PhaseAEtlPipes])
[PhaseAEtlPipes].GetField('stdoutThread',$flags).SetValue($done,[PhaseAPartialReaderFixture]::Stopped())
[PhaseAEtlPipes].GetField('stderrThread',$flags).SetValue($done,[PhaseAPartialReaderFixture]::Stopped())
if(-not $done.WaitReaders(0)){throw 'FINISHED_READERS_REJECTED'}
$missing=[Runtime.Serialization.FormatterServices]::GetUninitializedObject([PhaseAEtlPipes])
[PhaseAEtlPipes].GetField('stdoutThread',$flags).SetValue($missing,[PhaseAPartialReaderFixture]::Stopped())
if($missing.WaitReaders(0)){throw 'MISSING_READER_FALSE_COMPLETE'}
'PASS absent, completed and missing-reader cases'
$rejected=$false
try {$null=$done.WaitReaders(-1)}catch [ArgumentOutOfRangeException] {$rejected=$true}catch {if($_.Exception.GetBaseException() -is [ArgumentOutOfRangeException]){$rejected=$true}else{throw}}
if(-not $rejected){throw 'INFINITE_READER_WAIT_ACCEPTED'}
'PASS unbounded reader wait rejected'
