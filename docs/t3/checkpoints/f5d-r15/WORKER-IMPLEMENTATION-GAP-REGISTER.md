# Demonstrated source gaps and bounded corrections

**IMPLEMENTATION_GAP_IDENTIFIED. Proposed corrections only.**

| Component | Exact demonstrated seam | Adopted claims/gates | Smallest proposed correction; separate authorization required |
|---|---|---|---|
| Protected-operation worker | Frozen test main calls only RunControlledWait; Actor.ps1 primitives use the separate file-gated actor API | PA19-PA26, U03/U04; G02/G07 | Add fixed non-test main/allowlisted dispatch reusing the five operation bodies and Stage3 preconditions; fixed role/target mapping only; no script or caller path execution |
| Production request/result boundary | Parse rejects non-CONTROLLED_WAIT/SYNTHETIC; v1 wire omits operation and observation fields | N01-N06/N14, U04; G02/G04/G07 | Separate bounded versioned codec/context boundary; preserve v1 unchanged; exact compatibility design approval before source edits |
| Machine authority and capability | ProductionStatus returns AUTHORITY_NOT_PROVISIONED; RequireAuthoritativeClaim unconditionally denies | N12-N14; G03/G04 | Implement approved independent machine JSON loader and request/manager/worker/run-bound capability at existing seams; no descriptor authority, global enable flag or synthetic promotion; consumed v1 history unchanged |
| Native Job/factory/release binding | IPhaseAFixedJobOwner has no production implementer; production release branch returns before session | PA11-PA15/PA27, N01-N11/N16, U05; G04/G06 | Concrete owner/factory using current atomic suspended launch/handles and bounded Job observations; bind exact worker/authority; reviewed restart handoff using current reconciliation contracts; no second controller |
| Trusted original-operation/durable evidence | Actor/probe records do not establish authenticated original-operation provenance or full restart retention | F01-F04/U04/C01 and dependent PA/U03; G07 | Identify and verify exact existing coordinator/capture coverage, otherwise submit separate claim-specific FIX_006 correction; no FIX_006 code here, no new witness architecture by implication |
| Permissive rename control cleanup | Stage3 inventory/cleanup allowlist includes protected original.bin.renamed but omits control/original.bin.renamed | U03/PA25/PA28; G07 | Add only the fixed control rename destination to identity-bound observation/cleanup validation and its regression cases; no unrestricted cleanup path |
| Approved actor token with fixed request pipes | Atomic.cs fixed scaffold calls CreateSelfWithRequestPipes; CreateWithTokenInDirectory passes no request/stdout/stderr pipes | PA01-PA10/U04/F01/F02; G04/G07 | Compose only the held approved role token with the existing atomic Job/explicit three-handle path behind a private fixed-worker factory; independently inspect suspended child token/process before resume; no arbitrary token/executable public API |

PA/N/F/U abbreviations in this table mean existing R11-PAxx/R11-Nxx/R11-Fxx/R11-Uxx IDs,
not new identifiers. Exact per-operation IDs, adopted wording and inherited gate strings
are in ADOPTED-OPERATION-EVIDENCE-MAP.csv. Production gaps are intentional missing
integration, not a newly demonstrated defect in SOURCE_VERIFIED_OFFLINE code.

Reused primitives: Actor.ps1 Read/Create/Overwrite/Delete/Rename and Stage3 scenario,
fixture, inventory and cleanup helpers. AccessWitness/ReadPipeWitness remain independent
narrow probes, never substituted for the original operation. FIX_006 is unchanged.

Non-source decisions: designate actual host/OS principals, fixture root/identity/ACL,
deployment artifact/version/trust policy, authority serialization/protection and
operation corroboration. Proposed 10000/1000/150 ms values await PS and native validation. Existing production store is UNKNOWN; local inventory
path absence does not authorize initializing or replacing another host's records.
