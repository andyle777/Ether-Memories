# Trench 6 — release candidate verification and freeze

Authority: [current owner T5 acceptance and T6 authorization](../t5/OWNER-FINAL-T5-ACCEPTANCE-T6-AUTHORIZATION.txt).
Input: accepted T5 `2f22a68c5cb877386b43c7e1dc69e9487844ab7b`,
tree `ac774edfb4fa1b1bb0b5a5905f037cc55a6582e7`, branch
`dev/v0.8.0-t3-m8-production-candidate`.

T6 verifies the existing integrated local-first product and freezes one exact
engineering candidate for owner review. It implements no new product feature.
T1–T5 remain accepted; T3 Path B remains closed. Scope is the owner's recovered
original T6 roadmap, not the older v0.7 T6 assignment.

| Owner requirement | Evidence/action | Completion condition |
|---|---|---|
| 1. Independent integrated review | Fresh read-only engineering review of actual T1–T5 integration seams and relevant contracts/tests. | No unresolved demonstrated release-blocking finding. |
| 2. Reuse applicable verification | Map exact-source T4/T5 results to unchanged runtime and retain adverse evidence. | No evidence silently reassigned to changed bytes. |
| 3. API/declarations/package | Compare supported root exports, declarations, private-path containment, emitted files and package metadata. | Actual inventories/types match intended public contract. |
| 4. Installed consumer | Run existing packed-consumer runtime/declaration checks against the actual local tarball and final CI packages. | Strict/default, explicit recoverable, migration and old consumers remain compatible. |
| 5. Release documentation | Preserve historical release records; add clearly unreleased v0.8 changes, capabilities and limitations. | No false released-version, protected-execution or security claims. |
| 6. Identities | Record source/tree, compiler/Node, lock/dependency, compiled-file and tarball identities; verify frozen binaries. | Evidence binds exact inputs and observed outputs. |
| 7. Genuine blockers only | Reproduce and surgically repair actual in-scope release blockers. | Applicable RED/GREEN and affected regressions pass. |
| 8. Exact-candidate OS/Node matrix | Existing Windows/Ubuntu Node22/24 CI at final committed candidate. | All four jobs and required existing proof/consumer steps pass. |
| 9. Dossier and T7 handoff | Finite T6 dossier, external exact-SHA freeze receipt and T7 handoff. | Frozen candidate synchronized; owner acceptance package ready. |

The historical known-advisory baseline is not a fresh vulnerability audit.
Current dependency observations must identify their time, actual result and
exposure scope. A demonstrated compatible dev-tool patch is allowed within
requirement7; no arbitrary threshold or expanded security architecture is added.

Freeze means a recorded immutable Git candidate and its content/artifact
identities, not a release tag, ACL change or production approval. A record cannot
contain its own future commit hash: tracked candidate material identifies inputs
and completed observations; after final commit/CI the external freeze receipt
binds the actual SHA and results without a metadata-only refreeze cycle.

No product/package/library version change, main merge, tag, npm publication or
GitHub release occurs in T6. Candidate package metadata remains0.7.0 until the
separately authorized T7 version update. Any T7 metadata/binary change requires
new recorded artifact identities and appropriate installed-consumer verification.

No M8/AL/CP requalification, privileged worker activation, VM, provisioning,
accounts, host ACL changes, WAL/schema redesign or new performance SLA.
Protected execution remains deferred, disabled and unqualified.
Production DENIED. Activation HOLD.
