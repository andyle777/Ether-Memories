# Owner decision ballot -- T3-PROSPECTIVE-ACCEPTANCE-v1.0

Status: PENDING_OWNER_ADOPTION. Every selection and approval reference is NOT_SELECTED / NOT_PROVIDED. Recommendations are the preparer's proposals, not owner decisions.

Original D01-D07 identifiers and exact parent questions are preserved, including D03a/D03b. Children permit the individual decisions required by R12. Historical evidence is reused from R11; no historical search is repeated.

## How to record an actual decision

Identify this exact version and the SHA-256 identities in ADOPTION-ARTIFACTS.json. Record a choice for all 16 entries, including each child. A parent choice does not silently select its children. If any selected alternative changes the recommended contract, regenerate the affected artifacts and approve their new exact hashes before adoption. Until then this version remains a draft.

Requirements approval does not grant WA worker approval, IA provisioning authority, PS configuration/binding authorization, NV execution authority, FA final acceptance or RA release authority. Unavailable production values/approvals remain NOT_PROVISIONED.

Owner identity/reference: NOT_PROVIDED. Exact artifact-set approval: NOT_PROVIDED. Adoption date: NOT_PROVIDED.

## D01

**Exact question:** Can the original matrix and adoption record be supplied/authenticated?

**Supporting evidence:** R11-U01; historical addendum at commit 8c1b57159c22641de916a9407f251ef281cfc4d9 explicitly says unrecovered; R11 bounded recovery report

**Alternatives:**

- A. Review and adopt a prospective v1.0 only after resolving this ballot, with exact artifact hashes; historical closure stays NOT_ESTABLISHED.
- B. Supply new authenticated original records and reconcile them before deciding prospective adoption.
- C. Defer adoption and retain all final acceptance holds.

**Recommended resolution (not selected):** A: use the prospective route; do not repeat the completed search without new records. Adoption is a new authority event, not recovery of original authority.

**FIX_005 impact:** Keeps verified R8/R9 source intact; supplies a prospective final gate map only if explicitly adopted.

**FIX_006 impact:** Defines which evidence/adjudication outcomes are required; authorizes no FIX_006 changes.

**Compatibility:** Preserve authenticated applicable history if later recovered; disclose any changed scope instead of retroactive waiver.

**Additional verification:** Verify the seven adoption-artifact hashes, every decision selection and exact 69-row identity/provenance continuity.

**If deferred:** Final mandatory scope remains unresolved and final T3 acceptance stays HOLD.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D02

**Exact question:** Was legacy 500 ms compliance mandatory in original T3?

**Supporting evidence:** R11-U02; original watchdog test line17; R4 record sources/attachments/80650b68-8645-4a6e-aff6-e252c6a0038b.txt:107-119; R10 scoped owner decision

**Alternatives:**

- A. Keep historical mandatory status INSUFFICIENT_EVIDENCE; prospectively exclude the synchronous compatibility API from independent-watchdog guarantees while preserving its RED test.
- B. Require legacy 500 ms compliance as an additional prospective gate; authorize no repair until a separate scope is approved.
- C. Defer prospective scope and keep final acceptance blocked.

**Recommended resolution (not selected):** A: preserve COMPATIBILITY_ONLY_NON_WATCHDOG within R8 release scope; enforce fixed-process selection and no fallback. Any future authenticated contrary requirement needs explicit reconciliation.

**FIX_005 impact:** No verified source reopening; original 500 ms assertion remains RED, not a passing or deleted gate.

**FIX_006 impact:** No relaxation of evidence origin, atomic publication or cleanup requirements.

**Compatibility:** Existing synchronous API/runtime label stays unchanged; no promise of concurrent foreign-runspace callbacks or independent timing.

**Additional verification:** Reuse exact R9/R10 guard evidence; future deployed caller must prove no missing/invalid mode or legacy-session substitution can select compatibility execution.

**If deferred:** The original historical mandate cannot be certified either present or absent; final scope remains unresolved.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D03a

**Exact question:** Were unauthorized delete and rename mandatory?

**Supporting evidence:** R11-U03; PROPOSED-ACCEPTANCE-ADDENDUM.md:1-16 explicitly denies original inclusion/exclusion and remains unadopted

**Alternatives:**

- A. Resolve D03a.DELETE and D03a.RENAME individually for prospective scope; retain original mandatory status unknown.
- B. Exclude both prospectively with explicit limitation and compatibility review; do not claim historical exemption.
- C. Defer both and block claims covering these operations.

**Recommended resolution (not selected):** A: use the individual children; recommendation is to include each on authorized synthetic fixtures, pending explicit adoption.

**FIX_005 impact:** Adds no watchdog implementation; process/claim/cleanup guarantees must cover any later authorized test invocation.

**FIX_006 impact:** Requires sufficient operation-specific evidence if included; original-actor requirements are determined by D03b.

**Compatibility:** Existing final.v1 has exactly 30 policy cases: do not append new cases/fields silently. Keep adopted supplemental evidence in a reviewed annex; any machine-policy extension needs separate compatible design review.

**Additional verification:** Separate preconditions, operation outcomes and before/after identity/content/security evidence for both cases, only after NV authorization.

**If deferred:** No acceptance claim can include delete or rename without adopted scope and evidence.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D03a.DELETE (child of D03a)

**Exact question:** Should unauthorized delete be mandatory in prospective v1.0?

**Supporting evidence:** R11-U03 and proposed addendum:7-14

**Alternatives:**

- A. Include a separate unauthorized delete case on the approved synthetic protected entry.
- B. Explicitly exclude delete from v1.0 claims and retain the limitation.
- C. Defer delete scope and keep that coverage unverified.

**Recommended resolution (not selected):** A: require verified original source existence/identity, an identity-bound delete attempt, the expected access-denied outcome, and independently unchanged protected inventory. Missing source, wrong target or setup error is not denial PASS.

**FIX_005 impact:** Future fixed-process attempts remain bound by existing deadlines and consumed claims; no test is executed here.

**FIX_006 impact:** Needs trusted operation binding and retained observations; no new authority from a child flag or plain hash.

**Compatibility:** No change to released delete APIs or persistence removal format; inclusion is a test/acceptance scope proposal.

**Additional verification:** Authorized and permissive controls, denied delete, before/after identity and security inventory, cleanup and failure/restart retention.

**If deferred:** Delete remains outside any affirmative acceptance claim until scope and evidence are complete.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D03a.RENAME (child of D03a)

**Exact question:** Should unauthorized rename be mandatory in prospective v1.0?

**Supporting evidence:** R11-U03 and proposed addendum:7-14

**Alternatives:**

- A. Include a separate unauthorized rename case on the approved synthetic protected entry.
- B. Explicitly exclude rename from v1.0 claims and retain the limitation.
- C. Defer rename scope and keep that coverage unverified.

**Recommended resolution (not selected):** A: verify source identity/existence and absent destination before the original identity-bound rename attempt; require expected access denial and unchanged source/destination/inventory. Wrong paths or absent prerequisites cannot pass.

**FIX_005 impact:** Retain existing timeout, resource ownership and replay rules for any later authorized attempt.

**FIX_006 impact:** Needs source/destination identity continuity and trustworthy original-operation evidence.

**Compatibility:** No general race-free filesystem guarantee or changes to released rename semantics are inferred.

**Additional verification:** Authorized/permissive controls, denied rename, source/destination identity continuity, inventory and cleanup; only on separately authorized fixtures.

**If deferred:** Rename remains unverified and cannot be included in affirmative v1.0 coverage.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D03b

**Exact question:** Must evidence prove the actor's original operation, or is a separate manager probe sufficient for a particular control?

**Supporting evidence:** R11-U04; master handoff:310-320; frozen EVIDENCE-MAP:34-36 and94-118 distinguish actor operation and separate witness

**Alternatives:**

- A. Require correlated original-operation evidence for claims about the actor; use a separate probe only for the narrower probe/effective-access claim.
- B. Accept a separate manager probe as sufficient for specifically enumerated controls, with an explicit reduction of the asserted actor-operation claim.
- C. Defer sufficiency and retain affected controls UNVERIFIED.

**Recommended resolution (not selected):** A: original actor claims require approved independent correlation of operation, process/identity, target, attempt and outcome. Read-open is not protected-byte retrieval; write access is not mutation; create/delete/rename require their actual outcomes. No particular audit or capture architecture is mandated.

**FIX_005 impact:** Transport/startup correlation alone cannot certify original filesystem operations; no controller redesign.

**FIX_006 impact:** Makes the existing original-operation/provenance gap an explicit acceptance dependency; no current FIX_006 repair is authorized.

**Compatibility:** Preserve current narrower witness observations and their limits; do not relabel them as stronger evidence.

**Additional verification:** Correlated genuine and substitution/replay controls for each adopted operation, plus independently checkable preserved observations. Any new mechanism needs separate review/authorization.

**If deferred:** Actor-specific security claims remain unverified, even if a separate probe succeeds.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D04

**Exact question:** Is the bounded job-closure observation sequence sufficient?

**Supporting evidence:** R11-U05; PROPOSED-INNER-JOB-ACCEPTANCE.md:6-38

**Alternatives:**

- A. Adopt the documented bounded sequence within a controlled-supervisor threat model, retaining its explicit global-ownership/causation limitations.
- B. Require stronger global last-handle or causation proof; specify the required outcome and feasibility/evidence before accepting it.
- C. Defer job-closure sufficiency and retain the control unverified.

**Recommended resolution (not selected):** A: correlate live child identity, query-only job inspection/membership/limits, checked query-handle release, actual close receipt, supervisor exit and independent child wait/exit/cleanup. A supervisor-death case is separate. No sampled count proves global uniqueness or closure causation.

**FIX_005 impact:** Supports a bounded native ownership/reconciliation claim; all process/group/IO obligations still apply.

**FIX_006 impact:** Requires trusted correlation and retention of negative/partial outcomes; a supervisor receipt alone is not independent authority.

**Compatibility:** No new global-handle-tracking architecture or stronger Windows guarantee is adopted by implication.

**Additional verification:** Missing/failed/mismatched close receipt, surviving child, duplicate query handle, pre-trigger exit, failed wait and incomplete cleanup controls in the authorized environment.

**If deferred:** Job-closure-dependent final claims remain BLOCKED or UNVERIFIED.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D05

**Exact question:** How do security FAIL, cleanup failure and aggregate RED/UNVERIFIED relate?

**Supporting evidence:** R11-C01; PhaseA.Verdict.ps1:11-64,72-103; frozen EVIDENCE-MAP:44-46; master handoff:401-411

**Alternatives:**

- A. Adopt independent conceptual dimensions with a conservative mapping onto the existing result schema; retain security facts independently of aggregate status.
- B. Request a separately reviewed versioned schema extension if existing evidence cannot carry the required distinctions; do not change schema in this tranche.
- C. Defer adjudication and keep affected final claims blocked.

**Recommended resolution (not selected):** A: SECURITY_RESULT PASS/FAIL/UNVERIFIED and CLEANUP_RESULT COMPLETE/INCOMPLETE/UNVERIFIED are review dimensions, not new wire fields. Use OVERALL_ACCEPTANCE ELIGIBLE/RED/BLOCKED only as the contract-level interpretation. Existing final.v1 status remains GREEN/RED/UNVERIFIED and cleanup COMPLETE/UNCONFIRMED/NOT_RUN. Verified security FAIL survives incomplete cleanup, exceptions and restart; incomplete cleanup blocks overall GREEN; later successful cleanup never converts FAIL to PASS.

**FIX_005 impact:** Keeps timeout terminality and cleanup independent; transport cleanup CONFIRMED is not whole-experiment cleanup COMPLETE or native security PASS.

**FIX_006 impact:** Requires durable/authenticated pre-cleanup violation retention and restart proof through the adopted authority; no assertion that all current paths already provide it.

**Compatibility:** No new status strings or fields in the exact 15-field final.v1 record, no69-case replacement for the 30-case policy, and no rewriting frozen reports. A review annotation cannot manufacture trust or durability.

**Additional verification:** Use the detailed D05 truth table and adversarial scenarios in the draft: fail+cleanup exception+restart, missing provenance, tampered evidence, cleanup later complete, and successful cleanup with retained FAIL.

**If deferred:** Aggregate UNVERIFIED must not be interpreted as erasing a verified adverse security fact; final acceptance remains blocked.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D06

**Exact question:** Does a recovered historical contract require LateAck root-cause closure?

**Supporting evidence:** R11-U06; R9 failure2673 ms and subsequent final passing lifecycle records; R10 scoped impact finding

**Alternatives:**

- A. Keep historical impact unknown and cause INSUFFICIENT_EVIDENCE; add no retrospective R8/R10 offline gate solely from that unknown cause.
- B. Add an explicit prospective root-cause-closure gate before final acceptance, with separately authorized diagnostic work.
- C. Defer prospective impact and retain final acceptance blocked.

**Recommended resolution (not selected):** A: preserve all failure/passing records and unchanged assertions; require every applicable adopted deadline/lifecycle/native gate to pass on its own evidence. Any new demonstrated failure is assessed as a current defect. A later authenticated historical rule must be reconciled explicitly.

**FIX_005 impact:** Does not reopen verified offline timing solely to create another revision; native timing remains a separate unverified gate.

**FIX_006 impact:** Requires accurate evidence provenance/chronology and no unsupported historical inference.

**Compatibility:** No threshold changes, rerun-as-root-cause claim or universal historical exemption.

**Additional verification:** Review preserved exact-source failure/pass differences; collect missing raw timing only on recurrence or separately authorized necessary investigation; complete native gates when authorized.

**If deferred:** Historical impact remains unknown; final acceptance cannot be inferred from the offline scope finding.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D07

**Exact question:** Which broader persistence/security and FIX_006 outcomes are mandatory for final T3?

**Supporting evidence:** R11-U07/P01-P03/H01; Phase A README:76-78; recovered Phase1 review/addendum:33-63; Option B design is explicitly unapproved

**Alternatives:**

- A. Adopt the individually scoped outcome requirements in D07.OW/RA/PV/DIO/PI/F006, without adopting a particular architecture.
- B. Explicitly narrow/defer named outcomes with claim limitations and compatibility review; regenerate the proposed contract accordingly.
- C. Defer overall production scope and retain final T3 acceptance HOLD.

**Recommended resolution (not selected):** A: decide each child individually; preserve local/released compatibility and explicit production claims. Research terms such as HEAD v2, durable anchors or new witness infrastructure are not automatically requirements.

**FIX_005 impact:** Distinguishes verified supervision from remaining production lifecycle/integration proof.

**FIX_006 impact:** Defines necessary evidence dependencies without importing the entire research backlog or authorizing implementation.

**Compatibility:** No silent change to WAL v1, HEAD, receipt/removal formats, existing local APIs or T1/T2 K12C boundaries.

**Additional verification:** Trace each selected outcome to the exact designated production interface, supported artifact inventory and evidence plan; unsupported claims remain blocked.

**If deferred:** The final production acceptance perimeter remains unspecified; no global production guarantee may be asserted.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D07.OW (child of D07)

**Exact question:** What old-writer exclusion outcome is required within the protected T3 deployment?

**Supporting evidence:** R11-U07/H01; Phase A README:76-78; archived Option B design:13-18; recovered review excerpt distinguishes released v1 limitations from proposed complete-history guarantees

**Alternatives:**

- A. Require each enumerated supported older writer to fail closed before unauthorized mutation of the designated protected T3 store; preserve ordinary legacy stores outside that boundary.
- B. Exclude older writers from supported protected deployment with an explicit enforceable deployment restriction and independently verified inventory.
- C. Defer old-writer claims and keep protected production acceptance blocked.

**Recommended resolution (not selected):** A: define the protected-store/authorized-principal perimeter and supported old-writer artifacts before testing. Prove the adopted denial outcome; do not assume a marker recognized only by new code constrains old binaries. No specific generation barrier or HEAD v2 is mandated.

**FIX_005 impact:** Admission/claims do not prove exclusion of binaries that bypass the release interface; separate deployment evidence is required.

**FIX_006 impact:** Requires trustworthy source/artifact/actor and outcome binding; no implicit authority from a version string.

**Compatibility:** Released v0.7.0 ordinary trusted-store semantics remain unchanged; any needed compatibility barrier needs explicit separate review.

**Additional verification:** Artifact-identified old-writer negative controls at adopted startup/restart/rotation boundaries, unchanged protected inventory and preserved authorized behavior.

**If deferred:** No protected deployment claim of old-writer exclusion can be accepted.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D07.RA (child of D07)

**Exact question:** Which protected-read interfaces require trusted read authorization?

**Supporting evidence:** R11-U07/P01/P03; Phase A README:76-78; recovered Phase1 review says the read-authorization seam remains deferred

**Alternatives:**

- A. Require application-established authorization and independent identity/target binding before protected-byte retrieval through every designated T3 protected-read interface.
- B. Limit v1.0 to explicitly identified interfaces and exclude broader read-authorization claims with owner-approved limitations.
- C. Defer read scope and keep protected read/security acceptance unverified.

**Recommended resolution (not selected):** A: enumerate the designated protected-read interfaces and authorized actors. Untrusted model metadata cannot authorize reads. Scope ordinary legacy local APIs separately rather than silently changing them; a handle-open is not proof of retrieval or denial of retrieval.

**FIX_005 impact:** A fixed process and timeout do not confer read permission or prove confidentiality.

**FIX_006 impact:** Needs original-operation and native authorization evidence consistent with D03b.

**Compatibility:** No retroactive global permission retrofit to ordinary trusted local Notes/Diary/Graph APIs is implied.

**Additional verification:** Authorized content retrieval, unauthorized read denial before protected bytes, wrong-target/identity/replay controls, and independent content/identity evidence.

**If deferred:** No affirmative read-authorization claim for unreviewed interfaces.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D07.PV (child of D07)

**Exact question:** What pending-data visibility is permitted through the designated T3 interfaces?

**Supporting evidence:** R11-U07/P02; Phase A README:76-78; dormant persistence review separates implemented boundaries from proposed complete-history guarantees

**Alternatives:**

- A. Require that uncommitted, denied or failed mutations are not presented as committed state through the designated protected read path; reconcile lost acknowledgements by stable intent/commit evidence.
- B. Adopt a narrower explicitly documented visibility boundary with owner-approved limitations and matching tests.
- C. Defer visibility semantics and keep related production acceptance blocked.

**Recommended resolution (not selected):** A: specify observation points and commit/acknowledgement semantics for the existing designated interfaces; a genuinely committed lost-ack mutation may be visible and reconciled. Do not promise invisibility to arbitrary equally privileged filesystem observers.

**FIX_005 impact:** Timeout/cleanup reporting alone cannot certify persistence visibility.

**FIX_006 impact:** Needs trustworthy intent, operation, commit and visibility observations; no model-forged success flags.

**Compatibility:** Preserve released replay/retry semantics; no new persistent anchor or complete-history guarantee is implied.

**Additional verification:** Read-during-pending, denial, pre/post-commit failure, lost acknowledgement, retry and restart cases against the adopted visibility boundary.

**If deferred:** No production visibility guarantee can be accepted.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D07.DIO (child of D07)

**Exact question:** How must late or unresolved I/O affect success, retry and committed state?

**Supporting evidence:** R11-N03/N09-N12/N15 and U07; fixed process lifecycle retention and publication-boundary evidence

**Alternatives:**

- A. Require terminal timeout, retained unresolved I/O ownership, blocked retry and no promotion of late/denied/failed work to accepted canonical state through the designated interfaces.
- B. Scope v1.0 only to process supervision and explicitly defer broader persistence delayed-I/O claims, with owner-approved limitations.
- C. Defer delayed-I/O production scope and retain related acceptance holds.

**Recommended resolution (not selected):** A: preserve the existing absolute success deadline and resource-reconciliation model; independently establish quiescence/disposition before retry. A cancellation request or parent exit is not completed I/O. Broader persistence outcomes require their own evidence, without selecting a new fencing architecture here.

**FIX_005 impact:** Retains the verified current deadline/retention behavior and requires separate native evidence.

**FIX_006 impact:** Needs consistent original-attempt/commit/evidence attribution when operations complete or throw late.

**Compatibility:** No budget extension, reset of consumed claims, physical power-loss guarantee or new durability format is introduced.

**Additional verification:** Pending reads/writes/flushes, late completion/exception, failed cancellation/close, restart and fresh-attempt gates; native confirmation when authorized.

**If deferred:** Late completion cannot be treated as success; broader unresolved guarantees remain unverified.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D07.PI (child of D07)

**Exact question:** What exact production integration is required for final T3 acceptance?

**Supporting evidence:** R11-N01-N16/F01-F04; R8 release contract; current production route returns AUTHORITY_NOT_PROVISIONED

**Alternatives:**

- A. Require the designated production caller to use the existing fixed-process release API with approved worker/authority/configuration/ownership and adopted evidence gates.
- B. Limit adoption to offline readiness with explicit exclusion of production security/behavior claims; retain native/final holds.
- C. Defer the production integration perimeter.

**Recommended resolution (not selected):** A: inventory the actual caller, request source, session owner and designated protected interfaces before final acceptance. A disconnected helper PASS or structurally valid descriptor does not establish integration; current denial stays intact until separately approved binding work exists.

**FIX_005 impact:** Production factory, authority and owner are still NOT_PROVISIONED; no code change or activation is authorized now.

**FIX_006 impact:** Required LIVE evidence paths must consume the same adopted manager/coordinator authority.

**Compatibility:** Reuse existing interfaces; do not create an unrelated entry point or silently select legacy callbacks.

**Additional verification:** End-to-end production selection/negative guards, admission/replay, lifecycle, retained-resource ownership and native evidence in the approved environment.

**If deferred:** Only offline source/readiness claims remain available.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## D07.F006 (child of D07)

**Exact question:** Which FIX_006 dependencies are required for the adopted final T3 claims?

**Supporting evidence:** R11-F01-F04/C01; historical CONT4-R7B-B2 specification:76-155,350-372; R10/R11 preparation-only restriction

**Alternatives:**

- A. Require the specific manager/launcher/coordinator/violation-retention outcomes on which adopted native security claims depend; defer unrelated research backlog explicitly.
- B. Defer all FIX_006-dependent security claims, limit current adoption to independently justified offline/process scope, and retain final T3 HOLD.
- C. Defer the dependency decision and keep affected claims blocked.

**Recommended resolution (not selected):** A: map F01-F04 to each relied-upon security claim and require scoped independent review/evidence before that claim can pass. FIX_005 offline source freeze does not require implementing all FIX_006 research; complete FIX_006 is not inferred from this map.

**FIX_005 impact:** Preserves R9 readiness; isolated process lifecycle evidence may be evaluated in its own separately authorized scope, without certifying broader security.

**FIX_006 impact:** Identifies atomic publication/origin/durable-violation acceptance work; authorizes no source edits, tests, integration or LIVE enablement.

**Compatibility:** Do not replace existing authority boundaries or use synthetic snapshots as LIVE evidence; keep schemas stable unless separately reviewed.

**Additional verification:** Exact registration/reservation-before-inspection, same-owner atomic publication/verifier read, substitution/concurrency/abort/capacity controls and authenticated violation restart retention, followed by required native corroboration.

**If deferred:** Affected native security claims and final T3 acceptance remain blocked; FIX_006 remains INCOMPLETE.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

