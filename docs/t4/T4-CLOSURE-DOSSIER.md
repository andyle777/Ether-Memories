# Trench 4 closure candidate — compatibility and snapshot migration

Baseline: `ae0bc72bfd929d2cc87d8b3ab7579d0bf0617f6c`, branch
`dev/v0.8.0-t3-m8-production-candidate`, plus the recorded T4 worktree changes.
Trenches 1–3 remain accepted foundations; G08/Path B is not reopened.
Owner acceptance and the next development-checkpoint publication are pending.
Local Windows implementation/verification is complete; remote Node 22/24
Windows/Ubuntu results for these uncommitted bytes remain pending publication.

The implementation is connected to the existing persistence architecture:
`migrateStandaloneSnapshot` uses the same capability selector, canonical snapshot
validation, deterministic recovery-generation validation and `FsDurableStore`
initialization as ordinary durable creation. The existing initial-checkpoint
construction was extracted into `initializeSnapshot`; there is no alternate WAL,
schema, authority, allocator or process factory. Automatic legacy conversion
remains refused. [Usage and limits](T4-MIGRATION.md).

## Acceptance evidence

| Owner requirement | Implementation/evidence |
|---|---|
| T4A inventory and authentic inputs | Existing B24 v0.7 masters/tests retained; two checksum-sealed T4 masters and original build/package identities recorded. |
| v0.6 provenance | Exact release tag/commit `493c7b69813e71af749e34bbf950803eb8ee589b`; original source unchanged; TypeScript 5.9.3, Node v24.19.0, dependency and 100 compiled artifact identities. `SOURCE_BUILT_V060`, not npm-produced. |
| v0.7 provenance | Exact npm archive SHA-256 `aa9d978e97d0fdbe68d7f79d9d430d91009ba5a98f09be753e32e1107f3a89e4`; original public producer, native Windows recoverable mode. `NPM_PRODUCED_V070`. |
| Historical reopen/state/provenance/identity | Twelve focused historical tests compare independent original-producer state/results; authoritative byte inventories prove no conversion on reopen/retry. |
| Receipts, old retries and rotation | Four retired mutations and one active mutation reconstructed exactly, including the original result before a later update; changed intent refused; all five survive another rotation. |
| Corruption and legacy Core | Checkpoint/WAL/receipt corruption refused without authority rewriting; legacy Core state and retrieval compared; existing legacy regressions retained. |
| T4B supported schema and field fidelity | Canonical standalone `ether.memory_store.v0.3`; full identity/Notes/Diary/graph field preservation, including dates, provenance, nested JSON and original IDs. Unknown/unrepresentable fields refused. |
| Absent destination/source preservation | Empty or active destinations refused; competing initializer and writer ownership preserved; raw source bytes and SHA-256 retained. |
| Honest new lineage | Fresh store/epoch identities and existing bootstrap sentinel; `history: snapshot-only`; no imported WAL transactions or historical receipts. Genuine later mutation/rotation/retry succeeds. |
| Malformed data and bounds | Duplicate/escaped fields, invalid UTF-8, oversized input, malformed timestamps/types/identities and unsupported graph semantics rejected before initialization. Existing 8 MiB ceiling unchanged. |
| Interruption/races/lost acknowledgment | Thirty-nine migration/fault tests; real file operations with injected boundary faults distinguish incomplete state, complete visible state and lost ACK. Reinitialization never replaces existing state. |
| Windows native recovery | C: NTFS, Windows x64, Node v24.19.0: all six existing process-termination cases and three migration cases passed. Original marked child termination is observed before test-only stale-lock handling. Source bytes unchanged; complete state recovers and incomplete state remains refused. |
| Native evidence must be genuine | Existing unavailable-junction and missing-child-marker negative controls passed; no synthetic native success substituted. |
| Strict/default/recoverable behavior | Strict default preserved, native Windows strict refusal retained, explicit recoverable opt-in tested. No power-loss or hard native-call deadline claim added. |
| Project regression/package surface | Full candidate suite: 1,311 PASS, 0 FAIL, 1 existing opt-in K12B diagnostic skipped, 63 files; typecheck/build/toolchain/worker-exit/packed-consumer exit 0. Packed artifact: 138 files, 35 exports, 68 private module paths blocked; original 34 exports retained and only migration added. See [verification results](T4-VERIFICATION-RESULTS.json). |
| Platform matrix | Existing Ubuntu/Windows × Node 22/24 workflow retained. Both Windows jobs run the existing native proof controls and the nine-case crash probe after build. These uncommitted candidate bytes have not yet run on remote CI. |

## Original inputs and evidence limitations

The npm registry reports no `ether-memories@0.6.0` (HTTP 404), and its GitHub
release has no binary assets. The [owner approved exact-release-source fixtures](OWNER-V060-EVIDENCE-SUBSTITUTION.txt).
This is a recorded evidence substitution, not a waiver or remaining engineering
blocker. It does not claim an original-release-built binary or an npm archive.

The v0.6 Windows producer uses the original internal test-I/O boundary: real file
I/O with modeled directory barriers. It is data-format compatibility evidence,
not native Windows strict-durability qualification. The v0.7 producer and current
native process-recovery tests use explicit recoverable semantics.

Masters were emitted once by the original libraries. Their original clocks and
UUID generation were not replaced. Tests verify master SHA-256 identities and
operate only on disposable copies; source state/results are independent of the
candidate reader. Reproduction into a fresh namespace creates fresh identities,
while the sealed reference masters remain unchanged. Raw archives and disposable
outputs remain ignored/local. No frozen protected worker was rebuilt.

## Demonstrated defects and preserved adverse evidence

- The new migration API was initially absent: preservation test RED, exit 1.
  The connected implementation and focused suites then passed.
- The oversized test originally used an expensive deep comparison of an 8 MiB
  Buffer and hit its timeout. A native byte-equality comparison preserves the
  same assertion without changing input limits or deadlines.
- The original v0.6 producer rejected a live `Date` in its plain-data command
  domain. Only the fixture input was corrected to an ISO string. The rejected
  partial fixture is preserved locally; original release source was not changed.
- Two initial legacy-query comparisons failed because the test compared an
  unwrapped array with Core's `Result`. The test now compares both actual values.
- An actual new migration losslessness defect accepted `expiresAt: null` and
  omitted it. A RED behavioral case demonstrated this; a migration-only condition
  now rejects it. Legacy Core validation and durable formats remain unchanged.
- The first full run accidentally discovered the copied v0.6 archive tests:
  2,001 tests (including 689 historical tests), three failures and one pre-existing
  skip. The failures and FileHandle-GC warnings are preserved. One failure was
  in the copied suite; two candidate cases hit timing/child-timeout failures.
  Candidate discovery now excludes only the ignored private evidence directory:
  63 candidate files, zero archived-source files. No candidate case, assertion,
  data bound or timeout was removed or increased.

Exact commands, exit codes, before/after source identities, master and binary
hashes, native observations and development failures are retained in the
verification result and the ignored local evidence directory. Remote CI results
are not inferred from local or original-release evidence.
The [build provenance](T4-BUILD-PROVENANCE.json) verifies all 122 original v0.6
source files and 100 build outputs unchanged, and all 130 v0.7 package files
against a fresh extraction of the pinned archive.

## Checkpoint and release boundary

T4 owner review/checkpoint preparation only: no commit, push, main merge, tag,
release or version change is implied. Publish the accepted development checkpoint
only under the corresponding owner instruction, then observe the existing four
CI jobs for those exact bytes. Continue the established v0.8 lineage; no main
merge until Trench 7 and final v0.8 acceptance.

The public package version remains 0.7.0. This development-only migration API is
not advertised as part of the published 0.7.0 artifact. The existing Trench 3
closure, 69 dispositions, M1–M7 records, protected source, historical failures and
four frozen artifact identities are preserved.
The [checkpoint manifest](T4-CHECKPOINT-MANIFEST.json) identifies the exact
reviewable worktree files. The real Git index/HEAD and remote branch are not
advanced by this preparation.

Production authority DENIED. Protected execution DEFERRED / DISABLED /
UNQUALIFIED. Activation HOLD. No CP-07, M9, provisioning, accounts, privileges,
host ACL changes, VM or v0.9 feature work.
