# R10 owner compatibility decision

Authority: the owner's FIX_005D-R10 request in this conversation. This document
records that decision after review of the frozen R8 release contract. It grants
no native-execution, provisioning or release approval.

**OD-1: CLOSED_FOR_R8_RELEASE_SCOPE.** Independently supervised release execution
uses the existing `FIXED_PROCESS_TRANSPORT` interface. The synchronous callback
API remains available where its existing compatibility contract permits.
Its support classification is **COMPATIBILITY_ONLY_NON_WATCHDOG**.
Existing callback/context constraints still apply; no concurrent foreign-runspace
callback execution or new timing guarantee is introduced.

The frozen implementation continues to return its existing execution label
`SYNCHRONOUS_INJECTED_NON_WATCHDOG`. The R10 support classification maps to that
existing route; it is not a new execution mode or an API rename. The release
interface rejects both labels as execution-mode selections.

Frozen R8 release contract lines 5-7 and 45-50 require independent process
supervision and explicitly exclude the synchronous route. No reviewed release
clause requires that route to satisfy 500 ms. Its unchanged regression at
PhaseA.AggregateIndependentWatchdog.Tests.ps1:17 still requires return before
500 ms and remains a recorded failure. Neither that test nor any result is
deleted, rewritten or counted as a passing watchdog case.

**HISTORICAL_T3_SCOPE: UNVERIFIED.** The frozen proposal documents state that the
historical T3 acceptance matrix was not recovered. This review does not turn
that absence into proof that it contained no additional legacy requirement.
Recover that matrix or explicitly establish the final adopted acceptance scope
before complete T3 acceptance. If an explicit mandatory legacy watchdog clause
is recovered, identify it and retain the conflicting requirement as a blocker;
this scoped decision does not silently waive it.

The decision supersedes R9's pending OD-1 only for the reviewed R8 release
contract. The R9 archive and its historical pending-decision record stay intact.
All other provisioning approvals remain outstanding.
