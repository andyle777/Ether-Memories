# M1 authority, admission and prelaunch implementation plan

**Goal:** implement M1's actual independent file loading, retained lease, create-once consumption and original-controller binding in disposable Windows installations.
**Architecture:** extend the existing controller by an additive internal partial; preserve its reservation/deadline/retained-worker machinery. New isolated offline components stay outside canonical loading and cannot create children, final contexts or requests. Use accepted parser/claim format and original I/E/T namespace. No existing source changes planned.
**Tech Stack:** Windows PowerShell5.1, existing .NET Framework C# compiler, local NTFS fixtures.
**Spec:** adopted M1 row in ../f5d-r16c3b/FINITE-INTEGRATION-SEQUENCE.md; accepted R16C.2 authority/context contracts and R16C.3A claim format. Current owner M1 request narrows execution to disposable offline resources.

## Global constraints

Baseline e76df1a98310c8cad64eeb20e2d0284acaadbfc5; existing branch dev/v0.8.0-t3-r16c-integration. Preserve all603 files, frozen R9/pins, all six completed components and separate FIX006. No production configuration/claims/permissions, native worker, issuer, FIX006 port, repin, force push, merge or release. WA/IA/PS pending. Individual receipt limit1048576; aggregate resource approval pending.

## Implementation decisions within approved M1

- Fixed offline fixture bootstrap takes only a fresh/test fixture ID under one dedicated disposable temporary namespace, never an admission-supplied production path. Independent persistent profile and accepted authority record are test-manager-provisioned once; no startup identity generation or repair. Equivalent filesystem/test-manager code remains inside the logical test trust model. Production bootstrap always denies; no production profile is minted.
- Load original profile/authority before mutable installation.id; validate exact parser data against actual opened fixed NTFS root identity. Retain non-inheritable authority/metadata/ancestor handles, reject reparse/unsupported/hardlink files, snapshot and recheck actual opened identity and owner/DACL bytes. Snapshot stability is not effective production protection; protection/authenticity flags stay false.
- Create claims relative to the retained root using NtCreateFile(FILE_CREATE), then exact approved audit-body write/Flush(true)/readback. Same existing hash/key/name, no run in key. Existing/partial/ambiguous claims are never repaired or removed. Separate pure claim-IO completion helper allows test-only faulting stream wrappers to verify actual partial-file retention without adding a production fault switch.
- Controller issues and registers original request/session/reservation/worker references before blocking IO; uses existing monotonic budget. Actual consume freezes immutable offline prelaunch binding. Revalidation requires the same original manager/request/worker/run/binding/lease and time; no reconstructed receipt/DTO can grant setup/dispatch. Missing authentic dependencies always deny actual setup/final issuance. Held resources close only after preparation thread exits; claim bytes persist.

## Review focus

- A/B/A and fresh runs must not change persistent eligibility or consumed bytes.
- A copied/reflected same-label context must fail registry/reference checks.
- Path aliases, changed identity/protection, wrong root or authority uncertainty must fail closed; no ACL modifications in tests.
- Deadline expiry during loading/IO cannot publish eligibility or release active ownership.
- Partial write/flush/readback errors and old/new/unknown claim bodies must never refund consumption.

## Tasks and verification

- [x] T1 Write focused M1 tests and missing-component RED. Test actual NTFS identity/held files and independent A/B/A; implement PhaseA.M1Authority.cs and test fixture bootstrap.
- [x] T2 Write claim/prelaunch integration tests before code. Implement PhaseA.M1Prelaunch.cs using existing controller; immutable request, registered reservation/binding, existing namespace/body and root-relative creation. No dispatch interface.
- [x] T3 Verify positive first consumption, original-context substitutions, missing dependencies, malformed authority/metadata, held replacement, restart/replay/race, old/partial/unknown bodies and real partial-file IO helper failures. Cross-process children execute M1 preparation only.
- [x] T4 Run focused compatibility and production denial; parse/compile/typecheck/build/project suite; independent whole-change review. Preserve all failures/repairs and final file hashes.
- [x] T5 Produce bounded aggregate-byte/concurrency/retention/copy/recovery recommendations for M3/M5, exact M1 exit map/blockers/report/inventory/manifest/byte-exact patch. Preserve roadmap and dependency register by reference.
- [ ] T6 Reviewed commit/push existing branch; verify exact remote identity/full tree/protected refs and standard CI. Record actual publication externally, keep raw/private evidence outside public repo.

Execution: inline under the owner's concrete M1 implementation authorization. No new design/requirements ballot or approval pause: existing accepted contracts and M1 scope settle the design. Independent review is mandatory before publication. Work beyond M1 still requires separate approval.

Local implementation, verification and source review complete. Final artifact review/commit/push/remote CI are ordered publication actions; exact post-review outcomes are recorded externally, not presumed by checked implementation tasks.
