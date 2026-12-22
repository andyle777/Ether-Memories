> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06: bounded native error 1314 compatibility investigation

2026-12-19 Australia/Sydney (native query captures dated 2026-12-18 UTC).
**The actual non-elevated runtime caller lacks both SeIncreaseQuotaPrivilege and
SeAssignPrimaryTokenPrivilege. No compatible replacement or authorized capable
runtime has been established. The existing factory is unchanged.**

CP-06/M8 PARTIAL. Production DENIED. Activation HOLD. No CP-07, VM, provisioning,
privilege grant, runtime elevation or protected-matrix retry was performed.

## 1. Exact caller facts and limits of the error

The earlier native failure remains
`ORIGINAL_CROSS_IDENTITY_LAUNCH_FAILED_SUSPENDED_PROCESS_WIN32_1314`.
The original test reverted actor impersonation before launch; consequently the
native caller was the provisioner's non-elevated process, not the retained actor
token passed as `hToken`. The retained intended primary token belonged to
`EM8CP06Broker`, SID ending `1005`; the caller belonged to
`<LOCAL_HOST>\<LOCAL_OPERATOR>`, SID ending `1001`. Token handle rights such as
`TOKEN_ASSIGN_PRIMARY` are not the caller's SeAssignPrimaryTokenPrivilege.

A new read-only native query outside the tool sandbox inspected the same host
identity/configuration, not the now-ended original launch process. It used only
TOKEN_QUERY, GetTokenInformation and explicit checked CloseHandle. It performed
no adjustment, duplication, restriction, impersonation or worker acquisition.

| Observed host token property | Native result |
|---|---|
| User SID | <LOCAL_ACCOUNT_SID_1001> |
| Elevated / elevation type | false / 3 (limited) |
| Thread token | OpenThreadToken false, ERROR_NO_TOKEN 1008; effective source is process primary |
| Token ID / authentication ID | 000000000f46f8d4 / 000000000004050e |
| Modified ID | 000000000004051d |
| SeIncreaseQuotaPrivilege | **Absent** from TokenPrivileges |
| SeAssignPrimaryTokenPrivilege | **Absent** from TokenPrivileges |
| Other present privileges | SeChangeNotify enabled; SeShutdown, SeUndock, SeIncreaseWorkingSet and SeTimeZone disabled |
| Query handle closure | CloseHandle confirmed true |

The privilege list agrees with the original runtime's retained `whoami /priv`
inventory. It is not inferred from the child token, account name, UAC group or
error number. The first successful query inside the tool sandbox instead showed
SID ending `1003`; that distinct sandbox token is retained separately and was
explicitly excluded as evidence of the original caller.

Microsoft specifies quota privilege as typically required and assignment
privilege as conditional on token assignability. Its documented restricted-own-
primary exception removes the assignment requirement. Necessary privileges
already present may be enabled temporarily by the API. This cannot supply a
privilege absent from the token.
[CreateProcessAsUserW contract](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw).
[AdjustTokenPrivileges cannot add privileges](https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-adjusttokenprivileges).

**Exact diagnosis:** both named caller privileges are absent, not merely disabled.
**Unresolved diagnostic detail:** 1314 does not identify the first failing internal
privilege check or establish whether assignment privilege was necessary for this
particular token's native assignability. No isolated single-privilege causal
experiment was conducted. Claiming that exactly one was decisive would exceed
the evidence. No repeat launch under unchanged conditions was made.

## 2. Restricted-primary-token compatibility

There is a legitimate documented API route: CreateRestrictedToken can derive a
restricted primary token from the caller's own primary token, and that relationship
waives the assignment-privilege requirement. Restriction can remove privileges,
make existing SIDs deny-only and add restricting SIDs; it does not turn the caller
into another account. A token/handle duplicate alone does not establish restriction.
[Microsoft restricted-token contract](https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-createrestrictedtoken).

This route preserves the choice of CreateProcessAsUserW and its extended startup
attributes in principle. It does **not** currently preserve this approved fixture:

- Restricting the retained broker token does not make it a derivative of the
  **<LOCAL_OPERATOR> process-primary** token. The documented own-primary exception cannot be
  claimed from actor impersonation or a different token with equivalent policy.
- Restricting <LOCAL_OPERATOR>'s primary token retains its user SID. The selected separate-
  standard-user fixture and `M8OriginalFixture.RequireSeparateProvisioner`
  (`PhaseA.M8.EndToEnd.Manager.cs:416`) reject that SID for either original launch
  or actual child token: `FIXTURE_SEPARATE_PROVISIONER_UNVERIFIED`. This is an
  intentional adopted boundary, not a demonstrated source defect.
- Replacing AL-02's retained actor token after preparation would also break
  original caller/statistics/provenance associations. The current manager must
  not silently substitute it at process creation.
- A successful restricted launch would still require genuine mutation-denial,
  ownership, privilege, parent-replacement and denied-read checks on both original
  tokens. A restricted flag or successful process creation is insufficient.

The unchanged local approval packet explicitly says that its implemented option
uses separate standard users; it has not adopted a same-SID restricted-token
policy. Any such policy would require a focused owner decision about actual
restriction, original caller derivation and provisioner/actor custody before
implementation or execution. No restricted token or child was created here.
The absence of quota privilege alone is **not** used to declare all restricted-
own-token Windows launches impossible: the present rejection is the concrete
fixture/custody and original-association mismatch, without an invented universal
quota-exemption result.

## 3. CreateProcessWithLogonW versus every mandatory invariant

Microsoft's 1314 advice is appropriate for alternate-credential process launch
in general. This API takes credentials, not an existing intended primary token;
its signature has STARTUPINFO and no bInheritHandles parameter. It returns the
original process/thread handles, from which the actual child token can be opened.
These facts do not establish compatibility with the existing AL ownership contract.
[CreateProcessWithLogonW contract](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-createprocesswithlogonw).

| Mandatory invariant | Compatibility result |
|---|---|
| Explicit retained intended-token provenance | **Fails as a drop-in replacement.** No hToken input consumes the exact AL-02 token. A new logon of the same username does not preserve the original token/acquisition association. Checking SID or later policy equivalence cannot repair origin. |
| Suspended creation | CREATE_SUSPENDED is a documented creation flag; possible in principle. No native compatibility run was performed. |
| Atomic Job association | **Not established.** Existing CreateIntoOwner requires PROC_THREAD_ATTRIBUTE_JOB_LIST at creation. No evidence here establishes this API's acceptance of the exact extended attribute list. Assigning a Job afterwards would violate the existing invariant, even with a suspended child. |
| Exact requestRead/stdoutWrite/stderrWrite inheritance | **Not established.** No documented bInheritHandles input; copying standard-handle numeric fields is not proof of inheritance, endpoint identity, or exclusion of other handles. No sensitive handles were inherited as an experiment. |
| Actual child-token verification | Original returned process handle could support OpenProcessToken and existing verification in principle; this does not restore missing intended-token provenance. No PID reopen is proposed. |
| Original M8 ownership and reconciliation | Returned handles could theoretically be registered under the original owner, but credentials/logon side effects and partial acquisition would need coverage. None was substituted into the owner, accounting or cleanup implementation. No new factory or owner was added. |

The existing factory's two attributes are Job list `0x2000d` and exact handle list
`0x20002`, with bInheritHandles true, STARTF_USESTDHANDLES and creation flags
`0x00080404` (extended information, Unicode environment, suspended). Microsoft's
handle-list documentation requires bInheritHandles true; its Job-list attribute
specifies assignment during creation.
[UpdateProcThreadAttribute](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-updateprocthreadattribute).
[Suspended and extended startup creation flags](https://learn.microsoft.com/en-us/windows/win32/procthread/process-creation-flags).

The generic flag table alone is not treated as proof that this API accepts every
required extended attribute. Nor is absence of that proof described as an
experimentally established OS rejection. The definite retained-token mismatch
already prevents adoption under the frozen contract. Therefore no replacement,
post-creation containment workaround or native logon-launch experiment was made.

## 4. Minimum existing authorized runtime context

**No existing authorized and verified context currently meets the unchanged
cross-identity launch prerequisite.** The authorized non-elevated host has the
absence above. The existing full administrator context was authorized only for
provisioning/sealing and rollback, not runtime launch. Its prior read-only
inventory shows SeIncreaseQuota present but disabled, SeAssignPrimaryToken absent,
and SeImpersonate present. Therefore “run elevated” is neither authorized nor
demonstrably sufficient; no new UAC request was made.

The conservative documented cross-identity caller baseline is existing quota and,
where native assignment requires it, assignment privileges, while the original
worker/child remains the separately approved standard token. No LocalSystem
service/token was borrowed, no service installed, no account policy changed and
no elevated development session started.

The remaining focused owner boundary is a **specific, separately authorized
one-shot runtime custody context with independently verified existing capability**,
or an explicitly reviewed restricted-token/provisioner policy within the original
contract. This investigation has not identified an already qualified instance of
either. It does not request or imply a permanent privilege grant. No alternative
transport, issuer, acquisition owner or architecture is proposed.

## 5. Evidence, commands, preservation and stop

Investigation evidence:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-1314-compatibility-314bee09c1e248e3b26a61201bfab2ce`.
Original failed acquisition/rollback evidence remains at the directory recorded
in `CP06-NATIVE-LOCAL-QUALIFICATION-RESULT.md`; none was overwritten.

The reproducible read-only query command was:

```powershell
powershell.exe -NoProfile -NonInteractive -File <investigation-evidence>\Query-CallerToken.ps1 -OutputPath <investigation-evidence>\original-host-native-caller-token.json
```

The host query ran outside the tool sandbox, without UAC or administrator
elevation, and exited **0**. A successful sandbox query also exited **0** but is
classified as a different identity. Two earlier query-only runs exited **1** on
ERROR_BAD_LENGTH while the investigator's temporary query buffer sizes were
incorrect; their errors remain recorded. Exact-size buffers for the fixed token
classes repaired the query. These were token metadata queries, not repeated
native acquisition attempts. The final query records its checked handle closure.

Native M8 launch attempts this investigation: **0**. Restricted-token creations:
**0**. Privilege adjustments: **0**. Protected operations: **0**. Production code
changes: **0**. No executable rebuild, checkpoint rerun or new GREEN claim.
Read-only source/API investigation and the temporary compiled metadata query are
the evidence classifications; no new protected-execution result is claimed.

All existing script/source hashes and all four frozen artifact hashes are checked
against the preserved before-inventory. Exact inspected source identities,
before/after manifests, query logs and evidence hashes accompany this report.
The previous attempt's checked closure, rollback and 12288 logical outcome-byte
snapshot remain historical evidence, not a new live or persistent accounting
pool. No new M8 reservations or resource lifetime were created by this task.

The stopping prerequisite remains original explicit-token child acquisition under
an authorized compatible runtime/actor configuration. The ten protected cases
remain unmet. Existing control results, legacy admission evidence, AL/CP source,
authority guards and frozen worker bytes are preserved. No further launch attempt
is justified under unchanged caller conditions.
