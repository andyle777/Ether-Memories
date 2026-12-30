# Changelog

## 0.9.0 — Cognitive Evolution

Release source for **Ether Memories v0.9.0 — Cognitive Evolution**. Actual
GitHub/npm publication, exact artifact identities, and independent registry
readback are recorded in the final `RELEASE-RECEIPT.json`; this changelog section
is not publication evidence.

- Added **Memory Notes v2** with content-addressed revision history, optimistic
  concurrency, exact mutation retries, and honest historical retrieval.
- Added **Diary v2** with caller-claimed event timestamps, temporal correction,
  half-open event queries, and explicit temporal-claim disclosure.
- Added **Temporal Mind Graph v2** with temporal intervals, typed evidence
  references, evidence-supported traversal, and bounded deterministic queries.
- Added **Retrieval Fusion v2** with unified Notes/Diary/Mind Graph context,
  historical retrieval, deterministic ranking, transparent evidence, and bounded
  path-closed admission.
- Added **Evidence-Assisted Bridge v2** with explicit operation/disclosure
  consent, proposal-only structured outputs, provider-neutral capability
  profiles, and platform-aware local-store planning for Windows, Linux, and
  macOS within the tested contracts.
- Completed integration and verification with genuine released-artifact
  historical compatibility, integrated cognitive lifecycle checks,
  installed-package examples and declarations, comparative performance
  measurements, independent review, and candidate freeze.
- Preserved the default `ether.memory_store.v0.3` store, explicit opt-in
  `ether.memory_store.v0.4`, WAL/receipt/HEAD/checkpoint v1, MemoryContext and
  Portable Record v1, `ether.dream.v1`, frozen fixtures, and historical retry
  identities. The product version is not a persistence-schema increment.
- Retained explicit Windows recoverable durability rather than strict Windows
  durability, native macOS/Linux strict qualification only within the tested
  contract, and no power-loss, secure-erasure, sandbox, encryption, universal
  host-authentication, automatic-proposal-application, fabricated-history, or
  universal performance-improvement claims.
- Preserved the F01 standalone artifact-verification limitation, the existing
  diagnostic skip, historical timing incidents, and the deferred/disabled/
  unqualified protected-execution boundary. Production authority remains DENIED;
  activation remains HOLD.
- Recorded the historical archived-worker custody limitation as
  `ARCHIVED_ARTIFACT_UNAVAILABLE_NOT_REVERIFIED`; the final release receipt also
  records the discriminating dependency checks and actual package-exclusion
  result. No protected execution is authorized.

See the [v0.9.0 release guide](docs/releases/v0.9.0.md). The historical
[v0.8.0 release guide](docs/releases/v0.8.0.md) and
[archived v0.8.0 manifest](docs/releases/v0.8.0-RELEASE-MANIFEST.md) remain
unchanged.

## 0.8.0 — Adaptive Continuity

Release-source version 0.8.0, authorized for T7 integration and publication.
The final release receipt records the observed main/tag/package identities.

- Added explicit host-capability summaries and adaptive routing with disclosure
  permission, deterministic local fallback, bounded selected evidence and honest
  pending-host/deadline reporting. The trusted application retains authorization.
- Corrected fresh candidate promotion and graph relation preservation while
  preserving verified historical mutation retries and existing durable formats.
- Added explicit canonical standalone snapshot migration into an absent durable
  destination, preserving source bytes and representable Notes/Diary/graph fields
  in a new lineage without invented historical transactions or receipts.
- Verified released-source v0.6 and npm-produced v0.7 durable compatibility under
  the recorded T4 evidence substitution and limitations.
- Completed retained-scope T5 integration/security/recovery/concurrency gates and
  observational resource/performance baselines; no new performance SLA.
- Patched the Vite development dependency from 7.3.7 to 7.3.8 for
  [GHSA-p4f5-76q4-ffq7](https://github.com/advisories/GHSA-p4f5-76q4-ffq7),
  with direct/nested version-gate regressions. Production dependencies unchanged.
- Protected Windows execution remains deferred, disabled and unqualified under
  accepted Path B. Production authority DENIED; activation HOLD.

See the [release guide](docs/releases/v0.8.0.md).

## 0.7.0 — Explainability, Dream Cycle & Windows Recoverability

Released as [GitHub v0.7.0](https://github.com/andyle777/ether-memories/releases/tag/v0.7.0)
and published as [ether-memories@0.7.0](https://www.npmjs.com/package/ether-memories/v/0.7.0).
See [the historical release manifest](docs/releases/v0.7.0-RELEASE-MANIFEST.md) for frozen code-lineage,
release-integration and published tarball identities.

- Added bounded, detached, read-only `explainMemory` and `inspectMemoryHealth`
  on Core and the durable facade.
- Added deterministic Dream v1 preview and analysis through `previewDreamCycle`
  and `runDreamCycle`: explicit bounded selection, evidence and ephemeral proposals.
  Dreams propose. Memory remains authoritative. No LLM, embeddings, RAG, automatic
  acceptance, canonical mutation or proposal persistence.
- Added explicit Windows process-recoverable durability. Strict remains default;
  recoverable covers tested application/Node-process termination with the OS and
  local filesystem operating, not power loss or machine/kernel failure. Writer
  locks are never auto-broken and weak acknowledgements remain process-recoverable.
- Preserved Store v0.3, WAL/receipt/HEAD/checkpoint v1, MemoryContext/Portable
  Record v1, Dream `ether.dream.v1`, five frozen fixtures and deterministic identity.
- Cleaned repository/CI and secured the Node22/24 test toolchain, with isolated
  packed-consumer gates and dedicated native Windows filesystem/termination proof.
- Release identity advanced to0.7.0; no migration or new persistence format.
- Fixed inherited durable-runtime directory-binding: capture the absolute store
  directory before asynchronous open so later cwd changes cannot redirect recovery,
  writes or maintenance to another store. Added an isolated real-source regression.

## 0.6.0 — Durable Persistence

- Added an opt-in durable store: `openDurableEtherMemories()` with WAL-transactional commits
  under exclusive writer authority and crash-consistent startup recovery.
- Added deterministic retry identity: caller-supplied mutation IDs reconcile lost
  acknowledgments without duplicate effects, including after restart.
- Added explicit `rotate()`: checkpoint activation, a cumulative durable receipt ledger,
  exact historical result reconstruction, and safe reclamation of the retired WAL segment
  only after the new lineage is authoritative.
- Added explicit `collectGarbage()`: reclaims only payload objects provably unreachable from
  every authoritative structure; committed objects are permanent roots and no tombstone
  engine exists.
- Added explicit `runMaintenance()`: one deterministic maintenance operation deriving a
  rotation recommendation from the configured active-WAL envelope and the frozen WAL v1
  frame cap, performing the existing rotation only when recommended, and following a fully
  successful rotation with the existing orphan collection. No background maintenance.
- T10 is frozen by owner decision at code-lineage SHA
  `6f298aea2cd0278078bf49344f75807355a4e09b`; subsequent naming/status documentation
  cleanup is separate from that frozen code lineage. Maintenance adds no persisted
  policy or formats, does not auto-break writer locks, and does not weaken exact
  mutation admission; GC failures preserve the already-committed rotation.
- Added bounded-memory operation for unbounded histories: streamed directory inventory,
  external cascade sorting, sealed and per-record-authenticated scratch processing, and
  captured-tip plus exact `marks ⊆ inventory` coverage proofs before any unlink.
- Preserved persisted formats: the store schema remains `ether.memory_store.v0.3`; snapshots,
  checkpoints, WAL frames, and frozen fixtures are unchanged.
- Known limitation: native Windows power-loss durability is not claimed; durable-mode
  initialization fails closed with `DURABILITY_UNAVAILABLE` on Windows, and probes use
  simulated directory barriers there.

## 0.5.0 — Deterministic Retrieval & Memory Intelligence

- Added match-class gated deterministic retrieval with a canonical Unicode tokenizer and
  structured retrieval evidence.
- Added deterministic Condensation v2 with candidate isolation and explicit promotion.
- Added transactional Portable Record v1 import with validation receipts.
- Preserved all persisted schema contracts and v0.4 persistence compatibility.

## 0.4.0 — Portable Recall

- Added validated transactional snapshot imports and stable graph-edge identities.
- Added injectable storage, crash-safer filesystem replacement, clone-on-read results,
  opt-in graph-assisted recall, and provider-neutral portable records.

## 0.3.2 — Forward-Compatibility Hardening

- Centralized the current library and schema versions.
- Rejected unsupported snapshot schemas before import state mutation.
- Preserved v0.3 snapshot, identity, hydration, and persistence behavior.

## 0.3.1 — Stability Hardening

- Hardened duplicate graph-edge handling.
- Added Diary text retrieval to `MemoryContext`.
- Kept FoundationLinker lifecycle state coherent through condensation and expiry.
- Corrected retrieval evidence and clarified bounded-context accounting.

## 0.3.0 — Three Rooms, One Transport

- Restored persistent identity and user-ID conflict protection.
- Added complete Diary CRUD.
- Added FoundationLinker and graph neighborhood helpers.
- Added provenance and thin lifecycle status.
- Added pinned edit shield and candidate promotion.
- Added deterministic retrieval explanations.
- Added bounded `MemoryContext` transport with schema version, purpose, budgets, citations, retrieval trace, and truncation reporting.
- Added pure `toPlainJson`, `toAgentToolResult`, and `toRlmEnv` adapters.
- Kept vectors, embeddings, LLM dependencies, autonomy, distributed sync, and runtime installation out of scope.

## 0.2.0 — Three Foundations of Memory

- Memory Notes, Diary, Mind Graph.
- Condensation demoted to processing layer.
- Deterministic retrieval.
- Local JSON persistence.
