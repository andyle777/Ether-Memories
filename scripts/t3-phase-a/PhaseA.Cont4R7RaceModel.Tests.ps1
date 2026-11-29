$ErrorActionPreference='Stop'
. "$PSScriptRoot/PhaseA.Evidence.ps1"
Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
public static class PhaseAR6RaceModel {
 public static int Run(Dictionary<object,string> records) {
  if(records.Count != 0) throw new InvalidOperationException();
  for(int i=0;i<127;i++) records.Add(new object(),"retained");
  var barrier = new Barrier(2); var gate = new object();
  Action work = () => {
   bool admitted = records.Count < 128;
   if(!barrier.SignalAndWait(5000)) throw new TimeoutException();
   bool publish = admitted && records.Count < 128;
   if(!barrier.SignalAndWait(5000)) throw new TimeoutException();
   if(publish) lock(gate) records.Add(new object(),"published");
  };
  Task.WaitAll(Task.Run(work),Task.Run(work));
  return records.Count;
 }
}
"@
$count=[PhaseAR6RaceModel]::Run($script:PhaseACompletedProcessTokenRecords)
if($count -gt 128){throw "SIMULATED_CAPACITY_OVERSUBSCRIBED_$count"}
'PASS modeled concurrent capacity admission'


