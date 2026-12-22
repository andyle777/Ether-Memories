> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 native local qualification result — 2026-12-18

**Configuration rejected: the approved non-elevated caller cannot launch the
separate disposable identity through the existing explicit-token factory.**
Windows returned `1314` (`ERROR_PRIVILEGE_NOT_HELD`). Checked reconciliation and
fixture rollback completed. The ten protected acceptance scenarios remain
unexecuted. CP-06 and M8 remain PARTIAL; production DENIED; activation HOLD.

## Authority and preserved baseline

The authoritative branch is `dev/v0.8.0-t3-m8-production-candidate`, HEAD
`4a995725b753d9258dd4783fab406c1719093d9d`, including its existing uncommitted work.
The original local approval packet remains byte-identical:
`CP06-NATIVE-LOCAL-FIXTURE-APPROVAL.md`, SHA-256
`be342ea1708d644d9b098cb1a28be6492a61e03b2cf10fcef3f1dccb88c8c794`.
That packet expressly requires recording failure to acquire the original
explicit-token child, rather than granting actor privileges or substituting a
launch API. Administrator authority was used only for new-object/account
provisioning and its checked rollback. No production authority was provisioned.

Evidence directory (local, not an independent backup):
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-local-qualification-c91bdf765ba74255a797534e19c86d19`.
Raw command output, descriptors, journals, before-images, source identities and
artifact hashes are retained there. Encrypted account credentials were kept only
inside the private fixture namespace and were removed during rollback; no
password or credential file was exported into this evidence directory.

## Actual identities, provisioning and custody

- Trusted operator: `<LOCAL_HOST>\<LOCAL_OPERATOR>`, SID
  `<LOCAL_ACCOUNT_SID_1001>`. Read-only UAC verification
  confirmed the same SID with administrator membership effective. Runtime used
  its non-elevated token, as specified by the local packet.
- Fresh namespace: `C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86` on
  NTFS. Native new-only directory creation refused existing objects. Actual
  readback confirmed SYSTEM ownership and protected DACLs on the root, Temp,
  Evidence, Secrets and private credential file. Actors received RX on the
  selected public directories; Secrets allowed only SYSTEM, Administrators and
  the original provisioner. Existing `C:\` security was not modified.
- Fresh standard users: `EM8CP06Broker` SID
  `<LOCAL_ACCOUNT_SID_1005>` and `EM8CP06Legacy` SID
  `<LOCAL_ACCOUNT_SID_1006>`. Native membership readback
  confirmed Users membership and no Administrators membership for both.
- Temporary enabling of the provisioner's already-held SeRestorePrivilege was
  restored and its native token handle explicitly checked closed before runtime.
  No local security-policy grant or persistent privilege change was made.
- An initial helper attempt rejected a 52-character account description before
  creating either account. Its original journal and source snapshot are retained
  in `initial-attempt-1`. The empty newly created namespace was removed using
  checked native `RemoveDirectoryW`. The description was shortened to
  `Disposable Ether Memories CP-06 actor`; the repaired helper completed initial
  provisioning. This first failure is retained, not rewritten as a success.

## Implemented source scope

No production C# ownership, bootstrap, handoff, accounting, admission or
reconciliation implementation changed in this transaction. Of the 354 previously
recorded script/source files, 353 remain byte-identical. The existing test runner
has the bounded qualification branch below; three new test/provisioning files
were added. The exact old runner was preserved and verified against its recorded
SHA-256 `a6d1d57c43e0a8f7423e0f99179270cdce38dbf7c1146eca8b8e6d9121da2a23`.

| Source under scripts/t3-phase-a | Change | Bytes | Flat-file SHA-256 |
|---|---|---:|---|
| PhaseA.M8.EndToEnd.Tests.ps1 | `-LocalQualification`: private input/custody checks; original SAM SID association; compile and enter existing M8 owner; restore process TEMP/TMP | 5927 | c3b497ca8a959a3ef09d2ac38382bef5f8fd433f5d7482fd71b9c3c25e8b6a40 |
| PhaseA.M8.LocalFixture.Tests.cs | `Qualify`: authenticate actual fresh actor, prepare under its effective identity, revert caller, use original manager launch-token/Job/pipe/process/child APIs, never resume, reconcile and explicitly close external authentication handle | 7153 | 7e10c9ab6e30753d43315beb4ed5ed5e6618e9efd52bef07d10d661f66b254f6 |
| PhaseA.M8.LocalFixture.Provision.ps1 | Fixed new-only namespace/accounts; protected descriptors; original SID journal; checked privilege restoration; bounded, resumable rollback | 13529 | b1779dfe63c4ea0b2bd2db8449e9e93d248fdaf56aff1b1d930280cd3d8b3a54 |
| PhaseA.M8.LocalFixture.Provision.Tests.ps1 | Actual rollback body with modeled SAM operations and actual disposable filesystem faults/substitution tests | 5671 | 7ff11c0c99742993560cb0a0477873cdcff412a18b8e296135792644b069a36a |

The task-only before/after source patch is
`CP06-local-qualification-source.patch` in the evidence directory, 33652 bytes,
SHA-256 `79982f8624beead6cbe54477f36ff1220688991a0f4afc04579c6de428321e88`.
It includes the existing runner delta and complete new files, preserving all
earlier dirty changes. It is a review artifact with local absolute paths.

Independent source review identified two rollback defects before host mutation:
pre-runtime partial provisioning was not recoverable, and cleanup could not
resume after a partial account/tree removal. Journaled partial-state rollback
and original-SID/attempt checks repaired these defects. Four behavioral cases
now pass; their SAM failures are modeled, not claims of observed Windows SAM
failure. Native actual rollback was separately verified below.

## Exact failed acquisition and remaining prerequisite

From the authoritative worktree, the actual command was:

```powershell
powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory <LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-local-qualification-c91bdf765ba74255a797534e19c86d19 -LocalQualification
```

Observed exit: **1**. Original-manager observations:

```text
prepare=BOOTSTRAP_PARSED_UNVERIFIED
intended=LAUNCH_TOKEN_RETAINED_DISPOSABLE
intendedSid=<LOCAL_ACCOUNT_SID_1005>
intended tokenId=000000000f023831 authenticationId=000000000f023675 type=1 modifiedId=000000000f0236b3
jobPipes=JOB_PIPES_RETAINED_DISPOSABLE
process=SUSPENDED_PROCESS_WIN32_1314
failure=ORIGINAL_CROSS_IDENTITY_LAUNCH_FAILED_SUSPENDED_PROCESS_WIN32_1314
nativeResourcesConfirmedClosed=True poolBytes=12288 managedJoined=True launchClose=CLOSED childClose=NOT_ATTEMPTED jobClose=CLOSED pipesClose=CLOSED
job=->->0
authenticationHandleConfirmedClosed=True neverResumed=true qualified=False
```

Source boundary: `PhaseA.M8.ManagerPreparation.cs`,
`AcquireM8OfflineSuspendedProcess` (line 762) ->
`M8Preparation.AcquireOfflineSuspendedProcess` (line 203) -> existing atomic
factory `PhaseA.Atomic.cs`, `CreateIntoOwner` (line 603),
`CreateProcessAsUserW` (line 634). The original retained primary token and selected
three endpoints were used; there was no fallback to `CreateProcessW`, later PID
lookup, alternate process factory, or privilege grant.

The actual non-elevated host token lacks SeIncreaseQuotaPrivilege and
SeAssignPrimaryTokenPrivilege. Microsoft documents that CreateProcessAsUserW
typically requires the former and may require the latter. Error 1314 does not
isolate which privilege was decisive; this test establishes the unsupported
caller configuration, not an individually isolated privilege diagnosis.
[Microsoft CreateProcessAsUserW contract](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw).

The genuine intended token was the separate standard actor, with no administrator
group, no restricting SIDs, and only the recorded standard-user privileges. The
native caller token capture and manager retention succeeded. No actual child
token was acquired, no child resumed and no operation core was invoked. This
qualifier does not claim that all deeper profile objects or both original tokens
have passed protected execution policy. The legacy actor was not attempted after
the first native prerequisite failed.

**Exact unmet invariant:** a privilege-compatible runtime caller must create the
original suspended child through the unchanged explicit-token factory, while
preserving separate actor identity and approved custody. The approved runtime
configuration cannot establish that invariant. The current decision permits
administrator provisioning/sealing only; changing runtime elevation/custody or
granting privileges requires a focused owner decision before that dependent work.
No such change was applied. Repeating the protected matrix under unchanged
conditions would not provide missing evidence.

## Accounting, reconciliation and rollback

Original M8 reconciliation joined the managed worker and explicitly confirmed
closure of its acquired launch token, Job and pipes. It observed final Job active
count zero. There was no child, so this run does not claim either complete-child
intermediate Job sequence. The existing `1 -> 0 -> 0` and `1 -> 1 -> 0` evidence
and acceptance policy remain unchanged. All live native resource reservations
from this attempt were released; **12288 logical bytes of outcome evidence**
remain recorded in the original pool snapshot. These are logical reservations,
not measured kernel memory or a persistent cross-process pool.

The separate LogonUser authentication handle was explicitly checked closed and
the original caller was successfully restored. Cleanup evidence is in
`qualification-cleanup.json`, with native closure, authentication closure and
never-resumed all true. Existing uncertainty retention semantics were not
changed. Synchronous native calls already in flight retain their existing timeout
limitation; no hard native-call deadline is claimed.

Only after these confirmations did the reviewed administrator helper roll back
the exact created SIDs and namespace. `provision-state.json` records both account
removals and namespace removal complete. Independent `rollback-readback.json`
confirms both SAM identities absent, the namespace absent and C:\ security
identical to its original SDDL. Neither actor profile directory existed; no
profile directory was deleted. Existing accounts, directory ACLs and user files
were not modified. No unresolved native resource or newly created fixture object
is reported by this attempt; the adverse outcome and logical evidence remain.

UAC helper launches returned process IDs and their completion was observed via
original journals and independent OS readback. Direct native helper process exit
codes were not captured; a successful journal is not reported as a captured exit
code. The initial description error and its rollback remain separate evidence.

## Behavioral verification and observed exits

Commands below ran in separate disposable Windows PowerShell processes from the
authoritative worktree. `$e` denotes the evidence directory above.

| Command / check | Exit | Classification and observed result |
|---|---:|---|
| Read-only `Local-ReadOnly.ps1` in evidence directory | 0 | Native identity, privilege, NTFS, collision and existing-root security inventory |
| `powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.M8.LocalFixture.Provision.Tests.ps1 -EvidenceDirectory $e` (initial model) | 1 | Fault model incorrectly raised a terminating error despite SilentlyContinue; repaired model to match cmdlet nonterminating error semantics |
| Same rollback test, repaired | 0 | Four modeled SAM / actual disposable filesystem cases: pre-runtime partial, interrupted account removal, interrupted tree removal, foreign SID substitution |
| `powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory $e -FixtureGateCase provisioner-bind` | 0 | Compilation and original same-user provisioner association/checked cleanup; not an elevated/protected execution claim |
| Non-administrator Initial invocation of provisioning helper | 1 | Expected ORIGINAL_APPROVED_ADMINISTRATOR_REQUIRED; no host mutation |
| `powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory $e -LocalQualification` | 1 | Actual cross-identity acquisition rejected by native error 1314; actual reconciliation succeeded |
| EndToEnd runner `-FixtureGateCase` with all 25 cases from the unchanged approval packet's verification command | 0 | Existing attachment, denied-read, committed-file, cleanup, binding, capacity, foreign/concurrent/deferred/uncertain-close and provisioner association regressions; modeled/injected and ordinary disposable filesystem evidence, not the ten protected scenarios |
| `powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.M8.ManagerPreparation.Tests.ps1` | 0 | Original token/manager/request ownership, accounting/capacity, deadline, reconciliation and mandatory admission denial regressions |
| `powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.FixedWorker.Tests.ps1` | 0 | Existing in-process five-operation / 15-scenario entry, replay and output regressions; not new protected cross-process acceptance |
| `git diff --check` | 0 | Existing tracked source whitespace check; warnings retained separately |
| PowerShell parser on all three changed/new PS scripts | 0 errors | Source parses; no native activation |

Raw outputs and exact status labels are in `exits.txt` and the corresponding logs.
The five prior passing control operations and the separate reproduced legacy
admission failure retain their original evidence; neither is relabeled by this
qualification attempt. No broad AL/CP rerun or full protected-matrix completion
is claimed. The ten protected acceptance cases remain unmet because acquisition
cannot establish the prerequisite child. The legacy admission issue therefore
does not supersede the currently demonstrated earlier blocker.

## Frozen artifacts

All four artifacts were rehashed at their original exact paths. No worker
executable was rebuilt or resumed in this transaction. Add-Type compiled the
test sources in the disposable PowerShell process.

| Artifact (exact path in frozen-artifacts.json) | Bytes | Unchanged flat-file SHA-256 |
|---|---:|---|
| Designated PhaseA.FixedWorker.exe | 207360 | 7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce |
| Prior connected disposable fixed worker | 64000 | 2c8b97730bc5d59b3589bceb1b468f21fc12a7023eda21d48f29560fef031db8 |
| Prior CP-05 disposable verifier | 45056 | 24263df6657285ef2ee6e4a848c13b6a5e6f4ce2dfc028f98f6ee6d2618395c1 |
| Prior source-only disposable successor | 389632 | 5d5f6edea9fd41e998305baa0c9a68b783e3340711436ad7d7fd526b88baa5fe |

These hashes are whole-file hashes, not Authenticode PE image digests. WA final
artifact approval, IA and PS remain pending. No installation, production signing,
claim consumption, production dispatch or release acceptance occurred.
