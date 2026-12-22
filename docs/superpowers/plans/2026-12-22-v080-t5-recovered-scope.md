# v0.8 Trench 5 Integrated Verification Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Verify the owner-approved retained-scope integration, security,
failure/recovery, concurrency and performance gates using accepted T1–T4 work.

**Architecture:** Compose existing public APIs over checksum-sealed historical
data migrated into a fresh disposable durable lineage. Reuse existing fault,
native recovery and bound tests; add a small integration suite and an
observational public-API benchmark, not a new runtime subsystem.

**Tech Stack:** TypeScript, Vitest, Node 22/24, npm, current Windows/Ubuntu CI.

**Spec:** [Approved T5 acceptance specification](../../t5/T5-ACCEPTANCE-SPECIFICATION.md)
and [owner recovered-scope decision](../../t5/OWNER-RECOVERED-SCOPE.txt).

## Global Constraints

- Baseline `e5d4fd77b949ce37009f409f9180d79bdaf78182` plus documentation-only
  T4 closure successor; existing development branch; T1–T4 accepted.
- Reuse valid unchanged evidence. Add tests only for uncovered composition;
  RED-first for actual defects, never manufacture an implementation regression.
- Strict default, explicit Windows recoverable opt-in, writer exclusion,
  canonical formats, source preservation, receipts and resource bounds unchanged.
- No new product feature, persistence architecture or security requirement.
- No arbitrary timing/heap thresholds; performance is a declared baseline.
- Preserve four frozen binaries, historical adverse evidence and T3 Path B.
- No protected-native qualification, M8/CP-06 restart, VM, privileges, ACL/accounts.
- Production DENIED; activation HOLD. No main merge/version/tag/release.

## Review Focus

1. Migrated private data cannot reach a denied host via a capability lookup,
   resolver error, unrelated field or concurrent request.
2. Retry/reopen must return the original durable result, not a new effect or
   current-state substitute; a competing writer must not steal authority.
3. Cancellation/timeout is not host cancellation or completed I/O; late output
   must not replace a settled result or release another operation's ownership.
4. Historical master/source bytes and canonical field fidelity must survive the
   composed workflow unchanged; no synthetic old transactions.
5. Timing/memory observations must describe the actual workload and limitations,
   without new release SLAs or claims of measured kernel/native memory.

### Task 1: Record accepted T4 closure and the recovered T5 scope

**Files:** New T4 final decision/closure/receipt/verification files;
`docs/t5/OWNER-RECOVERED-SCOPE.txt`, `T5-ACCEPTANCE-SPECIFICATION.md`, this plan.
**Consumes:** Owner decisions; accepted SHA and run 50945986050.
**Produces:** Documentary closure and nine-row evidence reuse matrix.

- [x] Verify exact T4 source identity and successful four-job CI; preserve
  historical pending records and all four frozen artifact hashes.
- [x] Recover the scope through the current owner's explicit adoption of the
  October 27 roadmap wording; do not substitute older v0.7 T5.
- [x] Validate links, JSON, staged manifest, secret patterns and whitespace.
- [x] Commit/push only these documents to the existing development branch;
  verify remote SHA and main preservation before T5 source/test work.

### Task 2: Add only uncovered public-API composition tests

**Files:** Create `tests/t5-system-integration.test.ts`.
Inspect/reuse `tests/snapshot-migration.test.ts`,
`tests/historical-durable-compatibility.test.ts`,
`tests/durable-runtime-concurrency.test.ts`,
`tests/host-capabilities.test.ts`, `tests/adaptive-routing-timeout.test.ts`.
**Interfaces:** Existing package-root `migrateStandaloneSnapshot`,
`openDurableEtherMemories`, `summarizeWithHost`, `summarizeAdaptive`.
No public signature change.
**Produces:** Integration assertions for matrix rows 1–4, 6–7.

- [x] Copy supported original-producer expected snapshot into a fresh standalone
  source, migrate with explicit recoverable option on Windows, and open through
  the normal public factory. Verify original IDs/provenance and unchanged source.
- [x] Exercise denied host summary/adaptive requests against actual migrated
  data using observable callbacks/proxies: zero host access; deterministic local
  result; no secret/error disclosure. Exercise explicit authorized minimal
  payload and captured immutable data separately.
- [x] Submit the same mutation ID concurrently through the existing facade:
  one durable effect, coherent original retry, no extra transaction. Reopen,
  retry again, and verify original result plus captured data fidelity.
- [x] Exercise pending/failed host work alongside independent durable work;
  preserve per-request disclosure decisions and honest pending-host outcomes.
  Reuse existing timer and writer-exclusion tests instead of duplicating them.
- [x] Run `npx vitest run tests/t5-system-integration.test.ts` and the directly
  affected routing/migration/concurrency suites. Record actual exits. If a
  defect appears, RED-to-GREEN repair only its proven cause.
- [x] Check Review Focus 1–4. Test success on existing implementation is valid
  new coverage, not a claim that a missing production feature was implemented.

### Task 3: Establish a reproducible performance/resource baseline

**Files:** Create `scripts/t5-system-measurements.mjs`.
**Consumes:** Existing built package-root APIs and disposable local filesystem.
**Produces:** JSON measurements with environment, workload, observations, exact
source/dependency identity and existing-bound assertions; no new runtime API.

- [x] Use a fixed-size synthetic Notes/Diary/graph snapshot, fresh absent
  destination and ordinary disposable NTFS fixture. Keep the source unchanged.
  Declare corpus size and encoded bytes before measuring.
- [x] Measure repeated deterministic local/denied routing, migration/open,
  concurrent mutation/retry and reopen using `performance.now()`. Declare
  warmup/sample counts; retain raw sample durations and median/range.
- [x] Record Node/platform/architecture/CPU and `process.memoryUsage()` at
  named boundaries, explicitly sampled rather than peak or per-request limits.
  Record any process maximum RSS only with its actual API semantics/units.
- [x] Assert only existing structural limits and behavior (bounded output,
  denied host calls, exactly-once retry, unchanged source and checked close).
  Do not introduce new time, heap or throughput acceptance thresholds.
- [x] Run twice in fresh disposable directories to establish reproducibility
  of the recipe, not identical timings/UUIDs. Check Review Focus 5.
- [x] Test failure cleanup and ensure fixture deletion follows runtime close;
  preserve evidence if completion/close cannot be established.

### Task 4: Final integrated verification and finite dossier

**Files:** Create `docs/t5/T5-VERIFICATION-RESULTS.json`,
`docs/t5/T5-CLOSURE-DOSSIER.md`; update matrix result cells with evidence.
**Consumes:** New tests/measurements, unchanged source hashes, accepted T1–T4 CI.
**Produces:** Actual nine-row results and precise remaining limitations.

- [x] Run `npm run verify:toolchain`, `npm run typecheck`, final `npm test`
  and `npm run verify:workers`, then build and run the measurement recipe.
  Record commands/exits/counts and source/dependency identities.
- [x] Reuse run 50945986050's nine Windows cases for unchanged production
  recovery paths. Run a native probe only if a demonstrated relevant source
  change invalidates that evidence. No protected execution campaign.
- [x] Confirm all accepted runtime/public/package/format/fixture identities
  remain unchanged unless an actual documented repair was necessary.
- [x] Record new test/measurement identities and reused evidence separately.
  Complete the bounded nine-row matrix; retain genuine failures.
- [x] Produce a finite T5 recommendation, preserving T6 independent review,
  exact-candidate cross-platform verification, packed consumer and freeze;
  T7 final integration/release remain separate. Do not begin either automatically.

## Self-review

All nine owner rows map to existing evidence plus Task 2 (composition),
Task 3 (measurement) or Task 4 (final observed evidence). The five review risks
have explicit checks. No new persistence/security implementation is selected.
The original scope is now supplied by an explicit owner decision; earlier
missing-input history remains valid as history, not a current blocker.

Execution follows T4 closure synchronization. Checkbox completion requires
observed work, not an anticipated passing result.

## Observed execution result

T4 closure synchronized at 7f632fa22ce66f7d9a52e082f2e9fd5df27a4006. T5 final full suite: 1,316 PASS, zero FAIL, one existing skip, 64 files. Five new composition/cleanup tests pass. Two deliberate leak controls passed the weak harness before repair and are rejected afterward; uncertain cleanup regression RED/GREEN observed. Two final measurement runs and injected-failure cleanup control pass. Production source and all 134 compiled files remain identical to accepted T4. See [verification results](../../t5/T5-VERIFICATION-RESULTS.json). No T6/T7 execution or release action.
