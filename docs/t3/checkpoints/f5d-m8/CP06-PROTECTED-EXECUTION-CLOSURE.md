> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 targeted protected-execution closure — 2026-12-18

CP-06 remains **PARTIAL**. The connected disposable control path is preserved.
The ten protected scenarios did not execute: the original acquisition tokens
genuinely have mutation rights to the held bootstrap chain. No adverse decision
was overridden. Production authority is DENIED; activation is HOLD.

## Exact evidence and preservation

Authoritative worktree: `github-sync-20261130/m8-production-candidate`, branch
`dev/v0.8.0-t3-m8-production-candidate`, published HEAD
`4a995725b753d9258dd4783fab406c1719093d9d`.

Evidence directory:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-protected-edb4dbf371534ea1832df5adfeb3a66c`.

`source-before.csv`, saved before-images, `source-identities.json`,
`source-after/`, `preservation.json`, and `targeted-closure.patch` identify this
task's delta separately from all earlier uncommitted work. Six existing source/test
files changed; 346 other existing top-level Phase A source/script files retained
their exact hashes. One test file was added. No reset, clean, commit or publication.
The task-only source patch has 194 additions and six removals; SHA-256
`6cdfb3274f7e81b3a48647e110c32b44f42c8eeb799d027e7edb871795678a42`.

## Rejection traced through the original acquisition

`M8Preparation.AcquireFixedDisposable` uses the existing fixed-worker adapter,
original preparation, reserved launch token, Job/pipes, suspended process/thread,
and child token opened from that retained process. `EvaluateAcquisitionProtection`
checks both primary-token associations and their retained impersonation duplicates.
`CheckAcquisitionToken` calls `BootstrapObjects.TokenCanMutateHeldChain`.

`M8ProtectedClosureTests.Trace`, invoked through the existing CP-06 runner, holds
the original manager/resource gates and reads live descriptors with M1Native.Stamp
from the original filesystem handles. It validates associations before and after
inspection, queries the two original primary tokens, and independently calls native
AccessCheck using their already-accounted impersonation duplicates. It creates no
additional verification token handles and never resumes the child. Full SDDL,
owner, DACL ACEs, file identities, groups, restricting SIDs, privilege attributes,
and individual requested/granted masks are in
`final-trace-checked/held-protection-trace.txt`.

Observed facts (disposable native evidence):

- Both primary tokens have user SID
  `<LOCAL_ACCOUNT_SID_1001>`, the same authentication
  association, different TokenIds, and token type PRIMARY. Token-object identity
  is not treated as policy equivalence. Both have zero restricting SIDs.
- Builtin Administrators is deny-only (`0x10`), not an enabled owner group.
  SeChangeNotifyPrivilege is enabled (`0x3`). SeShutdown, SeUndock,
  SeIncreaseWorkingSet and SeTimeZone are present but disabled. None of the
  existing dangerous-privilege list is present. This rejection is not caused by
  an enabled restore/take-ownership/debug privilege.
- The first held object with genuine mutation grants is `<LOCAL_PROFILE>`.
  Its owner is Administrators, but its DACL explicitly grants the original user
  `FILE_ALL_ACCESS` (`0x001f01ff`). Both tokens are granted EA `0x10`,
  DELETE_CHILD `0x40`, attributes `0x100`, DELETE `0x10000`, WRITE_DAC `0x40000`
  and WRITE_OWNER `0x80000`. Each is an independent successful native API call
  with AccessStatus TRUE and the requested bit in GrantedAccess.
- The selected AppData/Local/Temp/EtherM1-Offline/attempt chain also grants
  mutation rights. Parent DELETE_CHILD is observed independently of the leaf.
  The held `profile.json` is owned by that user, has inherited full-control
  entries, and lacks DACL protection. Its independent descriptor status is
  `BOOTSTRAP_OWNER_UNVERIFIED`; it also fails the protected-DACL requirement.
- At `C:\`, sibling creation (`0x4`) is granted while all tested selected-object
  mutation bits are denied. This is not evidence of replacement of the selected
  existing child. The native acquisition mask already handled this correctly.
- Native AccessCheck's API result and AccessStatus are recorded separately.
  A stale last-error value on successful access is explicitly marked
  non-authoritative. Native per-bit results agree with the acquisition decision
  for both retained tokens. Held-object opens request READ_CONTROL/attributes
  (`0x00020080` for directories, `0x80020080` for the file); their successful
  opening does not imply that mutation is denied to the token.

The API-success/AccessStatus distinction follows Microsoft's
[AccessCheck contract](https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-accesscheck).
The recorded deny-only administrator group is also distinct from an assignable
owner group under the documented
[token owner requirements](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntifs/ns-ntifs-_token_owner).

## Minimal repairs and RED/GREEN evidence

1. **Manager directory classification.** The separate ManagerProtection path
   included directory add-file/add-subdirectory bits in its mutation mask.
   Extracting its existing mask without changing behavior allowed a native
   create-only regression to fail with
   `ANCESTOR_SIBLING_CREATE_MISCLASSIFIED_AS_SELECTED_CHILD_MUTATION_0x00000002`
   (exit 1). The shared `WindowsAccess.SelectedMutationRights` now selects
   directory `0x000d0150` and file `0x000d0116`; both existing manager and
   acquisition checks use it. The native regression passes (exit 0), including
   retained DELETE_CHILD, metadata, ownership, file-write and append checks.
   The genuine acquisition rejection remains unchanged.
2. **CP-05 test publication read.** A fresh affected regression failed with an
   IOException reading `cp05.challenge` (file in use). The precise conflicting
   holder was not identified. The test-only reader now reconsiders only sharing/
   lock errors `0x80070020/21`, within the original signed QPC deadline, validates
   exact length 32, and checks expiry after the read. It does not retry signing,
   authorization or native closure. Deterministic held-file, expiry and incomplete
   challenge tests and all 17 existing child cases pass (exit 0). Production and
   disposable worker/verifier implementation sources were not changed.
3. **Contradictory protected acceptance assertion.** The existing test first
   required every protected case to be denied, then required it to execute.
   A semantics-preserving extraction reproduces that contradiction (modeled
   behavioral RED exit 1). The repaired assertion distinguishes verified
   execution from adverse rejection, and requires the original scenario's actual
   ALLOWED/ACCESS_DENIED expectation, typed response and exactly-one-call evidence
   for verified execution. Modeled GREEN exit 0 creates no trusted context.
   Native protected acceptance still fails; no positive protected result is claimed.

## Commands and observed exits

All commands run in separate Windows PowerShell processes from the authoritative
worktree, with prefix `powershell.exe -NoProfile -NonInteractive -File
.\scripts\t3-phase-a\`. Substitute the evidence directory above for `$e`.
Raw outputs and every actual retry/failure are preserved in the evidence directory.

| Script and arguments | Exit | Evidence classification / observation |
|---|---:|---|
| `PhaseA.M8.WindowsAccess.Tests.ps1` | 1 → 0 | Native AccessCheck against controlled descriptor inputs; not protected deployment |
| `PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory $e -ProtectedAssertionsOnly` | 1 → 0 | Modeled acceptance assertions only |
| `PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory $e\final-trace-checked -ProtectionTraceImage <preserved CP06 delivery exe>` | 0 | Original suspended native acquisition, both retained tokens and held descriptors |
| `PhaseA.M8.AuthorizationHandoff.Tests.ps1` | 0 | CP-01 |
| `PhaseA.M8.AuthorizationHandoffSignature.Tests.ps1` | 0 | CP-02 disposable RSA-PSS/CNG |
| `PhaseA.M8.LiveProvenance.Tests.ps1` | 0 | CP-03 native/injected adverse retention |
| `PhaseA.M8.OneShotAuthorization.Tests.ps1` | 0 | CP-04 deadline/concurrency/retained accounting |
| `PhaseA.M8.ChildVerification.Tests.ps1 -EvidenceDirectory $e\CP05-repaired` | 1 → 0 | CP-05 native; first sharing failure retained |
| `PhaseA.M8.ManagerPreparation.Tests.ps1 -IntegratedNative` | 0 | AL-08 original adapter and native owner |
| `PhaseA.M8.ManagerPreparation.Tests.ps1 -AccountingOnly` | 0 | Accounting conservation and repeat cleanup |
| `PhaseA.M8.ManagerPreparation.Tests.ps1` | 0 | Bootstrap, checked handoff, original-token ownership and admission denial |
| `PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory $e\final-connected` | 0 | Five control operations execute exactly once; ten adverse protected rejections; eleven existing fault cases |
| `PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory $e\final-protected -RequireProtectedExecution` | **1** | **CP06_PROTECTED_EXECUTION_PREREQUISITE_ACQUISITION_MUTATION_ALLOWED** |
| `PhaseA.FixedAdmissionGuard.Tests.ps1`, current / preserved pre-CP06 source | 1 / 1 | Same pre-existing TEST_CLAIM_NOT_ESTABLISHED |
| `git diff --check` | 0 | Source whitespace verification |

Initial optional evidence-generation command `py -3` exited 112: no installed
Python. Evidence recording used PowerShell/Git instead; this did not block tests.

## Accounting, artifacts and remaining requirement

Original acquisition charges are logical reservations, not measured kernel memory.
The suspended trace and successful connected cases conserve `1,586,499 → 16,384`
bytes, with independent token/process/thread/pipe/Job closure and final Job emptiness.
Observed trace Job sequence is `1 → 0 → 0`; `1 → 1 → 0` remains an accepted
intermediate sequence. Repeated cleanup does not release the evidence again.
The existing CP-06 injected uncertain-close case retains `1,463,619` bytes and
does not repeat failed closes. CP-05 uncertain fixture close retains `1,201,475`
bytes; repeat close-call count stays 3. Failed original claim loading retains
16,777,216 bytes. Adverse files/outcomes are not erased or reclassified as cleanup
success. Process exit at the end of a disposable test is not original checked
closure evidence. Synchronous native calls already in flight still have no
established hard timeout.

The frozen designated worker remains 207,360 bytes, flat-file SHA-256
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`,
verified before and after. The final separate CP-06 disposable image is 64,000
bytes, SHA-256 `2c8b97730bc5d59b3589bceb1b468f21fc12a7023eda21d48f29560fef031db8`.
The repaired CP-05 test's separate verifier is 45,056 bytes, SHA-256
`24263df6657285ef2ee6e4a848c13b6a5e6f4ce2dfc028f98f6ee6d2618395c1`.
Their existing build-input manifests retain source, compiler and disposable public
pin identities; these are not new approved production candidates or reproducible
production-build claims.
`artifact-identities.json` also records before/after artifact readback and the
Framework compiler, version `14.8.10001.0`, SHA-256
`eca02e6b15cde93009a59a3d129d5a77fb5008f2e1cf62cf573b6737c747ecc3`.

**Cause classification:** A is demonstrated: the ordinary inherited same-user
temporary fixture is unsuitable for protected execution. C is ruled out for the
primary acquisition rejection by native agreement; the separate manager-mask
defect is repaired. No erroneous token-duplication transaction (B) was demonstrated;
it faithfully preserves the original identity, which can mutate this namespace.
D remains: no approved, independently provisioned protected profile/chain and
actor/fixture security policy is available to this execution path.

The precise dependent input is a genuinely provisioned disposable scope satisfying
the existing protected-profile contract §§3–4: SYSTEM/Administrators-owned profile,
protected present DACL, selected parents and protected verification/authority
objects nonmutable to both actual acquisition tokens and the original manager,
and the approved actual provisioner/request-manager/controller/broker/legacy actor
associations and fixture-manager protections needed by all 15 scenario mappings.
The current IA package marks actual identities, paths and effective-access policy
NOT_PROVISIONED. The current deny-only administrator-group and privilege facts do not authorize
inventing another principal, selecting an arbitrary replacement token or widening
privileges. Hardening only the temporary leaf leaves mutable ancestors intact.
The ordinary core CreateDisposable fixture is not a protected fixture receipt.

The focused owner/provisioner decision needed is the actual conforming disposable
profile, actor-token/fixture protection policy and isolated provisioning custody
under those existing contracts. Any required privileged provisioning must be
separately authorized for that disposable scope; this source task does not supply
it. No new transport, owner, authority issuer or accounting pool is proposed.

The legacy failure is separate: read-only inspection found the existing
Admission-Test root's ACL valid but its sibling Admission-Test-Authority directory
absent. ClaimCore consequently returns AUTHORITY_NOT_PROVISIONED before claim
creation; the legacy test requires CLAIM_RECORDED_SYNTHETIC_ONLY. Both original
and current runners fail identically. This is not a new CP-06 acquisition regression
or the cause of the protected rejection: the disposable M8 path uses its original
M1 fixture claim association. It prevents an unqualified all-regressions-GREEN
claim and remains an unresolved legacy fixture prerequisite, not a newly added
CP-06 acceptance requirement or a waived broader readiness gate. No persistent
synthetic authority or production configuration was provisioned.

All ten protected-execution acceptance requirements remain unestablished. No
CP-06 GREEN, production acceptance, claim authority, WA/IA/PS approval or activation
is inferred from the passing control and rejection suites.
