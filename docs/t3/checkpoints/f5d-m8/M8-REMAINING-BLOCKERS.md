> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# M8 remaining blockers — 2026-12-20

M8 remains PARTIAL. Production DENIED; activation HOLD. This inventory changes
no adopted acceptance requirement and grants no provisioning, acceptance or
release authority. Classifications describe engineering priority and deployment
scope, not permission to waive requirements.

## Current baseline and evidence

Authoritative worktree: `github-sync-20261130/m8-production-candidate`, branch
`dev/v0.8.0-t3-m8-production-candidate`, HEAD
`4a995725b753d9258dd4783fab406c1719093d9d`. The parent workspace is a different
checkout (`main`, `382d5f20…`); it is not the implementation baseline. All prior
uncommitted work and evidence remain. Fresh task evidence is under
`<LOCAL_PROFILE>\AppData\Local\Temp\em8-final-88d5aeb8`.

Fresh verification: typecheck/build pass; project suite **1,260 passed, zero
failed, one skipped**. Thirteen focused M8 suites and the new preflight test
pass. Component native evidence is same-user disposable acquisition, not the
protected cross-identity matrix. See `M8-VERIFICATION-RESULTS.json` for exact
commands, exits, classifications, preserved failures and source identities.

The accepted threat-model distinction is explicit in `SECURITY.md`: this is a
local memory library, not an authentication/authorization system; callers control
OS permissions and disclosure. The adopted R13 prospective T3 contract and two
M8 contracts additionally require a protected Windows execution/evidence profile.
Their current mandatory scope cannot disappear by relabeling it P2.

## Finite outstanding inventory

| Requirement / priority | Current source and contract | Failure consequence | Current disposition / next action |
|---|---|---|---|
| Memory persistence, retrieval and mutation identity — P0 | `src/core/{DurableEtherMemories,MemoryRetriever}.ts`, `src/persistence/{StartupRecovery,walReplay,receiptLedger,recoveryMutationIndex}.ts`; R11-P01/P02/P03/H01/U07 | Lost, repeated, misattributed or incorrect memory; malformed imports accepted | Implemented and freshly verified within existing tests. No reproducible new core defect found; do not reopen closed milestones. Preserve supported formats and identity/intent checks. |
| Input/resource/cleanup correctness — P0/P1 | M3 pool, `PhaseA.M8.ManagerPreparation.cs`, `PhaseA.Atomic.cs`, `PhaseA.FixedTransport.cs`; R11-N03–N15, PA12–15/27–29 | Late success, unbounded work, leaked handles or duplicate release/operation | Original owner and exactly-once accounting have fresh component evidence. Full protected lifecycle remains unverified. No physical-memory or hard synchronous-native-call deadline claim. |
| Missing startup inputs — P1 | `LocalFixture.Run.Tests.ps1`; `Startup.Tests.cs:114`; CP06 instrumented qualification | Accounts/rights can be provisioned before an avoidable missing-file failure | **Repaired and verified.** All three fixed startup files must be present before staging/elevation. RED 1 → GREEN 0; actual administrator boundary mocked, zero elevations. Presence grants no artifact approval. |
| Fresh acquisition evidence after bootstrap — P1 if fixed-worker feature is enabled | `M8.LiveProvenance.cs` (`ReadDisposableProvenance`, `Observe`), `M8.EndToEnd.Manager.cs` (`FormM8ExecutionHandoff`); R11-F01/F02/N14, profile §§3–4, handoff contract | Wrong/expired native association could authorize an operation, or legitimate dispatch is denied | Implemented but integrated verification unresolved. Historical `ORIGINAL_NATIVE_EVIDENCE_REQUIRED` has no subordinate native cause. The next invocation failed before probes because of packaging; it did not re-exercise that predicate. Do not guess token access error 5 or loosen checks. |
| Actual cross-identity execution and 15-case matrix — P2 profile assurance; P1 correctness within that feature | `LocalFixture.Tests.cs`, `M8.DisposableFixedWorker.cs`, CP-01–06; adopted PA01–30/U03/U04 and original R15 map | Protected access claims and token/endpoint/deadline binding remain unproved | Same-user AL/CP evidence is not complete acceptance. Prior five controls remain historical; ten protected cases unaccepted. Latest invocation has all 15 NOT_RUN. Requires a separately authorized, complete disposable run if this profile is retained. No provisioning run in this task. |
| Production worker entry join — P1 for production fixed-worker support; P2 optional deployment feature | `PhaseA.FixedWorker.cs` Main calls `RunBound(null,null,null)`; M6 lifecycle and profile §4 | Production worker cannot obtain a verified context; dispatch stays denied | **Unimplemented production join**, not merely missing configuration. A real entry point/build exists, but main intentionally returns context unavailable. Disposable CP implementation cannot silently become production. Complete existing context/trust binding if feature retained; otherwise explicitly defer disabled feature through contract amendment. |
| Protected bootstrap/claim/setup/final-context issuance — P1 within protected feature | `M8.ManagerPreparation.cs`, M1/M6; profile §§1/3/4 | Forged/self-authenticated configuration or claims; unsafe production dispatch | Held IO/parser/protection foundations exist; `ProductionAuthorityVerified` and `SetupPermitIssued` remain false. **Production issuer/source join not complete.** Approved source contracts are not missing approval again. Actual production host/store/principals and provisioning provenance remain external IA inputs. |
| Original-operation and native-Read corroboration — P2 | M4/M5, `ReadPipeWitness`, protected fixture observation; R11-PA19/F02/U04/U07 | A later probe or handle open could be falsely reported as original protected-byte retrieval | Disposable core/typed protocol exist. Authentic production witness/custody remains incomplete; do not manufacture it from receipts. Must complete or explicitly defer protected-operation assurance, retaining ordinary memory read correctness. |
| Authenticated production durable evidence and independent recovery — P2, with ordinary durability P0 retained | `M8.EvidenceFrame.cs` / `EvidenceSignature.cs` are untrusted diagnostics; M7 offline path; companion §§3–6, R11-F03/F04/C01 | Forged, suppressed or rolled-back security conclusions may be accepted | **Production source gap:** trusted signer/public-authority/current-inventory/recovery-owner joins and final verdict consumption remain incomplete. Missing production keys/independent custody are additional external inputs. No amount of parsing or valid fixture signatures establishes production authority. |
| Worker artifact approval/deployment — P1 correctness and P2 protected deployment | WA package / profile §2, G02 | Unreviewed or substituted executable executes | Mode selected: owner-approved flat hash/protected deployment; signer null. Exact frozen candidate/build evidence exists; final WA approval and actual protected deployment pending. Any successor bytes require new hash/review. Authenticode is not an additional mandatory mode. |
| Installation and protected trust configuration — P2 | IA packet, profile §§1–4, companion §§4–5; G03 | Untrusted actor can change policy, identity, key or recovery selection | Actual deployment host/installation/root/principal/ACL/key/recovery facts NOT_PROVISIONED. Disposable Runtime/Broker/Legacy roles are not production configuration. No host changes here. |
| Execution-authorization key source/representation — P2 | Owner authenticated-handoff decision, closed profile §2 and handoff contract | A handoff could authenticate itself, or reuse durable-evidence signing authority for execution | The independent production verification-key source and signing custody remain unresolved. Execution signing is separate from durable evidence. Any needed closed-profile/approval representation amendment must receive the already-required focused approval; no schema fields or caller-selected trust source are added by this review. |
| Production capacity/timing/retention policy — P1 bounded operation, P2 assurance profile measurement | PS packet and companion §7; G04 | Saturation, inadequate recovery headroom or false deadline/heap promises | Existing 16 MiB logical pool/limits preserved; fresh ownership tests pass. Production provider/native/storage/concurrency costs unverified. Proposed timings and logical reservations are not measured kernel/heap usage or power-loss guarantees. Requires bounded PS decisions if profile retained. |
| Legacy admission fixture — P1 for that legacy regression, not a new core gate | Existing admission runner; R11-A02/U02/N16 | Cannot claim every historical regression passed | Historical `AUTHORITY_NOT_PROVISIONED` versus expected synthetic claim result is preserved; authority fixture absent in recorded run. Not retested unchanged or provisioned here. Does not prove current memory-library failure or cause CP06 native rejection. |
| Closed historical/root-cause searches and VM detours — P3 | R11-A03/U01/U05/U06, original single-host contract and later owner cancellations | Wasted scope; unsupported retrospective or global-handle claims | Preserve evidence; no repeat campaign. VM/VirtualBox not mandatory. No new anchor, supervisor, allocator, issuer, transport, M9 or hardware-security campaign. |
| Final acceptance and release — existing governance, P1 | Adopted G08/G09, R11-A05 | Unsupported production/release claim | Pending. Package metadata is currently 0.7.0 on the 0.8 development branch. No automatic version bump, merge, release, or v1.0.0 claim. |

## Historical labels that must not drive redevelopment

`PRODUCTION-SOURCE-GAP-DISPOSITION.csv` predates AL/CP and still says no fixed
main or acquisition owner. The current source disproves those blanket statements.
The original plan/registers also retain old pending contract labels; the owner
subsequently approved bounded source contracts and authenticated handoff work.
Those approvals do not grant final WA/IA/PS or production execution. This new
inventory supersedes stale *current-state descriptions*, not immutable contracts,
old failures, or the scope of earlier evidence.

## Finite completion recommendation

1. Retain all P0/P1 memory, validation, ownership, deadline, compatibility and
   truthful-result obligations. Current fresh engineering evidence is passing;
   retain the repaired early packaging check and the skipped/out-of-scope test
   disclosure. Resolve only newly reproducible regressions.
2. Make one scope disposition under the **existing** adopted contract: either
   retain the protected Windows production profile and finish the finite source
   joins and native evidence above, or explicitly amend the adopted acceptance
   scope to defer its P2 assurance/deployment obligations while leaving dispatch
   disabled and removing corresponding product/security claims. No amendment is
   presumed. A P2 label alone cannot close T3.
3. For the retained scope, complete its applicable evidence dossier and obtain
   existing T3 final acceptance. Artifact/release decisions remain separate. Do
   not introduce a successor milestone or infer v1.0.0 readiness from these tests.

There is no demonstrated outstanding core-memory defect in this run. There are
still real **unimplemented protected-production joins**, unverified native
integration, external deployment inputs and owner scope/acceptance decisions.
These are distinct; none is hidden behind an environmental blocker or relabeled
as completed engineering.
