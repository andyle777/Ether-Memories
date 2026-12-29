# T6 — Minimal Public Examples (v0.9.0 dev candidate)

Copyable snippets using only public root APIs, shaped from the installed
declarations and the passing test suites. Synthetic data only. Demo callbacks
are fake hosts — live vendor integrations are not certified. Product version
remains 0.8.0; these examples describe the unreleased candidate API surface.

```ts
import {
  EtherMemoriesCore, openDurableEtherMemories, createMutationId,
  planLocalMemoryStore, migrateStandaloneSnapshot,
  STORE_SCHEMA_VERSION_V04
} from "ether-memories";
```

## Notes with revisions (T1)

```ts
const core = new EtherMemoriesCore({ userId: "demo", schemaVersion: STORE_SCHEMA_VERSION_V04 });
const note = core.addMemory({ content: "I prefer tea", tags: ["pref"] });
if (!note.ok) throw new Error(note.error.code);
const revised = core.reviseMemory(note.value.id, { content: "I prefer coffee" }, createMutationId());
// Historical retrieval through Fusion v2 (durable or core):
//   buildMemoryContextV2({ asOf, noteIds: [id], historyAt: <ISO cutoff> })
// selects the latest real revision at or before the cutoff; pre-first-revision
// cutoffs are honestly unavailable, never inferred.
```

## Diary event-time claims (T2)

```ts
const entry = core.addDiaryEntry({
  content: "Market visit", eventAt: "2026-05-01T09:30:00+10:00" // strict offset ISO string
}, createMutationId());
// Half-open range query: [from, to)
//   buildMemoryContextV2({ asOf, diaryIds: [id], eventRange: { from, to } })
// The claim itself is emitted only with includeDiaryEventTimeClaims: true.
```

## Temporal graph evidence (T3)

```ts
const edge = core.addGraphEdge?.("edge-1", `memory:${aId}`, `memory:${bId}`, "supports", {}, createMutationId(), {
  intervals: [{ from: "2026-01-01T00:00:00.000Z", to: null,
    evidence: [{ kind: "note", sourceId: aId, stance: "supports" }] }]
});
// Durable runtime: store.addGraphEdge(id, source, target, rel, data, mutationId, temporal)
// Only supported edges traverse; disputed/unavailable/unknown are counted, never promoted.
```

## Fusion v2 retrieval (T4)

```ts
const ctx = core.buildMemoryContextV2({
  asOf: new Date().toISOString(),       // required strict RFC3339 with offset
  text: "preferred drink",
  noteIds: [note.value.id],             // optional explicit IDs
  graph: { enabled: true },             // default disabled; opt-in expansion
  budget: { maxItems: 8 }
});
// ctx.value.items[].cite / excerpt / retrievalClass / history; ctx.value.trace
// is a small controlled enum/count projection — no raw diagnostics.
```

## EAB v2 preview, consent, fallback (T5)

```ts
const bridge = core.createEvidenceBridgeV2();
if (!bridge.ok) throw new Error(bridge.error.code);
const plan = bridge.value.prepare({
  operation: "local_excerpt", allowOperation: true,
  query: { asOf: new Date().toISOString(), noteIds: [note.value.id] },
  selectedCitations: [`note:${note.value.id}`]
});
// plan.value.preview shows aliases (e1…) and the exact proposed payload.
const result = await bridge.value.execute(plan.value, {
  allowOperation: true, allowHostDisclosure: false, allowDegradedFallback: true
});
// Denied operation => reason "operation_denied", zero host calls.
// No capability + fallback allowed => status "local_fallback", labeled excerpt.
// Proposals (suggest_note_correction etc.) are never applied by the bridge.
```

## Platform planner (T5)

```ts
const plan = planLocalMemoryStore({
  baseDirectory: "C:\\data\\memory base", // absolute, caller-owned
  storeName: "main-store",
  durabilityGuarantee: "recoverable"      // Windows explicit; POSIX strict candidate
});
// Pure lexical plan; creates nothing. Windows strict => supported:false with
// strict_unavailable_on_windows (no silent downgrade).
```

## Durable open + migration into a NEW path (T1/T4)

```ts
const store = await openDurableEtherMemories({
  userId: "demo", directory: plan.value.directory,
  schemaVersion: STORE_SCHEMA_VERSION_V04,
  durabilityGuarantee: plan.value.recommendedGuarantee, openMode: "create"
});
// Migration: source snapshot file is read-only; destination must be absent.
const receipt = await migrateStandaloneSnapshot({
  userId: "demo", sourcePath: "./backup/store-v0.3.json",
  directory: "./new-store-must-not-exist", schemaVersion: STORE_SCHEMA_VERSION_V04,
  durabilityGuarantee: "recoverable"
});
// receipt.value.history === "snapshot-only"; source bytes unchanged.
```

## v1 compatibility

```ts
const v1 = core.buildMemoryContext({ purpose: "debug" });
// schemaVersion "ether.memory_context.v1"; lossy projection by design.
// Existing v1 adapters (portable/agent/RLM/host summaries) are unchanged.
```

## Windows explicit recoverable / POSIX strict

```ts
// Windows: strict fails closed with DURABILITY_UNAVAILABLE; pass
// durabilityGuarantee: "recoverable" explicitly for the process-failure contract.
// Linux/macOS: strict candidate with checked directory sync; actual open decides.
// On alias-exposing temp paths (macOS /var), canonicalize a trusted base first:
//   const base = fs.realpathSync(os.tmpdir()); const dir = fs.mkdtempSync(path.join(base, "app-"));
```
