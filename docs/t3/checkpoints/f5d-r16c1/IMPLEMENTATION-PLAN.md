# R16C.1 core observations and offline adapter plan

Goal: close only the documented stage-observation gap on the exact published R16B baseline `131fda90a3f9628ce76d8dad9894f5941d755c75`.

Architecture: retain the existing disposable core and every aggregate field; add an immutable operation-stage observation populated only at actual call returns/caught terminal exceptions. A separate internal offline adapter maps those observations to the unchanged v2 wire-data types and keeps subsequent verification/error diagnostics separate. No canonical-loader, controller, admission, authority or production-dispatch integration.

Stack: existing compatible C#/.NET Framework, Windows PowerShell 5.1; no dependency/runtime changes.

Authority: current owner R16C.1 instruction. Contract: unchanged approved R16A pair and R16B `REMAINING-INTEGRATION-GAP-REGISTER.md`. No new protocol requirements or wire fields.

## Constraints and review focus

- Preserve all15 scenarios, fixed targets/payload, 4096+one-probe Read bound, fixture construction/cleanup restrictions, aggregate outcomes/counts/digests, v1 and v2 bytes.
- Start is recorded before the original operation API; completion means an observed terminal operation return/exception, not success or cleanup. Open/flush/close positives require their actual calls to return. Snapshot reads never populate operation observations.
- Preserve confirmed partial counts; a WriteByte exception before return leaves its count uncertain. Keep primary operation and later close/derived/snapshot errors separately. Do not fabricate positive facts or overwrite adverse observations.
- Only a digest computed from the actual Read bytes can set READ_DIGEST_PRESENT. Preserve the legacy write-payload hash as aggregate data but never map it into v2 contentDigest.
- Keep ALLOWED original-operation facts when subsequent verification fails, while overall eligibility remains UNVERIFIED. No security/authentication/authority claim.
- Fixture/scenario/operation association mismatches reject. A fresh same-expectation decode is not persistent replay protection.
- No production context, launch, native actor/Job/factory/fixture integration, FIX006 expansion or changed timing thresholds.

## Task1 - test the gap before source changes

- [ ] Save a failing baseline test that performs an ordinary disposable Read and demonstrates missing stage observations.
- [ ] Add `PhaseA.CoreObservation.Tests.cs/.ps1` covering all15 mappings, actual Read versus write digests, preconditions, association, post-verification separation and existing-field preservation.
- [ ] Write closed test-only FileStream fault variants for partial Read, growing4097 probe, failed Write/Flush/Close, combined operation+close failure and derived/snapshot failures. Test utilities stay outside product classes.

## Task2 - minimal stage observations and adapter

- [ ] Modify only `PhaseA.FixedOperationCore.cs` operation observation boundaries. Add immutable `CoreOperationObservation` on CoreResult; internal mutable state freezes before result publication. Keep original aggregate semantics and public execution/factory signature.
- [ ] Add `PhaseA.CoreObservationAdapter.cs`: internal `OfflineCoreResultAdapter.Map(CoreResult, ResponseExpectation, string disposableFixtureId)` returns a wire result plus immutable original/verification diagnostics. It is not a production request/context/dispatch interface.
- [ ] Verify stage/error/count/digest flags from actual call events; retain source failures and repair only demonstrated defects. Add per-file byte-preservation attributes for new files.

## Task3 - applicable verification and decisions

- [ ] Rerun original30 core cases, original34 v2 groups, existing v1/CONTROLLED_WAIT/production-denial guards, compilation/parsing and project checks. Do not repeat the R16B implementation campaign or timing/native acceptance campaigns.
- [ ] Identify exact remaining FIX005 versus claim-specific FIX006 integration dependencies from existing adopted IDs, gates and source. Prepare a minimal proposed next scope; do not implement it.
- [ ] Fresh independent review of source, mapping, tests and publication evidence. Preserve all RED/fault/failure records; raw logs, fault-source copies and binaries remain private.

## Task4 - reviewed publication

- [ ] Emit actual source/test patch, mapping specification, verification results, exact changed inventory, independent review, gap/decision register, report and SHA-256 manifests.
- [ ] After review and applicable regressions pass, commit/push only `dev/v0.8.0-t3-r16c-integration`; verify remote tree/head and standard CI. Preserve all other reference heads and frozen archives/pins.

Ruling: controlled failure tests compile isolated copies using a test-only FileStream subclass. The product core gains no injectable delegate, external path/provider, test switch or authority factory. Such tests exercise ordinary disposable IO plus synthetic error paths, never native authorization evidence.
