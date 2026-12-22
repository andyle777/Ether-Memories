# Trench 5 retained-scope engineering closure dossier

**T5 engineering gates: GREEN within the owner-approved Path B scope.**
This records verified engineering results, not a new owner final-acceptance
decision, production readiness or T6/T7 release completion.

## Authority and exact candidate

The [owner's recovered-scope decision](OWNER-RECOVERED-SCOPE.txt) adopts
integrated system verification: security, failure injection, recovery,
integration, concurrency and performance gates. The
[acceptance specification](T5-ACCEPTANCE-SPECIFICATION.md) retains the nine-row
matrix. No older v0.7 T5 contract is substituted for the v0.8 assignment.

T4 is accepted/closed at `e5d4fd77b949ce37009f409f9180d79bdaf78182`.
Its closure and approved T5 plan were synchronized at
`7f632fa22ce66f7d9a52e082f2e9fd5df27a4006` on the existing development branch.
The [structured results](T5-VERIFICATION-RESULTS.json) bind that base, the exact
new test/measurement source SHA-256 values and unchanged runtime source tree.
The subsequent checkpoint commit binds the completed documentary results;
this record does not invent its own future commit hash.

There are **zero production-source/API/dependency/workflow/format changes**.
The new implementation consists of five public-API composition/cleanup tests
and a disposable measurement script. All 134 rebuilt runtime/declaration files
match the previously verified T4 package byte-for-byte. Four frozen native
binaries, accepted T1–T4 foundations and historical fixture masters are intact.

## Observed acceptance coverage

| Requirement | Evidence/action | Result |
|---|---|---|
| 1. Integrated compatibility across T1-T4 | Five new composed tests plus final full suite. | GREEN |
| 2. Authorization, privacy and disclosure boundaries | Distinct concurrent private inputs, external callback histories and observed zero denied-host access; injected leak mutants rejected. | GREEN |
| 3. Deterministic local fallback and adaptive routing | Migrated/reopened historical excerpt equality; existing timer/late-result/error cases rerun. | GREEN |
| 4. Mutation identity, retry integrity and writer exclusion | Original result survives later mutation/rotation/reopen; committed tip unchanged on retry/conflict. Existing held-writer exclusion tests reused/rerun. | GREEN |
| 5. Failure injection, crash recovery and corruption rejection | Final existing fault suites pass; nine Windows process-recovery cases per accepted Windows CI job reused for byte-identical runtime. No protected native campaign. | GREEN |
| 6. Migration fidelity and historical compatibility | Both sealed historical expected states pass composition; 51 T4 tests rerun; master identities unchanged. | GREEN |
| 7. Concurrency and resource ownership | Concurrent consent and same-ID durable behavior, injected uncertain fixture cleanup RED/GREEN, worker exit 0, six runtime closures per measurement run. | GREEN |
| 8. Performance and resource-bound measurements | Two final declared baselines; existing limits rerun; observed access counters and actual fixture removal checked. No arbitrary timing/memory thresholds. | GREEN |
| 9. Exact-candidate regression and acceptance evidence | Content-addressed verification delta; final 1316/0/1 in 64 files, typecheck/build/worker/toolchain 0; 134 compiled files byte-identical. | GREEN |

Final local Windows Node v24.19.0 candidate run: **1,316 PASS, zero FAIL,
one existing skip, 64 files**. Typecheck, known-advisory toolchain baseline,
build and test-worker exit checks returned zero. Initial affected suites had
230 PASS, zero FAIL and the same skip in nine files; the repaired composition
file has five passing cases. No existing assertion/limit/timeout was weakened.
The existing K12B poisoned-constructor diagnostic remains the sole skip.

The trusted host still supplies application authentication, authorization and
redaction. Caller names, provenance and model output do not establish authority.
T5 verifies enforceable callback/disclosure and durable-state boundaries; it
does not claim sandboxing, encryption or multi-user OS isolation.

## Demonstrated harness defects and repairs

A focused fresh implementation review found three important verification gaps
and no production-runtime defect. All were repaired in one pass:

- The original concurrent case reused the same text and did not independently
  observe allowed-host calls. A temporary injected leak to the already allowed
  host passed the weak harness; distinct historical inputs and captured callback
  histories now reject it at the actual payload assertion.
- The measurement script inferred that a denied host was untouched, although
  exceptions could be caught by the router. An injected descriptor access also
  passed before repair. Observable access counters and the denial reason now
  reject it with actual access count 1 versus required zero.
- A failed test close emptied runtime ownership before detaching fixture roots;
  a later cleanup could remove the uncertain fixture. A behavioral regression
  failed RED with ENOENT, then passed after both registries were detached before
  checked closure. Failed resources/paths remain in adverse evidence and are
  never reconsidered by later cleanup. The fault double owns no native handle;
  this is injected harness evidence, not fabricated native-close evidence.

Both deliberate leak mutants had exit zero before repair, demonstrating false
GREEN, and exit one after repair at the intended assertions. The control runner
then returned zero. These are temporary verification copies, not production
mutations; they were removed before final full-suite discovery. Minor fixes
check actual fixture disappearance, avoid retaining closed facades in a Set,
require the exact conflicting-intent error and unchanged committed tip, and
verify deterministic fallback again after reopen. No review finding is deferred.

Earlier results and failures remain preserved locally: the missing measurement
entry point, pre-review baseline measurements and the PowerShell stderr JSON
collector failure. Raw subprocess capture repaired the collector. The final
injected failure occurs after a real runtime opens, returns the expected child
exit one, and independently records one checked close, zero retained runtimes
and confirmed fixture removal; its behavioral gate returns zero.

## Declared performance/resource baseline

Both final runs use the same 77,801-byte synthetic canonical snapshot with
66 Notes and 17 Diary entries, plus the retained graph. Each has 25 routing
warmups, 500 measured denied-routing calls in five batches, and three fresh
migrate/open/mutate/rotate/reopen samples. Each sample has eight unique
mutations with two concurrent submissions per identity. Original source bytes,
exact retry effects, receipt counts and reopened state are checked.

Median elapsed milliseconds, observational only:

| Workload | Run 1 | Run 2 |
|---|---|---|
| 100-denied-routing-calls | 1.482 | 0.714 |
| migration | 115.276 | 115.585 |
| open-existing | 185.132 | 180.647 |
| 8-mutations-with-concurrent-retries | 6527.467 | 8197.080 |
| rotation | 266.246 | 331.491 |
| reopen-after-rotation | 196.297 | 195.908 |

Each run observes six checked runtime closures, zero retained runtimes and
fixture removal after closure. Raw timing samples, named process-memory samples,
CPU/Node/OS metadata and workload identities are in the structured result.
Host load is not controlled. These are declared baselines, not new timing,
heap, throughput or peak-memory SLAs, and not measurements of native kernel
resource charges. Existing input/output/checkpoint/scratch caps remain enforced
by their passing boundary tests, including the exact 8 MiB checkpoint and
bounded mutation-index cases. No new arbitrary performance threshold is adopted.

## Evidence reuse, limitations and finite next step

[Accepted T4 CI run 50945986050](https://github.com/andyle777/Ether-Memories/actions/runs/50945986050)
passed all four Windows/Ubuntu Node 22/24 jobs: 1,311 PASS, zero FAIL and one
existing skip each. The documentation-only closure successor also passed
[run 50958148132](https://github.com/andyle777/Ether-Memories/actions/runs/50958148132).
Both Windows jobs in those unchanged-runtime checks pass the six existing
recovery and three migration interruption cases plus genuine-proof controls.
That evidence is reused for the byte-identical runtime, not attributed to the
new verification files. New T5 harness evidence is local Windows Node24 only.

All accepted limitations remain: source-built v0.6 fixture provenance and
modeled producer directory barriers; explicit Windows process-recoverable
semantics rather than power-loss durability; no hard preemption claim for
synchronous calls already in flight; one existing diagnostic skip; and the
deferred, disabled, unqualified protected execution profile. Historical adverse
evidence remains genuine and no security denial is overridden.

No retained-scope T5 engineering blocker remains in the observed gates.
The finite next step is the owner's review of this result and progression to
the already defined T6 work: independent release review, exact-candidate
cross-platform verification, packed-consumer validation and release freeze.
The focused T5 harness review is not that T6 release review. T7 remains final
main integration and v0.8 release. Neither trench has been started here.

No merge, package version change, tag, npm publication or GitHub release.
No M8/CP-06 reopening, protected-native campaign, privileges, accounts, ACLs or VM.

**Protected execution DEFERRED / DISABLED / UNQUALIFIED.**
**Production authority DENIED. Activation HOLD.**
