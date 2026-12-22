# Path B essential dependency resolution

This is part of the owner's 2026-12-21 applicability amendment. It is not native
qualification or final acceptance. Every P0/P1 row has an individual decision
in `T3-PATH-B-REQUIREMENT-DISPOSITION.json`; this document explains the practical
dependency boundaries and supporting local evidence.

## Evidence boundary

`tsconfig.build.json` builds only `src/**/*.ts` into `dist`. `package.json`
publishes `dist` and the existing package documents, with only the library root
and package metadata in its supported exports. The actual npm dry-run inventory
contains 134 files and no Phase A script, C# file, executable or DLL. Source
inspection finds no PhaseA/M8/FIX_005/FIX_006 or child_process reference in `src`.
`runPrivateT3Admission` has only its declaration in `src`; no supported public
entry point delegates to that dormant private seam. The public durable runtime
continues through its existing local mutation/authority implementation.

This proves a supported API/package perimeter, not an OS sandbox against a
caller deliberately running repository scripts or importing private files by
absolute filesystem path. The library's trusted-caller/OS-permission boundary
in SECURITY.md is unchanged. Production M8 native dispatch guards, including
the context-unavailable production worker entry, remain byte-for-byte unchanged.

## Retained P0 dependencies

| Rows | Retained local duty and implementation | Supporting reused tests / excluded dependency |
|---|---|---|
| N12, P02 | Stable mutation ID plus stable intent yields one effect and reconstruction of the original committed result; changed intent rejects. `DurableEtherMemories`, `mutationPreparation`, `receiptLedger`, `productionOperations`, `FsWalStore`. | `durable-runtime`, `b24-t3-retry-identity`, `b24-t3-retry-barrier`, `recovery-mutation-index`, `mutation-history-verification`. Does not require Windows I/E/T claims, source tokens or a production worker. Historical claims stay consumed. |
| N13 | Reject wrong store/user/intent and malformed authoritative state without discarding committed data. `StartupRecovery`, codecs, recovery authority and local identity checks. | `startup-recovery`, `persistence-codecs`, `persistence-contracts`, `portable-import`, `b24-t3-admission`. No production MachineGuid/profile provisioning is inferred. |
| N14, P01 | Model/import data does not grant identity or write authority; supported edits remain application-controlled and disclosure stays within existing host capability rules. | `host-capabilities`, `adaptive-routing`, `portable-import`, local API validation suites. `userId` is not upgraded into an authentication credential. No universal authorization retrofit or protected worker is needed. |
| P03 | Deterministic provider-absent memory/retrieval, compatible local APIs, unchanged store/context/portable/WAL/receipt/HEAD/checkpoint semantics and supported platform guarantees. | Full project result, including memory, retrieval, codecs, roundtrip and Windows recoverable suites. Existing out-of-contract K12B diagnostic remains skipped; accepted K12C remains. No new format or physical power-loss claim. |
| H01 | Existing local/public-path receipt and mutation-history integrity remains; no erased-WAL complete-history or external signed provenance claim. | `b24-phase1-public-receipts`, `receipt-ledger`, `mutation-history-verification`, `production-roundtrip`. Does not require a protected independent security signer/recovery service. |
| U07 | Retain each applicable local old-writer/read/visibility/IO/integration obligation below. | Do not substitute the deferred native matrix for local tests or treat a private seam as public production integration. |

The cited suites are the existing passing suites in the preserved 1,260-pass
project result, not newly invented tests or claims of Windows security approval.
Their source/build/config/lock inputs remain unchanged and the same Node runtime
is recorded. The previous full project run is reused; it is not described as a
new full-suite run on this date.

## U07: each local dependency remains required

1. **Old writer:** existing recovery/writer authority, stable store association,
   retry barriers and rejection of incompatible work remain. The public runtime
   and `withRecoveryAuthority` do not require Windows account separation.
   `durable-runtime-concurrency`, `b24-t3-session`, `b24-t3-retry-barrier` and
   `b24-t3-retry-identity` cover applicable local interactions. No hostile-process
   or privileged old-writer exclusion guarantee is added.
2. **Read/disclosure:** correct memory content, existing local selection/user
   checks and opt-in host disclosure remain. Callers still supply OS permissions
   or an application service boundary. Broker/legacy access-token denial and an
   independent native-Read witness are outside this release's claims.
3. **Pending visibility:** a published committed generation must not be replaced
   by an uncommitted candidate. Pending writes retain exclusion; an unsettled
   write is not success. `b24-t3-pending-write`, pending/session tests and durable
   runtime concurrency exercise existing mechanisms.
4. **Delayed IO:** preserve ownership, retry/acknowledgement barriers and recovery
   or error state until actual disposition. `b24-t3-pending-write`,
   `b24-t3-retry-disappears`, `b24-t3-retry-barrier`, WAL fault and recovery tests
   cover local behavior. Cancellation is not proof of completion. No global
   synchronous-native-call deadline is promised.
5. **Integration/FIX_006:** ordinary published memory mutations and receipt/replay
   behavior stay required. `runPrivateT3Admission` remains dormant and unexported
   through the supported package root; tests of it are scoped internal evidence.
   The original full native FIX_006/protected integration remains incomplete and
   deferred. That status is not converted into PASS. No HEAD v2, new anchor,
   alternative issuer or permission bypass is introduced.

## P1 native non-applicability and retained local equivalents

PA12–15 and PA27–29 refer to protected child/Job/fixture-account experiments.
N02/N04/N07/N08 and U05 refer to protected dispatch acknowledgement, supervisor
reporting, process exit, groups or Jobs. All twelve are non-applicable to a
supported package API that creates none of those profile resources. This
decision is tied to the measured package/build/export/source boundary above.
It is not based merely on their priority label and is not a native PASS.

Ordinary local resource obligations remain in N05/N09/N10/N11 and C01: owned IO,
writer exclusion, correct cleanup/error/recovery state and no false successful
completion. Existing filesystem/runtime/recovery tests supply local evidence.
When a preserved native component is separately used or tested in the future,
its original owner, bounded reconciliation, uncertain-charge and no-blind-close-
retry rules still apply; this amendment grants no new native execution authority.

N01/N03/N06/N15/N16 retain configuration/validation, existing timeout contracts,
correct outcomes and compatibility without requiring the disabled transport.
A07 retains truthful timing/no late success under existing API contracts while
its native percentile benchmark is deferred. PA30 retains the requirement for
individual evidence under this amended scope, not a false claim that all native
experiment stages completed.

## Recovery, confidentiality and limitations

Deferring F03/F04's authenticated independent security-evidence service does not
defer WAL/receipt integrity, crash recovery or known adverse observations. C01's
separate operation/security findings, cleanup and acceptance remain; a successful
cleanup cannot erase a known failure. The historical protected profile keeps its
failed/unverified/not-run findings independently of the local-scope verdict.

Windows process-recoverable support remains explicit opt-in, strict remains the
default, and regular-file synchronization remains mandatory. Existing limits
on power loss, OS/kernel crash, mapped/cloud/network storage, hardware failures,
universal filesystem support and lock breaking remain exactly the documented
ones. Internal scratch integrity is not an independently signed security claim.

No unresolved retained-scope dependency on protected tokens, Job/pipe owners,
production signing keys, independent recovery principals or profile provisioning
was found. This is limited to the defined release and valid evidence; it does
not assert that every possible defect or future deployment is covered.
