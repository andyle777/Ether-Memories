# Offline authority/context components implementation plan

> Execute inline using the executing-plans and test-driven-development skills; independent whole-change review before publication.

Goal: implement the approved isolated parser, immutable validated data and untrusted offline context-state checks, while production remains denied.

Baseline: d598e1c22cfff388a771bd572fcab0854ea40b65. Specs: the three exact approved f5d-r16c2 proposal documents. Their hashes are verified before source edits. This plan executes the owner's explicit bounded offline source authorization; it does not reopen contract review.

## File and interface decisions

- Add scripts/t3-phase-a/PhaseA.InstallationAuthorityRecord.cs: internal strict bounded JSON reader, immutable ParsedAuthorityRecord, OfflineDeploymentAssociation, OfflineValidatedAuthorityData and AuthorityRecordValidator.Validate. No file IO, provisioning, ACL changes, leases, capability registry or production issuer. Validation is supplied-data consistency only.
- Add scripts/t3-phase-a/PhaseA.OfflineContextState.cs: immutable OfflineContextBinding, OfflineContextState, closed OfflineContextStage and OfflineContextStateValidator. Positive model transitions are untrusted simulations only. They do not mint a WireRequest, permit, dispatch authority or authentic fixture/acquisition receipt. A separate explicit production-dependency disposition always denies while trusted receipt schemas/issuer are absent.
- Add scripts/t3-phase-a/PhaseA.AuthorityContext.Tests.cs and .Tests.ps1: compile the two isolated files with the existing v2 identity validator, test real disposable-file bytes, parser rejection classes, copy immutability, original-reference/state consistency and missing authentic dependencies. No production resources.
- Add checkpoint documentation, lineage source/test patch, changed-file and SHA-256 inventories; preserve raw failures, build/test outputs and final delivery receipts outside publication tree.

## Tasks

- [x] 1. Write tests first. Run missing-component tests and preserve RED. Implement strict UTF-8/no-BOM/no-NUL/max32768 parser with string/object grammar only, exact six/three members, duplicate detection including escaped names, strict escapes/surrogate pairing and no unsupported JSON values. Validate IDs, canonical local Windows root, SID, store identity and explicit deployment associations separately. Positive disposable JSON read, order/whitespace and escape tests must pass; caller arrays must be cloned.
- [x] 2. Implement offline context consistency after its initial RED. Bind immutable supplied metadata to original manager/session/request/reservation/worker/permit and fixture/acquisition model associations. Enforce ordered state progression, consume-before-setup, evidence-reserve-before-acquisition/final context, terminal ownership before reconciliation, unchanged nonce/context and no out-of-order/stage replay or wrong-original-binding reconstruction. Every model output remains explicitly untrusted and non-dispatchable. No synthetic authentic receipt or production final context is constructed.
- [x] 3. Preserve applicable core30, v2 groups34, v1 checks, adapter/fault, canonical/production-denial and admission authority/manager/cross-process/failure regressions. Run compilation/PS parsing and applicable project checks. Do not repeat full timing campaign. Log every failure and correction; do not weaken assertions.
- [x] 4. Present exact *proposed only* production claim body/legacy-reader treatment and minimal authentic receipt interfaces/evidence dependencies for separate approval. Update dependencies with exact R13 N01/N12/N13/N14 and F01/F02 wording and preserve separate FIX006 RED classification.
- [ ] 5. Obtain independent review of actual source/tests and scope. Resolve demonstrated findings with RED-first tests. Verify patch replay, all old baseline files unchanged, accepted hashes and 26 pins/R9 preservation, final manifests. Commit/push reviewed checkpoint to the existing branch, then verify remote identity and four standard CI jobs.

## Review focus

Duplicate/escaped names must not be collapsed by a permissive JSON library; tests use literal and escaped collisions. Oversized/deep/invalid UTF-8 or surrogate data must reject without recursion/large allocation. Windows aliases/ADS/UNC/device/relative/reserved-name paths must not gain validity from normalization. Supplied association equality must never become OS identity/protection verification. A complete positive offline model must still have no authority, no wire producer and no production dispatch, and uncertain-write no-frame behavior must remain unchanged.

Ruling: use a small closed string/object JSON reader, not PowerShell ConvertFrom-Json or a new dependency, to retain duplicate and unsupported-type detection on Windows PowerShell5.1/.NET Framework. No old source/loader is modified. All new types are internal and absent from canonical loading. Existing synthetic admission remains the sole existing tested admission fixture; the new parser does not write claims.

WA/IA/PS PENDING; PRODUCTION_AUTHORITY NOT_PROVISIONED; PRODUCTION_CONTEXT_ISSUER NOT_IMPLEMENTED; PRODUCTION_INTEGRATION/NATIVE_EXECUTION/T3_ACCEPTANCE HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED.
