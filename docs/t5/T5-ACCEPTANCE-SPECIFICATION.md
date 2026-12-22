# Trench 5 acceptance specification — integrated system verification

**Status: RETAINED-SCOPE ENGINEERING GATES GREEN. No T6/T7 execution or release acceptance is implied.**

The [owner's recovered-scope decision](OWNER-RECOVERED-SCOPE.txt) identifies
Aether's October 27, 2026 architectural roadmap as the source of:
“T5: Security, failure-injection, recovery, integration, concurrency and
performance gates.” Acceptance gate: “All specified acceptance and regression
tests pass.” The present owner explicitly adopts that scope under T3 Path B.
This decision resolves the original-scope gap recorded in the earlier local
handoff. It does not pretend that the original October roadmap file was
independently located or that v0.7 T5 is the current roadmap.

## Accepted inputs and scope

T4A/T4B are [accepted and closed](../t4/T4-FINAL-CLOSURE.md) at
`e5d4fd77b949ce37009f409f9180d79bdaf78182`, tree
`23fe17d76df577756339781989a880837a75f4ff`. The implementation base is that
checkpoint plus its documentation-only closure successor on
`dev/v0.8.0-t3-m8-production-candidate`. T1–T4 are settled foundations.

T5 verifies the existing local-first library as an integrated system. It adds
focused tests or measurements only where evidence is missing and repairs only
demonstrated retained-scope defects. It adds no product features, persistence
format, authority mechanism or native security campaign.

## Bounded acceptance matrix

The row labels below organize the nine owner requirements; they are not claims
to recovered original historical IDs. The result cells are backed by the observed [verification results](T5-VERIFICATION-RESULTS.json),
including repaired negative controls and the final candidate source digests.
The missing-evidence/action columns retain the baseline gaps; GREEN means the
referenced evidence closed them within the agreed T5 scope.

| Requirement | Existing evidence | Missing evidence | Required action | Result |
|---|---|---|---|---|
| 1. Integrated compatibility across T1–T4 | Accepted 1,311-test suite and four-job T4 CI; host/adaptive, durable, portable and T4 compatibility/migration suites. | Explicit composition from migrated historical state through host/adaptive decisions and durable retry/reopen in one lifecycle. | Add focused public-API composition tests, preserving existing contracts. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |
| 2. Authorization, privacy and disclosure boundaries | `host-capabilities`, `adaptive-routing`, `promotion-contract`, `portable-import` tests; [trusted-host authority contract](../promotion-contract.md), T3 Path B. | Host-denial/minimal-disclosure assertions in the integrated migrated-state path. | Verify denied callbacks are untouched and explicit disclosure contains only selected frozen data; no credentials/attestation claims. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |
| 3. Deterministic local fallback and adaptive routing | `adaptive-routing*` and `host-capabilities` cover local/host/hybrid, unavailable/malformed hosts, timeout, late results and timer release. | Deterministic fallback against the same migrated/reopened data and honest pending-host reporting in that composition. | Add only uncovered composition assertions; reuse fake-timer boundary tests. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |
| 4. Mutation identity, retry integrity and writer exclusion | `durable-runtime-concurrency`, `receipt-ledger`, `durable-rotation`, B24 retry tests; historical receipts and T4 destination-race tests. | Confirm integrated updates/retries preserve one durable effect and original result through reopen. | Assert same-ID retry and competing writer behavior on the new composed path. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |
| 5. Failure injection, crash recovery and corruption rejection | Startup/WAL/object/maintenance fault suites; accepted Windows jobs each passed six existing recovery and three migration interruption cases plus negative controls. | No new native gap established; inspect any actual integration delta for affected failure semantics. | Reuse accepted exact-source native evidence; rerun affected injected tests, and final regression. No protected-native rerun. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |
| 6. Migration fidelity and historical compatibility | T4's 12 historical and 39 migration tests, sealed original-producer masters and provenance. | No format/migration implementation gap established; final integrated regression for added composition. | Reuse exact fixture identities and source-built v0.6 substitution; include both suites in final run. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |
| 7. Concurrency and resource ownership | Existing runtime races, pending I/O/writer tests, adaptive timer tests, resource-cap tests and worker-exit gate. | Combined independently authorized routing calls alongside same-ID durable requests and checked final close. | Add a bounded concurrency composition; ensure no duplicate mutation or cross-call disclosure, late output replacement or unowned timer. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |
| 8. Performance and resource-bound measurements | Existing documented payload/record/reference limits and boundary rejection tests. Existing CI timings are suite durations, not workload benchmarks. | Reproducible public-API workload timing and sampled memory baseline for the accepted architecture. | Add a bounded disposable measurement script; record sizes, counts, warmup, Node/OS/CPU, elapsed samples and memory; gate correctness/existing limits only. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |
| 9. Exact-candidate regression and acceptance evidence | Accepted T4 SHA, manifest, build provenance, four-job CI and native artifacts. | Source-delta identities, final candidate test results, measurements and finite T5 dossier. | Record exact source/tree/dependency identities, actual exits, reused evidence and limitations; no predeclared PASS. | GREEN — observed evidence in [verification results](T5-VERIFICATION-RESULTS.json) |

## Security meaning and evidence policy

The library's writable-runtime holder is the trusted host; caller names,
provenance fields and model output are not authentication. Applications must
supply authentication, authorization, disclosure/redaction and OS permissions.
T5 must verify the library's existing enforceable boundaries without claiming
multi-user isolation, sandboxing, encryption or protected execution.

Use accepted [CI run 50945986050](https://github.com/andyle777/Ether-Memories/actions/runs/50945986050)
as starting evidence: Windows/Ubuntu Node 22.24.0/24.24.0, each 1,311 PASS,
zero FAIL, one pre-existing skip, 63 files. Both Windows jobs passed the nine
native process-recovery cases. An unchanged component need not be requalified
merely because another integration assertion was added. New tests and actual
repairs require affected-suite and final integrated-candidate verification.

A new test for previously unmeasured but already working behavior may first
pass; do not deliberately break production source to manufacture RED. For a
reproducible missing behavior or defect, record RED before the minimal repair.
Retain adverse results, including expected security denials. Test/model
injection, native process-termination observation and documentary approval
remain distinct evidence classes.

Performance measurements establish a declared baseline, not a new SLA. The
script must identify workload, sample count and memory sampling limitations.
Do not turn arbitrary elapsed time or machine-dependent heap readings into
pass/fail thresholds. Existing structural input/output/resource bounds remain
mandatory and their existing tests must pass.

## Preserved limitations and prohibited scope

Preserve strict durability defaults, explicit Windows recoverable opt-in,
writer exclusion, source bytes, canonical formats, original receipts and
bounded ownership. Windows evidence covers process termination, not power loss
or hard preemption of synchronous calls. v0.6 fixtures remain owner-approved
SOURCE_BUILT_V060 with modeled Windows directory barriers; no historical npm
artifact is fabricated. The one existing diagnostic skip remains recorded.

T3 Path B is closed. Protected execution remains DEFERRED / DISABLED /
UNQUALIFIED. Preserve all four frozen binaries and AL/CP evidence; no M8/CP-06
restart, VM, new privileges, host ACL changes or accounts. No persistence
redesign or new product feature. No arbitrary thresholds or expanded security
requirements without evidence and owner approval.

T5 closes only when the nine retained-scope rows have adequate observed
evidence, affected and final regression gates pass, and any genuine unresolved
requirement is reported explicitly. T6 remains independent review, exact-
candidate cross-platform verification, packed-consumer validation and release
freeze. T7 remains final main integration and v0.8 release. This task does not
merge, change version, tag or publish.

**Production authority DENIED. Activation HOLD.**
