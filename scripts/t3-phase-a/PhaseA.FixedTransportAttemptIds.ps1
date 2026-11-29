# Test data only: these identities do not confer admission authority.
function New-PhaseAFixedTransportTestRequests {
 $experiment=[Guid]::NewGuid().ToString('N')
 foreach($i in 1..4){
  [PhaseAWorkerRequest]::Parse(@{schema='phasea.worker.synthetic.v1';experiment=$experiment;attempt=[Guid]::NewGuid().ToString('N');operation='CONTROLLED_WAIT';budgetMs=500;role='SYNTHETIC';source='SYNTHETIC'})
 }
}
