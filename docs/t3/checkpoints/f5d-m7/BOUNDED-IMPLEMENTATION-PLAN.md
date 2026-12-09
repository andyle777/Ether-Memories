# M7 bounded offline durable evidence implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task after focused owner approval. Do not begin under this documentation checkpoint.

**Goal:** Prove bounded disposable pre-cleanup publication, independent verifier restart and monotonic adverse-test retention under the exact approved companion contract.

**Architecture:** Reuse original M1-M6 coordinator/context/ownership and shared accounting. Add a closed offline evidence snapshot/signature/file reader, never a production issuer or alternative admission path.

**Tech Stack:** Existing Windows PowerShell 5.1/.NET Framework/C# compiler, RSA-3072 SHA-256, existing canonical JSON primitives and no-follow filesystem patterns; no dependency/runtime change.

**Spec:** [DURABLE-EVIDENCE-CONTRACT-OWNER-REVIEW.md](DURABLE-EVIDENCE-CONTRACT-OWNER-REVIEW.md), exact owner-approved digest required.

## Global constraints

- Existing 15 scenarios, v1/v2 layouts, both receipt schemas and final.v1 unchanged.
- Existing I/E/T claims and E/T coordinator semantics unchanged; no claim refund or deletion.
- 1 MiB artifact ceiling; 16 MiB shared logical candidate accounting; 32/128/128 existing capacities; no eviction.
- Offline authority only; production provenance/context/dispatch unavailable; unknown-write-count has no result frame.
- Existing operation/cleanup budgets/reporting criteria and original monotonic success cutoff unchanged.
- No implementation before focused contract approval. No native activation, production source authority/provisioning, unrelated FIX006, WAL changes, repinning, merge or release.

## Review focus

1. A correctly signed untrusted/native-looking record must remain untrusted; test both schema-valid forged provenance and wrong signing scope.
2. Restart must use independently pinned expected inventory, not trust artifacts/key data beside the evidence; test missing/rolled-back trust fixture and unknown required records.
3. Interrupted publication before persistence cannot guarantee recovery; pending-required marker must block success without fabricating a saved record.
4. Any direct lower cleanup route must encounter the original pre-cleanup publication barrier before destructive mutation; test cancellation, partial source and cleanup races.
5. Retained buffers/catalog/signature/parser costs must exhaust the original shared pool predictably; test simultaneous last slot, blocked IO and retained failures, not just one happy-path record.

## Task 1: Exact format, observation mapping and disposable authority

Create `scripts/t3-phase-a/PhaseA.M7.DurableEvidence.cs`, `PhaseA.M7.DurableEvidence.Tests.cs` and `.Tests.ps1`. Reuse `ReceiptCanonicalJson`/`ReceiptValue` inside the same offline test assembly and existing accepted receipt validators; do not alter their grammar or limits. Sealed internal types: `M7OfflineSnapshot`, `M7OfflineRecoveryExpectation`, `M7HistoricalView`; none can construct live locators or dispatch contexts.

Proposed internal interfaces, authority-limited to the fixed disposable runner: `byte[] EncodeSigned(M7OfflineSnapshot original, M7OfflineSigningLease lease)` and `M7HistoricalView VerifyHistorical(byte[] artifact, M7OfflineRecoveryExpectation expectation)`. The signing lease must be provisioned by the authorized disposable manager; no generic caller-provided signer delegate/key import or production entry. Expected artifacts/authority fixtures use the exact contract serialization, never implicit parameter defaults.

- [ ] Write RED tests for byte framing/order/length/signature coverage, exact key scope and immutable original-source export; preserve actual failure output.
- [ ] Implement canonical shapes/capture mapping without reinterpretation; preserve M5 status/aborted, all original/partial/failed/adverse/unknown data, exact opaque Stage2 bytes and separate closed Stage2 failure/lifecycle snapshots. Test timeout/launchError/operationFailure and exact later resource snapshots; existing blobs alone are insufficient.
- [ ] Verify positive roundtrip and rejection of all unsupported fields/versions, missing vs null, false positive Read digest, unknown write count/frame, mismatched original receipts, signature tampering and malformed bounds.
- [ ] Verify RSA provider support under actual supported runtime without persisted production key containers; fixed parameters only. Inspect canonical roundtrip/partial source loss independently.

## Task 2: Owned publication, historical restart and resource reservation

Create `PhaseA.M7.OfflinePublication.cs`, `PhaseA.M7.OfflineLoader.ps1`, `PhaseA.M7.Restart.Tests.ps1` and a fixed `PhaseA.M7.RestartVerifier.ps1` test entry. Test-only file layout is confined to a manager-created disposable subtree. No general path/executable interface or production evidence writes. Interfaces: `PublishM7Offline(M6OfflineContext original)` returns an immutable IO-observation view; `ReadM7HistoricalOffline(M7OfflineRecoveryExpectation expected)` returns a historical view with independent authentication/source/IO dimensions. No method returns eligibility or a production context.

- [ ] Add RED process-restart test: publish exact original disposable facts, close publisher/verifier state as permitted, start a separate process with public expectation/pin only, verify original adverse-test and uncertainty survives; prove the child has no private key or original object references.
- [ ] Reserve all required slot/byte/copy/parser/crypto charges through M3 before allocation; retain original buffers/IO ownership on uncertainty. At most one outstanding owned publication/readback per context; one shared parser. No blocking IO under controller gate.
- [ ] Implement CreateNew/full write/Flush(true)/close/separate handle readback and immutable expectation generations; each fact separate. Preserve partial artifacts, pending markers and prior generations.
- [ ] Exercise actual disposable disk/restart paths plus explicitly labeled injected write/flush/readback/close/IO-hang faults. Test wrong context/record/key/expectation/claim/run/epoch, duplicate publication vs legitimate reread, tamper/truncation/extension, reparse/root replacement, replay/rollback/deletion and capacity race.
- [ ] Measure serialized bytes/base64 expansion, all logical charges, copies/parser nodes/crypto allocations, retained heap/private/working set, IO concurrency, write/flush/readback/restart latency and retained failure disk costs. Distinguish observations from modeled bounds. Keep PS pending.

## Task 3: Original cleanup barriers and D05 integration

Bounded candidate modifications: `PhaseA.M6.ContextLifecycle.cs` and original lower cleanup guards in `PhaseA.M3.ResourceComposition.cs`; `PhaseA.M5.OriginalEvidence.cs` immutable snapshot access only if necessary. `PhaseA.Stage2.ps1` and `PhaseA.Evidence.ps1` may gain separately reviewed capture/reader seams with test-only denial and original source checks; no authentic native publisher/issuer activation. Preserve live reader semantics and old callers with M7 inactive. `PhaseA.EvidenceCoordinator.cs` is a candidate only if original capacity/ownership cannot be reused without a minimal seam; no second coordinator.

- [ ] Add RED tests for direct cleanup/cancel/finally bypass, initial adverse finding plus cleanup exception/incomplete IO, restart during sequence-1 publication and later successful cleanup; original sequence 0 must remain exact and its adverse-test floor monotonic.
- [ ] Insert pre-cleanup freeze/publication/readback barrier while original source/fixture/token/process references are retained. IO remains outside gate; original controller owns all pending operations. On failure, deny destructive cleanup and retain ownership; safe termination that destroys evidence requires a demonstrated separately reviewed policy, never silent bypass.
- [ ] Ensure the optional cleanup artifact does not overwrite/re-sign original observations or alter operation cutoff. Cleanup expiry and actual reconciliation remain distinct; missing cleanup evidence blocks positive acceptance.
- [ ] Verify historical authenticated model FAIL is retained across later cleanup; genuine security remains UNVERIFIED without original-production provenance. Keep final.v1 validation/serialization untouched.

## Task 4: Exit verification, review and publication

- [ ] Run each new test script under `powershell -NoProfile -File ...`, then applicable original M1-M6 source/loader/fault/claim/receipt/protocol/v1/unknown-write/adverse-verdict regressions, compile and PowerShell parsing. Record exact commands/runtime/results, initial RED and repairs; no native test campaign.
- [ ] Run project typecheck/build/tests and required standard CI after reviewed implementation changes. Preserve previous failure/timing/frozen archives and all old remote branch heads.
- [ ] Require independent source/evidence review, resource/accounting review and exact source/test patch/manifest; correct demonstrated defects with RED-first tests and scoped repeats.
- [ ] Only after actual authorized implementation, independent restart and applicable regressions pass may report `M7_F03_F04_D05_DURABLE_EVIDENCE_VERIFIED_OFFLINE`. Otherwise state exact remaining defects. Do not start M8 automatically.

This plan is not a production implementation approval. Real source details and exact test outputs must be reviewed after authorization; planned tests here have not run.
