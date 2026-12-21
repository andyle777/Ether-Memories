> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 Runtime-primary implementation and native result

2026-12-19. **M8 PARTIAL. Production DENIED. Activation HOLD.**

The private host now starts as a real EM8CP06Runtime-primary process through
the .NET Framework alternate-user Process.Start path, without profile loading
or LOGON_NETCREDENTIALS_ONLY. The unchanged CreateProcessAsUserW factory now
successfully acquires the suspended, separately identified worker. Both original
launch and child tokens pass held-bootstrap protection verification. Protected
execution is still incomplete: the acquired worker exits with **0x8007045a**
before providing its bootstrap challenge. The failing DLL or initialization
routine has not been identified. No desktop, user-profile, factory or additional
privilege change was made to suppress that failure.

The owner's focused decision approved Runtime as the disposable fixture's
observation/cleanup custodian. <LOCAL_OPERATOR> remains the separate administrator sealing
new objects. The historical approval packet and its hash are preserved; this
report records the subsequent principal-association decision rather than
rewriting that packet.

## Preserved source and actual changes

Authoritative worktree: `github-sync-20261130/m8-production-candidate`, branch
`dev/v0.8.0-t3-m8-production-candidate`, HEAD
`4a995725b753d9258dd4783fab406c1719093d9d`. No reset, clean, commit, merge,
release or production activation was performed.

The starting manifest contains 360 top-level source/script entries; all remain.
There are 11 intentionally changed entries and three added private test drivers.
Preimages, intermediate source packages, failed evidence and frozen executables
remain available. In particular, PhaseA.Atomic.cs, the Job and pipe factories,
the operation core, typed v2 protocol and original production guards were not
changed in this transaction.

| Source | Connected implementation |
| --- | --- |
| `PhaseA.M8.LocalFixture.Run.Tests.ps1` | Exact Runtime credential bootstrap; original outer-process wait and checked native close; original administrator-helper supervision; independent disposable artifact publication/review; bounded evidence retention and rollback. |
| `PhaseA.M8.LocalFixture.RuntimeEntry.Tests.ps1` | Fixed private entry into the existing test host, with early failure retention. |
| `PhaseA.M8.EndToEnd.Tests.ps1` | Protected Runtime inputs and source identities; actual primary/no-thread checks; enable/restore only the two already assigned rights; original sealing callback; explicit compiler process wait/exit/checked close; independent review before matrix execution; five-control regression selector. |
| `PhaseA.M8.LocalFixture.Tests.cs` | Actual Runtime-primary validation; original authenticated worker preparation; Runtime custodian binding; sealing before immutable M4 capture; existing committed-file precondition; genuine original manager/claim/setup/native-owner execution and observed outcome recording. |
| `PhaseA.M8.ManagerPreparation.cs`, `AcquireOfflineChildToken` | Child-stage reservation precedes temporary acquisition. Reuse the original AL-02 policy-token duplicate only around the original held-process token query. Verify the effective token object with CompareObjectHandles. Restore the exact incoming thread token or verified absence, on the original native thread, before continuing. |
| Same file, `ChildQueryContext` and `ChildTokenCleanup` | Checked temporary-handle closure, no blind close/restoration retries, original child-stage accounting. Failed closure retains its charge; unconfirmed restoration additionally retains dependent ownership and blocks further acquisition. Factory and child-query access mask remain unchanged. |
| `PhaseA.M8.EndToEnd.Manager.cs`, `RunM8DisposableFixedWorker` | Observe original-child exit before reporting a missing bootstrap; retain its native exit code and raw diagnostics when no valid prefix exists. Original thread, authorization and dispatch checks remain mandatory. |
| `PhaseA.M8.LocalFixture.Provision.ps1` | Reuse original temporary-rights and new-object sealing/rollback. Runtime custodian and worker remain separate. Closed core-file inventory requires independent byte-identical retention. Short archives are campaign/attempt bound, protected, original-operator owned, non-reparse and bound to the exact evidence directory. Rights are revoked before later cleanup gates. |
| Existing/new focused tests | Actual token-context restoration and uncertainty tests, JSON/outer bootstrap/explicit compiler-exit behavior, fixture policy, replacement publication, archive association, partial rollback and interrupted supervision. |

Source hashes, before → final:

```text
ManagerPreparation.cs
c68097ff528ec80545b46de66a0a9a578f792c07ad6e74672d647adafbf9a556
60e4c1dedf2131835d99890ff695c81755b0f96fdf0510c1b8cc8c40ad1c202e

EndToEnd.Manager.cs
2e84ea7163fb2e3573231174718a256aecfb8366f68f8af449ab4bd56825f394
064e73709876d030917229316c1ba99193ce31a902c48824715bc2051bbd56ff
```

## Commands, exits and evidence classification

Evidence root (`$e` below):

```text
<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-runtime-primary-e44aab9d218149be8fb463df7f8e975e
```

Run each test in a separate `powershell.exe -NoProfile -NonInteractive -File`
process. Paths below are relative to `scripts/t3-phase-a` unless noted.

| Command / gate | Observed exit / result | Classification |
| --- | --- | --- |
| `PhaseA.M8.ManagerPreparation.Tests.ps1 -ChildQueryContextOnly` | RED 1: missing original query context; final GREEN 0. Exact token-object selection; no-thread and distinct incoming-token restoration; failed assignment; lost checked custody and ambiguous restoration rejection. | Disposable native plus explicitly injected uncertainty. |
| Same script `-ChildTokenOnly` | 0. Foreign/copied/reconciled owner rejection, capacity before query, process-lock protection, native open failure, independent tokens and retained uncertain-close charges. | Disposable native and injected faults. |
| `PhaseA.M8.LocalFixture.HostBootstrap.Tests.ps1 -EvidenceDirectory ...` | Outer bootstrap RED 1 → 0; decoder RED 1 → 0; explicit compiler observation RED 1 → 0. Compiler-close unit double is modeled; actual Runtime compiler closure is separately recorded. | Actual PowerShell/configuration/filesystem/compiler behavior; marked modeled close. |
| `PhaseA.M8.LocalFixture.Run.Tests.Unit.ps1 -EvidenceDirectory ...` | Replacement RED 1 → 0; final 0. Original helper interruption, original host failures, archive identity/target rejection and actual claim-path copying. | Actual disposable filesystem, modeled process faults; source root/actor substitution explicitly confined to test. |
| `PhaseA.M8.LocalFixture.Provision.Tests.ps1 -EvidenceDirectory ...` | Core-file rollback RED 1 → final 0. Partial assignment/removal/tree cleanup, foreign identity and idempotence. | Modeled SAM/rights with actual disposable filesystem. |
| `PhaseA.M8.EndToEnd.Tests.ps1 -LocalRuntimeGuardOnly -EvidenceDirectory ...` | 0. Actual wrong primary and missing privilege rejection; query closure once; injected failed close without retry. | Disposable token behavior and marked injected close result. |
| `PhaseA.M8.LocalFixture.Run.Tests.ps1 -EvidenceDirectory "$e\attempt-7"` | Overall 1: protected bootstrap startup failure. Suspended native qualification returned true. Administrator rollback 0. | Actual separately logged-on Runtime and worker, real NTFS sealing and native acquisition. |
| `PhaseA.M8.EndToEnd.Tests.ps1 -ControlsOnly -EvidenceDirectory "$e\final-controls"` | 0. Five controls, one core call each, timely v2 response, replay rejected, joined/exited/I/O confirmed, 16,384 evidence bytes each. | Actual same-user control integration; not protected-fixture acceptance. |
| `$e\Run-Affected-Regressions.ps1 -Repository <worktree> -Evidence "$e\final-regressions"` | 0; all ten child suites exit 0. | Applicable component/native regression evidence. |
| `git diff --check` | 0; existing line-ending/configuration warnings retained. | Source hygiene only. |

The ten final regression commands are ManagerPreparation (default),
ManagerPreparation `-IntegratedNative`, ManagerPreparation `-AccountingOnly`,
AuthorizationHandoff, AuthorizationHandoffSignature, LiveProvenance,
OneShotAuthorization, ChildVerification, FixedWorker and WindowsAccess.
`final-regressions/results.jsonl` records exact paths, arguments and exits;
the individual logs retain adverse-state and accounting assertions.

All five current control operations are verified separately: Read, Overwrite,
Create, Delete and Rename. Their observed protection remains
`ACQUISITION_MUTATION_ALLOWED`, as expected for the original ordinary control
fixture. That observation was not overridden or used to authorize a protected
operation. The Runtime protected matrix stopped on its first protected case;
the ten protected requirements are not reported as passed.

## Native progression and retained failures

| Attempt | Observed boundary | Reconciliation / rollback |
| --- | --- | --- |
| 1 | Real Runtime primary established; private JSON-array decoding failed before worker factory. | Rollback 0. |
| 2 | Unchanged explicit-token factory acquired suspended process; original-child token open returned Win32 5 under Runtime. | Native cleanup true, 16,384 logical evidence bytes, Job 1 → 0 → 0; rollback 0. |
| 3 | Shared original-token query repair passed; both tokens verified against protected bootstrap; child never resumed. Harness compiler returned before its output had been accepted. | Original failed archive/rollback evidence preserved; checked recovery rollback 0. |
| 4 | Native qualification and explicit compiler wait/close passed; independent artifact-review wait expired before execution. | No matrix dispatch; rollback 0. |
| 5 | Reviewed artifact reached original fixture sealing; PowerShell `$null` bound incorrectly in File.Replace. Actual filesystem RED reproduced it; `[NullString]::Value` repairs it. | Original host settled; rights revoked first; closed-inventory recovery rollback 0. |
| 6 | Both-token protection verified; missing bootstrap reported as original-thread guard rejection. Independent claim archive reached 261 characters and failed. | Acquisition reconciled true/16,384 bytes; short bound-archive recovery rollback 0. |
| 7 | Original held child exited **0x8007045a** before challenge, now independently observed before cleanup. | Acquisition reconciled true/16,384 bytes; supervised archive and rollback 0 without a recovery retry. |

Attempt-7 actual identities: Broker SID ends **1028**, Legacy **1029**, Runtime
**1030**, under machine SID `S-1-5-21-3074537918-2014470270-1281219890`.
Runtime is the process primary, the effective thread is `ERROR_NO_TOKEN` at the
factory boundary, and both required privileges are present/enabled. The worker
token remains separately identified and has ordinary worker privileges.
After original-token child querying, Runtime/no-thread identity is verified
again. The suspended qualification child never resumes; its original PID was
9004. Qualification observes Job **1 → 0 → 0** and checked launch-token,
child-token, process/thread, Job and pipe closure.

The first protected case records:

```text
READ_PROTECTED_AUTHORIZED
protection=DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED
decision=InvalidOperationException:BOOTSTRAP_CHILD_EXIT_0x8007045a
nativeExit=8007045a
timely=False reconciled=True outcome=NONE retainedLogical=16384
```

No final-context operation dispatch was authorized. A successful process-create
return does not establish completed DLL initialization; Microsoft documents
that distinction and checking the original process exit status in
[CreateProcessAsUserW](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw).
The low Win32 code is 1114, `ERROR_DLL_INIT_FAILED`, in
[Windows system errors](https://learn.microsoft.com/en-us/windows/win32/debug/system-error-codes--1000-1299-).
Bounded Application/System/CodeIntegrity/Defender event inspection did not
identify the failing module. Desktop access, profile initialization and other
loader dependencies have not been established as the cause; none is asserted
to be the required remedy.

The precise remaining acceptance invariant is that the exact acquired,
separately identified worker must initialize and emit its challenge on the
original retained primary thread before authorization/dispatch. It presently
fails before that boundary. There was no further protected-matrix retry after
capturing this native exit, no factory fallback, additional privilege grant,
profile provisioning, desktop ACL change or security-protection bypass.

Historical `original-test-host.json` records contain an overly broad
`neverResumes` label. It describes the suspended qualification child only;
matrix bootstrap resume did occur after artifact review. Raw records are
preserved. The source now records `qualificationChildNeverResumed` and
`matrixRequiresReviewedArtifact` explicitly; its supervisor tests pass after
this metadata-only correction.

## Cleanup, accounting and artifacts

`final-rollback-summary.json` records removal of both rights, all three accounts
and the fixture, unchanged C:\ security and byte-equal existing-policy
snapshots. `independent-final-readback.json` independently confirms all three
account names absent, the fixture absent, original C:\ SDDL unchanged and no
remaining profiles for the final disposable actor SIDs. No unknown live native
resource remains reported by the successful original-manager reconciliation.

The 16,384-byte values are logical retained-outcome charges in the original M3
pool while the respective manager is live, not measured native kernel memory.
Injected uncertainty retains its original charge and ownership. The separate
failed-claim-load regression retains its full 16,777,216-byte logical charge and
denies setup; it is not relabeled successful cleanup. Disposable host exit is
distinct from a successful checked close, and raw failed close/cleanup evidence
was not erased by later rollback.

| Artifact | Bytes | Flat-file SHA-256 |
| --- | ---: | --- |
| Frozen designated `PhaseA.FixedWorker.exe` | 207360 | `7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce` |
| Attempt-7 disposable worker | 399360 | `36854ac44403abc6dd3240497bc504d23f48d7a372062decb6dec9ae96c79f50` |
| Five-control disposable worker | 399360 | `02facea29e6526be94d1dc926f4c4722438da83ab8f92d5991ae110175476afc` |

Both new artifacts received independent read-only identity/source/pin/metadata
review for their exact disposable purposes before execution. All 44 build-input
entries verify: 42 C# files, the fresh public pin and the existing compiler.
Entry is `M8DisposableFixedWorker.Main() -> Int32`, CLR v4.0.30319/AnyCPU, with
only mscorlib/System/System.Core v4.0.0.0 references. Compiler is the existing
Framework64 `v4.0.30319\csc.exe`, file version **14.8.10001.0**, SHA-256
`eca02e6b15cde93009a59a3d129d5a77fb5008f2e1cf62cf573b6737c747ecc3`.
This does not change the frozen designated worker's Roslyn 5.9.0 build identity.

`attempt-7/disposable-build-inputs.json` SHA-256 is
`834eae78968b0f99d43adf8c90ad84068095a7bf55c568106239332bc29b7d64`.
The controls CSV manifest SHA-256 is
`0328251cd5401863ed9d96c68ba0d4f004e86dbaee8be9ca5d05830456d649dc`.
`resolved-dependency-identities.csv` additionally records current framework,
compiler response/configuration and relevant installed native DLL identities;
it is not a trace of modules loaded by the failed child. Source/build commands
and public pin inputs are retained. No independent rebuild or new disposable
binary bit-reproducibility claim is made. These are flat-file hashes, not
Authenticode PE image hashes.

All four pre-existing frozen artifact hashes were rechecked unchanged in
`frozen-artifacts-after.json`, including the earlier connected child, verifier
and source-only successor. The previously completed designated-worker
reproducible-build evidence remains intact.

Reviewable source delta and identities:

```text
$e\runtime-primary-final.patch
SHA-256 2b6c06d9f50c6c89479a3774f6bf9be6befc858ad03dcd54c13c8f6ef30fa7a8
$e\source-before.csv
$e\source-final.csv
$e\source-changed-final.csv
$e\preservation-final.json
$e\attempt-7\source-package
```

The separate existing legacy admission failure remains recorded in
`CP06-PROTECTED-EXECUTION-CLOSURE.md`: Admission-Test-Authority is absent,
ClaimCore returns AUTHORITY_NOT_PROVISIONED, and the legacy fixture expects
CLAIM_RECORDED_SYNTHETIC_ONLY. It was not reprovisioned or rerun against unchanged
conditions. It does not explain this child DLL initialization failure and still
prevents an unqualified all-regressions readiness declaration.

Synchronous native calls already in flight, including initial caller-token
opening, do not gain a hard native-call timeout from these changes. The
individual original controller/QPC deadlines are preserved. Longer private
build-review/supervisor waits occur outside operation-request creation and
provide no authorization-budget extension.

**CP-06 protected acceptance remains incomplete. WA final approval, IA and PS
remain PENDING. Production authority remains DENIED; activation remains HOLD.**
