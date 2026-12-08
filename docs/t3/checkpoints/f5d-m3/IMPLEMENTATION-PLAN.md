# M3 suspended factory and resource ownership implementation plan

**Goal:** compose the adopted M3 lifecycle/ownership seams offline on the original M1/M2 controller, preserving denial of production activation.
**Architecture:** optional original-worker hooks in M2 integrate a sealed offline resource composition. Reuse PhaseAEtlPipes and IPhaseAFixedProcessOperations/IPhaseAFixedProcess signatures with a closed symbolic backend; never instantiate the native backend. An explicit shared offline accounting scope evaluates the existing byte/count/parse/copy proposals across original controller invocations. It is not an installation authority or production coordinator.
**Tech Stack:** existing Windows PowerShell5.1/.NET Framework and compiler, existing fixed core/v2/M1/M2. Execute inline using the executing-plans and TDD workflows; one independent reviewer at completion.
**Spec:** owner M3 request over b712ebe556fc6870394fc0790f019f27c818aa91; ../f5d-m2/M3-INTEGRATION-DEPENDENCIES.md; existing M1-M8 finite roadmap. Existing decisions are adopted, so no new architecture/requirements approval campaign.

## Concrete scope and implementation decisions

- Add PhaseA.M3.ResourceComposition.cs: original-reference registration on the same controller; resource owner, simulated actor/Job/process and three endpoint roles; preparation/terminal/cancel/reconciliation distinctions. Existing pipe owner creates and closes only symbolic handles through the sealed offline backend. Native guards remain unchanged. Actual core IO and typed observations remain M2; modeled endpoint/process completion is explicitly not native evidence.
- Extend only PhaseA.M2.FixedWorker.cs and PhaseA.M2.TypedTransport.cs with optional before-core, after-return, publication and cleanup hooks. Calls erase in standalone M2. Only its exact original retained thread may prepare resources; attached M3 cannot be bypassed by calling M2 directly. Cleanup waits outside the controller gate and cannot release M1/M2 ownership while M3 remains unresolved.
- Add PhaseA.M3.OfflineAccounting.cs: shared disposable experiment scope,2MiB pair reservation before M3 copies; charge original canonical bytes retained through M2 plus M3 defensive copies; one parse at a time with explicit bounded canonical-copy allowance. Retain required evidence after resource cleanup, no eviction.16MiB and32/128/128 candidate backpressure do not change production configuration/coordinator guarantees. Counters are logical live encoded allocations, not managed-heap/GC limits. Existing M2 parser/data allocations before attachment remain outside this scope and are disclosed.
- Add strict separate M3 offline loader, fixed source set, exact marker/type/controller associations. No factory/image/command/script/path inputs, native callbacks or alternate context issuer.
- Tests reuse existing disposable M1/M2 setup in test-only code. Cover original references, interrupted/partial setup, unknown creation, cancellation versus completion, pending three-role IO, exit/Job/close failures, original deadline, adverse result retention and accounting backpressure/copies/parse contention. No native workers or protected resources.

## Review focus

Uncertain creation and failed closes must retain ownership; neither cancellation nor a termination request proves completion. No cleanup waits under the controller gate. No foreign/copied invocation gets cleanup or recovery authority. Resource cleanup cannot erase operation facts or refund claims. Required evidence remains charged after cleanup. Symbolic signals never become production authentication. All15 scenarios, five operations,74/71 and172/220 layouts, unknown-count no-frame, M1-IR-01 and M2 source/ownership repairs remain.

## Tasks

- [x] T1 Preserve baseline and missing-component RED; implement positive/negative regressions first.
- [x] T2 Implement resource/accounting composition and minimal optional M2 hooks; run isolated disposable tests and preserve all RED/repairs.
- [x] T3 Verify loader, applicable M1/M2/protocol/authority/receipt/ownership/production guards, compile/parse/project; collect accounting observations without another full timing campaign.
- [x] T4 Independent source/evidence review, exact patch/inventory/exit map/remaining M4 dependencies/report/manifest and preservation checks.
- [ ] T5 Reviewed commit/push existing branch, exact remote tree/reference readback/four standard CI jobs, private evidence archive and receipt.

WA/IA/PS PENDING; production authority NOT_PROVISIONED; authentic producers/context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; LIVE UNVERIFIED; FIX005 BLOCKED; FIX006 INCOMPLETE; RELEASE NOT_AUTHORIZED. M4-M8 and FIX006 implementation are not authorized by M3. No production provisioning/claim writes/permissions/privileged activation/repin/force push/merge/release.

T5 remains post-review publication/evidence closure; exact final remote/CI and archive outcome is recorded externally after publication.
