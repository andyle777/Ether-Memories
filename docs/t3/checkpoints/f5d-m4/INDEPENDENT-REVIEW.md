# Independent M4 review -- preserved initial findings and closure

Independent source/static and parent-executed raw-evidence review, not an independent suite rerun or production acceptance. Original initial report and closure snapshots remain private.

# Independent M4 initial source review

Baseline: b5108ba2621ffc29aa676545584b0999f6957f42 on existing dev/v0.8.0-t3-r16c-integration. Review date: 2026-12-08. This is a preserved initial review of the exact sibling independent-initial-source snapshot and its SHA256SUMS.txt. Subsequent source changes require a separate follow-up review; do not overwrite this initial snapshot.

Disposition: no demonstrated blocking source defect found in the bounded implementation reviewed. This is not final M4 exit approval. The loader, targeted fault tests, full applicable regressions and final evidence/manifest were still developing at review time. No independent test suite was executed by this reviewer. The parent-run 04-outside-focus.log reports 25 groups, zero failures and 301 assertions; this report does not relabel that run as independent execution.

Reviewed scope: actual disposable filesystem file IDs/security descriptors/read snapshots and held directory handles; exact untrusted supplied receipt object consistency; same original M1/M2/M3 manager/reservation/invocation objects; M3 symbolic process/token/Job state only. No authentic producer, original native operation provenance, production principal/protection or native authorization is established.

Source findings and checks:

- Factory provenance is derived from the actual exact FixedOperationCore object at constructor completion through the partial hook. It is independent of caller receipt identity fields. Initial root/protected/control and seed observations are immutable retained records.
- Original manager and M3 registration are checked under the original controller gate before adding the attachment. Copied attachment/composition references and foreign managers do not satisfy OwnM4/OwnM3. Exact receipt object equality is enforced against original M2 data; original M2 binding validation remains upstream.
- Actual preflight/revalidation hold the original directory chain plus protected/control directories. File observations use actual handles, require non-reparse regular single-link objects and read metadata/security/content. Those file read handles close before the fixed operation, so this review makes no handle-bound or hostile race-free original operation claim.
- M4 filesystem capture and lease disposal run outside the controller gate. The record-original hook runs under that gate but performs reference/state work only. Snapshot reads release that gate before taking the attachment lock.
- Attachment registration precedes validation. Incomplete or failed validation leaves a registered terminal ineligible attachment. Preparing/revalidation failures retain available immutable snapshot facts, prevent core entry, and leave the attempt consumed.
- M3 closing intent blocks new attachment/verification while reconciliation proceeds. Retained worker completion is checked before M4 lease release. Verification sets an in-progress marker before dropping the controller gate; ReleaseLease refuses that marker. Direct M2 cleanup checks both original M3 reconciliation and M4 lease closure.
- Original M2 observation is retained by exact reference. A distinct one-shot subsequent snapshot cannot replace it. Payload/verification digests are not assigned into original worker Read fields. Existing M2 no-frame mapping for unknown write count is unchanged.
- Resource charging reuses the original M3 ticket/pool. Four maximum 1 MiB retained observation charges correspond to factory, preflight, revalidation and follow-up. Charges survive cleanup; one parser/copy/count/aggregate behavior remains in the existing subsystem. Factory capture occurs before ticket allocation; native/managed overhead and preexisting origin observations are not certified as a heap or installation-wide bound.
- Cleanup verifies original directory identities and any surviving seed/rename identity before the existing closed-tree cleanup. Path-based cleanup remains a bounded disposable operation, not an authentic production cleanup guarantee.

Open verification work, not newly adopted requirements:

1. Preserve targeted RED/repair evidence for observed defects; add meaningful original-owner, stale/copied substitution, filesystem identity/type/security/partial-read, attachment/verification/cleanup overlap, deadline and observation/accounting exhaustion cases as applicable. The initial test source covers positive fifteen mappings, basic manager/reference rejection, supplied missing/copied/partial/digest mismatch, physical seed substitution/content change, extra inventory, original deadline and symbolic cleanup failure. It does not itself demonstrate all listed adversarial cases.
2. Verify strict fixed-source loader rejection and rerun applicable M1-M3/core/protocol/receipt/accounting/denial checks using the final exact sources.
3. Capture methods enumerate unexpected entries until enumeration completes even after the first unexpected entry is observed. The closed disposable fixture and independent controller deadline limit eligibility, but this is not a strict per-enumeration work bound or cancellable filesystem read. Retained hung work must continue to retain ownership; avoid describing validation as synchronously deadline-cancellable.
4. Final review must bind results to final hashes and preserve this initial report/source snapshot and original RED evidence.

Boundary classification remains WA/IA/PS PENDING; production authority NOT_PROVISIONED; authentic producers/context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED. No product or repository documentation was edited by this reviewer, and no FIX006 code was changed or executed.


---

# Independent bounded M4 source closure

Date: 2026-12-08. Baseline HEAD: b5108ba2621ffc29aa676545584b0999f6957f42. This follow-up preserves INDEPENDENT-REVIEW.md and independent-initial-source unchanged. Exact reviewed final source/test bytes are separately frozen in independent-closure-source, with eleven paths and SHA-256 values below. Parent implementation and verification remain separate from this independent source/evidence review.

Disposition: no unresolved blocking source defect identified in the bounded M4 attachment/association changes at these hashes. The three demonstrated gaps are repaired with preserved RED-to-GREEN evidence. This closes independent bounded source review, not the entire milestone: final resource/project/regression results, consolidated deliverables, commit/remote/CI verification remain the parent's outstanding work. No independent test execution is claimed by this reviewer.

## Repair closure

- 05-partial-directory-red.log demonstrates an already acquired root observation was erased when opening a later child directory failed. Capture now acquires the chain, attempts each fixed child separately, then records each available held directory before marking the snapshot incomplete. 09-partial-directory-green.log and extended case pass. Files remain explicitly unobserved when directory association is incomplete; no operation eligibility is inferred.
- 06-missing-accounting-red.log demonstrates retained factory evidence lacked its charge on failed missing-receipt attachment. ValidateSupplied now attempts the original M3 ticket's 1 MiB factory-observation reservation before receipt/null/reference/completeness validation. Invalid supplied records remain terminal and consume no operation. 10-missing-accounting-green.log and the extended case pass. If that reservation itself cannot be admitted, the attachment remains ineligible; the preexisting factory object and minimal failure marker still exist. This remains engineering accounting, not a literal measured heap bound.
- 07-capacity-observation-red.log demonstrates snapshot reservation failure left no retained failure snapshot. Capture now returns an immutable incomplete snapshot with the original stage/fixture/error when reservation fails. Prepare/Revalidate retain that record and prevent core entry. 11-capacity-observation-green.log and the extended backpressure case pass; unrelated unresolved tickets remain retained.
- The initial review's full-scan concern is addressed: unexpected fixed inventory now throws at the first unexpected entry. Filesystem calls can still block; fail-fast enumeration does not establish cancellable native IO or a synchronous wall-clock completion bound.

## Ownership, concurrency and observation integrity

- The factory-issued M4Origin belongs to the exact core instance, and immutable factory observations remain independent of supplied receipt fields. The early root identity comparison rejects a replacement even with forged creation time and records the observed replacement identity. Root-substitution evidence confirms operation rejection and cleanup refusal before explicit test restoration.
- Original controller/M3/attachment reference checks remain under the original controller gate. Registration happens before validation; attached=false prevents reconciliation during attachment validation. Missing/copied/partial records do not acquire execution eligibility or a replacement attachment.
- Actual M4 filesystem reads/metadata/lease disposal occur outside the controller gate. Original-return and publication hooks under that gate perform state/reference work. Prepare/Revalidate use attachment synchronization; verification uses the one-shot in-progress marker established under the controller gate before doing IO.
- M3 closing intent prevents concurrent verification admission while reconciliation begins. Existing retained-thread checks prevent lease release during a live preflight/core worker. ReleaseLease refuses while verificationState is in progress. Cleanup retry after an uncertain lease disposal retains firstCloseError; direct M2/M1 reconciliation cannot bypass unresolved M3/M4 ownership.
- The original M2 envelope remains exact-reference associated and immutable. Subsequent verification is a distinct one-shot record, including partial read/deadline/capacity failures. No verification digest or known write payload becomes an original worker Read digest; unknown completed write count still yields no frame even after successful later actual verification.
- M3's shared ticket/pool/parser/count/defensive-copy accounting is reused. Successful factory/preflight/revalidation/follow-up reservations have a four-unit maximum and survive cleanup; no automatic eviction was introduced. Factory capture precedes ticket allocation; failure-marker allocation, native/managed object overhead, actual heap size, installation-wide enforcement, recovery and deployment timing are not certified by these counters.

## Reviewed test evidence and its limits

These are parent-run artifacts read by the independent reviewer, not newly executed independent runs. Their hashes are frozen in independent-closure-source/REVIEWED-EVIDENCE-SHA256SUMS.txt.

- 16-extended-focus.log: 31 groups, zero failures, 333 assertions, all fifteen fixed scenario mappings plus invalid receipt/security, seed/root substitution, hardlink, partial directory, extra inventory, accounting backpressure, original deadline and cleanup uncertainty cases.
- 12-loader-first.log: nine passing fixed-source loader cases covering fresh/repeat/canonical coexistence, legacy-first/partial typesets, duplicate feature/base types and marker mismatch. The loader compiles22 product files, checks38 selected types in one assembly and invokes the existing M3/M2 canonical compatibility checks. No descriptor/configuration format or production entry was changed.
- 14-faults-repaired.log and faults-02/FAULT-RESULTS.json: five copied-source cases exit0. The injected preflight and follow-up read faults retain three actual returned bytes and incomplete digest state. The write wrapper actually writes then throws, leaving completed write count unknown and result frame absent. The pending verification barrier rejects premature lease release. Original source files are checked unchanged by each driver.
- The close-failure test injects IOException before M1Opened.Dispose, retains that real directory handle, then actually disposes it on retry. It demonstrates offline lifecycle/error retention around a failed disposal attempt. It does not induce native CloseHandle returning FALSE. ReleaseLease's SafeFileHandle.IsClosed check observes managed disposal; independent kernel close-result certification is not supplied.
- 13-faults-first.log/faults-01 preserve a test-helper compilation error: a public method accepted internal M1Opened. Making the helper internal resolves accessibility. This was not a demonstrated product defect and must remain distinct from the three actual product RED cases.
- 15-filesystem-junction.log: actual fresh disposable same-fixture junction rejected; target bytes preserved; original protected directory restored before cleanup. The test makes no account/ACL/production changes. Hardlink/reparse/type/security checks are observations of these disposable cases, not production protection certification.

## Filesystem assurance perimeter

Capture now requires a fixed local NTFS volume. Handle metadata/security readback and file IDs improve disposable association beyond creation-time/path/content checks. Held directory handles preserve the observed directory lifetime within this experiment. File read handles close before the fixed operation; the original fixed operation and cleanup still use their existing paths. There is therefore no handle-bound native original-operation provenance, hostile filesystem race-free guarantee, certified effective authorization, principal identity proof or durable authenticated producer. Later reads and manager probes remain corroborating records only. M3 process/token/Job states remain symbolic.

WA/IA/PS PENDING; authority NOT_PROVISIONED; authentic producers/context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED. M5/FIX006 producer-reader work remains separately proposed and was not implemented, ported or executed. No product/docs edits, commit, permissions/provisioning or native activation were performed by this reviewer.

## Exact eleven-path source/test SHA-256 inventory

```text
7301f334072992c8ff428990ae41aa690def65717aab27fdace83cad5fb7a269  scripts/t3-phase-a/PhaseA.FixedOperationCore.cs
0d90f57b3d22076f75f24f19ae319d11a6ae687e13f2b8af4d7a9a63055ed2f3  scripts/t3-phase-a/PhaseA.M3.OfflineAccounting.cs
8d404b32c015ed9a42ca5cb4592434392ee2bb5c02b7dd0d783bd42bc631678b  scripts/t3-phase-a/PhaseA.M3.ResourceComposition.cs
b75ca5d4b6927e02a0b2b12398ef9e5e3106caff22c44003449d7157cf154f67  scripts/t3-phase-a/PhaseA.M4.CoreOrigin.cs
54312d23fb40b6d40886c8e4613085ebfd88e489cb649aa72e4f96394187dd78  scripts/t3-phase-a/PhaseA.M4.FixtureAttachment.cs
e3513e38f6d629e949141213fb034df9d4d962ebad588f1fbcd0bd16c8ad0d56  scripts/t3-phase-a/PhaseA.M4.OfflineLoader.ps1
7731b29df89212c5173ea05d399da80a5f9609837e66707e5bec0d88c2247614  scripts/t3-phase-a/PhaseA.M4.Tests.cs
0833bfadbdf5afca90d570aad2eb8745d909ef466f3cf097d3b4b37ff22abc7c  scripts/t3-phase-a/PhaseA.M4.Tests.ps1
07bfa3905325a23188bbee7780fb5fb3f95c024dea805fe1a2324dfc6044629c  scripts/t3-phase-a/PhaseA.M4.Loader.Tests.ps1
46e9aaadde9685fa1692239df70c0b743f0061c431f45b8497d38fba9ed62a43  scripts/t3-phase-a/PhaseA.M4.Faults.Tests.ps1
8ef231c535cd98b6665c94abc960937f6f73f3bca6c8e54258b8ae4c5652ab2b  scripts/t3-phase-a/PhaseA.M4.Filesystem.Tests.ps1
```


## Final artifact review

# Independent final M4 artifact review

Date: 2026-12-08. Baseline b5108ba2621ffc29aa676545584b0999f6957f42. This is a separate final artifact review; the initial report/source snapshot and source closure remain preserved. The exact eleven source/test files still match independent-closure-source and the f390108f2630b3f887f6dccf638a9f42841cd74c3256b0bad09f1e70c30cf813 source-closure report. No new product/test source change was reviewed or needed.

Disposition: no unresolved blocking source or artifact defect identified for the bounded offline M4 checkpoint at the reviewed state. The report/exit map support M4_FIXTURE_ASSOCIATION_VERIFIED_OFFLINE within the explicitly stated evidence classes and assurance limits. Reviewed publication to the existing development branch may proceed under the owner's existing authorization after this review is incorporated and the resulting manifest/index identities are refreshed and verified. Commit/push, exact remote commit/tree/ref readback, four standard CI jobs and final private archive/delivery receipt remain PENDING; this review does not claim those actions have completed.

## Artifact identity checks independently performed

- Recomputed every one of the28 manifest record hashes and sizes from the exact current paths. All match. Reviewed SHA256-MANIFEST.json hash:241C800672276606FFE5BB3D3F3DDDC6A19206D82F8F351CCE4B70D4F4FC9767. Manifest excludes itself and the changed-file inventory includes its path. Incorporating this review will legitimately change the public review file and manifest; the parent must record the final manifest hash externally, not preserve this old hash as final.
- Independently compared all eleven source/test files with the frozen closure snapshot: exact byte hashes unchanged. CHANGED-FILES.json has29 paths:26 additions and only three baseline extensions (core partial/inventory/origin-cleanup hooks, M3 original attachment/lifetime hooks and existing-ticket observation charges). Its path set equals the actual Git baseline delta.
- Independently compared baseline Git blob identities with current index entries:669 of672 baseline files unchanged; exactly the three declared extensions differ. Original M1/M2/protocol/authority/claim/receipt/denial source and historical tracked evidence are preserved.
- Rehashed all21 unchanged reference inputs and all twelve read-only FIX006 preparation paths against SOURCE-REFERENCE-HASHES.json. All match; the separate FIX006 worktree is clean at d3b837fc75754c388586b4f922fab2af6b679223.
- Compared all39 mapped exact adopted requirement wording rows with the unchanged R13 adopted gate map: matches. The scoped exit map does not promote those source results to full native/security acceptance; each row carries the production/provenance/native limitation. The finite roadmap and M4/M5 separation remain intact.
- Independently rehashed all26 historical R9 runtime pins, checking size as well as hash, and the separate R9 archive against PRESERVATION.json: all match. Reviewed the parent's2814-entry earlier M1/M2/M3 regular-file preservation record and its unchanged classification; did not rerun that entire fixture hash pass independently.
- Scanned all29 public changed paths for user-home paths, private account SID patterns, common credential/private-key patterns, and checked relative Markdown link destinations: no matches/errors. Raw fixture/claim/config/host records and physical file identities remain in private evidence rather than the public artifact tree. This is a targeted privacy check, not a claim of exhaustive secret discovery.
- Reviewed the byte-exact eleven-file patch replay record: replay starts from exactly the three modified baseline source files and adds the eight new files. The patch SHA-256 matches the public manifest and verification record. The parent executed replay; this reviewer checked its artifact identity and recorded result without rerunning patch application.

## Verification and resource evidence assessment

Parent-executed raw evidence and result files agree with the report:31 focused groups/333 assertions/zero failures including all fifteen fixed mappings; nine strict loader cases; five copied-source fault cases; actual same-fixture junction and hardlink/replacement checks;20 applicable standalone/combined regression groups;22 product-file standalone compile and strict loader;184 PowerShell parses; project typecheck/build/test exits0 and61 files/1260 tests pass with one skipped in376.15s. This is independent evidence readback plus source/artifact checking, not an independently executed test suite.

The initial three actual product RED failures and their GREEN repairs remain distinct from sandbox inspection denial, test-helper accessibility failure, private enum-observer lookup and logging-scope repairs. No assertion was weakened to hide the original failures. The final raw focused/fault/filesystem records remain available; early logging-scope missing raw folders are disclosed rather than reconstructed.

The corrected resource log19-resource-observations-corrected.log and observer source hash agree with RESOURCE-OBSERVATIONS.json. Independently checked arithmetic in each of three trials:4194304 bytes for four1MiB observation units plus28460 bytes for original/copy canonical accounting gives4222764 charged bytes; that exact charge remains after cleanup, active count becomes0, and the observer explicitly checks tracked held directories become0 after reporting10 during the experiment. Public allocation/retained-heap/process peak measurements remain separate empirical observations. Factory/original parsed objects preexist attachment; counters are engineering backpressure, not approved heap/native-close/installation-wide/GC/concurrency/recovery/timing maxima. PS remains pending.

## Scope and next-decision assessment

The report and implemented-boundaries document consistently separate actual disposable NTFS/file-ID/security/read/worker observations, untrusted supplied receipt records/clocks/hashes and M3 symbolic process/token/Job/endpoint states. File read handles close before the fixed operation; path-based operation/cleanup, file-ID lifetime limits, hostile race exposure and managed SafeHandle-versus-native-close proof remain explicit. No authentic production fixture/original-operation provenance, effective production authorization or final security verdict is claimed.

The consolidated M5-AUTHORIZATION-PROPOSAL.md accurately reuses existing same-manager coordinator injection, original owner/launcher/reservation references, pre-inspection/pre-resume reservation and retained-handle inspection preparation. It identifies the actual deliberate publication failure/LIVE reader closure, preserves current experiment/attempt E/T key semantics, requires the full original I/E/T/R/session/reservation/epoch and source-reference associations, and preserves32/128/128 limits plus partial/adverse/abort/consumption behavior. It proposes genuine acquisition/original-operation producers and original-source reader/verifier work under separate authorization, without starting that work. Relied-upon M7 F03/F04/D05 durable authenticated evidence remains distinct; M6/M8/production/native/release gates are not silently closed. No placeholder authentic producer or wholesale FIX006 merge appears in the M4 patch.

WA/IA/PS remain PENDING; production authority NOT_PROVISIONED; authentic receipt producers/context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED. This reviewer wrote private review artifacts only and made no product/document edit, source port, test execution, commit, permission/provisioning change or native activation.
