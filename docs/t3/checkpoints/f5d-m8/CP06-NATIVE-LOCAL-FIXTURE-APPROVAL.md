> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 native local fixture: source result and focused owner approval

2026-12-18. **Source association implemented and ordinary disposable behavior
verified. Local protected provisioning/execution NOT APPLIED.**
Production DENIED. Activation HOLD. WA final approval, IA and PS remain pending;
CP-06/M8 remain PARTIAL. No CP-07, VM installation or rented infrastructure.

## Controlling contract: a VM is not mandatory

The original [protected-profile contract](M8-PROTECTED-MACHINE-PROFILE-CONTRACT.md)
section 1 specifies:

> single-host, local Windows, administrator-provisioned machine configuration

It also identifies the bootstrap source as configuration installed by a
**separately authorized local administrator**. Section 3 requires actual owner,
protected DACL, effective-token/privilege and parent-replacement verification, and
says that no broad changes to ProgramData/volume-root ACLs are authorized. Section
4 retains original manager, claim, setup, genuine acquisition and final-context
associations. None of those conditions names a VM or hypervisor.

The original durable-evidence contract, adopted-requirement disposition and native
validation proposal likewise contain no VM mandate. Their native evidence,
independent recovery, failure retention and acceptance conditions remain intact.
The later CP06-DISPOSABLE-FIXTURE-PROVISIONING-PLAN.md selected an isolated VM for
test custody; that environment choice was not an original M8 security requirement.
The latest owner decision supersedes that choice. Its old identity/evidence and
the VirtualBox/storage reports remain historical, byte-identical records.

Native Windows mechanisms are therefore a permitted candidate, subject to the
same checks. Windows edition or a newly protected leaf does not prove those checks
pass. The earlier 160 GiB VM workspace / 80 GiB image-backup dependency applies to
the terminated VM option; no reduced VM budget or weaker VM rollback is adopted.

## Implemented source association

The existing `M8OriginalFixture` now owns provisioner context resources inside its
already reserved 8 MiB fixture envelope in the original M3 pool. No new accounting
pool, acquisition owner, protocol, authorization issuer or privileged service was
introduced. Three files changed, with before-images and successor hashes retained:

- `PhaseA.M8.EndToEnd.Manager.cs`.
- `PhaseA.M8.FixtureIntegration.Tests.cs`.
- `PhaseA.M8.EndToEnd.Tests.ps1`.

`PrepareM8DisposableProvisionedFixtureExecution` registers the original fixture
against the original request/preparation. All protected fixture requests also
require this association through the existing preparation entry. Initial
attachment holds metadata/identities without reading protected data as the actor.
An unbound provisioner cannot borrow the fixture for an operation or enter the
existing manager's execution path.

`BindM8DisposableFixtureProvisioner` accepts original live manager/preparation,
request and core references; it accepts no supplied token, credential, PID or
serialized context. It rejects foreign managers, copied requests, substituted
fixtures, closing/reconciled preparations, acquisition races and replay. The
existing fixture charge precedes native acquisition. Capture opens the **binding
caller's effective thread token**, falling back to its process token only on
ERROR_NO_TOKEN. It queries actual identity, compares the configured provisioner
association, creates a distinct impersonation token with DuplicateTokenEx and
checks original/derived token statistics and non-inheritance. Duplication does not
prove policy equivalence or provisioning approval.

Before/after independent observation and handle-based deletion run as three fixed
stage kinds on explicitly joined helper threads within this same resource owner.
They accept no arbitrary privileged callback, queue or autonomous cleanup request.
Each helper explicitly assigns and queries the retained token; ambient identity
is not accepted as proof. Every temporary verification token is registered within
a fixed bound before its native open and checked closed. The caller's original
token remains unchanged. Provisioner tokens are never passed to the atomic factory,
selected child endpoint list, handoff, worker or signing authority.

Protected dispatch additionally rejects provisioner/actor SID equivalence and
retains the existing checks on **both original launch and child tokens**. This
implementation targets the separate-standard-user option. No same-SID restricted
token policy has been invented or approved.

Cleanup first joins active context use, records independently confirmed deletion,
then closes remaining tokens exactly once. A later exclusive cleanup reservation
can resume a deferred close without re-deleting files or querying a token already
confirmed closed. Real failed/ambiguous closes and context uncertainty remain
charged. Cleanup immediately revokes fixture eligibility. Original attempt and
overall cleanup deadlines are reused; no stage starts a fresh budget. Synchronous
native calls already in flight, including initial provisioner token capture, still
have no established hard timeout.

Parsing, association and current-user impersonation success do not establish
protected deployment or production authority. A profile provisioner SID alone is
not sufficient: the original fixture/held-object binding and the unchanged final
protection/authority guards are still required.

## Exact local changes proposed for approval — none applied

The exact proposed new namespace is
**`C:\EtherMemories-CP06-e2609d77f8c14949b591fe4018951e86`**, on the existing fixed
NTFS C: volume. Read-only checks found it absent and both proposed actor account
names absent. Nothing was created; recheck absence immediately before application
and refuse any collision rather than adopting or modifying an existing target.
Neither C:\ itself nor any existing directory permission is changed. Do not place
the fixture under the user's inherited writable profile chain, existing project,
ProgramData deployment or production Admission/Authority directories.

| Item | Proposed bounded change / approval needed |
|---|---|
| Trusted provisioner | Owner designates an existing trusted local administrator/operator and records its actual SID and approved executable/script identities. Elevation is limited to initial creation/sealing of new objects. Runtime fixture custody preferably uses the same provisioner's non-elevated token with explicit rights only to this new namespace. No new administrator/service account, persistent privilege grant or production principal. |
| Actor identities | Prefer two already suitable owner-designated standard users. Otherwise approve creation of **only** fresh `EM8CP06Broker` and `EM8CP06Legacy` local accounts with ordinary Users membership, distinct SIDs and no administrative/operator groups. No change to existing accounts. Credentials remain private/transient and never enter source, evidence or the worker. |
| Context hosting | Explicitly approve the trusted fixture test host arrangement below; do not assume that source approval grants it. |
| Fresh namespace and selected parents | SYSTEM ownership, present protected DACL; SYSTEM/Administrators/provisioner control. Actors receive only needed metadata/read/traverse rights and narrowly required add-new-file rights. No actor DELETE_CHILD, selected-object DELETE/WRITE_DAC/WRITE_OWNER/EA/attribute write on bootstrap, deployment or root chain. No inherited broad write grant. |
| `Temp\EtherM1-Offline\<id>` | Original M1 factory creates/registers fresh scopes before preparation. Provisioner writes and seals their profile/image/authority/metadata before eligibility. TEMP/TMP changes are per-test-process only. Existing fixed locator and scope registry are unchanged; no production bootstrap override. |
| `Fixtures` and original core scope | Use the existing core factory and policy-before-M4-capture hook. Preserve exact original objects/receipt references; no directory scanning, caller-root attachment or post-capture origin refresh. Both actors can inspect required metadata at the root. |
| `protected` directory and files | SYSTEM ownership and protected explicit DACL on pre-existing objects. Provisioner/SYSTEM/Administrators and broker receive the approved operation rights. Legacy may receive required directory traversal/listing and file READ_CONTROL/READ_ATTRIBUTES only; **no file READ_DATA or mutation right**. Do not propagate directory read/list into file-data read grants. Preserve parent delete/replacement checks. |
| `control` directory and files | Fresh permissive legacy control scope for the existing five cases. These grants do not reach protected/bootstrap objects. |
| `Deployment` / bootstrap image | Exact reviewed **disposable** worker and dependencies, protected read/execute for actors. No production configuration or key. All four existing artifacts remain frozen. A newly compiled successor requires a new hash and independent review before execution. |
| `Evidence` | Provisioner-controlled retention and export of original descriptors, observations, commands, failures and accounting. Actor output remains untrusted until corroborated. No production evidence/recovery authority is provisioned. |

Use explicit per-object DACLs with actual OS-assigned SIDs and export exact binary
SDs/SDDL/hashes. No `icacls /reset` on an existing tree, inherited user-full-control
shortcut or temporary read/delete grant to an actor. Files created by genuine
authorized actor operations retain their observed owner/DACL; do not silently
rewrite that evidence as SYSTEM ownership.

Provisioner may temporarily enable **its already-held SeRestorePrivilege** only
for ownership assignment on these new objects, with checked restoration of its
prior state. Do not grant a missing privilege or change local security policy.
Finish/revert provisioning privilege changes **before** retaining its context:
later token-statistics changes revoke the association. Both actor tokens must
satisfy the unchanged prohibited-privilege policy, with SeBackup absent for genuine
denied Read. The selected standard-user plan uses zero restricting SIDs. Failure
to obtain the original explicit-token child is recorded, not repaired by granting
the actor privileges or substituting another launch API.

### Focused trust decision: private fixture test host and effective actor

The proposed minimal source-compatible arrangement is a **one-time trusted,
non-elevated fixture test host** under the provisioner's identity. Its authority
is the explicit provisioner ACL on this fresh namespace. A separately confirmed
elevated provisioning step seals the new objects before immutable M4 capture and
before any request deadline; it does not return an elevated token or credentials
to the runtime host. The host retains the original fixture and original registered
scopes; original manager preparation is entered under the actual standard actor's
effective caller token. Actor authentication must use genuine authorized local
logon credentials/context, held privately by the operator, not a SID-string token
substitute. The original captured actor token
continues through AL-02 and actual child acquisition. Provisioner binding is a
separate explicit invocation under the provisioner context, before any execution.
Only that private fixture owner retains provisioner token handles; the child gets
the original standard primary token and the unchanged three selected pipe ends.

This provides separate effective identities and private source capabilities inside
trusted test code. **It is not OS process isolation between the manager code and
the provisioner test host**, and the host's provisioner process-primary token is
distinct from the original actor caller token. Owner must explicitly approve this
test-only custody arrangement and its exact host/actor token facts before use.
No actor process is granted SeImpersonate or administrator membership to make the
association work. If required impersonation or the original explicit-token factory
is unavailable under these contexts, record the actual native error and fail
closed. An elevated runtime host is not an automatic fallback; it would need a
separate focused custody decision. Current source tests demonstrate same-user
context assignment on the existing non-elevated test path, not the future
cross-identity launch prerequisite.

If the owner requires a separate ordinary process-primary token for all manager
code as well, do not silently adopt this arrangement or invent a privileged broker/
cross-process fixture transport. That is the exact remaining custody decision,
not a VM requirement. Existing source tests prove lifetime/association with real
same-user tokens; they do not resolve this elevated-versus-actor decision.

### Verification, failure containment and rollback

1. Confirm operator SID, selected actor SIDs, host/candidate hashes and new namespace
   absence. Read the existing C:\ ancestor security without changing it. If its
   selected-object/parent checks cannot pass, stop; do not alter existing host ACLs.
2. Approve only the names/objects above, then create/seal fresh scopes and retain
   original handles. Establish the committed-file precondition with the actual
   original Create/write/flush/close association before the Read request; do not
   seed an equivalent byte file or add another operation to a one-shot Read.
3. Verify **both retained original tokens** against every required held acquisition
   object and selected parent. Record token IDs/authentication/modification facts,
   groups/restrictions/privileges, SD owner/DACL, each requested/granted mutation
   bit, native API success separately from AccessStatus, and native object identity.
   Actual denied Read must be an attempted core Read returning native error 5 and
   zero bytes; independent provisioner observations must remain complete. Never
   relabel a metadata/preflight error as operation denial.
4. Once genuinely satisfied, execute the unchanged ten protected scenarios and
   preserve the five controls through connected CP-06, original acquisition,
   one-shot handoff and typed v2. Keep production admission denied. No same-user
   unprotected fixture is rerun as a protected-matrix substitute.
5. Reconcile using the original exclusive reservation and one cleanup deadline.
   Verify worker/process/Job/I/O/closure separately; keep uncertain handles,
   fixtures, adverse evidence and charges. A failed provisioner context does not
   authorize actor-side cleanup or credential transfer. Capture required adverse
   evidence before destructive fixture cleanup.
6. Rollback means stopping new requests, retaining failed state/evidence, completing
   checked original resource cleanup, and removing **only positively identified new
   fixture objects** where cleanup is authorized and confirmed. Keep consumed
   claims/evidence for review; do not refund/reuse them or delete a host Admission
   store. Disable/remove only newly approved test account records after their
   processes/handles are confirmed closed and the owner-approved retention policy
   permits it. No existing user files or profile directories are deleted. Any
   unexpectedly created account profile stays retained for a separate decision.

No host-wide rollback is needed for unchanged directories/settings, and no VM
snapshot is substituted for resource reconciliation. Namespace/account rollback
must still be recorded, not assumed from a successful operation.

The native fixture does not contain an 80 GiB OS image. An actual ordinary original
fixture retained by this run measures **44 bytes of seeded content**; the untrusted
review profile is **4535 bytes** and the unchanged disposable PE is **389632 bytes**.
Those measurements are component observations, not a complete protected campaign
disk budget. Keep the existing 4096-byte-per-file, 32768-byte-profile and bounded
handoff/frame limits. Before applying the local plan, enumerate the exact approved
files/output retention and measure/account for their filesystem overhead and any
account-profile side effects. No revised VM storage budget or reduced evidence/
rollback safeguard is approved by these small component measurements.

## Observed source verification and remaining acceptance

Evidence directory:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-native-fixture-association-aa34c8c2e3064bb7bbef9feb4047581c`.

RED tests exited **1** for unbound operation, managed-lock deadline escape,
unresumable cleanup after confirmed deletion, and eligibility during cleanup.
The repaired final suite exits **0**, with **25 explicitly logged passing cases**:
12 provisioner cases plus all 13 prior fixture cases. Cases include real original
token/context use, foreign/copied/substituted source rejection, wrong provisioner,
injected actual-token substitution, provisioner-as-actor rejection, active use,
expiry, deferred confirmed closures and ambiguous close retention.

Current-user token tests perform actual Windows token opening/duplication,
impersonation, file observation/deletion and checked closure. Their profile inputs
and control requests remain **unverified disposable** inputs, not provisioning or
protected-execution evidence. Substitution/failed-close/timing faults are explicitly
injected. An initial exit 2 and subsequent exit 1 exposed interop defects (null
SafeHandle clear; importing an inline-only effective-token helper); both were
repaired with actual native clearing and registered OpenThreadToken probes. All
raw failures remain in `exits.txt` and logs.
The additional modeled unconfirmed-helper-start case passed on its first run using
the existing fail-closed reconciliation guard. It is not counted as a behavioral
RED or evidence of an actual Windows Thread.Start failure.

Logical accounting: normal provisioner cases **9,713,127 -> 0**; deferred successful
delete/close also reaches zero on a later reservation with exactly three additional
real native closes and no repeat. Injected ambiguous-close/token-substitution and
expired-observation cases retain **9,713,127** each; prior metadata-close uncertainty
retains **9,713,106**. These are reservation bytes, not kernel-memory measurements.
Some injected tests deliberately leave unresolved fresh fixtures; their exact roots
and adverse/retention outcomes are logged. Process exit is not claimed as their
checked reconciliation or durable production recovery.

Affected regression exits: M4 **0** (31 groups / 333 assertions), M6 **0** (24 / 242),
fixed worker **0** (all 15 scenarios/five operations), M8 preparation **0** (original
ownership, token, bootstrap, capacity, deadline and denial behavior). No protected
native child or unchanged failed protected matrix ran. No frozen checkpoint was
reopened as a separate implementation task.

Independent read-only review confirmed no original VM mandate and found one
Important resumable-cleanup defect; its RED regression reproduced the issue and
the final suite verifies the repair. Review declined to judge actual local ACLs,
elevated custody, protected F01/F02 and native acceptance because they are not
provisioned. Those are recorded pending, not silently waived.

351 existing source/script files retain their exact hashes; three authorized
successors have before-images and before/after hashes in `changed-source-identities.json`.
AL-01 through AL-08, CP-01 through CP-05, the operation core, typed v2 and production
admission source files were not edited. All four recorded artifacts remain exact;
no worker executable was rebuilt or executed. The designated worker stays
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`, 207360 bytes.
Compiler/PowerShell file identities and raw logs are retained separately.

Task-only `source.patch` SHA-256:
`1fbccf76d5d8cc8e0c4f44d575e360a726587dec470b62b84a4793968fcbeb58`.
`git diff --check` exits 0, and all three changed source/script files have no
trailing-whitespace lines. The original Framework64 compiler file is version
14.8.10001.0, SHA-256
`eca02e6b15cde93009a59a3d129d5a77fb5008f2e1cf62cf573b6737c747ecc3`;
the tests invoke Windows PowerShell explicitly and compile via its existing
Add-Type runner. No byte-identical new worker build is claimed.

Reproducible focused test command (same runner, fresh evidence directory):

```powershell
powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory <new-evidence-directory> -FixtureGateCase 'provisioner-unbound,provisioner-bind,provisioner-foreign,provisioner-wrong-identity,provisioner-deadline,provisioner-token-substitution,provisioner-actor-rejection,provisioner-active,provisioner-delete-deferred,provisioner-close-deferred,provisioner-uncertain-close,provisioner-unconfirmed-start,policy-order,attachment,read,committed,cleanup,binding,attached-operations,capacity,foreign,concurrent,deferred,uncertain-close,manager-observations'
```

The source preparation follows the documented
[OpenThreadToken](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-openthreadtoken),
[DuplicateTokenEx](https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-duplicatetokenex)
and [SetThreadToken](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-setthreadtoken)
boundaries. Unavailable required token access/impersonation is rejection, never
an instruction to enable a privilege or fall back to worker ambient authority.

**Approval requested before host changes:** the named administrator and two actual
standard actor identities (or precisely named new accounts), fresh namespace and
per-object policy above, explicit trusted-host/effective-actor custody, exact
disposable artifact/input review, and new-object-only rollback/retention scope.
No production principal/key/configuration, claims, dispatch or release is authorized
by approval of this local disposable campaign.
