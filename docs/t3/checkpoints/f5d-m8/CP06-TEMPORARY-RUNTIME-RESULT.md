> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 temporary runtime privileges — native result

2026-12-19 Australia/Sydney. **The single native qualification failed with error
1314. Temporary rights, accounts and fixture were rolled back.** The source and
native evidence are retained. No child was created or resumed, and the ten
protected scenarios were not entered. CP-06/M8 remain PARTIAL; production DENIED;
activation HOLD. No CP-07 or factory replacement.

## Authorization, custody and exact executed arrangement

The owner expressly authorized the two temporary privileges on a fresh dedicated
trusted runtime identity, excluding personal accounts and workers. This supersedes
the earlier prohibition only within this disposable test. The original approval
packet and previous AL/CP evidence remain unchanged.

The implementation retained the existing private, non-elevated provisioner-owned
PowerShell host under `<LOCAL_HOST>\<LOCAL_OPERATOR>`, SID
`<LOCAL_ACCOUNT_SID_1001>`. It authenticated the fresh Runtime
identity and used that token as the **effective thread caller** only around the
original Job/pipe and suspended-process acquisition. Original preparation captured
the genuine broker identity. Child-token inspection, if reached, would use that
original actor context and original process handle. Provisioner/runtime tokens
were private and non-inheritable, never selected for child inheritance.

This preserved the existing trusted P-owned host custody boundary described in
the local approval packet and kept both trusted identities out of an actor-owned
process. Independent source review found this arrangement within the new bounded
authorization. **It did not make Runtime the process-primary identity.** This
distinction is material to interpreting the failed native result; the test does
not qualify a Runtime-primary private host or declare that such a host would fail.

Actual new resources:

| Role | Name / exact namespace | Actual assigned SID suffix |
|---|---|---|
| Trusted runtime, Users member; only recipient of the two additional rights | EM8CP06Runtime | 1009 |
| Standard intended worker | EM8CP06Broker | 1007 |
| Standard legacy actor | EM8CP06Legacy | 1008 |
| Fresh NTFS namespace | `C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86` | not applicable |

All three SIDs share prefix `S-1-5-21-3074537918-2014470270-1281219890-`.
Initial provisioning rejected existing names/namespace. No existing account was
adopted or modified. Elevated helpers under the approved original operator created
and sealed only new objects, and later performed rollback. Codex and its private
test controller remained non-elevated.

The helper used LsaAddAccountRights for precisely SeAssignPrimaryTokenPrivilege
and SeIncreaseQuotaPrivilege on the journaled Runtime SID. It used
LsaRemoveAccountRights with AllRights=false for those same two names. There was
no policy export/import replacement, persistent service/task or privilege grant
to <LOCAL_OPERATOR>, Broker or Legacy. A full explicit LSA account-rights snapshot was taken
before and after; the helper required exact equality after revocation.
[Microsoft LSA rights contracts](https://learn.microsoft.com/en-us/windows/win32/secmgmt/managing-account-permissions).

## Source implementation and behavioral checks

The original atomic factory, manager, M3 pool, handoff, v2 protocol and production
guards were unchanged. Four existing test/provisioning files changed and three
test-only files were added. Of the 357 pre-existing top-level Phase A files,
353 remain byte-identical. All four frozen executables remain byte-identical.

- `PhaseA.M8.LocalFixture.Provision.ps1`: original new-only helper extended with
  journal-before-call rights assignment, original SAM name/SID validation,
  existing-holder conservation, checked LSA close/free, new profile sealing and
  rights revocation before subsequent cleanup gates. It compares the full prior
  policy and existing C:\ security, checks new-SID logon sessions/processes, and
  removes only original recorded new objects/accounts.
- `PhaseA.M8.LocalFixture.Privileges.Tests.cs`: narrow native LSA support used
  directly by that helper. Only the two fixed rights can be changed; session
  buffers use LsaFreeReturnBuffer and policy buffers use LsaFreeMemory.
- `PhaseA.M8.LocalFixture.Tests.cs` and `PhaseA.M8.EndToEnd.Tests.ps1`: fresh Runtime
  logon, actual primary/effective token inspection, original actor capture,
  unchanged manager-owned suspended acquisition, and explicit identity reversion
  and checked cleanup. The original M1 scope is created first; the administrator
  seals its exact new profile before preparation starts. The native protection
  checker for both original tokens is wired after child-token acquisition, but
  was not reached in this failed run.
- `PhaseA.M8.LocalFixture.Run.Tests.ps1`: one explicit orchestration invocation
  whose finally covers Initial, runtime start/wait and rollback. It settles the
  original Initial helper before permitting rollback, avoiding concurrent writes.
  It keeps the original test-process object through exit observation. Reuse of
  the same provisioning journal/evidence is now rejected before any new UAC call.
- Existing provisioning tests and new `PhaseA.M8.LocalFixture.Run.Tests.Unit.ps1`
  exercise partial assignment, foreign identity, holder conservation, repeated
  removal, partial account/tree cleanup, Initial failure, runtime start/wait
  failure, and interrupted administrator-helper wait. SAM/process faults are
  modeled; their filesystem scopes are disposable. They are not fabricated
  production/native acquisition evidence.

Rights behavior first failed with
`TEMPORARY_RUNTIME_PRIVILEGES_NOT_ASSIGNED` (exit 1), then passed (exit 0).
Independent review caught missing conservative runtime-transition bookkeeping
and an Initial/rollback overlap race. Both were repaired and behaviorally tested
before host mutation. Failed unit-harness scope/wrapping runs are retained rather
than omitted.

## Actual native command and failure

From the authoritative worktree:

```powershell
powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.M8.LocalFixture.Run.Tests.ps1 -EvidenceDirectory <LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-runtime-rights-1daafb8545574bf78b3237b7211733de
```

The reviewed Initial, Seal and Rollback administrator wrappers recorded **0**.
The enclosing qualification transaction recorded **1**. The native call returned
failure / Win32 **1314** and the managed qualification returned false.

```text
freshRuntimeSid=...-1009 requiredPrivilegesPresent=true nonInheritable=true
runtime privilege=SeAssignPrimaryTokenPrivilege attributes=0x00000000 enabled=False
runtime privilege=SeIncreaseQuotaPrivilege attributes=0x00000000 enabled=False
runtime tokenId=0000000010386b75 authenticationId=0000000010386b40 type=1
intendedSid=...-1007 tokenId=00000000103956ed
actualNativeCallerSid=...-1009 freshAuthenticationId=0000000010386b40
jobPipes=JOB_PIPES_RETAINED_DISPOSABLE
process=SUSPENDED_PROCESS_WIN32_1314
failure=ORIGINAL_CROSS_IDENTITY_LAUNCH_FAILED_SUSPENDED_PROCESS_WIN32_1314
nativeResourcesConfirmedClosed=True poolBytes=12288 managedJoined=True
launchClose=CLOSED childClose=NOT_ATTEMPTED jobClose=CLOSED pipesClose=CLOSED
job=->->0
runtimeHandlesConfirmedClosed=False
authenticationHandleConfirmedClosed=True neverResumed=true qualified=False
```

The broker token had only the five recorded standard-user privileges and no
administrator group or restricting SIDs. Runtime had those five plus the two
authorized rights; both additional privileges were present but initially disabled.
The effective-token probe verified Runtime SID and the fresh authentication
association before the call. No separate AdjustTokenPrivileges enabling operation
was performed on Runtime; the existing API path remained unchanged.

Exact unchanged source boundary:
`M8Preparation.AcquireOfflineSuspendedProcess` -> `EtherPhaseAAtomic.CreateIntoOwner`
-> `PhaseA.Atomic.cs:634`, CreateProcessAsUserW with original retained intended
token, atomic Job attribute, selected three-endpoint handle list and suspended
creation flags. No CreateProcessW fallback, later PID lookup or alternate worker
factory was used.

**Result limit:** presence on a fresh Runtime primary token and an effective
Runtime thread token did not establish successful privilege handling by this
P-primary calling process. Microsoft describes required caller privileges and
temporary enabling, but 1314 does not expose which internal check failed. This
run does not isolate quota versus assignment, nor prove an enabling rule or
Runtime-primary result.
[CreateProcessAsUserW contract](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw).

The remaining native invariant is successful original factory acquisition from
a qualified calling-process security context while preserving the original
provisioner/actor custody. The implemented effective-R variant did not establish
it. A Runtime-primary host is not implemented/qualified by this evidence; this is
not labeled an external environment blocker or a new owner-approval requirement.
No second factory qualification was attempted under the one-qualification bound.

## Demonstrated cleanup defect, repair and adverse evidence

The native run exposed a test-helper error: after the runtime query handle's first
checked close succeeded, finally tested IsInvalid alone after SetHandleAsInvalid
and could attempt that numeric handle again. Its aggregate runtime closure field
was false. The exact error of the later close was not recorded, and no successful
per-handle Runtime close claim is substituted for that adverse field.

The final source now keeps explicit attempted/confirmed flags, latches the result
before invalidating the SafeHandle, and never calls a failed/ambiguous native close
again. An actual query-token handle test verifies exactly one successful native
close; an injected non-native failure verifies exactly one attempt and retained
failure. Both pass. The injected numeric sentinel is never used in a native API,
token identity or authority check. The original failed native evidence remains
unchanged; no factory retry was used to mask it.

The original M8 owner independently confirmed managed completion and closure of
the acquired launch token, Job and pipes, leaving **12288 logical outcome bytes**.
No child token existed. Final Job count was zero; this is not a new complete-child
`1 -> 0 -> 0` or `1 -> 1 -> 0` observation. Logical reservations are not measured
kernel memory or a persistent cross-process pool.

Because the runtime close field was adverse, rollback used the separate original
test-process exit observation and required native new-SID session/process checks
before removing the fixture. The journal records
`ORIGINAL_TEST_PROCESS_EXIT_WITH_ADVERSE_CLOSE_EVIDENCE`; it does not call process
exit an explicit CloseHandle success or erase original accounting evidence.
No failed close was retried during rollback.

The first qualification-host ExitCode property was null after timed waiting; its
numeric exit was not captured (`NATIVE_QUALIFICATION_EXIT=` in the raw ledger).
The enclosing transaction's **1** is observed separately. The final orchestrator
pins the process handle before waiting; a separate harmless PowerShell utility
that exits 7 verified numeric exit capture. That utility was not a factory or
worker qualification. No worker artifact was rebuilt or resumed.

## Checked rollback and independent readback

The administrator helper revoked exactly the two rights before later cleanup
checks. Its native new-SID session/process checks passed and it confirmed:

- Runtime, Broker and Legacy original SAM records removed.
- Exact new namespace removed; no user/profile tree was deleted.
- Full explicit existing account-rights policy snapshot restored exactly.
- Original C:\ SDDL unchanged; temporary SeRestore enabling restored and its
  token handle checked closed after provisioning and sealing.

Independent non-elevated readback exited **0** and confirmed all three names and
profile directories absent, namespace absent, policy snapshots equal, existing
C:\ security unchanged, and current <LOCAL_OPERATOR> host still non-administrator. No
permanent privilege assignment or newly created fixture resource remains reported.
Credentials stayed in the private P-protected DPAPI file, which was removed with
the namespace; no password/credential file was copied to evidence.

The existing synchronous-native-call supervision limitation remains. The outer
test-process wait/termination policy does not establish a hard deadline on native
calls already in flight or restart the original M8 deadline. Profile sealing ran
before original request preparation; no authorization budget was extended.

## Observed verification exits

Each script ran in a separate Windows PowerShell process. `$e` is the evidence
directory in the command above; scripts are under `scripts\t3-phase-a`.

| Command/check | Observed exit/result |
|---|---|
| LocalFixture.Provision.Tests.ps1 -EvidenceDirectory $e, rights RED | 1, missing assignment |
| Same test after implementation/final repair | 0, rights and four existing rollback cases |
| LocalFixture.Run.Tests.Unit.ps1 -EvidenceDirectory $e, final | 0, Initial/start/wait failure and original admin-helper interruption |
| EndToEnd.Tests.ps1 -EvidenceDirectory $e -LocalRuntimeGuardOnly, final | 0, actual ordinary-token denial and exactly-once query closure; modeled failed-close retention |
| LocalFixture.Run.Tests.ps1 -EvidenceDirectory $e, native transaction | 1; original native API returned 1314 |
| Reviewed administrator Initial / Seal / Rollback wrappers | 0 / 0 / 0 |
| ManagerPreparation.Tests.ps1, original host | 0 |
| FixedWorker.Tests.ps1, original host | 0, existing 15-scenario/five-operation in-process regression |
| Independent rollback readback | 0 |
| Attempt to reuse completed one-shot evidence | 1, expected pre-UAC rejection |
| git diff --check | 0 |

Manager/fixed-worker regressions first exited 1 inside the distinct tool sandbox
(`AUTHORITY_OPEN_UNVERIFIED` / fixture invocation failure); their raw errors are
retained. Both passed under the original non-elevated host. These passing
regressions preserve prior controls; they do not claim new protected cross-process
acceptance. The separate legacy admission evidence was not relabeled or rerun.

## Exact identities and preservation artifacts

Evidence root:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-runtime-rights-1daafb8545574bf78b3237b7211733de`.
This is local evidence, not an independent backup. It contains raw logs/journals,
before-images, actual copied administrator helper identities, current source
identities, full policy snapshots, independent readback and outcome evidence.

Task-only review patch: `CP06-runtime-rights-source.patch`, 61616 bytes, SHA-256
`8fd22cd3943c1d424575fb848d95ad76a3a2d23f000ee5270ad12c8311c1e12e`.
It compares the four exact pre-task before-images and includes all three new
files; earlier dirty changes were preserved. Patch headers contain local paths.

| Final source | Flat-file SHA-256 |
|---|---|
| LocalFixture.Provision.ps1 | bf493e1b900f416bc63cd869d22ed2649fee4d59da0c92fc2efb2ac997bb1d6d |
| LocalFixture.Provision.Tests.ps1 | be6af4086c5f898ff9303d5ba58363b770668af40e06b5c0a5c8d6c202487997 |
| LocalFixture.Tests.cs | a9fff6809ff2400208023f71cf065af1ba4d6427cba6632da554d97d60cb2573 |
| EndToEnd.Tests.ps1 | ac7d3dbbd6c5476dcbcf19a6f71ba69459490538d0c1b85708f142b46746a750 |
| LocalFixture.Privileges.Tests.cs | 8098d681953f529f81d15db9cd373ee8f16d70824b86cb9666ce3893f21ac5bd |
| LocalFixture.Run.Tests.ps1 | 0d4c37d41dc09a028f605b2ab5ec7c72f2e1e7c06ea6ddae6c6d6644f53a6e22 |
| LocalFixture.Run.Tests.Unit.ps1 | 1cbd3233261a0a4079d72c707721d8164f4e5cfb10ae874ebd8dad9c9044f497 |

Names above have prefix `PhaseA.M8.`. Final source includes the post-native close
and exit-capture repairs, verified by focused tests, not by another privileged
launch. Final source hashes must not be presented as the exact pre-repair native
test version. The copied administrator helper/LSA/wrapper files used by the actual
run are separately hashed in `executed-administrator-helper-identities.json`.

Add-Type compiled the test code; there is no new worker executable. The available
Framework64 csc.exe has file version 14.8.10001.0 and SHA-256
`eca02e6b15cde93009a59a3d129d5a77fb5008f2e1cf62cf573b6737c747ecc3`;
the actual compiler subprocess identity was not independently traced. The shell
and compiler file identities are recorded separately. No Roslyn/frozen-worker
reproducibility claim is substituted for these test compilation observations.

All four exact frozen artifact paths/sizes/hashes are rechecked in
`frozen-artifacts.json`. The designated 207360-byte PhaseA.FixedWorker.exe remains
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`.
These are whole-file hashes, not Authenticode image digests. WA final approval,
IA and PS remain pending; no production claim, setup permit, dispatch, deployment
or activation was authorized or performed.
