> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 bounded fixture source work and VM discovery

Status: **PARTIAL — protected native acceptance not established.**
Owner authorization references provisioning-plan SHA-256
`2f071816d411d689ebcd9165f53f8658de94a9c58542d169daa577a2b0310d7e`.
This work does not close all four source gates. One important original-producer
security-context association remains unresolved, independently reviewed below.
No CP-07, production activation, provisioning, host ACL/account changes or new
privileged execution mechanism was introduced.

## Preserved baseline and actual source delta

Authoritative dirty worktree remains `github-sync-20261130/m8-production-candidate`,
branch `dev/v0.8.0-t3-m8-production-candidate`, HEAD
`4a995725b753d9258dd4783fab406c1719093d9d`. All prior work is preserved; no
reset/clean/commit/push. The approved plan remains byte-identical.

Evidence root:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-fixture-source-b0e1ff65300d48189ba6a4b85418785f`.

Before-images and SHA-256s cover 353 existing Phase A files. Five changed; 348
retain their exact hashes. Added `PhaseA.M8.FixtureIntegration.Tests.cs`.
The AL acquisition/reconciliation files, CP-01–CP-05 implementations, M1/M3/M4/M6
foundations, protocol codec and production admission guards were not edited.
The shared operation core changed only for the explicitly approved fixture paths;
default-path compatibility was checked through the affected existing regressions.

Task-only source patch: `source.patch`, SHA-256
`833e322e13b6212ed43701589d64afe333c9678a46f962c4d5a87138b1562b9b`.
`source-identities.json` and `source-after/` give exact before/after source identity.

| File / method | Implemented behavior and limit |
|---|---|
| `PhaseA.FixedOperationCore.cs:AttachOriginalFixture` and borrowed view | Reuse the original fixture, preserve original identity, and defer worker-side cleanup. A borrowed view cannot become the original M4 producer. |
| `CreateDisposableForFixtureManager` | The original fixture producer can apply actual provisioning policy before immutable M4 capture. Existing CreateDisposable passes null and retains its prior behavior. The callback returns no trust/approval value; this task's test changes no ACL. |
| `FixedOperationCore.Execute` | Attached actors skip content snapshots. They still invoke the existing real operation body and retain actual operation/native errors. Unavailable independent observations stay explicitly unverified; preflight denial is not relabeled as operation denial. Ordinary M1–M7 execution retains its prior snapshots. |
| `HasOriginalCommittedPrecondition` / `OnM8CommittedHandle` | Require an actual successful original CreateNew/write/Flush/close operation, retain identity captured from its real write handle, and reject a planted or substituted committed file. A path, seed, matching bytes or creation timestamp alone is insufficient. This does not assert production authorization of the earlier operation. |
| `PhaseA.M8.EndToEnd.Manager.cs:PrepareM8DisposableFixtureExecution` | Bind the original core/M4 source to the original preparation/request. Reserve an additional 8 MiB logical fixture envelope inside the existing initial 16 MiB bootstrap reservation, before new fixture IO; no new pool or higher global limit. Foreign ownership and copied requests fail. |
| `M8FixtureMetadata` | Open the fixed adjacent canonical profile and retained directory/file identities using M1 stamps. Validate exact root/profile associations and role permissions against both retained original policy tokens at protected boundaries. Temporary observation/cleanup handles are registered and explicitly checked closed. |
| `M8OriginalFixture` | Parent-produced before/after observations, original setup-digest comparison, typed result/content corroboration, and bounded outcome evidence. No acceptance from parsing or an untrusted worker's digest alone. **The distinct trusted observer/cleanup OS context is still missing.** |
| `M8FixtureMetadata.DeleteOriginal` | Acquire DELETE handles and compare native identities before destructive work; delete the identified objects by handle, check native close results and verify absence separately. Failed/ambiguous closes and deletions are not blindly retried. Unresolved ownership/charges remain with the original preparation. |
| `PhaseA.M8.DisposableFixedWorker.cs:Main` | Reuse the same held-object implementation; bind the signed setup/profile digest, reject protected dispatch without an attached source, preserve CP-05 before the operation, and defer fixture cleanup to the original owner. Existing three-pipe/bootstrap framing and typed v2 are unchanged. |
| `PhaseA.M8.EndToEnd.Tests.cs:RunPreparedFixture` | Test entry accepts live original prepared objects and calls the existing manager/native adapter; it does not reconstruct a capability from IDs, paths or JSON. It has not been executed in a provisioned guest. |

Native deletion uses the documented DELETE access requirement and BOOLEAN
FILE_DISPOSITION_INFO layout. A successful disposition is not treated as physical
deletion until the relevant checked closes and absence checks succeed.
[Microsoft FILE_DISPOSITION_INFO](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_disposition_info),
[SetFileInformationByHandle](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-setfileinformationbyhandle).

## Behavioral evidence and actual exits

Each test runs in a separate Windows PowerShell process with
`powershell.exe -NoProfile -NonInteractive -File
.\scripts\t3-phase-a\PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory <evidence-root>
-FixtureGateCase <case>`.

| Case | Observed exits | Classification / observed behavior |
|---|---:|---|
| attachment | 1 → 0 | Real disposable filesystem: borrower previously deleted original fixture; now defers to original owner. |
| read | 1 → 0 | Real sharing denial, native error 32: failed observation previously prevented the real Read; now the actual Read is attempted and its own failure retained. **Not a native access-denied-5 proof.** |
| committed | 1 → 0 | Real filesystem: planted byte 0x41 rejected; actual original Create accepted; replacement with restored creation time rejected. |
| cleanup | 1 → 0 | Real original manager-owned fixture removal and accounting release; repeated cleanup does not release again. |
| policy-order | 1 → 0 | Real factory ordering with observation-only callback; policy hook runs before immutable M4 origin. No ACL applied. |
| binding | 0 | Correct native-object digest accepted as a consistency check; substituted profile/setup digests rejected. No authorization minted. |
| attached-operations | 0 | All five actual filesystem operation bodies through the borrowed held-object view; no child process. |
| capacity | 0 | Existing M3 capacity denial prevents new fixture/native acquisition and preserves the other owner's reservation. |
| foreign | 0 | Foreign manager cannot take/reconcile fixture; copied request cannot reach native acquisition. |
| concurrent | 0 | Exactly one reconciliation succeeds; no double deletion/release. |
| deferred | 0 | Active view use makes 150 ms reconciliation defer; a later explicit reservation completes after use ends. |
| uncertain-close | 0 | **Injected** false close result: two attempted close callbacks; repeated cleanup adds no calls and retains all applicable charges. Not claimed as an observed Windows CloseHandle failure. |
| manager-observations | compile error → 0 | Real before/after observations, transition checks and original-owner cleanup for all five operations; explicitly modeled v2 associations; substituted Read digest rejected. No fabricated child/acquisition evidence. |

The four initial baseline failures were the actual expected missing behaviors:
CP06_BORROWER_DELETED_ORIGINAL_FIXTURE,
CP06_OBSERVATION_FAILURE_PREVENTED_ORIGINAL_READ,
CP06_UNATTRIBUTED_COMMITTED_SEED_ACCEPTED,
CP06_MANAGER_DID_NOT_RECONCILE_ORIGINAL_FIXTURE.
An initial sandbox run could not establish fixtures (FIXTURE_SETUP_UNVERIFIED);
those failures were retained and not counted as the behavioral RED results.
Subsequent source/schema/array-bound and missing-namespace failures are also retained
in the raw logs; repairs were driven by their observed errors.

Affected existing regressions, also separate disposable/in-process PowerShell runs:

- `PhaseA.M4.Tests.ps1`: exit 0, 31 groups / 333 assertions.
- `PhaseA.M6.Tests.ps1`: exit 0, 24 groups / 242 assertions.
- `PhaseA.FixedWorker.Tests.ps1`: exit 0, all 15 scenarios / five operations,
  original-context binding, input rejection, replay and failed/late output.
- `git diff --check`: exit 0.

The 13 source cases pass. This is not 13 protected native acceptances. No repeated
host run of the unchanged acquisition-mutation failure or frozen AL/CP native
campaign was used to claim progress.

Prepare-only fixture accounting was observed as `9,713,106 → 0` logical bytes.
The injected uncertainty case retains `9,713,106` across repeated reconciliation.
These are reservations, not measured kernel-memory consumption. The full new
native lifecycle's final 16,384-byte outcome reservation remains a guest acceptance
obligation; it was not demonstrated by these prepare-only tests. One cleanup clock
is passed through the new parent stages. Synchronous native calls already in flight
still have no established hard timeout.

## Successor build, independent review and frozen identities

Build command: the same runner with `-EvidenceDirectory <evidence-root>\build
-BuildOnly`. Initial compilation failed on the test's missing R16C1 namespace;
repair compiled successfully, exit 0. The resulting PE was **not executed**.

- Separate `PhaseA.M8.DisposableFixedWorker.exe`: 389,632 bytes.
- Flat-file SHA-256: `5d5f6edea9fd41e998305baa0c9a68b783e3340711436ad7d7fd526b88baa5fe`.
- MVID: `e325cdda-0ae7-4d9b-9608-e4889f1c764c`.
- Framework compiler: 14.8.10001.0, SHA-256
  `eca02e6b15cde93009a59a3d129d5a77fb5008f2e1cf62cf573b6737c747ecc3`.
- `build/build-manifest.json` records compiler, managed dependency identities/hashes,
  CLR metadata and all 44 rehashed build inputs (42 sources, public pin, compiler).
  This is an exact candidate build record, not byte-identical reproducibility proof.

Independent read-only review verified the artifact hash/size, all 44 input hashes,
source membership and absence of duplicate paths. It did not execute the artifact,
approve WA, or establish protected native completion. It confirmed the factory
ordering repair and the remaining P1 below. No further important defect was found
in the reviewed implemented paths; native/provisioner behavior remains untested.

All three frozen artifacts were independently rehashed unchanged:

| Artifact | Bytes | Flat-file SHA-256 |
|---|---:|---|
| Designated PhaseA.FixedWorker.exe | 207360 | 7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce |
| Prior CP-06 disposable worker | 64000 | 2c8b97730bc5d59b3589bceb1b468f21fc12a7023eda21d48f29560fef031db8 |
| Prior CP-05 disposable verifier | 45056 | 24263df6657285ef2ee6e4a848c13b6a5e6f4ce2dfc028f98f6ee6d2618395c1 |

## Read-only VM discovery

Reproducible commands and complete results: `VM-Discovery.ps1` and
`vm-discovery.json` in the evidence root. No VM was started, created or changed.

- Host: HP ProBook 430 G6; HypervisorPresent=True.
- No Get-VM command, Hyper-V module, accessible Hyper-V VM namespace, registered
  VMware/VirtualBox inventory or default provider executable was found.
- `Get-CimInstance -Namespace root/virtualization/v2 -ClassName
  Msvm_ComputerSystem`: Invalid namespace.
- `Get-WindowsOptionalFeature -Online -FeatureName Microsoft-Hyper-V-All`
  (and VirtualMachinePlatform/HypervisorPlatform): requires elevation. Feature
  state is **unknown**, not declared disabled. CPU virtualization flags reported
  false while a hypervisor is present; that does not establish a BIOS diagnosis.
- No suitable VM was identified in the accessible inventories. This does not prove
  that no VM exists elsewhere. Actual guest UUID, administrator, isolation settings
  and rollback checkpoint remain unavailable.

`Ether-M8-CP06-Disposable` remains a proposed designation. The external prerequisite
is access to a suitable isolated Windows guest and its trusted administrator, plus
focused owner confirmation of its actual identity, isolation and checkpoint.
Host virtualization features/security/accounts were not changed or enabled.

## Precise remaining source and native requirements

**Open P1 — original trusted fixture-manager execution context.** This is a source
association gap, not something that is cured merely by creating a VM or renaming an
account. `M8OriginalFixture.Attach` calls `Metadata.Observe` at
`PhaseA.M8.EndToEnd.Manager.cs:356`; it opens/hashes protected contents in the current
manager context. Under the approved same-principal, unrestricted legacy
manager/child policy, genuine denied Read also denies that inventory read.
`M8FixtureMetadata.DeleteOriginal` likewise requests DELETE rights under the
current context; the genuine denied actor lacks provisioner-only cleanup rights.

The existing M6 lifecycle carries original object/source associations, but supplies
no separately retained Windows execution context for that provisioner. The new
owner/digest/lifetime code does not manufacture one. The actual original trusted
fixture producer's observation/cleanup context must be bound and invoked while
preserving the original manager/claim/setup/acquisition, frozen token transaction,
independent deadline and existing transport. No such cross-security-context binding
was established here. It would be false to label these gates fully closed.

The plan's §4 explicitly says to reuse existing fixture/M4/M6 ownership and,
"if unavailable, stop at this exact missing association." That is the remaining
dependent boundary. No privileged impersonation, actor read/delete grant, second
issuer, context reconstruction from serialized receipts, new transport, or
post-sealing M4-origin refresh was substituted for it. Source approval for the four
gates is retained; any missing trust-sensitive mechanism cannot be assumed from an
ordinary callback or untrusted fixture/profile bytes.

The actual guest-specific confirmation and the original provisioner execution
association are both required before the ten protected cases can be exercised.
The source changes and passing ordinary/model tests are preserved; no new milestone
or broader architecture is proposed. Genuine native access-denied-5 observation,
protected role matrix and full child accounting/reconciliation remain unverified.

Legacy admission remains separate: preserved baseline and current evidence show
TEST_CLAIM_NOT_ESTABLISHED with the host's synthetic Admission-Test-Authority absent.
That host store was not provisioned or retested here, and its failure was neither
erased nor relabeled as a CP-06 regression. Existing passing control evidence is
preserved; this turn's in-process five-operation regressions pass as recorded.

Production authority DENIED. Activation HOLD. WA final approval, IA and PS remain
PENDING. CP-06 and M8 remain PARTIAL.
