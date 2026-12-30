# Ether Memories v0.9.0

Canonical project name: **Ether Memories**; package and repository: `ether-memories`.

## Release status

Release source: **v0.9.0 — Cognitive Evolution**. The
[release manifest](RELEASE-MANIFEST.md) describes the release source. Actual
GitHub/npm publication, exact artifact identities, and independent registry
readback are established only by the final `RELEASE-RECEIPT.json` attached to
the GitHub release. This README, owner authorization, and release links are not
publication evidence.

- [GitHub v0.9.0](https://github.com/andyle777/Ether-Memories/releases/tag/v0.9.0)
- [npm ether-memories@0.9.0](https://www.npmjs.com/package/ether-memories/v/0.9.0)

After verified publication:

```bash
npm install ether-memories@0.9.0
```

See the [v0.9.0 release guide](docs/releases/v0.9.0.md) and
[changelog](CHANGELOG.md). Historical v0.8.0 documentation remains available in
the [v0.8.0 release guide](docs/releases/v0.8.0.md) and
[archived v0.8.0 manifest](docs/releases/v0.8.0-RELEASE-MANIFEST.md).

**Civilian-grade, local-first memory infrastructure for humans and AI systems.**

## v0.9.0 — Cognitive Evolution

- **T1 — Memory Notes v2:** content-addressed revision history, optimistic
  concurrency, exact mutation retries, and honest historical retrieval without
  fabricated historical memory.
- **T2 — Diary v2:** caller-claimed event timestamps, temporal correction,
  half-open event queries, and explicit temporal-claim disclosure.
- **T3 — Temporal Mind Graph v2:** temporal intervals, typed evidence
  references, evidence-supported traversal, and bounded deterministic graph
  queries.
- **T4 — Retrieval Fusion v2:** unified Notes, Diary, and Mind Graph context;
  historical retrieval; deterministic ranking with transparent evidence; and
  bounded path-closed admission.
- **T5 — Evidence-Assisted Bridge v2:** explicit host-operation and disclosure
  consent, proposal-only structured outputs, provider-neutral capability
  profiles, platform-aware local-store planning, and Windows, Linux, and macOS
  qualification within the documented platform contracts.
- **T6 — Integration and verification:** genuine released-artifact historical
  compatibility, integrated cognitive lifecycle verification, installed-package
  examples and declarations, comparative performance measurements, independent
  review, and candidate freeze.

The product release is independent of persistence formats: the default legacy
store remains `ether.memory_store.v0.3`, `ether.memory_store.v0.4` remains
explicit opt-in, and WAL, receipt, HEAD, and checkpoint framing remains v1.
MemoryContext v1, Portable Record v1, and `ether.dream.v1` identities are
preserved. Host proposals are never applied automatically. Comparative
performance measurements are observations, not universal improvement claims or
SLAs. See the [release guide](docs/releases/v0.9.0.md) for compatibility
evidence and all retained limitations.

Protected execution remains **DEFERRED / DISABLED / UNQUALIFIED**. Production
authority remains **DENIED**; activation remains **HOLD**.

## Historical v0.8.0 — Adaptive Continuity

Explicit host-capability summaries and adaptive routing provide
permission-controlled disclosure and deterministic local fallback. Canonical
standalone snapshot migration creates an honest new durable lineage while
preserving the source. Historical durable stores retain their formats and retry
identities. See the [release guide](docs/releases/v0.8.0.md),
[migration contract](docs/t4/T4-MIGRATION.md) and [changelog](CHANGELOG.md).

The owner's [Trench 3 Path B amendment](docs/t3/checkpoints/f5d-m8/T3-SCOPE-AMENDMENT-PATH-B.md)
limits this release to local memory persistence, retrieval and recovery.
Protected Windows production execution and the additional high-assurance
evidence profile remain **DEFERRED / DISABLED / UNQUALIFIED**. Protected-execution
production authority remains **DENIED**; activation remains **HOLD**. This release
does not promise privileged worker isolation, independent signed security
attestation or tamper/rollback-resistant recovery against an equivalent-rights
writer. Host applications retain authentication, authorization and redaction.

## Foundations

Ether Memories has three foundations:

1. **Memory Notes** — durable explicit facts, preferences, and project knowledge.
2. **Diary** — chronological narrative history.
3. **Mind Graph** — relationships between memory entities.

Condensation is a **processing layer**, not a fourth foundation.

## Retained v0.7 features — Explainability, Dream Cycle & Windows Recoverability

Core and the durable facade expose `explainMemory`, `inspectMemoryHealth`,
`previewDreamCycle` and `runDreamCycle`. Inspection reports bounded, detached,
read-only evidence. Dream analysis is local, deterministic, bounded and ephemeral:
it uses no LLM, embeddings or RAG, changes no canonical memory and never applies
or persists proposals. **Dreams propose. Memory remains authoritative.**

Windows process recoverability is explicitly opt-in through
`durabilityGuarantee: "recoverable"`; strict remains the default. The historical v0.8.0 release identity was 0.8.0; v0.9.0 preserves persistence
formats and Dream v1 identity.

### Dream Plan preview

`previewDreamCycle(selector, options?)` selects and binds a bounded, ephemeral
plan on Core and the durable facade. Provide explicit IDs, exact tags, a local
content-token query, a creation date window, or explicit `all_active`. A single
`asOf` grounds active/promoted eligibility and expiry; callers may lower the
production budgets. Only relationships between selected Memory Notes count.
Graph neighbors and Diary never expand sources. Plans and IDs are deterministic,
detached, and contain no source bodies. Preview performs no analysis,
condensation, proposal generation, mutation or persistence. See [the exact Dream v1 selector, dependency
and limit contract](docs/dream-plan.md).

`runDreamCycle(plan)` validates and independently recaptures that plan, then
returns bounded deterministic proposals from the same selected snapshot.
It calls local Condensation analysis only, changes no memory or durable state,
and never applies or persists proposals. Re-preview on `CONFLICT` before trying
again. Core and the durable facade expose this synchronous method; see
[Dream Analysis](docs/dream-analysis.md) for the preview → run example,
evidence, exact duplicate rules and fixed output limits.

## Durable Persistence

Introduced in v0.6.0, the opt-in durable transactional store serves the same three foundations: an append-only write-ahead log, exclusive writer authority, and crash-consistent startup recovery. The in-memory core and deterministic retrieval remain supported.

### Durable persistence

- `openDurableEtherMemories()` — explicit asynchronous factory for the durable runtime; the classic in-memory core is untouched and remains fully supported.
- WAL-transactional commits with caller-supplied mutation IDs: lost acknowledgments reconcile deterministically without duplicate effects, including after restart.
- Crash-consistent startup recovery that distinguishes two cases: a repairable incomplete final transaction tail is truncated at the last complete transaction under writer authority, synchronized, and the WAL is rescanned — startup may then succeed — while complete or structural corruption always fails closed and requires explicit recovery.
- Explicit `rotate()`: activates a new checkpoint, writes a cumulative durable receipt ledger, preserves exact historical result reconstruction, and reclaims the retired WAL segment only after the new lineage is authoritative.
- Explicit `collectGarbage()`: reclaims only payload objects that are provably unreachable from every authoritative structure — committed objects are permanent roots, and no tombstone engine exists.
- Explicit `runMaintenance()`: one deterministic maintenance operation that derives a rotation recommendation from the configured active-WAL envelope and the frozen WAL frame cap, performs the existing rotation only when recommended, and follows a fully successful rotation with the existing orphan collection. Failures return the existing errors with the original details plus the maintenance stage; maintenance never runs in the background.
- Bounded-memory operation for unbounded histories: streamed directory inventory, external cascade sorting, sealed and per-record-authenticated scratch processing, and captured-tip plus exact coverage proofs (`marks ⊆ inventory`) before any unlink.
- Deterministic failure classification: maintenance failures alone leave the runtime ready; authority uncertainty and authoritative corruption retain precedence and can require recovery.

Maintenance is operator-driven: there is no background scheduler or automatic GC
threshold. A no-op reports only that no rotation was recommended from that
invocation's observation; exact mutation precommit remains the envelope admission
authority. GC runs only after rotation fully succeeds, and a GC failure does not
roll back that committed rotation. Writer locks are never auto-broken. T10 adds no
persisted maintenance state and changes no schema, wire, receipt, or checkpoint
format. See [maintenance orchestration](docs/af1-tranche10-maintenance-orchestration.md)
for the frozen T10 contract and code-lineage receipt.

Retention and garbage collection are not secure erasure. Deleted content may
persist in retired WAL or receipt artifacts until rotation/GC; no physical
erasure guarantee is made.

### Platform support

Strict is the default durability guarantee. Linux/macOS backends provide native
file and directory barriers; on Windows strict initialization fails closed with
`DURABILITY_UNAVAILABLE` when directory/activation barriers cannot be established.
Explicit `durabilityGuarantee: "recoverable"` supports tested application/Node-process
termination while the OS and filesystem remain operating in local Windows
conditions. Native Windows Server2025 evidence covers Node22 and24; filesystem
type is not detected and universal filesystem support is not claimed.

Regular-file synchronization is mandatory. Recoverable mode does not promise
power-loss, kernel/machine-crash, reset, network/mapped/cloud storage or
controller/cache/media-failure durability. Weak internal acknowledgements remain
process-recoverable, never confirmed/atomic; historical durability is unknown in
receipt ledgerv1. Writer locks are never auto-broken and recovery does not reacquire
authority. See [Windows process recoverability](docs/t5-windows-recoverability.md)
for exact tested boundaries and path/identity protections.

### Compatibility

v0.9.0 keeps the product release independent of the persisted schema contracts:

- Default legacy store: `ether.memory_store.v0.3`
- Explicit opt-in store: `ether.memory_store.v0.4`
- MemoryContext: `ether.memory_context.v1`
- Portable Record: `ether.portable_record.v1`

WAL, receipts, HEAD and checkpoints remain version 1. Dream remains
`ether.dream.v1`; the release version is separate from these identities.
Fusion v2 adds the additive `ether.memory_context.v2` projection without
replacing MemoryContext v1. Existing v0.3 stores retain legacy read/write
behavior by default; v0.4 capabilities require explicit opt-in, and standalone
snapshot migration creates a new lineage rather than converting a store in
place. Historical absence is reported as unavailable, never reconstructed.

The durable store persists the same canonical snapshot payload; its on-disk layout (HEAD, checkpoints, WAL, receipts) is an internal implementation detail, not a public path contract. Legacy snapshot persistence (`EtherMemoriesCore` with a `StoragePort`/`storagePath`) is unchanged.

### Historical v0.7 release verification

The frozen v0.7.0 release passed fresh clean Node22/24 local typecheck, full tests,
worker-exit, build, pack and isolated packed-consumer gates, plus full and
production security audits with zero vulnerability totals. The frozen evidence
records 1,039 passing tests across 41 files, 130 intended package files,
32 runtime exports and 64 blocked internal paths. All four standard
Ubuntu/Windows × Node22/24 CI jobs and both dedicated Windows2025 native jobs
passed at the frozen T6 code-lineage SHA. Native proof includes production and
integration cases, missing-evidence negative controls, filesystem identity checks
and six synchronized process-termination scenarios with exactly-once retry
convergence. After separate owner approval, PR #31 was merged normally, preserving
the frozen SHA as an ancestor of the release-integration commit. All four standard
CI jobs passed on that integration commit, which the released tag identifies.
The published npm tarball is byte-for-byte identical to the audited candidate;
a clean registry consumer install/import passed. See [the historical release manifest](docs/releases/v0.7.0-RELEASE-MANIFEST.md)
for the distinct frozen code-lineage and release-integration identities.

The following v0.6.0 record is historical provenance, not v0.7.0 release-gate evidence.

AF1 Tranche 10 is frozen by owner decision at code-lineage SHA
`6f298aea2cd0278078bf49344f75807355a4e09b`. Subsequent naming and status documentation
commits do not replace that frozen SHA. Merge commits record integration into the
stacked bases and `main`; see [integration lineage](docs/v0.6.0-integration.md).
The released v0.6.0 integration SHA and tag are
`493c7b69813e71af749e34bbf950803eb8ee589b`. The
[GitHub Release](https://github.com/andyle777/ether-memories/releases/tag/v0.6.0)
was published; npm publication was left as a separate action in that historical record.

v0.6.0 verification (AF1 Tranches 1–10) runs:

- Full test suite (29 files / 687 tests at the frozen T10 SHA), TypeScript typecheck, and production build.
- Compiled recovery, runtime, rotation, garbage-collection, and 10,000-mutation maintenance probes, with simulated directory barriers on Windows.
- Frozen wire-fixture digest gates, package-root public-surface and declaration gates, a destructive-collector containment audit over every emitted module, and packed-consumer verification.

## Architecture

```text
L0 Durable Store
  Notes + Diary + Mind Graph + identity
          |
          v
L1 MemoryContext
  bounded / citeable / explainable projection
          |
     +----+----+----------------+
     |         |                |
    LLM      Agent             RLM
     |         |                |
  adapters   adapters        adapters
```

The core is provider-neutral. OpenAI, Anthropic, Gemini, local models, agent hosts, and future RLM implementations can consume the same canonical transport without becoming dependencies of the memory engine.

### RAG boundary

Ether Memories is retrieval-native but deliberately does **not** require embeddings or a vector database. A future RAG adapter can turn `MemoryContext` records into chunks; semantic/vector implementations remain outside this release.

### RLM boundary

`toRlmEnv()` provides stable handles and a bounded context. An RLM host may re-enter Ether through ordinary APIs. Ether does not contain an RLM runtime.

## Quick start

In-memory core:

```ts
import { EtherMemoriesCore } from "ether-memories";

const ether = new EtherMemoriesCore({ userId: "local-user" });

ether.addMemory({
  content: "My project uses TypeScript.",
  tags: ["project"]
});

const result = ether.buildMemoryContext({
  purpose: "agent_tool",
  query: {
    text: "TypeScript project",
    budget: {
      maxNotes: 8,
      maxDiary: 2,
      maxNodes: 16,
      maxEdges: 16,
      maxChars: 8000
    }
  }
});
```

Durable mode (Linux/macOS):

```ts
import { openDurableEtherMemories, createMutationId } from "ether-memories";

const opened = await openDurableEtherMemories({
  userId: "local-user",
  directory: "./ether-store"
});

if (!opened.ok) {
  // The factory returns Result<DurableEtherMemories>: handle failure explicitly.
  throw new Error(`durable open failed: ${opened.error.message}`);
}

const ether = opened.value;

// The mutation ID is the caller's stable identity: retain it, and a retry
// after a lost acknowledgment reconciles to the original committed
// transaction instead of duplicating it.
const addProjectNote = createMutationId();
await ether.addMemory(
  { content: "My project uses TypeScript.", tags: ["project"] },
  addProjectNote
);

await ether.rotate();          // explicit checkpoint + receipt ledger rotation
await ether.collectGarbage();  // explicit reclamation of orphaned payload objects
await ether.close();
```

## Memory inspection

`core.explainMemory(noteId, { asOf })` reports stored evidence and direct graph
relationships. `core.inspectMemoryHealth({ asOf })` reports bounded logical-state
findings with explicit coverage and non-authoritative suggestions. The durable
facade exposes the same two read-only methods. `asOf` is epoch milliseconds;
omitting it captures the clock once. See [the inspection contract](docs/memory-inspection.md)
for fixed bounds, evidence fields, and failure semantics.

## Scope fence

Ether Memories is a standalone public memory infrastructure project. Agent orchestration, distributed coordination, personality systems, autonomous self-modification, private framework integrations, and unrelated experimental architectures are intentionally outside project scope.

Ether Memories is intentionally civilian-grade.

It does not provide authentication, authorization, multi-tenant security, distributed synchronization, autonomous memory decisions, personality modeling, self-modification, or an embedded AI model.

**LLM-friendly does not mean LLM-inside.**

## Development

```bash
npm ci
npm run verify:toolchain
npm run typecheck
npm test
npm run verify:workers
npm run build
npm pack
npm run verify:packed
npm audit --json
npm audit --omit=dev --json
```

The packed-consumer gate installs the generated tarball in an isolated temporary
project, checks snapshot persistence and the public durable facade, compiles its
declarations, and verifies that package exports block internal module imports.
On Windows it verifies the strict factory's `DURABILITY_UNAVAILABLE` result and
explicit recoverable operations/reopen; Linux and macOS exercise native strict
durable writes and reopen within the tested canonical-path contract. It also
exercises inspection, the preview → run Dream sequence, T1–T6 installed-package
smoke scenarios, public declarations, and blocked internal paths. CI runs these
checks on Windows, Ubuntu, and macOS with Node 22 and Node 24. Tests run before
build so a clean checkout does not require a pre-existing `dist/`.
The frozen test toolchain is Vitest 4.1.12, Vite 7.3.8, and source-map-js 1.2.2,
with no Tinypool dependency.

## Contributors and acknowledgements

Created and maintained by Andy Le, with assistance from ChatGPT (OpenAI), ChatGPT (Codex, OpenAI), GitHub Copilot, and Mistral Vibe. See [CONTRIBUTORS.md](CONTRIBUTORS.md) for contribution details.

MIT licensed.
