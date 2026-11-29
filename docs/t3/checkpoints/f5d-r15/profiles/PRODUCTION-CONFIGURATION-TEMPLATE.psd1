# REVIEW TEMPLATE ONLY. NOT LOADABLE AS AN AUTHORIZED DEPLOYMENT.
# Exact existing five keys; missing worker identity intentionally fails validation.
# Timing 10000/1000/150: OWNER_PROPOSED_PENDING_PS_APPROVAL_AND_NATIVE_VALIDATION.
@{
  schema = 'phasea.release.supervision.v1'
  executionMode = 'FIXED_PROCESS_TRANSPORT'
  environment = 'PRODUCTION'
  workerConfiguration = @{
    imageName = 'PhaseA.FixedWorker.exe'
    version = 'NOT_PROVISIONED'
    sha256 = 'NOT_PROVISIONED'
  }
  processSupervisionConfiguration = @{
    aggregateBudgetMs = 10000
    cleanupMs = 150
  }
}
