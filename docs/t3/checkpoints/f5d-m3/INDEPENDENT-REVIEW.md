# Independent M3 review -- preserved initial findings and closure

Independent source/static and parent-executed raw-evidence review, not an independent suite rerun or production acceptance. Original initial report and closure snapshots remain private.

# M3 independent review - initial source pass

Date: 2026-12-08. Reviewer: independent bounded source-review agent.
Disposition: PARTIAL - the findings below require resolution and focused concurrency/accounting regressions before an M3 source-complete claim.

## Scope and evidence

Reviewed the owner request attachment, f5d-m3/IMPLEMENTATION-PLAN.md, f5d-m2/M3-INTEGRATION-DEPENDENCIES.md and the adopted finite integration sequence. Reviewed the actual uncommitted M3 accounting/resource source, M2 optional hooks, M3 tests and existing pipe/resource helpers. Baseline was verified as b712ebe556fc6870394fc0790f019f27c818aa91 on dev/v0.8.0-t3-r16c-integration.

Read the existing private 05-repaired-focus.log, which reports 20 groups passed, 0 failed, 147 assertions. This reviewer did not rerun the suite, compile an independent reproduction, execute a native backend, provision anything, modify product source or commit anything. Findings below are source-derived execution schedules, not independently observed runtime failures. Loader, accounting measurement, broad regressions and final checkpoint artifacts were still being implemented when this initial pass was requested and are not covered by a completion judgment.

The symbolic backend creates integer handles only; actual disposable M2 core I/O remains separate. Original controller/reference checks, production denial, unknown creation retention, pending endpoint distinctions, no-frame gating and failed-close retention are visible in the inspected source. These are offline model properties, not Windows process/token/Job containment or actual production reconciliation evidence.

## M3-IR-01 - P1 - Reserve reconciliation intent before releasing the controller gate

Location: scripts/t3-phase-a/PhaseA.M3.ResourceComposition.cs:100-103, especially line 101; corresponding model cleanup at lines 70-78 and worker entry at PhaseA.M2.FixedWorker.cs:87-88.

ReconcileM3Offline checks that the invocation is not RUNNING and captures ran under gate, but releases gate before waiting or closing the resource model. It does not reserve a closing phase or otherwise prevent RunM2Offline from changing RECEIVING to RUNNING in that gap. Consequently a stale ran=false reconcile skips the original worker join and can execute ReconcileModel while the original worker is running.

Source reproduction schedule:

1. With an attached, RECEIVING invocation, thread A enters ReconcileM3Offline, observes ran=false at line 101, releases gate, and is descheduled before line 102.
2. Thread B calls RunM2Offline. It changes the M2 phase to RUNNING, starts the original retained worker, and lets Prepare finish through symbolic resume. Pause the worker immediately after Prepare or during core.Execute.
3. Resume thread A. Its stale ran=false skips WaitForFixedProcessWorker. ReconcileModel sees returned=false, so the pending-endpoint check at line 75 is skipped. It terminates the symbolic child, disposes pipes and sets cleanupComplete=true at line 78.
4. ReconcileM2Offline then correctly refuses the RUNNING invocation, but the earlier resource closure is not undone. The original worker can execute/finish the real disposable M2 operation, since its post-Prepare check only validates the M1/M2 deadline and terminal state. ActualReturn can also repopulate completion observations after model reconciliation.

Impact: resources can be labeled reconciled and closed before/during the original operation, violating the M3 ownership/lifecycle composition even though M1/M2 ownership itself is not prematurely released. Offline publication can subsequently observe a returned operation on a resource model already marked reconciled. No production/native exploit is claimed.

Required repair: atomically establish original-owner reconciliation/closing intent under gate before releasing it for waits and model close; make worker start/attachment honor that intent. Restore a conservative retained state when reconciliation cannot finish. Add a deterministic two-thread regression covering the exact pre-run reconcile versus start schedule, not only cleanup attempted after RUNNING is already visible.

## M3-IR-02 - P2 - Finalize M3 accounting when permitted direct M2 cleanup completes

Location: scripts/t3-phase-a/PhaseA.M3.ResourceComposition.cs:99-103; PhaseA.M3.OfflineAccounting.cs:42; PhaseA.M2.TypedTransport.cs:87-92.

ReconcileModel sets cleanupComplete=true before the remaining M2 wait/fixture cleanup. Line 103 can subsequently return false because the budget expires (left<1) or because M2 cleanup is incomplete. Once cleanupComplete is true, BeforeM2CleanupForComposition allows direct ReconcileM2Offline calls. A later successful direct M2 reconciliation releases the invocation and restores its prior owner without calling composition.Complete or ticket.MarkResourcesComplete. ReconcileM3Offline then rejects the RELEASED invocation at line 101, so the original M3 caller cannot repair the accounting either.

Source reproduction path: let the first M3 reconciliation finish model cleanup but exhaust its budget before M2 completion; call the already-exposed original-owner ReconcileM2Offline with a fresh cleanup budget; then call ReconcileM3Offline and inspect M3 phase and accounting snapshot. The second call can release M2, while the third returns false and Active remains charged despite actual resource completion. Required retained byte evidence should remain charged; only the active resource count and completion phase are wrong.

Impact: a supported M2 bypass path leaves M3 permanently in MODEL_RESOURCES_RECONCILED_M2_PENDING and leaks the active-count slot. Repeated mixed-route cleanup across the shared experiment scope can produce false 32-active backpressure and untruthful lifecycle reporting.

Required repair: bind M3 completion to successful original M2 cleanup or allow original M3 finalization of an already-released invocation when the original model reconciliation is confirmed. Keep evidence bytes retained and completion idempotent. Add a regression for partial M3 reconciliation followed by direct M2 completion and final M3 readback.

## M3-IR-03 - P2 - Dispose completed synchronization handles without discarding evidence

Location: scripts/t3-phase-a/PhaseA.M3.ResourceComposition.cs:39,43,78-80.

Every attached M3Composition creates two ManualResetEvent objects. Neither successful model cleanup nor Complete disposes either event. The controller retains the composition in m3Resources, and the retained evidence/accounting graph also outlives successful cleanup, so these event SafeWaitHandles remain rooted rather than becoming eligible for finalizer cleanup. Even fully successful offline runs therefore retain two real synchronization handles each, beyond the intentionally retained receipt evidence.

Reproduction by inspection: run the normal successful path and retain the original controller as intended for evidence. PreparationEntered and preparationRelease remain undisposed. This source observation was not verified by an independent process handle-count run.

Impact: helper resource ownership is incomplete and successful cleanup accumulates native synchronization handles in longer-lived experiment scopes. This is distinct from the symbolic process/Job/endpoints and is not a privileged/native-backend activation claim.

Required repair: after original worker completion and successful cleanup, dispose both events exactly once while retaining immutable evidence and receipt accounting. Keep them alive while preparation or pending original work can still use them.

## Evidence/reporting observations

AttachM3Offline registers the composition under gate at line 90, then performs receipt/accounting adoption outside gate at line 91. Concurrent RunM2Offline can discover an attachment whose ready flag is still false and terminally fail preparation before attachment returns. Treat attach-in-progress explicitly when addressing M3-IR-01; no independent false-success claim is made for this race alone.

M3ResourceSnapshot.ToString currently omits the modeled exit code and Job-empty observation. AdverseExit/NonemptyJob fixture names identify the injected case, but durable resource-state.txt content should record the actual modeled adverse observation if the final report relies on those artifacts for retained adverse facts. The actual M2 observation itself remains retained separately and is explicitly untrusted/offline.

Successful accounting arithmetic reserves a 2 MiB original pair, adds a 2 MiB defensive-copy allowance before cloning, and reconciles to twice the retained encoding size. The parse allowance is logical canonical-byte allocation accounting, not a managed heap/GC claim. Existing pre-attachment parser/data allocations are outside that experiment scope as disclosed by the plan. Full resource accounting measurements were outside this initial pass.

## Reviewed source hashes

SHA-256 of the exact initial reviewed files:

- PhaseA.M3.ResourceComposition.cs: 28A3B7F040544B53FF3105D192697320BBEBD0B9C94FA8084F19B57E3B39E2F8
- PhaseA.M3.OfflineAccounting.cs: 5800224A72A9B4E3410259719C067EC6FD05D01CFF665A45BBB4993A6268E5FA
- PhaseA.M2.FixedWorker.cs: E644C4A66F40777CE6871B3B6618DF4C3018AD280572036CA958758D51CA746C
- PhaseA.M2.TypedTransport.cs: EA9D469A71A4083DE56EA144F547FBAC92E326CE8CBB501A2C1837F1976270A4
- PhaseA.M3.Tests.cs: A00544774B8336B2D239E3144E185638BD43B21F6F72D2BDC47DE92822309553
- PhaseA.M3.Tests.ps1: 9F7857A7167F2517D9620B40F1DFC5DDF8E874A7CA88AF833FD65AF338C94D11

This is the preserved initial review snapshot. Any repair review should be a separate addendum or new file and must not silently replace these findings or hashes.

WA/IA/PS remain PENDING; production authority NOT_PROVISIONED; authentic receipt producers and production context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED. No final M3 verified disposition is issued by this initial review.

---

# M3 independent review - closure addendum

Date: 2026-12-08. This is a separate bounded repair review. The initial INDEPENDENT-REVIEW.md remains unchanged: 10017 bytes; SHA-256 435D4383ED52FA341BAE1759ADE88C5C786D4593AD586C4FE4E46F7C26C8FCD1.

Disposition: M3-IR-01, M3-IR-02 and M3-IR-03 are CLOSED in the inspected repaired source. No additional concrete source blocker was found within this bounded concurrency, ownership, cancellation, retention and accounting review. This is not a final milestone, native, production or CI completion assertion.

## Review method and retained evidence

Read the repaired actual product source and hooks, new focused tests, copied-source race harness, strict M3 loader and loader tests, existing RED/GREEN logs, final focused log and resource measurements. This reviewer made no product edits, reran no suite, compiled no reproduction, performed no native activation or provisioning, and created no commit. Runtime results below are independently inspected owner-run evidence, not independently executed tests.

Inspected preserved failures:

- 07-race-red.log: original core invocation remained active while M3 model cleanup marked resources reconciled.
- 08-direct-cleanup-red.log: direct successful M2 cleanup stranded M3 active accounting.
- 09-signals-red.log: completed owner retained the helper event handle.
- 10-race-green.log: first repaired-source run still failed because the harness retained the real disposable core lock after the fixed worker had correctly refused start. The revised harness releases that lock when OperationCalls remains zero; it retains the lock when an original operation did start. This preserves the original adverse schedule while allowing the repaired no-start outcome to complete.

Inspected repaired results:

- 14-race-final-green.log: PASS M3 reconciliation/start atomic ownership. race-green-02/RACE-RESULT.json records the exact product-source and scheduling-copy hashes and explicitly labels copied-source deterministic scheduling with actual disposable M2 I/O, not native evidence.
- 15-direct-final-green.log: PASS direct-cleanup regression.
- 16-signals-final-green.log: PASS helper-signal disposal regression.
- 20-final-focus.log: M3_GROUPS_PASSED=22 FAILED=0 ASSERTIONS=158.
- 13-loader-repaired.log: all nine strict M3/canonical same-assembly typeset cases passed, including partial-core rejection. Earlier loader failure remains preserved separately.

## M3-IR-01 closure - original-owner reconciliation intent is atomic with start

Repaired source: PhaseA.M3.ResourceComposition.cs:42-48,90,101,106-111; PhaseA.M2.TypedTransport.cs:57-63.

ReconcileM3Offline now adds m3Closing and calls BeginReconcile with the original controller gate held, before any worker wait or model cleanup. RunM2Offline checks the optional before-run hook under the same gate before completing the request decoder or changing phase to RUNNING. If start wins, reconciliation observes RUNNING and refuses; if reconciliation wins, CanStart becomes permanently false through cleanupAttempted. Removing the temporary m3Closing membership does not restore execution eligibility after an incomplete cleanup attempt. The stale ran=false schedule from the initial report can no longer start the original worker.

attachmentComplete is published only after accounting adoption returns or fails. Before-run refuses an incomplete attachment without consuming EOF or transitioning the original invocation; reconciliation also refuses attachment-in-progress. This addresses the related attachment race noted in the initial report.

Actual waits remain outside the controller gate. The composition synchronization gate is not held across the paused preparation wait. Unknown creation, unconfirmed termination and incomplete endpoints remain unresolved; cleanup intent does not manufacture their completion.

## M3-IR-02 closure - direct original M2 cleanup finalizes M3 accounting

Repaired source: PhaseA.M2.TypedTransport.cs:90-96; PhaseA.M3.ResourceComposition.cs:83,105,107-110; PhaseA.M3.OfflineAccounting.cs:42.

A new after-M2-cleanup hook runs after actual successful M2 release, outside the controller gate. It finds the original attached composition and calls idempotent Complete. Thus the supported route of model cleanup succeeding, M2 fixture cleanup failing, then direct original-owner M2 cleanup succeeding now finalizes M3 accounting as well. MarkResourcesComplete remains idempotent, decrements the active count, and retains encoded evidence/copy charges as intended. ReconcileM3Offline returns true for an already-finalized original composition instead of becoming permanently unfinishable after M2 release.

DirectCleanupCase exercises a concrete disposable fixture obstacle rather than depending only on a near-zero cleanup timing window. The inspected RED reproduces the initial accounting defect; the GREEN and final focused suite demonstrate the repaired original-observation retention and zero active count.

## M3-IR-03 closure - successful original cleanup disposes both helper events

Repaired source: PhaseA.M3.ResourceComposition.cs:83,105.

Complete now disposes PreparationEntered and preparationRelease once, then finalizes the retained accounting and phase. It is reached after the original M2 worker has completed and actual M2 cleanup succeeded, including the direct-M2 route. Repeated completion returns without disposing again. Retained evidence no longer keeps these completed helper handles open. Pending work and unresolved cleanup retain the events until successful original-owner completion.

ManagedSignalsCase checks disposal by attempting WaitOne after successful reconciliation and requiring ObjectDisposedException. Source review confirms both event fields, although the assertion directly probes PreparationEntered only. ManagedSignalsClosed in the final snapshot records successful finalization.

## Retained adverse observations and resource accounting

The durable snapshot now includes modeled exit code, Job-empty state, actor/Job ownership and managed-signal closure. Inspected focused-final-02/AdverseExit-after/resource-state.txt preserves MODELED_EXIT_CODE=17 alongside the unchanged actual M2 ALLOWED observation and MAPPED_UNTRUSTED classification after cleanup. NonemptyJob-before records MODELED_JOB_EMPTY=False, held actor/Job ownership and RESOURCE_MODEL_RECONCILED=False. These remain simulated resource observations with actual disposable M2 operation evidence; neither is authenticated production provenance.

The inspected resource observation reports a 973883-byte first canonical receipt pair, charged at 1947766 bytes for original canonical storage plus M3 copies; seven fully adopted large pairs before conservative 16 MiB backpressure; 15731514 charged bytes including the unresolved eighth reservation; and approximately 20.6 MB allocated per parse. Observed process peak working set was 108670976 bytes. These values support the stated distinction between encoded accounting and managed/process memory. The counter does not represent a heap bound, installation-wide authority or PS approval. Original pre-attachment parsed data, parsed trees, strings and GC behavior remain outside the encoded charge model.

One parse lease and one exported copy per receipt remain explicitly bounded, the existing32/128/128 coordinator is unchanged, and required unresolved evidence is not evicted. The production memory/concurrency/retention/recovery/timing decision remains PENDING_PS.

## Broader verification status at this addendum

The inspected 21-applicable-regressions.log currently contains M2-in-M3 EXIT=1 and APPLICABLE_REGRESSIONS_FAILED. The exact private wrapper failure was traced to M2-in-M3.ps1 comparing [M2Tests]::Run() with zero even though PhaseA.M2.Tests.cs:92 declares Run as void. Its implementation throws on failed tests itself; the log reports 25 groups passed, 0 failed and 487 assertions before the wrapper rejects its null return. This is a concrete verification-harness defect, not evidence of a product test failure. The owner was sent the exact correction: invoke the void method directly, as the standalone wrapper does, preserve the failed evidence, and rerun the corrected combined case. Until corrected evidence is read back, this addendum does not classify the full16-group campaign as passing.

Final exact-file inventory, remaining M4 dependency artifact, report/manifest, preservation verification, commit/push remote readback and standard CI remain the implementation owner's checkpoint work. Closure of the three review findings does not substitute for those steps.

## Exact repaired source hashes inspected

SHA-256:

- PhaseA.M3.ResourceComposition.cs: 9127A8120464595DCBBB559BB2BA7A084C6BCC2130A4B0735DCB2A9B2387DA4F
- PhaseA.M3.OfflineAccounting.cs: 5800224A72A9B4E3410259719C067EC6FD05D01CFF665A45BBB4993A6268E5FA
- PhaseA.M2.FixedWorker.cs: E644C4A66F40777CE6871B3B6618DF4C3018AD280572036CA958758D51CA746C
- PhaseA.M2.TypedTransport.cs: A89509E82B1471C39CF70C5AA56DF1E0E6981FC0172A5A907D2628EBD21327E2
- PhaseA.M3.Tests.cs: 53EC6E85B63115E1D46F7F31409F28259F696D196AC86383A717EB0FF88D72B7
- PhaseA.M3.Tests.ps1: 9F7857A7167F2517D9620B40F1DFC5DDF8E874A7CA88AF833FD65AF338C94D11
- PhaseA.M3.OfflineLoader.ps1: 120D65C0BA5F36CC1249F69E8FB51986D9D75B1BFD61DF26572475BA4CA9375A
- PhaseA.M3.Race.Tests.ps1: 44A9908573F9C68DC15304BA1BFDDB35CEAED42300BA0865498B31DD35A4CEC6
- PhaseA.M3.Loader.Tests.ps1: 44C3543DD53635384EEC4E0878F71EAFD29FD5AD85399BC0C7F17DAC963C17B0

All source and evidence classification boundaries from the owner request remain. WA/IA/PS PENDING; production authority NOT_PROVISIONED; authentic producers/context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED. The separate FIX006 reference and original RED evidence were not changed by this review.

# M3 independent final source review

Date: 2026-12-08.
Disposition: PASS for this bounded offline source review. No remaining concrete source blocker was found. The original M3-IR-01, M3-IR-02 and M3-IR-03 remain CLOSED. This is source review, not a claim of native containment, production reconciliation, release approval or completed remote/CI publication.

## Preserved prior review snapshots

The initial review and closure addendum were not changed:

- INDEPENDENT-REVIEW.md: 10017 bytes; SHA-256 435D4383ED52FA341BAE1759ADE88C5C786D4593AD586C4FE4E46F7C26C8FCD1.
- INDEPENDENT-REVIEW-CLOSURE.md: 9920 bytes; SHA-256 3C92335996FFCCDD46A9B544F3551BB3605F921F532D29F76500783F7A36D8C6.

Review work remained read-only except for private review artifacts. No product edit, independent suite rerun, independent compilation, native activation, provisioning, commit or permission change was performed by this reviewer. The logs below are inspected owner-run evidence.

## Cleanup-budget correction

Inspected narrow source delta: PhaseA.M3.ResourceComposition.cs:15-16,42-43,85,107-112; regression at PhaseA.M3.Tests.cs:63.

22-cleanup-budget-red.log preserves the concrete prior failure: ReconcileM3Offline returned true after its30ms cleanup budget while the disposable fixture's actual cleanup was held by the test-owned core gate for60ms. The repaired line111 checks the elapsed cleanup budget after successful M2 cleanup as well as at prior model/remaining-budget failure boundaries. Late actual completion now returns false for that call and records CleanupBudgetExpired. NoteCleanupExpiry distinguishes RECONCILED_AFTER_CLEANUP_BUDGET from unresolved expiry, without altering the original actual M2 observation.

Inspected focused-publication/cleanup-budget-late-facts/resource-state.txt records RECONCILED_AFTER_CLEANUP_BUDGET, CLEANUP_BUDGET_EXPIRED=True, actual resource-model completion and closed managed signals, alongside actual M2 ALLOWED and MAPPED_UNTRUSTED. This records both the late completion and the failed timing outcome; neither fact substitutes for the other.

The real disposable M2 fixture cleanup is synchronous and may remain blocked until the actual cleanup call returns. This correction rejects late success; it does not establish bounded real-time cleanup return or independent process termination. Those limitations remain explicit and do not become native evidence.

## Additional worker-wait expiry observation and repair

This review found one additional reporting gap at line110: the existing original-worker wait could exhaust the cleanup budget and correctly return false without setting the new sticky expiry fact. The owner preserved its concrete RED in29-worker-wait-expiry-red.log: expired worker wait did not retain cleanup expiry.

The inspected final source now calls NoteCleanupExpiry when that wait fails and the elapsed cleanup budget is exhausted. The regression assertion is integrated into Interrupted(true) at PhaseA.M3.Tests.cs:53, with ExpiredWaitCase exposed for a focused run at line62. This reporting gap is CLOSED by source inspection. Unknown/pending work still does not reconcile, and the original worker must finish before model/M2 ownership release.

At this review snapshot,30-final-compile-parse.log verifies exact current product compilation and loader/parse compatibility. The latest complete full M3 log inspected is28-publication-focus.log, which predates only this final wait-reporting branch/assertion update. No claim is made here that the new wait-expiry assertion has already run GREEN; final implementation verification must read back that targeted/full result before making an exact final-source suite claim.

## Ownership, concurrency and accounting readback

The gate-held original-owner closing intent and before-run hook remain intact. Start and reconciliation cannot both win a stale RECEIVING observation; attachment-in-progress remains ineligible. Irreversible cleanupAttempted prevents later start after a failed cleanup attempt. Original worker waits and final M3 bookkeeping remain outside the controller gate.

The after-successful-M2 cleanup hook still finalizes M3 for either the M3 route or the permitted original M2 route. Completion disposes both helper events once and idempotently decrements active accounting while retaining required receipt bytes. Copied/foreign controller or invocation objects do not gain cleanup authority.

The new SharedOwners test uses two real original disposable contexts against one accounting/parse scope. It checks shared active/seen accounting, single-parse contention, original-owner isolation, independent actual operations and no retained-byte eviction when either original owner completes. The existing accounting implementation and cap constants are unchanged from the prior reviewed source. Required failed/uncertain reservations remain conservatively charged; encoded limits are not heap limits or production configuration approval.

The backend remains sealed and symbolic, using the existing reviewed signatures and pipe helper with integer handles. It never instantiates the native backend, authentic receipt producer or production context issuer. Actual M2 operation observations remain separate, original-reference-bound disposable evidence.

## Inspected verification evidence

- 28-publication-focus.log:24 groups passed,0 failed,177 assertions, including late cleanup facts and shared original-owner accounting. This complete log precedes the final worker-wait reporting-only update described above.
- 30-final-compile-parse.log: exact20-product standalone compilation; zero public M3 exports; strict M3/M2/canonical loader;179 PowerShell files parsed. This checks the final product source hashes below.
- 23-M2-in-M3-corrected.log:25 groups passed,0 failed,487 assertions. The earlier private void-return wrapper failure remains preserved. PhaseA.M2.Tests.Run is void and already throws on failed tests; the corrected wrapper invokes it directly.
- COMPONENT-REGRESSION-RESULTS.json:16 entries, all exitCode0, all referenced log files present. Its initial index remains preserved as COMPONENT-REGRESSION-RESULTS.initial.json, including the original wrapper failure.
- PROJECT-RESULTS.json: typecheck, build and test exitCode0. Project test log:61 test files passed;1260 tests passed and1 skipped.
- Earlier deterministic race, direct-cleanup, helper-signal and strict nine-case loader evidence remain preserved as listed in INDEPENDENT-REVIEW-CLOSURE.md.

Full component/project results are inspected evidence, not independent reruns, and do not widen the classification to native or production proof. Final report/manifest, artifact review, remote exact-tree/reference readback and standard CI remain the implementation owner's separate checkpoint work.

## Exact nine source/test files inspected

These are the two changed M2 hook files plus seven new M3 files. SHA-256 of exact current filesystem bytes:

- PhaseA.M2.FixedWorker.cs: E644C4A66F40777CE6871B3B6618DF4C3018AD280572036CA958758D51CA746C
- PhaseA.M2.TypedTransport.cs: A89509E82B1471C39CF70C5AA56DF1E0E6981FC0172A5A907D2628EBD21327E2
- PhaseA.M3.OfflineAccounting.cs: 5800224A72A9B4E3410259719C067EC6FD05D01CFF665A45BBB4993A6268E5FA
- PhaseA.M3.ResourceComposition.cs: 65E7E23B156B9B7976F302F88949E23EC933E2E04536152CBABCE3D5222CEB39
- PhaseA.M3.Tests.cs: D80A0692DA3853DB78FE21DC9346D53C07E7EB0E51CCE17DF6D67F5E7EF96D63
- PhaseA.M3.Tests.ps1: 9F7857A7167F2517D9620B40F1DFC5DDF8E874A7CA88AF833FD65AF338C94D11
- PhaseA.M3.OfflineLoader.ps1: 120D65C0BA5F36CC1249F69E8FB51986D9D75B1BFD61DF26572475BA4CA9375A
- PhaseA.M3.Race.Tests.ps1: 44A9908573F9C68DC15304BA1BFDDB35CEAED42300BA0865498B31DD35A4CEC6
- PhaseA.M3.Loader.Tests.ps1: 44C3543DD53635384EEC4E0878F71EAFD29FD5AD85399BC0C7F17DAC963C17B0

WA/IA/PS remain PENDING; production authority NOT_PROVISIONED; authentic receipt producers and production context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED. No change to the separate FIX006 reference or original historical RED evidence is implied by this source review.

## Final artifact review

# M3 independent final artifact review

Date: 2026-12-08.
Disposition: PASS for the bounded offline M3 source/artifact checkpoint. No blocking artifact finding remains. This review does not claim remote publication, standard CI, native validation, production reconciliation, T3 acceptance or release approval.

## Reviewed snapshot and independent artifact checks

Reviewed docs/t3/checkpoints/f5d-m3 and the nine-path source/test lineage patch against the frozen source and baseline b712ebe556fc6870394fc0790f019f27c818aa91. Reviewed the report, ownership/evidence boundaries, strict-loader compatibility, resource observations, exact adopted requirement mapping, M4 dependencies, verification results, exit criteria, preservation records and public historical review excerpts.

Independent read-only byte/hash/schema checks and a private isolated patch replay completed successfully. INDEPENDENT-ARTIFACT-CHECK-RESULT.json records:

- 27 changed paths:25 additions and two original M2 extensions; inventory matches the actual Git diff.
- 26 manifest records, each exact path/size/SHA-256 matching current bytes; only the manifest itself is excluded to avoid self-reference.
- Reviewed manifest SHA-256: B233B6381234F32A16A3930A483CFB27DD767EFD3439E951524709659F8095BE.
- Nine lineage patch paths, restricted to the two M2 extensions and seven new M3 source/test files. Seeded the two M2 files from the exact baseline into a new private scratch repository, checked/applied the patch with core.autocrlf=false, and compared all nine replayed files byte-for-byte with frozen source. No product files were changed.
- 647 original baseline files read through Git object storage:645 remain byte-identical; only the two inventoried M2 files differ.
- 20 unchanged local source/dependency references and four separate FIX006 revision references match the recorded hashes.
- 26 historical runtime pins independently rehashed at the separate historical-runtime base; exact sizes and hashes match. These pins are not located under the integration source root.
- 49 adopted requirement/dependency rows match exact adopted wording and gate IDs in the unchanged R13 map.10 scoped exit-criteria rows are present.
- No raw user-directory path or sampled current fixture identifier was found in the public artifact text. Raw fixture/claim/config records and replay scratch remain private.

The first private replay-check attempts exposed only reviewer harness setup issues: applying inside an enclosing repository skipped paths, and global autocrlf then produced CRLF replay bytes. The completed isolated-repository replay with explicit autocrlf=false matches all nine exact files. These were not product/patch defects and required no product edit.

## Exact final-source evidence readback

The prior final source review recorded the last worker-wait reporting assertion as not yet executed. That pending verification is now closed by reading31-final-focus.log:24 groups passed,0 failed,178 assertions. The nine product/test hashes are unchanged from INDEPENDENT-FINAL-SOURCE-REVIEW.md.

32-final-race.log reports PASS for reconciliation/start atomic ownership. race-final-freeze/RACE-RESULT.json names the same exact resource source hash65E7E23B156B9B7976F302F88949E23EC933E2E04536152CBABCE3D5222CEB39 and records the distinct scheduling-copy hash. It remains explicitly copied-source deterministic scheduling with actual disposable M2 I/O, not a native process test.

The corrected combined M2 wrapper evidence23 reports25 groups/487 assertions with no failure. The current component index has16 passing entries with all referenced logs present; its initial failed wrapper index/log remain preserved. Exact compile/strict-loader/179-file PowerShell parsing and local project checks remain correctly reported. Project evidence records61 test files passed,1260 tests passed and one skipped,485.90s. This reviewer inspected those executor results and did not rerun source suites or project tests.

## Claim and scope assessment

The implementation report's M3_FACTORY_RESOURCE_COMPOSITION_VERIFIED_OFFLINE disposition is consistent with the bounded owner-authorized offline scope and the inspected source/evidence. The original controller/request/reservation/consumed-attempt and M2 original worker/observation associations remain explicit. The symbolic backend never becomes an authentic acquisition/authority/context issuer.

Cancellation/termination requests are distinguished from confirmed completion, and partial/unknown resources retain ownership. The report distinguishes failed cleanup timing from later actual cleanup facts and accurately discloses that ordinary synchronous fixture cleanup may pend. It makes no bounded real-time native cleanup-return guarantee. Actual disposable M2 observations and managed thread/event cleanup remain separate from symbolic process/token/Job/endpoint facts.

Resource observations preserve the distinction between973883 encoded bytes,1947766 charged canonical bytes, approximately20.6MB parser allocations and108670976-byte observed process peak working set. Seven adopted pairs and the conservative eighth reservation are accurately described.1MiB/16MiB/2MiB, one parse, defensive copies and32/128/128 remain offline engineering candidates, with production memory/headroom/concurrency/retention/recovery/timing PENDING_PS. No encoded-capacity-equals-heap-bound claim was found.

Remaining M4 work follows the unchanged finite roadmap: bounded authentic fixture consumer/attachment and original-operation association need separate authorization and genuine inputs. M5 F01/F02 and relied-upon M7 F03/F04/D05 remain separately authorized FIX006 dependencies. No substitute producer, FIX006 port/merge, M4-M8 implementation or authority/provisioning/native activation is implied. Every exit row is scoped offline and explicitly declines full adopted native/security requirement closure.

The public independent review intentionally preserves historical initial findings, closure and final source snapshots, including their then-pending verification statements. This artifact review supplies the current31/32 readback without rewriting that history. The three private originals were rehashed unchanged:

- Initial:435D4383ED52FA341BAE1759ADE88C5C786D4593AD586C4FE4E46F7C26C8FCD1.
- Closure:3C92335996FFCCDD46A9B544F3551BB3605F921F532D29F76500783F7A36D8C6.
- Final source:BF3731DE7E7C7AAC49993FC89415F977526F23B37F779033031A7C7EBDD1CF72.

## Publication and preservation limits

The report and verification JSON explicitly leave exact remote identity and the four standard CI jobs PENDING_POST_PUSH. No premature CI, remote identity or release success claim was found. The reviewed manifest hash above identifies this pre-publication artifact snapshot; adding this review to the public review document requires the expected manifest refresh and exact final-byte readback. Such a refresh must not change the frozen nine source/test files.

Runtime pins were independently verified in this pass. R9 archive rehash, broader private fixture/archive closure and remote/reference/CI checks remain separately recorded delivery work; this reviewer does not replace that evidence with source checks. Original RED and FIX006 classifications are preserved, rather than rerun or relabeled as production success.

WA/IA/PS remain PENDING; production authority NOT_PROVISIONED; authentic receipt producers/context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED.
