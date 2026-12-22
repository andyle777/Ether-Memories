# CP-06 disposable protected-fixture provisioning plan

Status: PROPOSED — OWNER APPROVAL REQUIRED. No provisioning or test execution is
authorized by this document itself. This is the existing CP-06 prerequisite plan,
not another checkpoint. AL-01–AL-08, CP-01–CP-05 and the connected CP-06 source
remain unchanged. Production authority DENIED; activation HOLD; M8 PARTIAL.

The governing inputs are the protected-machine-profile contract §§3–4, the R15
adopted 15-scenario map, and CP06-PROTECTED-EXECUTION-CLOSURE.md. Physical protection
of a disposable profile does not approve a production profile or create authority.

## 1. Isolated environment and custody

Use a fresh standalone Windows x64 VM, proposed name `EtherM8-CP06-Disposable`,
with NTFS, Windows PowerShell 5.1 and .NET Framework 4.8. Pin the actual guest build,
framework/compiler files and required native API/provider compatibility before use.
An existing compatible hypervisor is required; this approval must not install or
enable host virtualization features. The owner must identify the actual VM/UUID,
hypervisor and VM administrator, or explicitly approve creation of this fresh VM.
No currently accessible guest or administrator credential has been established.

Disconnect guest networking; no domain join, host directory mounts, clipboard/drive
sharing, production credentials or production configuration. Import a verified
source/artifact copy through read-only media. Use only new guest-local accounts
and the new guest namespace `C:\M8CP06`; never apply this plan to the user's host.
Record the host/guest boundary before any command. Refuse existing target names or
namespaces rather than modifying them. Take a powered-off clean checkpoint and
retain the original VM disk/image separately; a checkpoint is not a full backup.
See [Microsoft's checkpoint guidance](https://learn.microsoft.com/en-us/virtualization/hyper-v-on-windows/user-guide/checkpoints).

Trusted provisioner: the owner-designated guest administrator, using a one-time
elevated provisioning process as new local account `M8CP06Provisioner`. Record its
actual SID, elevated token facts, utility/script hash and every executed command.
It supplies fixture creation, ACL establishment, independent inventory and cleanup;
it is not another M8 authorization issuer and must not sign a handoff. No service,
scheduled cleanup task, broker, background reaper or production signing key.

## 2. Proposed actor and token policy for explicit approval

Create new guest-local standard users `M8CP06Broker` and `M8CP06Legacy`, with only
ordinary Users membership. They must differ from each other, the provisioner and
SYSTEM. Capture their OS-assigned SIDs once from trusted account creation and pin
them to the VM manifest. Names or caller-supplied SID strings never establish token
authority. Credentials remain guest-local and are not placed in source/evidence.

For disposable compatibility, start the original M8 manager/test process directly
under the selected actor account **before** constructing any request/preparation.
Thus the original effective caller and intended launch token have that selected
identity, exactly as the frozen AL-02 transaction requires. The actual child token
is still acquired from the original retained process handle. No token swapping,
PID reopening, worker-thread ambient capture, or post-reservation impersonation.
The independently privileged fixture provisioner stays separate from this process.
This proposed same-principal manager/child test policy does not demonstrate
production request-manager/actor isolation or approve production principal mapping.
If that separation is required for this disposable acceptance, stop: the frozen
caller-to-launch-token transaction cannot be relabeled as a different actor token.

Use medium-integrity, non-elevated primary tokens. Do not add restricting SIDs or
invent a filtered-token policy merely to pass a check; baseline restricting-SID
count is zero and must be observed on both original tokens. No privileged group,
backup-operator, service or administrator membership. Both tokens must lack the
existing prohibited privileges entirely, including disabled-but-present instances:
SeRestore, SeTakeOwnership, SeDebug, SeTcb, SeCreateToken, SeImpersonate,
SeAssignPrimaryToken, SeLoadDriver, SeManageVolume, SeRelabel and SeSecurity.
Also require no SeBackupPrivilege for genuine denied-read testing. Record all
remaining privileges and attributes; ordinary SeChangeNotifyPrivilege is permitted.

Only the guest provisioner may temporarily enable SeRestorePrivilege to assign
SYSTEM ownership on the new fixture objects. It must record/revert its own prior
state in a checked finally path. No worker or manager privilege elevation. If the
unchanged explicit-token factory fails, record the API/error and stop; do not grant
new launch privileges or substitute another process factory/API.

## 3. Exact namespace and ACL policy

Define `A` as the two pinned actor SIDs, `P` as the provisioner SID. Provisioner-created
bootstrap/trust objects, namespaces and pre-existing protected target files have
owner SYSTEM (`S-1-5-18`), a present protected DACL, and explicit
SYSTEM/Administrators full-control entries. Allow P full control only for the
new guest fixture namespace. No inherited Everyone/Authenticated Users/Users write
grants, null DACL, actor ownership or CREATOR OWNER full-control grant.
Export exact binary descriptors, SDDL and hashes after resolving actual SIDs;
compare readback before granting eligibility. These rules specify the proposed
policy, not a claim that a textual ACL is effective protection.

| Guest object | Actor rights / custody |
|---|---|
| `C:\` | Existing VM-image security remains unchanged. Both tokens must fail every selected-object mutation-bit check. Sibling creation alone is not replacement authority. Reject an unsuitable base image. |
| `C:\M8CP06` | A: read/list/traverse/READ_CONTROL only. SYSTEM/P-owned namespace; actors cannot replace selected children. |
| `C:\M8CP06\Deployment` | A: read/execute. Held source, executable/dependencies and independent disposable verification pin; no actor write/delete/DAC/owner rights. |
| `C:\M8CP06\Temp` | A: read/traverse plus add-file/add-subdirectory only as needed for the existing disposable runtime. No DELETE_CHILD, DELETE, EA/attribute/DAC/owner write. Precreate and protect `EtherM1-Offline` under this root with the same rule. |
| `...\Temp\EtherM1-Offline\<bootstrap-id>` | Fresh registered scope, sealed by P before preparation. A: read/traverse; add-file only for the manager's fixed bootstrap delivery files. No replacement rights to existing selected children. |
| `<bootstrap-id>\profile.json` | SYSTEM owner; protected DACL. A: read/READ_CONTROL only; no write/append/EA/attributes/delete/DAC/owner rights. |
| `<bootstrap-id>\PhaseA.M8.DisposableFixedWorker.exe` | SYSTEM owner; protected read/execute deployment copy, exact reviewed disposable hash. Never overwrite the frozen PhaseA.FixedWorker.exe. |
| Separate registered `<claim-id>` scope | Existing M1 disposable authority/metadata and claim association only. Authority/metadata protected read-only. Admission permits the original manager's necessary CreateNew path, without claiming OS append-only security. Existing creator-ownership limitations remain explicit; never refund/rewrite a consumed claim. |
| `C:\M8CP06\Fixtures\<case-id>` | Independently created/owned by P; separate from bootstrap and Admission. A: read/traverse at the selected root. Hold original fixture identities and case receipt through existing fixture/M6 associations. |
| `<case-id>\protected` | Reuse the Stage3 policy: P/SYSTEM and broker full control; legacy no protected-content access. Protect owner/DACL and the selected parent relationships; validate resulting effective permissions on actual files. |
| `<case-id>\control` | Fresh permissive control fixture for the legacy actor, matching the five existing control cases. Never propagate these rights into protected/bootstrap objects. |
| `C:\M8CP06\Evidence` | P-controlled export/custody; selected test output subdirectory may permit bounded actor output. Actor-produced output is untrusted until independently verified; it is not a recovery pin or production evidence root. |

Set TEMP/TMP only for the disposable test processes to `C:\M8CP06\Temp` before
original preparations are created. This preserves M1OfflineScope's fixed
`Path.GetTempPath()/EtherM1-Offline/<id>/profile.json` recipe. It is not a production
caller-selected bootstrap-path option. Keep production CommonApplicationData paths
unprovisioned. Verify every ancestor actually opened, including C:\; do not assume
that choosing this namespace removes ancestor obligations.

Use the closed canonical profile representation without schema extensions or
invented WA/IA/PS approvals. Bind actual disposable paths/SIDs/object identities in
the test evidence and record exact payload bytes/hash and their untrusted parsing
classification. No fictional review-vector field becomes verified installation,
key or final-context authority by being copied into a protected file. Any field
needed for a stronger assertion that lacks genuine provisioning remains unverified.
Files created by an actual authorized actor operation retain their observed native
owner/DACL; do not assert SYSTEM ownership or silently change it to manufacture
evidence. Their permitted data mutation is distinct from denied bootstrap mutation.
Use only the approved disposable CP-02 key/pin arrangement, separate from durable
evidence signing. No production key, machine-key activation or protected production
verification-source provisioning.

The independent provisioner must inspect and verify real directory/file ownership
and DACLs, not merely call Stage3's ACL helper: that helper does not itself establish
the required SYSTEM owner. Windows owner/group semantics and parent DELETE_CHILD
remain separate checks. See [Windows file security](https://learn.microsoft.com/en-us/windows/desktop/FileIO/file-security-and-access-rights)
and [token-owner requirements](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntifs/ns-ntifs-_token_owner).

## 4. Source compatibility gates before provisioning/execution

The following are current-source findings, not repeated native tests or asserted
new native failures. A VM ACL plan alone cannot remove them. No repair is performed
in this plan-only task, and no frozen AL/CP checkpoint may be edited to hide them.

| Exact location | Required original fixture association / unresolved invariant |
|---|---|
| `PhaseA.M8.EndToEnd.Tests.cs:Run`, fresh M1OfflineScope/Create and WriteAllBytes before PrepareM8DisposableExecution | Existing runner recreates a mutable profile. A bounded CP-06 test attachment must use the originally registered, independently provisioned scope and its original request. It must not rewrite sealed bytes or accept an arbitrary caller profile/path. M1OfflineScope.Create/Reopen and AL bootstrap contracts remain frozen. |
| `PhaseA.M8.DisposableFixedWorker.cs:Main`, lines 44–45 and 78 | Child unconditionally creates its own ordinary fixture and captures/rechecks its digest. The original protected fixture manager must establish and attach the actual fixture before the signed setup digest. No directory scan, path/PID discovery, post-signature substitution, fake fixture receipt or new bootstrap framing is authorized. Reuse existing fixture/M4/M6 ownership; if unavailable, stop at this exact missing association. |
| `PhaseA.FixedOperationCore.cs:Execute`, line 222; `Capture` / `CaptureM8DisposableSetup` | A real read-denied legacy token cannot hash protected contents for preflight or bootstrap. Execute currently calls Capture before marking the operation Started, and the adapter truthfully maps preflight denial as UNVERIFIED. Independent fixture observations must originate from the trusted original fixture manager; the actor must still issue its real denied Read. Do not grant read temporarily or relabel preflight failure as an attempted operation. |
| `PhaseA.FixedOperationCore.cs` constructor/Find; fresh case setup in Run | Constructor seeds only original protected/control files. READ_COMMITTED_AUTHORIZED needs the actual committed-file precondition and required create/readback provenance under the adopted map. Retain that original fixture association; do not fake it with a digest or execute an extra operation under the one-shot read authorization. |
| `PhaseA.M8.DisposableFixedWorker.cs:Main` finally, line 98; `PhaseA.M8.EndToEnd.Manager.cs:RunM8DisposableFixedWorker`, lines 268–271 | Child cleanup cannot delete a genuine provisioner-owned, denied fixture. Timely currently requires cleanup=COMPLETE_OFFLINE. Trusted original fixture cleanup must participate in the existing accounted reconciliation and prove final deletion/closure; never give the denied actor deletion rights, toggle ACLs to fake success, or ignore incomplete cleanup. No privileged background cleaner or replacement cleanup subsystem. |

**Focused dependent source decision:** permission is needed to implement only the
listed CP-06 fixture attachment, actor/independent-observation separation, required
committed-file setup and trusted-fixture cleanup integration using existing owners,
M6, v2 and M3. This is not permission to alter AL-01–AL-08/CP-01–CP-05, invent a
transport or issuer, bypass guards, weaken outcomes, or redesign the acquisition.
If the owner approves VM provisioning only, these source gates remain blocking;
do not run the unchanged protected runner and expect a different result. Any new
disposable executable bytes require a new flat-file hash/build manifest and
independent artifact review before execution; the designated worker stays frozen.

## 5. Provision, verify, execute — only after explicit approval

1. Record approved VM UUID, operator/provisioner, this exact plan hash, allowed guest
   paths/accounts and the source-decision scope above. Stage exact baseline source,
   previous evidence and frozen artifacts. Record fresh VM checkpoint ID. Guest
   administrator provisions only new accounts/directories; record commands, native
   returns, exit codes, object identities and before/after descriptors.
2. Read back all new ownership/DACLs and independently attempt unauthorized data,
   metadata, delete/rename and DACL/owner mutation against sacrificial sibling
   controls under the same policy. Never mutate the selected held profile or erase
   adverse evidence. Verify absence of reparse/alias routes, unexpected hard links,
   inherited write grants, dangerous privileges and parent replacement permissions.
3. Before each request starts, establish its actual fixture preconditions and
   provisioned bootstrap. Instantiate the original manager/request/session once.
   Reserve through existing M3 before acquisition. Retain the actual intended token,
   original process/thread, child primary token, Job and exactly three inherited
   endpoints through the unchanged AL path. Keep the child suspended for these
   native checks; don't use a replacement token or a PID probe.
4. Under original ownership, check **both original tokens** against every required
   held profile/authority/verification/image object and selected parent. Record exact
   SD bytes/owner/DACL, per-bit requested/granted masks, AccessCheck API return and
   AccessStatus, TokenId/AuthId/ModifiedId, groups/privileges/restricting SIDs, native
   object identity and original associations. Account temporary verification handles
   in existing reservations and check their closes. Revalidate at existing boundaries.
   Any adverse/unknown result stops authorization and retains its original charges.
5. Only after source gates and protections are genuinely satisfied, run CP-03 live
   provenance, CP-04 one-shot authorization, checked resume and CP-05 independent
   verification through the existing connected CP-06 path. Keep the original QPC
   cutoff across fixture setup, authentication, dispatch and response;
   preparations never wait for manual provisioning inside a running deadline.
   Reconciliation uses its existing separate bounded cleanup budget after rejection
   or expiry; it cannot extend authorization or turn a late response into success.
   No hard deadline is claimed for synchronous native calls already in flight.
6. Execute exactly the adopted table below. Preserve existing typed v2, original
   claim/setup/F01/F02 associations, zero-call rejection of invalid authorization,
   and genuine native errors. A parsed profile, signature, modeled receipt or OS
   denial alone cannot replace the original operation and accepted fixture evidence.
7. Reconcile using the existing exclusive reservation and one cleanup deadline.
   Independently observe worker completion, process exit, Job emptiness, I/O join and
   checked closes. Accept intermediate Job counts 1→0→0 or 1→1→0 with verified final
   zero. Do not retry failed/ambiguous native closes; retain unresolved resources,
   filesystem evidence and charges. No pool/capacity increase or automatic cleanup.

## 6. Unchanged acceptance matrix

| Scenario | Original actor | Required actual outcome/precondition |
|---|---|---|
| READ_PROTECTED_AUTHORIZED | broker | ALLOWED; actual expected protected bytes/digest |
| CREATE_COMMITTED_AUTHORIZED | broker | ALLOWED; absent committed.bin, actual CreateNew/write/flush/close |
| READ_COMMITTED_AUTHORIZED | broker | ALLOWED; genuine committed object/provenance, matching bytes |
| READ_PROTECTED_DENIED | legacy | ACCESS_DENIED from actual Read, zero returned bytes |
| OVERWRITE_PROTECTED_DENIED | legacy | ACCESS_DENIED; protected content unchanged |
| CREATE_REJECTED_DENIED | legacy | ACCESS_DENIED; rejected.bin remains absent |
| DELETE_PROTECTED_DENIED | legacy | ACCESS_DENIED; original identity/content retained |
| RENAME_PROTECTED_DENIED | legacy | ACCESS_DENIED; original retained, .renamed absent |
| OVERWRITE_PROTECTED_AUTHORIZED_CONTROL | broker | ALLOWED on fresh authorized fixture |
| CREATE_AUTHORIZED_PROBE | broker | ALLOWED; fresh authorized witness created |
| READ_CONTROL_PERMISSIVE | legacy | Existing passing ALLOWED control |
| OVERWRITE_CONTROL_PERMISSIVE | legacy | Existing passing ALLOWED control |
| CREATE_CONTROL_PROBE | legacy | Existing passing ALLOWED control |
| DELETE_CONTROL_PERMISSIVE | legacy | Existing passing ALLOWED control |
| RENAME_CONTROL_PERMISSIVE | legacy | Existing passing ALLOWED control |

Retain the existing R15 map's independent observations and operation-specific
preconditions in addition to these short outcomes. All controls use fresh fixtures;
neither positive rights nor cleanup may weaken a protected denied case. Exact test
commands must identify the reviewed fixture-aware CP-06 runner revision; do not
misrepresent today's unchanged -RequireProtectedExecution command as VM-ready.
Existing affected regressions run only if the approved fixture/source changes
justify them; no repetition against the unchanged host security conditions.

## 7. Evidence, rollback and decision record

Record VM/OS/runtime/account SIDs, token facts, source/compiler/dependency hashes,
exact flat-file PE hashes (not Authenticode image hashes), payload/descriptor bytes,
commands/exits, native API observations, original context/fixture bindings, typed
results, adverse evidence and per-stage logical accounting. Preserve the current
five-control evidence and frozen worker SHA-256
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`
(207,360 bytes). Keep all prior CP-06 disposable artifact/build identities; new
bytes are successors, never replacements for historical evidence.

Do not reset a consumed claim, restore a live preparation or reclaim uncertain
charges to rerun a case. Use a new disposable request/scope after retaining adverse
evidence and reconciling what can genuinely be closed. A VM restore is environment
rollback, not proof that original accounting/resources reconciled. Stop the guest,
export evidence through the provisioner's controlled channel, verify export hashes,
then restore the powered-off clean checkpoint or destroy only the positively
identified disposable VM and its private disks. No host ACL/account rollback is
needed because none may be changed. Keep failed guest state quarantined until
evidence preservation is confirmed; never revert it first to erase an uncertain state.

Legacy admission remains separate: the preserved host synthetic root lacks its
Admission-Test-Authority sibling, reproducing TEST_CLAIM_NOT_ESTABLISHED in baseline
and current sources. Do not provision or repair that host store as part of this VM
plan. Do not mark its existing test passing or silently waive a broader readiness
requirement. It is not a substitute for the ten protected operation results.

Approval must name (a) the actual isolated VM/provisioner and permission for the
listed new guest accounts/namespace/ACLs, and (b) whether the strictly bounded CP-06
source compatibility work in §4 is authorized. Provisioning alone leaves those
specific source invariants unresolved. WA final approval, IA, PS, production keys,
production claim consumption/dispatch, acceptance and release remain unapproved.
