# Trench 6 release-candidate verification dossier

**Tracked preparation record: local candidate checks and independent review
complete; final exact-commit CI/freeze is recorded subsequently in the external
T6-FROZEN-CANDIDATE.json receipt. No future CI success is asserted here.**

The [owner decision](../t5/OWNER-FINAL-T5-ACCEPTANCE-T6-AUTHORIZATION.txt)
accepts T5 at 2f22a68c5cb877386b43c7e1dc69e9487844ab7b/CI51033983526 and
authorizes the existing T6 release verification/freeze scope. Final T5 closure
is separately [recorded](../t5/T5-FINAL-CLOSURE.md); it is not contingent on T6.
T1–T5 accepted foundations and Path B remain intact.

## Requirement disposition

| Owner requirement | Observed evidence | Status at preparation |
|---|---|---|
| Independent integrated review | Fresh read-only source/contracts review, actual dependency/gate/docs follow-up and stress-observation disposition. | COMPLETE; no demonstrated unresolved Critical/Important blocker |
| Evidence reuse | Accepted source 2f22a68c, four-job T5 CI51033983526 and historical fixtures/native results linked to unchanged production bytes. | VERIFIED; no retroactive PASS assigned |
| API/declarations/package | Existing35 runtime exports, 134 compiled files, 138 package files, 68 private paths blocked; actual tarball compared to current build/metadata. | LOCAL PASS |
| Installed consumer | Existing runtime/declaration gate covers old API, T1/T2, migration, strict/default, explicit recoverable, rotation/GC/maintenance/reopen. | LOCAL PASS |
| Release documentation | Clearly unreleased changelog/README/guide; historical 0.7 manifest untouched; trusted-host/Windows/fixture limitations explicit. | VERIFIED |
| Source/dependency/build identities | [Exact manifest](T6-CANDIDATE-IDENTITIES.json), compiler/Node/npm digests, lock patch, all compiled/package file hashes and four binaries. | VERIFIED |
| Genuine blockers only | One current critical development-dependency audit finding; compatible Vite patch and four real gate regressions. | REPAIRED; full/prod audits 0 |
| Final Windows/Ubuntu Node22/24 | Must run existing full default suite and native/consumer steps at final committed candidate. | PENDING; external receipt required |
| Closure/freeze/T7 handoff | This dossier, structured results, freeze protocol and [T7 handoff](T7-RELEASE-HANDOFF.md). | PREPARED; final SHA/CI receipt follows |

## Independent review and minimal repair

[Independent review](INDEPENDENT-REVIEW.md) traced disclosure/fallback,
canonical migration/shared bootstrap, promotion/legacy lookup-only retry,
authority-held history, queue/publication/recovery and close-drain seams. The
reviewer changed no files and ran no tests/native campaign. Production source
is unchanged from the reviewed accepted T5 input, so that review remains
applicable. Nonblocking documentation navigation/spacing observations were
addressed without rewriting historical contracts.

The current full dependency audit reported one critical Vite 7.3.7 development
finding; production audit was clean. The official
[GHSA-p4f5-76q4-ffq7](https://github.com/advisories/GHSA-p4f5-76q4-ffq7)
describes a network-exposed dev-server condition, not demonstrated exposure or
exploitation of this repository. Only Vite 7.3.7→7.3.8, its lock archive/integrity
and the existing offline floor changed. No other package, engine constraint,
production dependency or product version changed. Direct/nested affected-version
controls failed RED because the old gate accepted them; two positive/prerelease
controls already passed. All four pass after repair. Fresh full/prod audits
both returned zero findings. Raw original adverse results remain retained.

## Local stress result is not hidden

The full local Windows Node24 run returned 1: 1,319 passing cases, one failure,
one existing K12B diagnostic skip, 65 files. The sole failure was the existing
66,000-entry GC sorter case at its unchanged 300,000 ms ceiling, observed 300,072 ms.
The reporter stored STACK_TRACE_ERROR at registration; no wrong-result assertion
was reported. The unchanged case passed isolated to one worker in 126,194.6 ms
with the same workload, sorted-set/cleanup assertions and deadline. The 104
filtered cases in that diagnostic run are selections, not new source skips.

The independent reviewer classified this as a nonblocking local execution-budget
observation with final verification pending; its cause remains unproven. The
failed full run remains failed. No timeout, count, assertion or source worker
configuration was relaxed, and the isolated pass does not replace the final
full four-job exact-SHA CI. Freeze is prohibited unless each final job passes
1,320/0/1 in 65 files with all required existing gates.

Known-advisory gate, typecheck, worker exit, build, pack and installed consumer
all returned 0. Production code and all 134 emitted JS/declaration files remain
byte-identical to accepted T4/T5. The four frozen native binaries are unchanged.
The local candidate tarball is 171,914 bytes, SHA-256
`d996dfb6a0eb3fa7b7fbd9f87cea418c01fff903e77a76c20f96637d379a1cb8`.
Its 0.7.0 metadata identifies a local development artifact, not the published
historical npm 0.7.0 or eventual versioned v0.8 release.

## Identity, freeze and release boundary

[Structured verification](T6-VERIFICATION-RESULTS.json) distinguishes completed
local facts from final CI still to observe. [Identities](T6-CANDIDATE-IDENTITIES.json)
record exact source inputs, compiler/Node/npm and all artifact files. Existing
Git CRLF/LF normalization must be distinguished from original worktree hashes.
The final receipt is external to the commit it identifies, preventing an endless
metadata-only commit/CI/refreeze loop. Its actual immutable SHA/tree, CI URL,
four-job observations and package hash define the frozen engineering input.

The [prospective candidate guide](V080-RELEASE-CANDIDATE.md) preserves the
source-built v0.6 evidence substitution/modelled producer barriers, supported
canonical migration, trusted-host security responsibility, explicit Windows
process-recoverable rather than power-loss semantics, no new synchronous-call
preemption guarantee, existing diagnostic skip and observational performance
baselines. Deferred protected execution has not passed native qualification.

T6 does not change package/library version 0.7.0, main, tags or releases. T7 owns
final integration, 0.8.0 versioning/tag and authorized publication; those changes
produce successor artifact bytes and hashes requiring appropriate verification.
No T7 action follows automatically from T6 gates or freeze. No additional
milestone, privileged campaign, account, ACL, VM or runtime redesign was created.

**Protected execution DEFERRED / DISABLED / UNQUALIFIED.**
**Production authority DENIED. Activation HOLD.**
