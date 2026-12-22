# v0.8 Trench 6 Candidate Verification Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Close accepted T5 records and verify/freeze one exact T6 engineering
candidate under the owner's existing local-first release scope.
**Architecture:** Reuse accepted runtime, persistence and verification tooling.
Only demonstrated toolchain/documentation defects get minimal repairs.
**Tech Stack:** TypeScript, Node22/24, npm, Vitest and existing GitHub Actions.
**Spec:** [T6 owner scope](../../t6/T6-ACCEPTANCE-SPECIFICATION.md).

## Global constraints

- Input2f22a68c5cb877386b43c7e1dc69e9487844ab7b; existing dev branch.
- T1–T5 accepted. Preserve evidence, schemas, source masters and four binaries.
- No protected-native campaign, provisioning, accounts/privileges/ACLs or VM.
- No new product feature, arbitrary performance threshold or runtime redesign.
- No main merge, version update, tag or package/GitHub release. DENIED/HOLD.

## Review focus

1. Disclosure permission and trusted-host authority cannot be inferred from data.
2. Stable retries reconstruct original effects and cannot steal writer authority.
3. Migration must preserve representable data/source bytes and refuse replacement.
4. Package/declaration boundaries must match actual installed consumer behavior.
5. Freeze/docs must distinguish historical versus current evidence and engineering
   candidate bytes versus future T7 versioned release bytes.

### Task 1: Record acceptance and independent integrated review

**Files:** New T5 final decision/closure/receipt; T6 scope and review report.
**Consumes:** Owner decisions, accepted SHA/CI and actual integrated source.
**Produces:** Final T5 closure and finite independent findings/dispositions.

- [x] Verify clean accepted baseline and exact four-job T5 run.
- [x] Dispatch independent read-only integrated engineering review.
- [ ] Record findings, reviewed source identities, limitations and reuse.
- [ ] Preserve old pending/historical records; synchronize final T5 closure with
  the final T6 checkpoint to avoid an unnecessary metadata-only CI cycle.

### Task 2: Resolve demonstrated release-preparation gaps and verify artifacts

**Files:** README.md, CHANGELOG.md, new prospective T6 release guide;
only demonstrated dependency/gate/test repairs; existing consumer tool reused.
**Consumes:** Review, actual audit output and current public API.
**Produces:** Honest release documentation and identity-verified package.

- [x] Observe fresh full/prod audits: production0, full critical Vite7.3.7
  GHSA-p4f5-76q4-ffq7; official compatible fix7.3.8.
- [x] Write/run gate regression: vulnerable direct/nested copies wrongly accepted
  (RED2 failures), stable/prerelease controls retained.
- [ ] Pin only compatible Vite7.3.8 and update existing floor, run GREEN controls,
  inspect exact lock delta and rerun full/prod audits.
- [ ] Add unreleased v0.8 changelog/guide; retain v0.7 history and0.7.0 metadata.
- [ ] Run known-advisory gate, typecheck, full tests, worker exit, build,
  local pack and installed consumer. No concurrent checkout Node process while
  running verify:workers.
- [ ] Record all source/dependency/compiler/build/package identities and verify
  unchanged production code, 134 compiled files and four frozen native binaries.
- [ ] Independently inspect only actual gate/dependency/new-doc deltas; do not
  rereview unchanged runtime or repeat protected execution.

### Task 3: Freeze one exact candidate and observe final verification

**Files:** T6 candidate dossier/verification/identity manifest, external freeze
receipt and T7 handoff. No new runtime API.
**Consumes:** Completed local observations, source review and artifact identities.
**Produces:** Synchronized exact-SHA candidate with passing four-job CI.

- [ ] Validate requirement coverage, links, secret/artifact manifest and diffcheck.
- [ ] Commit/push development candidate without force/tags. Record exact SHA/tree.
- [ ] Observe final Windows/Ubuntu Node22/24 jobs, actual test counts, existing
  Windows process recovery/proof and installed-package declaration/runtime gates.
- [ ] If a job fails, diagnose only its demonstrated invariant and minimal fix.
- [ ] Record external final SHA/CI/artifact freeze receipt and finite T7 handoff.
  Do not add another commit merely to embed a commit hash in itself.
- [ ] Confirm clean synchronized branch, main/version/tags/releases unchanged,
  preserved T1–T5 evidence and all four binaries. Deliver owner acceptance package.

## Evidence meaning

No anticipated output is PASS. Runtime review initially applies to accepted T5;
reuse it for a successor only after proving those production sources unchanged.
Final exact-SHA CI applies to the final engineering candidate. T7 versioning will
produce successor package bytes and must not reuse pre-versioning tarball hashes
as if identical. Raw failures and local verification evidence remain preserved.
