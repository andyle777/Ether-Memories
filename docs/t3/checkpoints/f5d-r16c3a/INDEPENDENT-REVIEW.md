# R16C.3A independent bounded review

Review date: 2026-12-05. Reviewed working tree: `<ISOLATED_DEVELOPMENT_WORKTREE>`, base `328b279231f1edf0f36646d53a1d48574b5591f1`. Separate FIX006 reference inspected read-only at `d3b837fc75754c388586b4f922fab2af6b679223`.

## Findings and disposition

No blocking source-correctness, scope, compatibility, circularity or receipt-proposal overclaim finding was identified in the reviewed files. No correction is required before publishing this bounded checkpoint. This disposition covers the three exact source files and the consolidated receipt proposal inspected here; it is not approval to implement receipt producers/readers or production integration.

`CLAIM_BODY_COMPONENTS_VERIFIED_OFFLINE` is supported by source inspection and a fresh isolated Windows PowerShell run: 10 groups passed, 0 failed, 436 assertions, process exit 0. Raw stdout is `independent-claim-body-tests.log` alongside this review. This confirms isolated format behavior only.

`RECEIPT_CONTRACT_PROPOSALS_READY_FOR_OWNER_REVIEW` is supported separately. The proposed schemas and original-context adapter remain unapproved proposals. Authentic evidence acquisition, issuer/reader integration, protected bootstrap, production writes and durability/replay proof are not implemented or verified by this review.

## Exact reviewed source SHA-256

| Path relative to integration worktree | SHA-256 |
|---|---|
| scripts/t3-phase-a/PhaseA.ClaimBodyFormat.cs | 307A373EE109083FE6927F34868F31AF86086865CC1276063FE080F494839E94 |
| scripts/t3-phase-a/PhaseA.ClaimBodyFormat.Tests.cs | 8B10A0FA8CE0BFA184B069D60B8AAFC2DD6831652F467F6724D425C3007E779B |
| scripts/t3-phase-a/PhaseA.ClaimBodyFormat.Tests.ps1 | A01F168F5D5D2EEA717A849B26519C39B19E3D850D1D4ED7945E731427972CA9 |

## Requirement coverage and source assessment

- The implementation exactly enforces the approved nine-field version, literal PRODUCTION and permanent CLAIMED_UNRESOLVED, nonzero lowercase 32-hex I/E/T/run, canonical SID, unchanged 15 v2 scenario identities, strict UTF-8/no BOM/exact final LF, mandatory field count and 1024-byte ceiling. Numeric/whitespace/combined enum spellings cannot pass canonical name comparison. The inherited operation-selector validation rejects unsupported enum values.
- Parsing snapshots input bytes before validation, and immutable output getters return clones. Compatibility snapshots bounded bytes once. The only collection retained is private and readonly. Oversized input is not copied into an alleged complete body; null length remains unknown.
- Existing supplied file state remains ATTEMPT_CONSUMED independently of optional parsing, including null, malformed, partial and unknown body bytes. Recognized legacy synthetic bytes retain their synthetic marker and exact bytes; the production parser rejects them. Non-file/unknown/ambiguous/reported-absent states remain UNVERIFIED. No classification grants dispatch, new-claim creation, restored eligibility, authorization, completion, durability or replay prevention.
- The source has no filesystem/claim write, loader registration, authority lease, production issuer, native dispatch, migration, deletion, reset or alternate namespace. Disposable fixture IO is confined to the test file. The implementation does not alter eligibility filename/key handling because it never calls the store.
- The fresh tests cover all 15 selectors, exact output bytes and round trips, malformed literals/fields/controls/UTF-8/BOM, every truncation of a canonical body, IDs/SIDs/enum aliases, input/output mutation, legacy and corrupt compatibility, uncertainty and oversize handling. No broader runtime claims are inferred from these tests.

## Receipt contract assessment

- The two proposed records are explicitly manager-local evidence records, not wire upgrades. Ordered closed fields, nested types, UTF-8/JSON byte canonicalization, duplicate/unknown-member rejection, exact single LF, byte bounds and re-encode comparison are specified. Neither digest nor schema validity is promoted to origin authentication.
- Obs fields retain actual adverse/false/zero facts separately from unavailable/API-failure facts. Completion is an observation-coverage label; genuine adverse values can be COMPLETE while context policy denies them. Missing actual timestamps remain null, expiry does not extend eligibility, and absent entries have narrowly defined inapplicability rules.
- Fixture names and all 15 scenario/operation/role mappings were checked against the existing core and R15 adopted map. All 15 operation/role pairs match; operands and rename destinations match the fixed core. Original held root/parent/object/protection associations remain required. The proposal explicitly does not claim that three directory records prove complete ancestor protection or that descriptor bytes prove effective access.
- Receipt IDs and resource IDs are correlation labels only. Required origin comes from the original retained producer/reservation/coordinator/resource association. A separately created coordinator, copied bytes/hash, reconstructed DTO or later PID reopen cannot substitute. Current legacy canonical snapshots and generic PublishEvidence(string) do not already implement the proposed schemas.
- The coordinator proposal accurately preserves current first-key call semantics: Stage2 passes Record.experiment, although the parameter is named run. Future forwarding of original E/T is explicit and separately approved; R remains in the full original tuple. The full I/host/E/T/R/session/reservation/epoch/scenario/worker/authority association must be bound before forwarding, and same-key conflicts deny. The manager-scoped coordinator does not replace the durable I/E/T admission key or recreate consumed eligibility on restart.
- Acquisition publication at the existing pre-resume finalization seam is consistent with obtaining the v2 digest before request dispatch. Its record contains only pre-dispatch observations. It therefore does not require a future operation result to create its own acquisition digest. Later original-operation and post-operation/cleanup evidence remains separate F02/F03/F04/D05 work and cannot mutate or republish this completed key.
- The current FIX006 finalization throw, LIVE reader UNVERIFIED and original race-model RED remain accurately described and untouched. The proposal identifies future producer/reader/interface incompatibilities and negative-test obligations; it asserts no unsupported old-reader compatibility guarantee. The 1 MiB record proposal and possible aggregate memory cost are explicitly reserved for owner/PS review.

## Verification boundaries

All 13 entries of SOURCE-REFERENCE-HASHES.json matched the exact files in their specified integration or FIX006 reference worktree during this review, including both owner-approved proposal hashes. Current HEAD values matched the declared base/reference revisions. Git status showed only the new R16C.3A docs and three new source/test files; no tracked existing file change was present at inspection.

The parent reports the unchanged regression matrix separately. This reviewer did not rerun that broad matrix, CI, native/protected-operation probes, timing campaigns, FIX006 tests or production IO, and does not independently attest to those execution results. Publication/remote/CI evidence must be added by the parent after the reviewed checkpoint is committed and pushed.

WA/IA/PS remain PENDING. PRODUCTION_AUTHORITY remains NOT_PROVISIONED; PRODUCTION_CONTEXT_ISSUER remains NOT_IMPLEMENTED; PRODUCTION_INTEGRATION, NATIVE_EXECUTION and T3_ACCEPTANCE remain HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED.


## Publication follow-up

The independent final-artifact review identified two documentation corrections: mark post-push CI explicitly pending, and distinguish the already owner-approved isolated format/reader policy from still-unimplemented production integration in N12. Both were corrected. The reviewer then confirmed the corrected reports and five proposal-only receipt signatures ready for authorized commit/push, with no source changes or repeated test campaign. Remote identity and standard CI remain post-push publisher checks.
