# Preserved independent review snapshots and final LF closure

The initial source/artifact reviews below retain their exact historical snapshots. The LF closure records final nine-file byte identities after restoring only baseline LF in three seams; all non-EOL source bytes are unchanged. The caller-mutation wording recommendation is closed by that review. Final focused24/242, all four faults and25-product/212-parse checks were repeated by the implementer on the exact final LF source. No independent test rerun or native acceptance is claimed. Publication/CI/archive require separate final readback.

---

# M6 independent source and evidence review

Review date: 2026-12-09 Australia/Sydney. Reviewer: separate M6 review agent.

## Disposition and reviewed scope

No remaining blocking source findings identified in this exact bounded M6 source snapshot. Inspected source and offline evidence support `M6_CONTEXT_DISPATCH_LIFECYCLE_COMPOSITION_VERIFIED_OFFLINE`, subject to the implementer's remaining final project, artifact, publication and standard CI checks. This is not production context issuance, authentic native evidence, FIX005/FIX006 closure, M7 authorization or release approval.

The reviewer read the owner M6 request, exact adopted M5 assessment, existing M1-M5 seams, all nine changed/new script source/test files, and the raw evidence listed below. No tests were independently rerun. No worker/native launch, token acquisition, provisioning, permissions or product/test source changes were performed by this reviewer. Source and evidence review is distinct from independently executed verification. Final publication/CI/archive identities were not available at this source-review snapshot.

Starting commit: `b55df60211137d49b5fa68c7a994f79517f2fabc`. Isolated successor branch: `dev/v0.8.0-t3-m6-context-lifecycle`. Adopted `M6-DEPENDENCY-ASSESSMENT.md` SHA-256: `03269476A843ED5FD15C33E1E89441043D8F81296062A8B5021042A6A814FC7B`. This value identifies the assessment document's published manifest entry, not the manifest file itself.

## Source assessment

- The new internal original-context registry lives on the existing `PhaseAIndependentControl`. No second controller, alternative authority, generalized execution interface or production issuer was introduced. It accepts only the original registered M5 source and M1-M4 invocation/resource/fixture objects, same manager/session/epoch, original admission reservation and original clock/start/deadline.
- Exact original context identity is checked against manager-owned dictionaries. Copied/reconstructed contexts and source bindings do not become capabilities merely by matching fields. Execution access is one operation/thread at a time through the original gate. Optional lower M2 request/dispatch/result and M1/M3 cleanup/M4 verification hooks deny bypass after M6 registration without changing standalone M1-M5 behavior when M6 is absent.
- Actual operation dispatch reuses the existing M2 typed request consumer and controller/worker lifecycle. Original authority/current deadline checks are preserved before dispatch. One-shot dispatch and result flags do not refund a consumed attempt after failure or cleanup. Exact v1/v2 layouts, fixed fifteen scenarios/five operations, claim identity and existing receipt contracts are unchanged.
- Result consumption validates the exact original M2 envelope through M5 and the original M2 registry, makes one fixed 220-byte private input copy, and invokes the existing verifier once. The caller cannot mutate the private bytes between decoding and original-byte comparison. Accepted results retain the original acceptance timestamp and `UNVERIFIED` security verdict; a successful typed exchange is not authorization or a security PASS.
- Original operation and later M4 verification remain separate. Partial/unknown-write results cannot acquire a result frame or Read digest from later verification. Late source observations remain retained while original success eligibility ends at the original effective deadline.
- The aggregate stopwatch is now private within the context, with read-only elapsed ticks and identity checking. The context no longer exposes direct `Restart`, `Reset` or `Stop` capability. As elsewhere in this offline manager trust model, this is not protection against arbitrary reflection/code with equivalent manager authority.
- Cleanup sets closing intent before operations, shares one monotonic budget across M3/M2 and M1, and retains ownership on unresolved paths. Known M1 cleanup completion is recorded separately from timely cleanup reporting. Cleanup expiry is preserved on successful-late and failed/uncertain-late returns; later explicit reconciliation cannot erase it or change the original operation decision/adverse facts. Retained observation reads remain usable after M1 execution registries are released.
- The fixed source list, same-assembly/type/signature/marker validation and zero-public-M6-product checks extend the existing loader pattern without widening production configuration. The resource envelope remains on the same M3-M5 ticket. No separate receipt pool, automatic evidence eviction or new capacity authority was introduced.

## Findings and repairs inspected

1. Direct lower M3 cleanup initially mutated resource closing state before the M6 access guard rejected it. RED03 records `M6_RED_LOWER_CLEANUP_MUTATED_RESOURCES`; current guard executes under the original gate before mutation. The final focused suite verifies rejection without poisoning legitimate execution.
2. Direct lower M4 verification was initially still available after M6 registration. RED05 reproduces the bypass. Current optional guard rejects before `BeginVerification`; the final suite verifies no verification state was created and the legitimate M6 verification remains available.
3. Reviewer identified mutable caller result input between decode and comparison. RED06 records `M6_RED_MUTABLE_CALLER_FRAME_ACCEPTED`; current consumer validates fixed length and clones 220 bytes before existing verification. GREEN08 and the final copied fault evidence demonstrate rejection of the deterministic mutation boundary without changing product bytes or codec layout.
4. Cleanup could return after the shared budget and still report timely completion. RED07 records `M6_RED_CLEANUP_BUDGET_EXCEEDED`; GREEN09 verifies separate actual cleanup-complete and expired reporting facts. A later explicit reconciliation uses confirmed completion but retains expiry and the original decision.
5. Reviewer identified mutable stopwatch exposure. RED16 records `M6_RED_CONTEXT_CLOCK_RESTART_EXTENDED_ELIGIBILITY`: an actual past-deadline restart previously extended eligibility. Private clock/read-only ticks repair is present; GREEN18 and the final focused suite verify denial and no public/internal mutable stopwatch exposure through the context interface.
6. Reviewer identified expiry loss on a failed M1 reconciliation return. RED17 records `M6_RED_UNCERTAIN_CLEANUP_EXPIRY_DROPPED`; GREEN19 and the final copied uncertain-expiry case verify unresolved ownership plus preserved expiry, without declaring reconciliation complete.

No existing timing threshold or operation budget was increased to repair these failures. No fixture or copied-finalizer evidence was promoted to authentic native acquisition. Original M1-M5 repairs, B2 compatibility history, original FIX006 race-model RED, legacy 500 ms RED and LateAck `INSUFFICIENT_EVIDENCE` remain outside the changed source set.

## Inspected verification evidence

- `24-focused-final.log`: 24 groups, 242 assertions, zero failures. Includes all fifteen actual disposable scenarios, original object/result consistency, no lower-entry bypass, malformed/oversized input, pending-result ownership, actual original deadline expiry, no mutable context clock, concurrent run/cancel/cleanup, historical retention after reconciliation and production denial.
- `faults-reviewed`: four final copied-source cases all pass and each recorded source identity matches the current actual product source. Unknown-write: 10 assertions; caller mutation: 6; successful cleanup expiry: 7; uncertain cleanup expiry: 4. Fault providers are test-only, explicitly untrusted and operate on disposable same-user resources. They do not establish genuine native provenance.
- Original 61-group component campaign: 59 exits zero and two private combined M1/M2 harness failures. The underlying original M1 suite reported 13 groups /145 assertions with no failures, and original M2 reported 25 groups /487 assertions with no failures. The private wrapper incorrectly compared a void-returning `Run()` to numeric zero. Corrected wrappers invoke the existing void/throw contract; targeted logs20/21 pass. This history is preserved, not relabeled as a clean original campaign.
- Existing native source denial, canonical/v1/v2/receipt/authority/claim/admission/ownership, M1-M5 original and combined suites, M6 loader and the original source/result boundaries are covered by the component campaign and targeted final evidence. The historical race RED and unrelated native acceptance limits are not silently waived by these offline results.
- `26-compile-parse-final.log`, private helper source and result JSON: 25 product files compile, 212 PowerShell files parse with zero recorded errors, M6 exported product type count zero, exact same-assembly M6/M4/M3/M2/canonical/coordinator checks. The printed line retained a private `M5` wording typo, but inspected source and JSON actually check M6 exports and invoke the M6 loader.
- `25-resource-final.log` and resource JSON: three actual disposable M6 context/consume/verify/cleanup trials each charge 5,283,206 bytes, including 4,194,304 fixture-observation reservation bytes and 1,060,442 source reservation bytes. Charges remain after cleanup; M3 active and coordinator active/pending are zero in the trials. Observed allocation deltas: 4,253,584 /2,259,856 /2,018,408 bytes; retained heap deltas: 372,240 /41,984 /26,808; process peak working set 89,083,904 bytes. All three consumed result timestamps precede their original effective deadlines and security verdicts remain `UNVERIFIED`.
- Initial focused timeout helper rejected a valid `M1Failure(TIMEOUT_UNRESOLVED)` as an unexpected exception type; its narrow exact-timeout catch was corrected without weakening denial. Initial resource observer `$args` binding and reflected byte-array argument errors were private measurement-harness defects; earlier failures remain and all three complete measurement trials were repeated. Source integrity tests retain their original assertions.

The full project verification was still running at the time of this review; no final project result is inferred here. Publication, final artifact manifest, exact remote identity, all standard CI jobs and archive checks remain the implementer's final verification responsibility.

## Production, native and M7 limits

The new context is explicitly an offline original-object composition. `ProductionDispatchEligible` and authenticity flags remain false; `RequireM6ProductionDispatch` denies with `AUTHORITY_NOT_PROVISIONED`. Actual production authority, approved worker artifact, host/principals, approved fixture policy, authentic fixture/acquisition receipts, native original-operation producers and production-capable context issuance remain absent or unverified.

The native Stage2 acquisition source and this typed M1-M6 offline composition remain separate paths. A successful production-capable join of the exact I/E/T/R/session/reservation/epoch, actual retained actor/process/token/Job/endpoint/worker/fixture and dispatch/result consumers is not supplied by disposable objects or matching hashes. Original native Read remains `UNVERIFIED / INDEPENDENT_OBSERVATION_MISSING`. Report this remaining source/runtime integration gap explicitly; no authentic producer or native acceptance is implied by this review.

The three resource observations preserve candidate 16 MiB scope and 1 MiB individual ceiling. They are engineering accounting/backpressure within an explicit offline scope, not a managed-heap, process memory, native resource or installation-wide bound. Existing setup/parsing and caller-held snapshots are excluded from parts of the measurement; native JSON/copies and concurrency/recovery/timing policy remain `PENDING_PS`.

F03/F04/D05 durable authenticated pre-cleanup evidence, replay/tamper resistance, independent verifier-restart recovery and durable adverse survival remain separate M7 authorization and implementation. No persistence service, WAL redesign, final-verdict schema or unrelated FIX006 implementation is present in the reviewed source delta. In-memory retention cannot satisfy those requirements.

WA / IA / PS remain PENDING. Production authority NOT_PROVISIONED; authentic production provenance UNVERIFIED; production context issuance unavailable; production integration HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; native execution HOLD; LIVE UNVERIFIED; T3 acceptance HOLD; release NOT_AUTHORIZED. M7 does not begin automatically.

## Exact reviewed source/test snapshot

Every row identifies the exact current filesystem bytes reviewed. Any later source change requires a reviewed delta and refreshed snapshot.

| Path | Bytes | SHA-256 |
|---|---:|---|
| `scripts/t3-phase-a/PhaseA.M2.TypedTransport.cs` | 13062 | `C112AA77F244CE2248E7BABF5A680A04FE873C0CC96DB46A4523089F3C5CF56D` |
| `scripts/t3-phase-a/PhaseA.M3.ResourceComposition.cs` | 18304 | `1BFE08856A10D8E3F522FDB4B53EF4D2F483A540A524666D35A8DDB5B348430C` |
| `scripts/t3-phase-a/PhaseA.M4.FixtureAttachment.cs` | 12809 | `8C8C544909D061E5E68EBAFFBB4BA3058564D0D38CDAFA7D1F67939FE85DF61E` |
| `scripts/t3-phase-a/PhaseA.M6.ContextLifecycle.cs` | 13685 | `43F7296D6DEB240F123BE5C54196EEBE807B23C6E36AED533DDC387DCCA3AC51` |
| `scripts/t3-phase-a/PhaseA.M6.Faults.Tests.ps1` | 2887 | `E44CDB49B24761ED29F23AB73D232D97ED1912029E5BEFB23A07EDD0C437A447` |
| `scripts/t3-phase-a/PhaseA.M6.Loader.Tests.ps1` | 4577 | `94872F38E0E2EF7DE5E0615CF6CBEE17350FBFECED3278E9096D8DDD098699C9` |
| `scripts/t3-phase-a/PhaseA.M6.OfflineLoader.ps1` | 5870 | `0D1E132D8AC047CAB03ACBE520A624FC24F9DB4D894119B0E6B9F054ADC0ABA1` |
| `scripts/t3-phase-a/PhaseA.M6.Tests.cs` | 14855 | `907AD283C84B9925231B7FD9B502465C1A96DDA4421EFF40D16D77BA372FFB92` |
| `scripts/t3-phase-a/PhaseA.M6.Tests.ps1` | 867 | `B31E14E16895E90CD1E0689076B24949CD0CF3DFD47247737F22B562053CB1CB` |


---

# M6 independent final artifact and claim-scope review

Review date: 2026-12-09 Australia/Sydney. This is a bounded review of the drafted checkpoint documents, distinct from the earlier source review and from final publication checks.

## Disposition

No blocking scope or evidence inconsistency identified in the reviewed draft artifacts. Source bytes remain exactly the nine-file snapshot recorded in INDEPENDENT-REVIEW-SOURCE-HASHES.json. The consolidated M7 proposal is a proposal only and does not begin M7, activate production authority, adopt a durable artifact format or authorize native execution.

The report/manifest/inventory/source-patch closure, exact remote identity, all standard CI jobs and final private archive were not yet available at this draft artifact snapshot. This review makes no claim they have passed. Future external delivery receipt and final artifact validation must supply those facts. No tests were independently rerun and no native actions were performed.

## Documents and requirement provenance

- The M6 context/lifecycle mapping agrees with the actual original-manager registry, private clock, fixed private result-copy, lower entry guards, one-shot typed consumer, shared cleanup budget and retained historical source code.
- The production/native dependency register explicitly retains absent approved worker, authority/host/principals, authentic fixture/acquisition and native original-operation sources, and the missing production-capable native/final-context join. Original native Read remains UNVERIFIED / INDEPENDENT_OBSERVATION_MISSING. Source completion does not close these dependencies or FIX005/FIX006.
- The exact eight adopted requirement wordings and gate mappings match the existing M5 dependency map. The D05 paragraph is present exactly in the cited R13 adoption document, whose SHA-256 independently matches CC2DF0A895DFDA6B389558ED4366C6723237B4F7B6AB9B951155D858DF47F24E. No reconstructed requirement was labeled authoritative.
- R15 single-host Windows proposal and10000/1000/150ms owner-proposed timing profile retain their PS/native approval qualifications. No unavailable production host, authority, principal, authentication material or worker approval was invented. WA/IA/PS, provisioning, native validation, final acceptance and release remain separate decisions.

## M7 authorization proposal boundary

The proposal is a single finite F03/F04/D05 tranche against the adopted roadmap. It correctly distinguishes the existing terminal CreateNew/Write/Flush(true) final.v1 writer from missing authenticated durable pre-cleanup publication and independent restart reading. Those existing writer operations were confirmed in Invoke-PhaseA.ps1; a checksum, durable-write primitive or serialized locator is not asserted to authenticate original production evidence.

It requires focused approval of exact durable artifact bytes/version/compatibility/authentication/restart-reader contract before implementation if no compatible accepted contract exists. It preserves final.v1, v1/v2, WAL and application attribution formats. It proposes only same-coordinator/reservation source publication, bounded artifact IO, authenticated audience, replay/tamper/recovery negatives and adverse survival. It explicitly prohibits a second coordinator/persistence service, hardcoded production authority or placeholder trusted producer.

Actual production storage/principals/authentication material remain NOT_PROVISIONED. Offline source work after a future separate authorization would remain distinct from genuine native/restart/security acceptance. M7 has not begun in the reviewed source delta. No M7 artifact schema, storage authority, PS policy, native activation or release approval is implied by this proposal.

## Evidence reconciliation

The public report and verification JSON match the inspected raw evidence: final focused M6 suite24groups242assertions/all15scenarios; four copied faults unknown-write10,caller-mutation6,cleanup-expiry7,uncertain-expiry4; strict loader9cases;25product compile and212PowerShell files parsed. Current four copied-fault source identity records match actual final source bytes. The private compile label typo is properly qualified by actual M6 checks/JSON.

The first61-group campaign is accurately retained as59passes plus two private void-return wrapper failures, followed by targeted corrected M1/M2 helper execution with original13/145 and25/487 controls. No all-green original historical run is fabricated. Earlier source RED/repairs and private harness failures are identified separately.

The final full project raw log reports61testfiles passed,1260tests passed and1skipped, duration435.66s. PROJECT-FINAL-RESULTS.json records zero exits for typecheck,build,test. This updates the earlier source review's then-pending project check; it does not retroactively change that source-review snapshot or claim independent test execution.

Three resource observations retain5,283,206candidate charged bytes after cleanup, with coordinator active/pending and M3 active counts zero. Public metrics agree with the raw resource JSON and omit private claim paths. They remain engineering scope observations, not heap/native/installation-wide/recovery/concurrency/timing approval.

The frozen R9 archive was independently rehashed read-only and matches8054946C37D6ECDD8209AED22E01F913D96F6278F7C1CEB6BDA6C9D954497902. All26historical runtime pin files independently match the recorded sizes and hashes. Final preservation of48remote heads still requires post-publication readback; prepublication preservation statements are not substituted for that proof.

## Wording precision recommendation

The current first paragraph of ORIGINAL-SOURCE-RESULT-ASSESSMENT.md says an invalid/mutating/oversized frame cannot become accepted. Clarify before publication: a caller may mutate its array after a valid private snapshot is taken; the guarantee is that caller mutation cannot alter the privately owned decoded/compared bytes and only an exact original valid snapshot is accepted. Recommended wording: invalid, oversized or non-original frame snapshots cannot become accepted; caller mutation cannot alter the privately owned decode/compare bytes. This is documentation precision, not a remaining source defect or a request to change tests. The recommendation has been sent to the implementer.

## Final limitations

M6 scoped offline composition can be reported with its exact classification after the remaining final checks. Production context issuance remains NOT_IMPLEMENTED; genuine/native provenance UNVERIFIED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; release NOT_AUTHORIZED. The residual genuine production-capable source/context/dispatch join is explicitly reported. No final security PASS, requirements waiver, M7 start or native approval is implied.

## Reviewed draft artifact snapshot

Manifest, inventory and patch are intentionally outside this draft snapshot because their final generation follows this review. Hashes below identify only the actual document bytes available to the reviewer.

| Path | Bytes | SHA-256 |
|---|---:|---|
| `docs/t3/checkpoints/f5d-m6/ADOPTED-REQUIREMENT-DEPENDENCIES.json` | 4362 | `0173A376ADFD363D1D30C53BD7BF1C7C4433FF5FBCB84951E1FC5B615A06221F` |
| `docs/t3/checkpoints/f5d-m6/FINAL-CONTEXT-LIFECYCLE-MAPPING.md` | 2942 | `44EE2F72493E3C3A058B4C5EEF3B71F320BC5C7335DC58B1FFF4537F99EEA420` |
| `docs/t3/checkpoints/f5d-m6/IMPLEMENTATION-PLAN.md` | 3699 | `0ECDC8BED6345C6C006A2E9232FD88EE40544F64D943223D6B74A3B55BD0857B` |
| `docs/t3/checkpoints/f5d-m6/M6-EXIT-CRITERIA-VERIFICATION.csv` | 2053 | `7073A5631E318D977DE569CE82664054BE12065C09BF9236101D60790A734E57` |
| `docs/t3/checkpoints/f5d-m6/M6-IMPLEMENTATION-REPORT.txt` | 4016 | `A1723A36D3F8C2E73D979B7B4602C5275538FF2FF00985F65E2C0068F71A8AD8` |
| `docs/t3/checkpoints/f5d-m6/M7-AUTHORIZATION-PROPOSAL.md` | 6047 | `D94DFA67C6705BF5D9119A2AAE8CDB55B624797714433AD826504DCA8794820A` |
| `docs/t3/checkpoints/f5d-m6/ORIGINAL-SOURCE-RESULT-ASSESSMENT.md` | 1883 | `6F7735ACA151F82AC05B8B6072918EA1812818AF28CE0DBD056229864B97F4D0` |
| `docs/t3/checkpoints/f5d-m6/OWNER-DECISION-RECORD.json` | 1034 | `9FEFB95D0E95879644C76463B574AF3B63DB160C3017D2B1A055C7B336C4B30B` |
| `docs/t3/checkpoints/f5d-m6/PRESERVATION.json` | 11563 | `86681D2A2A53D11C3C891F43F6BAB3387F1BD86AB31AC0458AF009ABE2E3F553` |
| `docs/t3/checkpoints/f5d-m6/PRODUCTION-NATIVE-DEPENDENCY-REGISTER.md` | 2980 | `DF187213D3CC7A3CDA429B5C83C6D4969AF4E1A01C3716A537DB0B3AFA2A2F42` |
| `docs/t3/checkpoints/f5d-m6/README.md` | 1336 | `72EC32C89EFADDB1BA6D6C485E108F431BCB1CC3C7E5836EA9120277C0180F14` |
| `docs/t3/checkpoints/f5d-m6/RESOURCE-OBSERVATIONS.json` | 2645 | `2AC84B862F8B2D5A476FE688FCC000C5D638F4A6E18B049756E215277F572B17` |
| `docs/t3/checkpoints/f5d-m6/VERIFICATION-RESULTS.json` | 2681 | `D42ADE4CA35318393BEE35FEE5728EBECABE791811048E63EC06C434792A35DE` |


---

# Independent M6 source LF preservation closure

Review date: 2026-12-09 Australia/Sydney. This bounded delta check supplements the preserved original independent source and artifact reviews; it does not replace their history or perform another implementation campaign.

## Disposition

The three baseline source seams were restored to the original baseline LF representation. Independent byte comparison confirms the only change from the previously reviewed source bytes is removal of CR before LF. All non-EOL bytes are identical. The six other reviewed source/test files are byte-for-byte unchanged. No remaining blocking finding arises from this EOL-only delta.

The actual original baseline Git blobs for the three files contain LF and no CR. Preserved `pre-eol-source` bytes match the hashes of the prior independent nine-file snapshot. Each final file exactly equals its preserved predecessor after CRLF-to-LF normalization. No verbatim or raw multiline string literal appears in these files, so this normalization does not change string data. The staged bytes for all three files match the final actual filesystem bytes.

The prior metadata is preserved byte-exact as `INDEPENDENT-REVIEW-SOURCE-HASHES-PRE-LF.json`. `INDEPENDENT-REVIEW-SOURCE-HASHES.json` now identifies the final nine actual source/test files. Independent original source review SHA-256 remains9CD938A3DD19F34578C38BEDCD3291685B13F9FEA5D447B9E025BCB9C4206E96; original artifact review remainsC18ED0B2A427040A05170D0756206382EC27F6B54345581687E396A830425749. Neither original report was edited.

## Documentation precision closure

The source/result assessment now describes invalid, oversized or non-original frame snapshots and explicitly says caller mutation cannot alter privately owned decode/compare bytes. This closes the earlier artifact review's wording recommendation. It does not promise that every caller use of a mutable array is rejected, and it changes no source behavior or assertion. The corrected assessment document is included in the implementer's final manifest generation.

## Evidence limits

This reviewer performed read-only baseline/index/file byte comparison and provenance checks. No tests, compilation, worker launches, token acquisitions or native actions were independently run. The implementer is rerunning final affected focused/fault/compile checks on these exact LF source bytes and must record their actual outcomes. The prior full source/evidence review remains applicable to unchanged logic. Final manifest, source patch replay, publication/remote identity, standard CI and archive verification remain separate final checks.

The closure grants no production/native authenticity, production-capable context issuance, M7 authorization, timing/PS approval, FIX005/FIX006/T3 acceptance or release authority. All previously reported genuine-production/native/context-join and M7 dependencies remain.

## Three EOL-only changed files

| Path | Removed CR bytes | Prior SHA-256 | Final SHA-256 |
|---|---:|---|---|
| `scripts/t3-phase-a/PhaseA.M2.TypedTransport.cs` | 102 | `C112AA77F244CE2248E7BABF5A680A04FE873C0CC96DB46A4523089F3C5CF56D` | `1B00C28B836B6A869F0FB4227724009C71FD2278243FBFEE71E20338ACF44B69` |
| `scripts/t3-phase-a/PhaseA.M3.ResourceComposition.cs` | 128 | `1BFE08856A10D8E3F522FDB4B53EF4D2F483A540A524666D35A8DDB5B348430C` | `7FADA4999C9D99E73817CCCF9507E09F0B1570AB5458AC059C95D440AE12E95C` |
| `scripts/t3-phase-a/PhaseA.M4.FixtureAttachment.cs` | 61 | `8C8C544909D061E5E68EBAFFBB4BA3058564D0D38CDAFA7D1F67939FE85DF61E` | `306B25A919D0362B149FC9707B57960B1A125662F587EE92C5CBD987744ED99B` |

## Final exact nine-file source/test snapshot

| Path | Bytes | SHA-256 |
|---|---:|---|
| `scripts/t3-phase-a/PhaseA.M2.TypedTransport.cs` | 12960 | `1B00C28B836B6A869F0FB4227724009C71FD2278243FBFEE71E20338ACF44B69` |
| `scripts/t3-phase-a/PhaseA.M3.ResourceComposition.cs` | 18176 | `7FADA4999C9D99E73817CCCF9507E09F0B1570AB5458AC059C95D440AE12E95C` |
| `scripts/t3-phase-a/PhaseA.M4.FixtureAttachment.cs` | 12748 | `306B25A919D0362B149FC9707B57960B1A125662F587EE92C5CBD987744ED99B` |
| `scripts/t3-phase-a/PhaseA.M6.ContextLifecycle.cs` | 13685 | `43F7296D6DEB240F123BE5C54196EEBE807B23C6E36AED533DDC387DCCA3AC51` |
| `scripts/t3-phase-a/PhaseA.M6.Faults.Tests.ps1` | 2887 | `E44CDB49B24761ED29F23AB73D232D97ED1912029E5BEFB23A07EDD0C437A447` |
| `scripts/t3-phase-a/PhaseA.M6.Loader.Tests.ps1` | 4577 | `94872F38E0E2EF7DE5E0615CF6CBEE17350FBFECED3278E9096D8DDD098699C9` |
| `scripts/t3-phase-a/PhaseA.M6.OfflineLoader.ps1` | 5870 | `0D1E132D8AC047CAB03ACBE520A624FC24F9DB4D894119B0E6B9F054ADC0ABA1` |
| `scripts/t3-phase-a/PhaseA.M6.Tests.cs` | 14855 | `907AD283C84B9925231B7FD9B502465C1A96DDA4421EFF40D16D77BA372FFB92` |
| `scripts/t3-phase-a/PhaseA.M6.Tests.ps1` | 867 | `B31E14E16895E90CD1E0689076B24949CD0CF3DFD47247737F22B562053CB1CB` |
