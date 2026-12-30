# T6 — Release Candidate Guide (v0.9.0 development candidate)

**Status: development candidate — NOT released.** Product version remains
**0.8.0** (`package.json`, lockfile root, `LIBRARY_VERSION`). This guide
prepares the T7 promotion; it is not a release announcement and does not
relabel any historical v0.8.0 fact. Base: `772f747e70d91171fd7567fa0f9c83e20c977605`
(T5 corrective checkpoint, CI #230 all six jobs GREEN).

## What the v0.9.0 candidate adds (on top of released v0.8.0)

- **T1 Memory Notes v2** — revision chains (max 32 revisions/note), honest
  historical revision retrieval, `reviseMemory` with `expectedRevisionId`
  optimistic-concurrency guard, receipt-first exact retry semantics.
- **T2 Diary v2** — caller-claimed `eventAt` instants with strict offset
  parsing, half-open event-range queries, explicit opt-in claim disclosure.
- **T3 Temporal Mind Graph** — supported-only temporal edges with evidence
  refs, intervals, digest verification, bounded deterministic traversal,
  path-closed budget admission.
- **T4 Retrieval Fusion v2** — `buildMemoryContextV2`: one frozen `asOf`
  generation, eligibility before ranking, transparent retrieval classes,
  typed-identity dedup, conflict visibility, exact budgets, deterministic
  repeatability, historical revision selection (`historyAt`).
- **T5 Evidence-Assisted Bridge v2 + platform integration** —
  `createEvidenceBridgeV2` (prepare/preview/explicit consent/stale binding/
  proposal-only operations, 8 plans / 4 dispatch slots per runtime-bound
  bridge), capability profiles (manual / text / structured / tool-proposal /
  local-inference — contracts, not brands), `planLocalMemoryStore` planner,
  six-job CI matrix (Windows/Ubuntu/macOS × Node 22/24) with canonical
  temporary-namespace fixture contract and robust worker-exit verification.

All v1 APIs, defaults, adapters, store schemas, WAL framing, receipts and
consent gates are unchanged. v1 context/Portable v1 remain documented lossy
projections — not full fidelity.

## Compatibility summary

See [T6-COMPATIBILITY-MATRIX.md](T6-COMPATIBILITY-MATRIX.md) for the full
CE-C01…C09 evidence matrix. In brief: sealed v0.6 (source-built, classified
honestly) and v0.7 (npm-produced) masters re-open with exact retry identities;
the new exact v0.8.0 npm-produced master re-opens with whole-state equality,
historical retries, lost-ACK simulation recovery and corruption negatives; the
actual released v0.8.0 reader opens v0.3 controls and fail-closed rejects v0.4
stores with unchanged bytes; standalone v0.3 snapshots migrate only into fresh
absent destinations with snapshot-only history.

## Safe migration preflight (user-owned copies)

1. **Back up first.** Copy the entire store directory (user-owned copy) before
   any migration. The library never modifies the source.
2. **Old stores stay v0.3 R/W by default.** Opening an existing v0.3 store
   keeps its schema; there is no in-place upgrade or cutover engine.
3. **Migrate standalone snapshots only into a NEW absent destination**
   (`migrateStandaloneSnapshot` with an explicit `directory` that does not
   exist). The destination receives a new store identity and snapshot-only
   history; no historical transactions or receipts are imported.
4. **Old clients fail closed on v0.4.** A released v0.8.0 reader rejects a
   v0.4 store with a typed error and leaves every byte unchanged — verified
   with the actual released package, not an imitation.
5. **Store schema ≠ package version.** `ether.memory_store.v0.3` /
   `ether.memory_store.v0.4` are persistence formats; the package version
   (0.8.0 now, 0.9.0 at T7) is independent.
6. **Unknown historical fields** are preserved as unknown, never inferred.
   Historical absence is reported as unavailable, not reconstructed.
7. **Retention/GC is not secure erase.** Deleted content may persist in
   retired WAL/receipt artifacts until rotation/GC; no physical-erasure claim
   is made.
8. **Trusted canonical paths.** On OSes that expose temporary directories
   through alias paths (macOS `/var` → `/private/var`), select an explicit
   verified canonical base (`realpath` of a trusted existing base, then one
   fresh owned child) before planning or opening durable stores. The planner
   performs no filesystem canonicalization; admission stays fail-closed.
   Never `realpath` a hostile store leaf and treat it as authorized.

## Platform notes

- **Windows**: strict fails closed (`DURABILITY_UNAVAILABLE`) by design;
  explicit `durabilityGuarantee: "recoverable"` is the tested process-failure
  contract (not a power-loss/kernel-failure certification).
- **Linux/macOS**: strict candidate with checked directory sync/rename; actual
  open decides. macOS qualified by CI #230 under the canonical trusted test
  parent; no F_FULLFSYNC or physical power-loss promise.
- **Protected execution**: DEFERRED / DISABLED / UNQUALIFIED; production
  authority DENIED; activation HOLD. Nothing in this candidate changes that.

## EAB consent model (summary)

Host assistance is opt-in per operation and per disclosure. Preparation
captures one readable generation; execution re-checks staleness before any
host access and after async return. Denied operations are terminal with zero
host property access. Proposals are never applied by the bridge; genuine
acceptance uses the existing mutation APIs with caller-stable mutation IDs.
Model output is untrusted data; no prompt-injection prevention, sandbox,
authentication or encryption is claimed across arbitrary third-party hosts.

## Performance observations (not SLAs)

Same-host paired benchmark (`scripts/t6-compare-benchmarks.mjs`, win32,
Node 24.19.0, i3-8145U 4 cores, recoverable guarantee, v0.3-default stores on
both sides, 2 rounds × 2 samples, alternating order): candidate/v0.8.0 median
ratios across the three recorded runs — open 0.641–2.110, 8 mutations 1.456–3.131,
rotate 1.328–1.887, reopen 0.971–1.850, 100 queries 0.798–1.524. The candidate write path
carries the additional T1–T5 machinery (revision lineage, receipt chain,
index maintenance); run-to-run variance on this uncontrolled laptop is large.
These are observations for owner review, not thresholds; no optimization was
performed in T6. New v2 features are reported separately (Fusion v2 top-k and
EAB local excerpt medians in the single-digit-to-twenties ms range at the
declared bounded scale). Medians and ratios: `T6-VERIFICATION-RESULTS.json`;
raw per-sample arrays are retained externally with SHA-256 pointers in
`T6-R1-BENCHMARK-EVIDENCE.md` (they contain private host paths and are not
committed); no benchmark determinism claim is made.

## Draft changelog (v0.9.0 — DRAFT, not final)

- Added: note revision chains with honest historical retrieval (`historyAt`).
- Added: diary `eventAt` claims with half-open event-range queries.
- Added: temporal mind-graph edges with evidence refs and supported-only
  bounded traversal.
- Added: `buildMemoryContextV2` deterministic fusion retrieval.
- Added: `createEvidenceBridgeV2` evidence-assisted bridge (proposal-only).
- Added: `planLocalMemoryStore` cross-platform store planner.
- Added: macOS/Linux CI qualification (six jobs), canonical temp-namespace
  fixture contract, robust worker-exit verification.
- Compatibility: exact v0.6/v0.7/v0.8 historical durable stores re-open with
  exact retry identities; released v0.8.0 reader fail-closed rejects v0.4.
- Unchanged: legacy v0.3 store behavior by default (v0.4 capabilities are
  additive explicit opt-in only), v1 APIs/defaults, WAL/receipt framing,
  consent gates, all T0 bounds, protected-execution deferral.

## T7 handoff (owner actions only)

T7 separately handles: version/lockfile/`LIBRARY_VERSION` bump to 0.9.0,
changelog/README promotion, final main integration, exact six-job CI on the
published commit, npm publication and the release receipt. No version, tag,
merge or publication action was taken in T6.
