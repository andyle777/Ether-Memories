# M8 release essentials — 2026-12-20

This is an engineering recommendation, not acceptance, a waiver, or release
authorization. M8 PARTIAL; production DENIED; activation HOLD.

## Essential for the existing local memory product

| Priority | Existing obligation / sources | Fresh result and practical limit |
|---|---|---|
| P0 | Correct memory read/write/import/export and retrieval; `MemoryRetriever`, `EtherMemories`, JSON/portable adapters; R11-P01/P03 | Existing full project tests pass. Test coverage does not establish protection against an authorized caller or privileged host compromise. |
| P0 | Durable mutation identity, intent consistency, receipts, replay and recovery; `DurableEtherMemories`, `StartupRecovery`, WAL/receipt/recovery-index components; R11-P02/H01/U07 | Existing persistence, corruption, rotation, restart and concurrency tests pass. Preserve formats and compatibility; no new HEAD/WAL/authority format. Process-restart tests are not physical power-loss certification. |
| P0 | Model/import data cannot grant identity or mutation authority; host disclosure stays controlled; R11-P01 | Preserve actual validation/application-owned mutation paths. `SECURITY.md` still assigns OS permissions/secret handling to callers. No invented authentication service. |
| P0/P1 | Reject malformed/oversized/noncanonical data before interpretation; existing codecs, profile, receipt and typed v2 parsers | Fresh project and M8 parser tests pass. Successful parsing never grants trusted authorization. |
| P1 | Bounded requests, original deadlines, no late success, one owner per reservation/handle, independent cleanup observations; N03–N15, PA12–15/27–29 | Fresh AL08/manager/CP03 component tests pass, including retained uncertainty. Keep no-blind-close-retry and exactly-once release. Do not promise preemption of synchronous native calls already in flight or measured physical memory from logical accounting. |
| P1 | Supported existing build/runtime/API compatibility; R11-P03/N16 | Typecheck/build and 1,260 project tests pass on the recorded Windows/Node environment. No dependencies installed or upgraded. Only this tested runtime is newly verified; no universal Node/Windows compatibility claim. |
| P1 | Honest diagnostics and packaging | New startup-input preflight passes three missing-input cases plus one complete-package case. Missing inputs fail before elevation; modeled fixtures are not artifact or native evidence. |
| P1 | Evidence lineage and scoped compatibility | Preserve M1–M7 closures, R9/R26 evidence, five-operation/15-scenario definitions, all adverse results and old legacy RED. No broad retrospective search or silent fallback. |

Fresh project totals: 1,261 registered tests, 1,260 passed, zero failed, one
intentionally skipped. The skipped K12B poisoned-promise-constructor diagnostic
is marked out-of-contract in `tests/adaptive-routing.test.ts:33`; accepted T1/T2
K12C compatibility is preserved. It was not enabled, repaired, or promoted to a
new M8 release gate. The sandbox esbuild access failure remains recorded
separately from the successful ordinary-caller run.

## Required only if the protected Windows execution profile remains in scope

These are **currently adopted** requirements, even where proportionate only to
the optional high-assurance profile. Until an explicit amendment they still
block full T3 acceptance:

- The production fixed worker must receive a genuine final context through the
  existing manager/claim/setup/acquisition chain. Its present `Main` denies
  context-unavailable entry; a disposable verifier cannot replace it.
- Fresh live acquisition evidence must pass after cross-identity bootstrap, then
  one-shot authorization, independent child verification, bounded dispatch and
  all 15 existing outcomes must pass with original accounting/reconciliation.
- Approved protected bootstrap/deployment/host/principal/key/recovery inputs,
  effective access checks and genuine F01/F02/Read provenance must exist.
- Production durable evidence, independent current selection/corroboration and
  verified-FAIL retention must satisfy F03/F04/D05 and the companion contract.
- WA/IA/PS, applicable native execution, T3 acceptance and release retain their
  existing distinct decisions. Select the already approved hash/protected-file
  mode; do not add mandatory Authenticode, VM, new privileges or more layers.

If the owner defers that profile, retain the implemented code and tests, keep
production dispatch denied, and state plainly that the release does not offer
privileged protected-worker execution, independent signed security attestation
or tamper/rollback-resistant evidence recovery. Ordinary data durability and
memory correctness remain essential and cannot be deferred with it.

## What would justify completion

For unchanged adoption: finish the specifically listed protected-production
source joins, obtain actual deployment decisions and genuine applicable native
evidence, then use existing G08/G09. For an explicitly narrowed local-library
scope: amend the affected adopted rows/contracts and product claims, retain the
disabled profile and passing P0/P1 evidence, then submit that exact finite scope
for existing T3 acceptance. Neither route introduces M9 or automatically starts
another tranche. Updating version/release metadata belongs to the separately
authorized release, not this assessment.
