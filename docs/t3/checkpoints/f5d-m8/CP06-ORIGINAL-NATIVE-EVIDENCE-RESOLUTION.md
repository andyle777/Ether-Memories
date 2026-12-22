> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 original native evidence attribution — 2026-12-20

CP-06 remains PARTIAL. Production authority is DENIED; activation is HOLD.
This task implements and tests bounded attribution, not a security-policy repair.
The historical protected run did not record its rejecting subordinate predicate.
Its native cause cannot be established retrospectively from a null result.
No account provisioning or full native qualification was performed in this task.

Authoritative worktree: `github-sync-20261130/m8-production-candidate`, branch
`dev/v0.8.0-t3-m8-production-candidate`, HEAD
`4a995725b753d9258dd4783fab406c1719093d9d`.

Task evidence: `<LOCAL_PROFILE>\AppData\Local\Temp\em8-provdiag-251e76da3d4f`.
Before-images and hashes were saved before modification. All 374 existing
top-level Phase A source/script files remain: six changed, 368 unchanged, none
missing or newly added. This document is additional. Existing dirty/untracked
work was preserved; no reset, clean, commit, merge, publication or release.

## Exact emitter and call chain

There is one C# emitter of `ORIGINAL_NATIVE_EVIDENCE_REQUIRED`:
`scripts/t3-phase-a/PhaseA.M8.EndToEnd.Manager.cs:633`,
`FormM8ExecutionHandoff`. It throws when
`ReadM8DisposableAcquisitionEvidence(preparation, preparation.Request) == null`.
The emitter and its external exception remain unchanged.

The protected route is:

1. `PhaseA.M8.LocalFixture.Run.Tests.ps1 -NoninteractiveDesktop`, private
   Runtime-primary host, `PhaseA.M8.EndToEnd.Tests.ps1 -LocalQualification`.
2. `M8LocalFixtureTests.RunProtectedMatrix`: seal the original producer objects,
   genuine actor logon, original caller capture, claim/setup association,
   separately bound Runtime custodian and original desktop association.
3. `M8EndToEndTests.RunPreparedFixture` ->
   `PhaseAIndependentControl.RunM8DisposableFixedWorker` -> original fixed
   adapter/acquisition owner -> intended token, Job/pipes, suspended process and
   thread, actual child token, independent protection checks.
4. Original endpoint-reference copies, original deadline and setup fixture,
   bounded readers, checked bootstrap resume, 72-byte challenge/thread/digest
   prefix, original-thread match, observed self-suspension, setup-digest match.
5. `FormM8ExecutionHandoff` -> `ReadM8DisposableAcquisitionEvidence` ->
   `M8Preparation.ReadDisposableAcquisitionEvidence` ->
   `ReadDisposableProvenance` -> `AcquisitionReferences.Observe` -> M5 original
   publication/readback. Any false/null/exception can reach the single emitter.
6. Only after this succeeds can CP-04 authorization/signing, the final checked
   resume, CP-05 acceptance and operation dispatch proceed.

The original manager gate serializes these reads with reconciliation. Original
process-handle borrowing still uses `UseOriginalAcquisitionHandles` to prevent
closure during active use. No additional handle acquisition was introduced.

## Predicate inventory, in evaluation order

| Stage | Existing required facts and rejecting outcomes |
|---|---|
| Manager entry | Exact original manager, preparation, request object and session; preparation still active; not in `m8Closing`; no native acquisition in progress. Foreign/copy requests remain null and cannot inspect or alter original diagnostics. |
| Current lifetime | Verified process-wide USER environment; preparation not terminal; original stopwatch exists and has not reached its original deadline. Checked again after native observation. |
| Offline and token custody | Registered original offline scope; bootstrap exists; original caller and access-token complete statistics match; `ChildTokenFromOriginalProcess`; complete intended-primary and actual-child-primary statistics match. Equality still includes every original byte. On mismatch, diagnostics separately report TokenId, AuthenticationId and ModifiedId equality booleans without their values. |
| Held bootstrap | Original parsed bytes present; each held chain/profile object revalidates; seek and bounded read succeed; exact profile length and bytes match. The held-object index identifies a failed association without exposing its path or handle. |
| Reference lifetime | Original reference owner exists, ready, not closed, selected endpoints exist, no uncertain/failed reference close, scratch slot unoccupied. |
| Object associations | `CompareObjectHandles` succeeds for process, primary thread, intended token, actual child token and Job against their retained originals, in that order. False is a mismatch; unavailable native comparison is distinct. Neither is assigned a stale Win32 error. |
| Process identity | PID from held process equals captured native PID; thread's process ID equals it; `GetProcessTimes` succeeds and native creation time matches the original. No PID reopen. |
| Three inherited endpoints | Each original selected child endpoint is duplicated from the original held process into the existing scratch slot, compared against the retained endpoint object, then explicitly closed. Failure stops before the next endpoint. |
| Fresh actual token | `OpenProcessToken(originalProcess, TOKEN_QUERY)` succeeds; its token object matches the retained child token; scratch close confirms. SID query succeeds within its existing bound, then statistics are read from that retained child object. |
| M5 original evidence | Existing reservation present; canonical record encodes; first publication succeeds with the original reservation/key/owner/launcher/source; subsequent fresh canonical observation equals the first publication; original readback matches it. No parsed field can supply original custody. |

`PhaseAEvidenceCoordinator` has no clock lease-expiry mechanism. Its actual
publication predicates require a bounded nonempty snapshot, matching run/attempt
key, exact pending reservation, exact original owner/launcher/source, and no
prior completion. Readback requires the exact stored reservation and original
references. Successful publication removes pending/active association state and
retains its immutable original snapshot. Subsequent reads reuse that publication;
they do not reserve/publish it again. Preparation deadline expiry is separate.

## Historical facts versus unproven causes

The preserved sharing-repaired qualification report
`CP06-NONINTERACTIVE-DESKTOP-RESULT.md` records the first
`READ_PROTECTED_AUTHORIZED` result as:

| Existing observation | Recorded value |
|---|---|
| Decision | `InvalidOperationException:ORIGINAL_NATIVE_EVIDENCE_REQUIRED` |
| Acquisition protection | `DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED` |
| Timely / reconciled | `False` / `True` |
| Typed outcome / native exit | `NONE` / `UNOBSERVED` |
| Retained logical accounting | 20,480 bytes for this preparation |
| Subsequent protected cases | Not executed after the first unexpected failure |

Source ordering establishes that bootstrap prefix/thread/self-suspension and
setup digest checks preceded this failure. It does not prove that later fresh
token/object observations succeeded. Confirmed cleanup is not evidence of
successful authentication. The successful startup preparations and this failed
preparation retained 81,920 logical evidence bytes in their separate managers;
these are logical reservations, not measured native kernel memory.

AL-08 `IntegratedNative` tests original ownership/accounting with an initially
suspended same-user child; it never reads CP-03 evidence. CP-03 tests fresh
provenance, publication and rereads with an initially suspended same-user child.
CP-06's first acquisition-evidence read occurs after the Runtime-to-actor child
has executed CLR bootstrap and self-suspended. CP-04 rereads it before and after
signing/verification. The earlier GREEN tests do not cover that transition.

Classification of the historical subordinate failure remains UNKNOWN:
absence, mismatch, expiry, API unavailability and genuine access denial have not
been distinguished. In particular:

- `Observe` performs its fresh token open in the effective context at that read.
  AL-04 acquisition uses `ChildQueryContext`. The Runtime/actor context
  difference is a concrete coverage gap, not proof of Win32 error 5.
- Complete token-statistics stability after CLR bootstrap has not been proved
  for that cross-identity path. A ModifiedId mismatch cannot be assumed.
- Original selected endpoint identity after bootstrap has not been established
  by the initially suspended tests. A substituted/closed endpoint cannot be
  assumed either.
- Successful cleanup disfavors an unresolved scratch close, but does not select
  a remaining predicate. M5 publication and deadline success are also unproven.

No authorization, access result, identity match, statistics comparison or custody
predicate was weakened to choose between these possibilities.

## Implemented diagnostic change and RED/GREEN evidence

`PhaseA.M8.LiveProvenance.cs` now keeps a bounded original-preparation trace:
read ordinal/phase, first adverse predicate, current rejected predicate and the
last 24 bounded stage results. Tests enforce a 3,072-byte output bound even
after 100 repeated failures. Native returns and meaningful last errors are
captured immediately before scratch cleanup can overwrite them. An expected
GetTokenInformation size-probe return of FALSE/122 is recorded as a native
outcome, not an authorization rejection. Exception messages, token buffers,
credentials, private keys and handle values are excluded.

Token-statistics, held-bootstrap and original-deadline diagnostics are optional
on the existing methods; ordinary callers retain their existing behavior.
Diagnostic state is separate from `AcquisitionReferences.Failure` and all close
attempt latches. It uses the existing native-stage/evidence lifetime and M3
pool, with no new reservation or capacity change. Original-owner snapshots
include current logical pool/process/evidence charges and reconciliation state,
and remain accessible after successful reconciliation under the original
retained-evidence association.

`RunM8DisposableFixedWorker` places that snapshot in its existing observation
after reconciliation; the actual protected-matrix logger records it as
`provenance=...`, separate from child stderr and the unchanged external decision.

The initial behavioral test failed before child acquisition with
`CP06_PREDICATE_DIAGNOSTIC_MISSING` (exit 1). After implementation it passed.
Independent review found a diagnostic attribution defect: an earlier failed
duplicate could be relabeled as unavailable scratch cleanup after the finally
block had closed it successfully. A new behavioral assertion reproduced
`CP06_SUCCESSFUL_CLEANUP_MISATTRIBUTED` (exit 1, raw `review-red.txt`). The repair
records failures before finally and does not relabel an already-attributed
propagated exception. That test then passed. Independent re-review found no
remaining important issue. This repairs diagnostic evidence, not the unknown
historical security condition.

Commands use separate processes, prefixed with
`powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\`.
`$e` below is the task evidence directory. Full command arrays, actual exits,
stdout and stderr are in `final-test-results.json` and the named output files.
`attribution-final-results.json` records the final two focused reruns after
making canonical-encoding and M5-readback exception stages explicit.

| Script / arguments | Observed exit | Classification / result |
|---|---:|---|
| `PhaseA.M8.LiveProvenance.Tests.ps1 -DiagnosticsOnly` | 1 -> 0; review 1 -> 0; final 0 | Actual same-user suspended acquisition plus injected mismatches: child ModifiedId, retained canonical snapshot, original owner/copy exclusion, real invalid endpoint DuplicateHandle FALSE/error 6, false/unavailable object comparison, deadline and reconciliation gates, bounded repeated reads and sanitization. No child resume. |
| `PhaseA.M8.LiveProvenance.Tests.ps1` | 0; final 0 | CP-03 original held custody, disposable signatures, substitutions/unavailability, uncertain close with no retry and retained accounting. |
| `PhaseA.M8.ManagerPreparation.Tests.ps1 -IntegratedNative` | 0 | Actual shared fixed adapter/owner; Job 1 -> 0 -> 0; partial capacity denial and pending I/O accounting. |
| `PhaseA.M8.ManagerPreparation.Tests.ps1` | 0 | Existing bootstrap, retained handoff and original ownership checks. |
| `PhaseA.M8.OneShotAuthorization.Tests.ps1` | 0 | CP-04 one-shot/concurrent authorization, cleanup races, original deadline faults and retained evidence. |
| `PhaseA.M8.AuthorizationHandoff.Tests.ps1` | 0 | CP-01 bounded canonical representation. |
| `PhaseA.M8.AuthorizationHandoffSignature.Tests.ps1` | 0 | CP-02 disposable authentication/provider compatibility. |
| `PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory $e\guard-evidence -LocalRuntimeGuardOnly` | 0 | Connected source compilation and genuine ordinary-caller negative custody/admission checks; no production permission. |
| Same script, `-EvidenceDirectory $e\committed-evidence -FixtureGateCase committed` | 0 | Actual committed-file precondition and substitution rejection. |
| `PhaseA.M8.DesktopOwnership.Tests.ps1 -EvidenceDirectory $e\desktop-evidence` | 0 | Original association, shared USER gate, deadline and injected environment-uncertainty checks; no desktop provisioning. |
| `PhaseA.M5.Source.Tests.ps1 -EvidenceDirectory $e\m5-evidence` | 0 | Modeled original-reference publication/readback, capacity and replay state. |
| `PhaseA.M8.ChildVerification.Tests.ps1 -EvidenceDirectory $e\cp05-evidence` | 0 | Separate same-user disposable child, actual independent key/process/token/endpoint verification and existing adversarial cases; not a protected matrix qualification. |
| `git diff --check` | 0 | Existing line-ending/safe.directory warnings retained; no whitespace error. |

An initial desktop regression invocation omitted its mandatory EvidenceDirectory
and exited 1 before running tests. The corrected command above passed. The
sandbox Python launcher also reported no installed Python; the preservation
script subsequently ran as the original ordinary caller and exited 0. Neither
failure was classified as a native security result.

Successful focused reconciliation retained 16,384 logical evidence bytes, with
live native stages released exactly once. Injected failed reference closure
retained process 65,536, Job/pipes 65,536 and evidence 8,192 logical bytes; pool
1,201,475 on both cleanup attempts, one actual injected close attempt, no retry.
These adverse component outcomes are preserved, not counted as successful
closure. Final AL-08 accounting snapshots are in `al08.final.stdout.txt`.

## Complete remaining prerequisite inventory

| Existing prerequisite | Readiness and remaining evidence |
|---|---|
| Original manager, request, claim/setup and shared native owner | Existing AL-08/CP-03 and guard regressions pass. Production claim/setup authority remains denied. No alternate owner or serialized authority source was introduced. |
| Runtime primary identity, only the two approved temporary rights, genuine actor logon, separate custodian | Preserved previously verified implementation and rollback evidence. No accounts exist by virtue of this task and no fresh provisioned run is claimed. Must be reverified from actual tokens in a separately authorized qualification. |
| Protected NTFS ancestor/profile/object owners and protected DACLs; both original token mutation checks | Prior first case reported protection verified. Every future case still requires the existing genuine held-object checks; no result was overridden. Earlier user-owned-fixture adverse evidence remains intact. |
| Existing explicit noninteractive station/desktop policy; native/CLR startup | Prior native exit 0, CLR marker/exit 37 and bounded diagnostic acceptance preserved. No desktop changes or startup retry here. Existing interactive desktop permissions remain outside scope. |
| Sealed artifact, committed-file precondition, genuine denied-read observation and separate trusted cleanup | Existing fixture gates retained; committed regression passes. All protected operations still need actual matching before/after observations under the original custodian. Expected denials are not API failures or proof of all other conditions. |
| Shared Job/process/thread/token/three-pipe ownership, strict inheritance, bounded I/O and reconciliation | Affected AL-08/CP-03/CP-05 regressions pass. Intermediate Job retention can be 1 -> 0 -> 0 or 1 -> 1 -> 0; final verified emptiness and explicit independent closure remain mandatory. Synchronous native calls already in flight still lack a proven hard deadline. |
| Fresh original native evidence AFTER cross-identity bootstrap/self-suspension | **UNRESOLVED.** Exact historical subordinate predicate and native values unavailable. New connected diagnostics identify it at the next separately authorized run. This is the immediate unmet invariant, not a demonstrated missing privilege or external environment prerequisite. |
| CP-04 at-most-once authorization, original deadline, CP-05 independent child acceptance | Focused regressions pass. Integrated protected execution has not yet passed their downstream gates; a guard denial alone does not establish them. |
| Typed v2 result, exactly one core operation, all 15 scenario expectations and timely acceptance | Existing five passing controls are preserved as historical evidence. No new full matrix is claimed. The ten protected scenarios remain unaccepted; the last qualification stopped at the first original-native-evidence rejection. All 15 individual outcomes are required in a future full acceptance run. |
| Evidence accounting, pending I/O, checked repeated cleanup and rollback | Current focused observations retain uncertainty and exactly-once release. Full protected fixture rollback/account/rights removal must again be verified on every outcome of any future qualification. Cancellation is not proof of I/O completion. |
| Separate legacy admission fixture | Historical `AUTHORITY_NOT_PROVISIONED` vs expected `CLAIM_RECORDED_SYNTHETIC_ONLY`: Admission-Test-Authority absent. Not retested unchanged, not this CP-06 failure. Blocks an unqualified all-regressions-GREEN claim; no authority provisioned or requirement waived. |
| WA final artifact approval, IA, PS, protected production trust/deployment and dispatch | All remain independently pending/denied. Diagnostic/source tests confer none of them. No production keys or trusted profile amendment. |

Source/test diagnostic readiness is established. Protected-execution acceptance
readiness is **not** established. No trust-sensitive authority decision was
implemented, no further native qualification was requested or executed, and no
security-policy repair is justified until a specific failed invariant is observed.

## Exact source and artifact identities

`source-changes.json` lists all six before/after SHA-256 pairs;
`source-after.json` identifies all 374 final files. `source-diff.patch` is the
task-only patch against the preserved local before-images, not the much larger
dirty diff against the published baseline. `frozen-verification.json` recomputes
the four prior frozen artifact sizes/hashes; every comparison is unchanged.
Task-only source patch SHA-256:
`eaedecf8c137964b7629ea442d840c129fb70b74b5512b92f0051ceca20023d0`.

The designated frozen worker remains 207,360 bytes with flat-file SHA-256
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`.
It was neither rebuilt nor executed. The three other frozen hashes remain
`2c8b97730bc5d59b3589bceb1b468f21fc12a7023eda21d48f29560fef031db8`,
`24263df6657285ef2ee6e4a848c13b6a5e6f4ce2dfc028f98f6ee6d2618395c1`,
and `5d5f6edea9fd41e998305baa0c9a68b783e3340711436ad7d7fd526b88baa5fe`.

CP-05 built its own new 45,056-byte disposable verifier under `$e\cp05-evidence`, SHA-256
`c775705d1534de8a0a0b16b5850fa755b26330713bd6b2e252123d884b6b42e2`.
Its exact binary path/hash and source/compiler identities are recorded in
`child-artifact.csv` and `child-build-inputs.csv`. This is a separate disposable
regression binary, not a successor production candidate. No fixed worker was
rebuilt. Any future changed worker executable still requires its own recorded
flat-file hash and independent artifact review.
