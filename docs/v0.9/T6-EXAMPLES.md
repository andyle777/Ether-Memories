# T6 — Minimal Public Examples (v0.9.0 dev candidate, T6-R1 F03 corrected)

Copyable, **runnable** snippets using only public root APIs, shaped from the
public declarations and the passing test suites. Synthetic data only. Demo
callbacks are fake hosts — live vendor integrations are not certified. Product
version remains 0.8.0; these examples describe the unreleased candidate API
surface. Every ```ts fence below is a complete program: it is typechecked with
`strict: true` against the package's **public declarations**
(`dist/index.d.ts`), emitted, and executed by `scripts/t6-examples-smoke.mjs`
(see the T6-R1 verification receipt). Plain-JavaScript users can drop the type
annotations; the runtime calls are identical.

## API map (read this first)

- **`EtherMemoriesCore`** — synchronous, in-memory. `addMemory(input)` and
  `addDiaryEntry(input)` take **no** mutationId. It has **no** `reviseMemory`
  and **no** `addGraphEdge`; those exist only on the durable facade.
- **Durable facade** (from `await openDurableEtherMemories(...)`, exported type
  `DurableEtherMemories`) — asynchronous mutations that each take a
  caller-stable `mutationId`: `addMemory(input, mutationId)`,
  `reviseMemory(id, patch, mutationId)`, `addDiaryEntry(input, mutationId)`,
  `addGraphEdge(id, source, target, relationship, data, mutationId, temporal?)`,
  plus `rotate()`, `collectGarbage()` and a checked `close()`. Reads
  (`getMemory`, `exportData`, `tip`, `buildMemoryContextV2`,
  `createEvidenceBridgeV2`) are synchronous `Result` returns on the same facade.
- **Results** are the exported `Result<T>` type —
  `{ ok: true; value: T } | { ok: false; error: { code, message } }` — always
  check `ok` before using `value` (the typed `unwrap` helper below does this
  and preserves the value type, so every call below is checked against the
  public declarations).
- **Schema**: stores default to the unchanged legacy **v0.3** behavior; v0.4
  capabilities (revision lineage, diary event-time claims, temporal graph
  evidence) apply only by **explicit opt-in** via
  `schemaVersion: STORE_SCHEMA_VERSION_V04` on a fresh store or migration
  destination. The same opt-in must be repeated when **reopening** a v0.4
  store — an absent `schemaVersion` defaults to v0.3 and fails closed on v0.4
  data (`INVALID_INPUT`, in-place schema conversion is forbidden). T6 adds no
  runtime exports.
- **Durability**: Windows strict fails closed (`DURABILITY_UNAVAILABLE`) — pass
  `durabilityGuarantee: "recoverable"` explicitly for the process-failure
  contract; Linux/macOS use `"strict"` with checked directory sync. On
  alias-exposing temp paths (macOS `/var`), canonicalize a trusted base first
  (`fs.realpathSync(os.tmpdir())`), as the examples do.

## 1. Durable cognitive lifecycle (plan → v0.4 opt-in → notes → revision → diary → temporal graph evidence → Fusion v2 → EAB → checked close)

```ts
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import {
  planLocalMemoryStore, openDurableEtherMemories, STORE_SCHEMA_VERSION_V04,
  type Result, type DurableEtherMemories
} from "ether-memories";

// Result<T> = { ok: true; value: T } | { ok: false; error } — check ok first.
const unwrap = <T>(r: Result<T>): T => {
  if (r.ok !== true) throw new Error(`unexpected error: ${r.error.code}`);
  return r.value;
};

const guarantee = process.platform === "win32" ? "recoverable" : "strict";
const root = fs.mkdtempSync(path.join(fs.realpathSync(os.tmpdir()), "em-example-lifecycle-"));
let store: DurableEtherMemories | null = null;
try {
  // Platform planner: pure lexical plan, creates nothing.
  const plan = unwrap(planLocalMemoryStore({
    baseDirectory: root, storeName: "demo-store", durabilityGuarantee: guarantee
  }));
  if (!plan.supported || !plan.recommendedGuarantee) {
    throw new Error("planner returned an unsupported plan");
  }

  // Explicit v0.4 opt-in on a FRESH store (absent schemaVersion = legacy v0.3).
  store = unwrap(await openDurableEtherMemories({
    userId: "example-user", directory: plan.directory,
    schemaVersion: STORE_SCHEMA_VERSION_V04,
    durabilityGuarantee: plan.recommendedGuarantee, openMode: "create"
  }));

  // Notes with caller-stable mutation identities (defined identifiers).
  const noteA = unwrap(await store.addMemory(
    { content: "I prefer tea", tags: ["pref"] }, "example-note-a"));
  const noteB = unwrap(await store.addMemory(
    { content: "Weekend hiking", tags: ["hobby"] }, "example-note-b"));

  // Temporal graph edge with a GENUINE evidence reference (source note B,
  // which is never revised, so the evidence digest stays valid).
  const edge = unwrap(await store.addGraphEdge(
    "example-edge-1", `memory:${noteB.id}`, `memory:${noteA.id}`, "supports", {},
    "example-edge-mutation",
    { intervals: [{ from: "2026-01-01T00:00:00.000Z", to: null,
        evidence: [{ kind: "note", sourceId: noteB.id, stance: "supports" }] }] }));

  // Revision through the durable facade. A FRESH note has no revisions yet
  // (revisions: []), so the first revision carries no expectedRevisionId guard.
  const first = unwrap(await store.reviseMemory(noteA.id,
    { content: "I prefer tea, then coffee" }, "example-revise-a1"));
  // Later revisions carry the expected head revisionId (optimistic concurrency).
  const revised = unwrap(await store.reviseMemory(noteA.id,
    { content: "I prefer coffee", expectedRevisionId: first.revisionId },
    "example-revise-a2"));
  if (revised.noteId !== noteA.id) throw new Error("revision identity mismatch");
  // Exact retry: identical mutationId + intent returns the ORIGINAL receipt.
  const retry = unwrap(await store.reviseMemory(noteA.id,
    { content: "I prefer coffee", expectedRevisionId: first.revisionId },
    "example-revise-a2"));
  if (retry.revisionId !== revised.revisionId) {
    throw new Error("exact retry did not return the original receipt");
  }

  // Diary event-time claim (v0.4 stores only): strict RFC3339 with offset.
  const diary = unwrap(await store.addDiaryEntry(
    { content: "Market visit", eventAt: "2026-05-01T09:30:00+10:00", tags: ["journal"] },
    "example-diary-1"));

  // Fusion v2 retrieval (synchronous Result on the facade).
  const asOf = new Date().toISOString();
  const ctx = unwrap(store.buildMemoryContextV2({
    asOf, noteIds: [noteA.id, noteB.id], diaryIds: [diary.id],
    graph: { enabled: true }, budget: { maxItems: 8 }
  }));
  if (!ctx.items.some((i) => i.cite === `note:${noteA.id}` && i.excerpt.includes("coffee"))) {
    throw new Error("revised head content not visible in Fusion v2");
  }
  if (!ctx.graph.edges.some((e) => e.id === "example-edge-1")) {
    throw new Error("supported temporal edge not traversed");
  }
  // Half-open diary event-range query [from, to).
  const ranged = unwrap(store.buildMemoryContextV2({
    asOf, diaryIds: [diary.id],
    eventRange: { from: "2026-05-01T00:00:00+10:00", to: "2026-05-02T00:00:00+10:00" }
  }));
  if (!ranged.items.some((i) => i.cite === `diary:${diary.id}`)) {
    throw new Error("diary event-range query missed the claim");
  }

  // EAB v2: explicit consent, provider-neutral, proposal-only. prepare/execute
  // take `unknown` inputs that the bridge validates at runtime; with no host
  // capability, local_excerpt is computed locally and deterministically.
  const bridge = unwrap(store.createEvidenceBridgeV2());
  const planEab = unwrap(bridge.prepare({
    operation: "local_excerpt", allowOperation: true,
    query: { asOf, noteIds: [noteA.id] },
    selectedCitations: [`note:${noteA.id}`]
  }));
  const excerpt = unwrap(await bridge.execute(planEab, {
    allowOperation: true, allowHostDisclosure: false, allowDegradedFallback: false
  }));
  if (excerpt.status !== "local_excerpt" || excerpt.text?.includes("coffee") !== true) {
    throw new Error("EAB local excerpt did not return the expected labeled excerpt");
  }
  // Denied operation => reason "operation_denied" with zero host calls; host
  // proposals (suggest_note_correction etc.) are never applied by the bridge.
  console.log("lifecycle example OK:", { noteA: noteA.id, revision: revised.revisionId, edge: edge.id });
} finally {
  if (store) unwrap(await store.close()); // checked close
  fs.rmSync(root, { recursive: true, force: true });
}
```

## 2. Migration into a NEW absent path (legacy v0.3 source preserved, explicit v0.4 destination)

```ts
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import {
  openDurableEtherMemories, migrateStandaloneSnapshot, STORE_SCHEMA_VERSION_V04,
  type Result, type DurableEtherMemories
} from "ether-memories";

const unwrap = <T>(r: Result<T>): T => {
  if (r.ok !== true) throw new Error(`unexpected error: ${r.error.code}`);
  return r.value;
};

const guarantee = process.platform === "win32" ? "recoverable" : "strict";
const root = fs.mkdtempSync(path.join(fs.realpathSync(os.tmpdir()), "em-example-migration-"));
const userId = "example-migration-user";
let source: DurableEtherMemories | null = null;
let destination: DurableEtherMemories | null = null;
try {
  // Legacy v0.3 behavior is UNCHANGED by default: no schemaVersion means v0.3.
  source = unwrap(await openDurableEtherMemories({
    userId, directory: path.join(root, "legacy-store"),
    durabilityGuarantee: guarantee, openMode: "create"
  }));
  const note = unwrap(await source.addMemory(
    { content: "Legacy v0.3 note", tags: ["legacy"] }, "example-migration-note"));
  const snapshot = unwrap(source.exportData()); // synchronous Result
  unwrap(await source.close()); // checked close before migration
  source = null;

  // Standalone snapshot file (read-only source; never converted in place).
  const sourcePath = path.join(root, "snapshot-v0.3.json");
  fs.writeFileSync(sourcePath, JSON.stringify(snapshot, null, 2));
  const sourceBytesBefore = fs.readFileSync(sourcePath);

  // One-way copy into an ABSENT destination with explicit v0.4 opt-in.
  const newDir = path.join(root, "migrated-store-must-not-exist");
  const receipt = unwrap(await migrateStandaloneSnapshot({
    userId, sourcePath, directory: newDir,
    durabilityGuarantee: guarantee, schemaVersion: STORE_SCHEMA_VERSION_V04
  }));
  if (receipt.sourceSha256.length !== 64) throw new Error("migration receipt missing source hash");
  if (!fs.readFileSync(sourcePath).equals(sourceBytesBefore)) {
    throw new Error("migration mutated the read-only source");
  }

  // Reopen the migrated destination and verify the carried state. The
  // destination is v0.4, so the reopen must opt in again — an absent
  // schemaVersion defaults to legacy v0.3 and fails closed on a v0.4 store.
  destination = unwrap(await openDurableEtherMemories({
    userId, directory: newDir, durabilityGuarantee: guarantee, openMode: "existing",
    schemaVersion: STORE_SCHEMA_VERSION_V04
  }));
  if (destination.getMemory(note.id).ok !== true) throw new Error("migrated note missing");
  console.log("migration example OK:", { storeId: receipt.storeId, sourceSha256: receipt.sourceSha256 });
} finally {
  if (source) unwrap(await source.close());
  if (destination) unwrap(await destination.close());
  fs.rmSync(root, { recursive: true, force: true });
}
```

## 3. In-memory core and v1 compatibility (correct synchronous usage)

```ts
import {
  EtherMemoriesCore, STORE_SCHEMA_VERSION_V04, MEMORY_CONTEXT_SCHEMA_VERSION,
  type Result
} from "ether-memories";

const unwrap = <T>(r: Result<T>): T => {
  if (r.ok !== true) throw new Error(`unexpected error: ${r.error.code}`);
  return r.value;
};

// EtherMemoriesCore is SYNCHRONOUS and in-memory: addMemory/addDiaryEntry take
// NO mutationId, and reviseMemory/addGraphEdge do not exist on Core — use the
// async durable facade (example 1) for revisions and graph edges.
const core = new EtherMemoriesCore({
  userId: "example-core-user", schemaVersion: STORE_SCHEMA_VERSION_V04
});
const note = unwrap(core.addMemory({ content: "Core note (in-memory)", tags: ["core"] }));
const diary = unwrap(core.addDiaryEntry({
  content: "Core diary", eventAt: "2026-05-01T09:30:00+10:00"
}));

// v1 context: lossy projection by design, claim-free by default.
const v1 = unwrap(core.buildMemoryContext({ purpose: "debug" }));
if (v1.schemaVersion !== MEMORY_CONTEXT_SCHEMA_VERSION) throw new Error("unexpected v1 schema");
if ("trace" in v1) throw new Error("v1 context must stay claim-free (no trace)");
console.log("core/v1 example OK:", { note: note.id, diary: diary.id, schema: v1.schemaVersion });
```

## Safety notes (unchanged contract)

- Migration is a one-way copy into an absent destination; the source file is
  read-only and old v0.8 readers fail closed on v0.4 stores
  (`UNSUPPORTED_PERSISTENCE_FORMAT`). Store schema ≠ package version.
- Retention/GC is not secure erase; no physical-erasure claim is made.
- EAB host proposals are never applied automatically; genuine acceptance uses
  the existing mutation APIs with caller-stable mutation IDs.
- Protected execution remains DEFERRED / DISABLED / UNQUALIFIED; these
  examples make no sandbox, encryption or authentication claims.
