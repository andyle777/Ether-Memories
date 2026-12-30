/**
 * T4-XP3 bounded benchmark (dossier §7). DETERMINISTIC synthetic fixed corpus,
 * frozen before measuring; warmups 3, measured repetitions 10; elapsed median
 * and range; serialized bytes; RSS/heap samples before/after (not peak).
 *
 * RUN: npm run build && node scripts/t4-benchmark.mjs
 * Measures the SOURCE-BUILT dist of the current working tree (labeled as such);
 * it never fetches any other version. Linux/CI numbers remain CI_PENDING until
 * actually executed there. No hard performance threshold is claimed from these
 * laptop timings; substantial observed regressions must be reported with a
 * concrete test (T6 owns final comparative qualification).
 */
import { performance } from "node:perf_hooks";
import {
  EtherMemoriesCore, STORE_SCHEMA_VERSION_V04
} from "../dist/index.js";

const WARMUPS = 3;
const REPS = 10;
const USER = "t4-benchmark";

const craftedNote = (id, content, extra = {}) => ({
  id, content, tags: [], source: "user", provenance: { kind: "user_explicit" },
  importance: 0.5, confidence: 0.75, pinned: false, status: "active",
  createdAt: "2026-02-01T00:00:00.000Z", updatedAt: "2026-02-01T00:00:00.000Z",
  metadata: {}, ...extra
});
const craftedDiary = (id, content, extra = {}) => ({
  id, content, tags: [], metadata: {},
  createdAt: "2026-02-01T00:00:00.000Z", updatedAt: "2026-02-01T00:00:00.000Z", ...extra
});

function coreV3(notes, diary) {
  const core = new EtherMemoriesCore({ userId: USER });
  const imported = core.importData({
    schemaVersion: "ether.memory_store.v0.3",
    identity: { userId: USER, createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z", preferences: {} },
    memoryNotes: notes, diary, graph: { nodes: [], edges: [] }
  });
  if (!imported.ok) throw new Error(`import failed: ${imported.error.code}`);
  return core;
}

/** Frozen corpus: 200 notes (40 relevant to the query set), 50 diary entries. */
function buildCorpusV3() {
  const notes = [];
  for (let i = 0; i < 200; i++) {
    const relevant = i % 5 === 0;
    notes.push(craftedNote(`bench-n${String(i).padStart(3, "0")}`,
      relevant ? `alpha topic ${i} quantum benchmark` : `filler content record ${i} omega`,
      relevant ? { tags: ["alpha"], importance: 0.9 } : {}));
  }
  const diary = [];
  for (let i = 0; i < 50; i++) {
    diary.push(craftedDiary(`bench-d${String(i).padStart(3, "0")}`,
      i % 5 === 0 ? `alpha diary entry ${i}` : `diary filler ${i}`));
  }
  return { notes, diary };
}

const QUERIES = [
  { text: "alpha topic" },
  { text: "quantum benchmark" },
  { text: "alpha" },
  { noteIds: ["bench-n000", "bench-n005", "bench-n010"] },
  { text: "alpha", noteIds: ["bench-n001"] },
  { text: "nonexistent zzz" },
  { text: "omega filler" },
  { diaryIds: ["bench-d000", "bench-d005"] },
  { text: "diary" },
  { text: "alpha", budget: { maxNotes: 4, maxDiary: 2, maxItems: 6 } }
];

function stats(samples) {
  const sorted = [...samples].sort((a, b) => a - b);
  const median = sorted[Math.floor(sorted.length / 2)];
  return { medianMs: Number(median.toFixed(3)), minMs: Number(sorted[0].toFixed(3)), maxMs: Number(sorted[sorted.length - 1].toFixed(3)) };
}

function measure(fn) {
  for (let i = 0; i < WARMUPS; i++) fn();
  const samples = [];
  let lastValue;
  for (let i = 0; i < REPS; i++) {
    const start = performance.now();
    lastValue = fn();
    samples.push(performance.now() - start);
  }
  return { ...stats(samples), lastValue };
}

const utf8Bytes = (value) => Buffer.byteLength(JSON.stringify(value), "utf8");

function heapSample() {
  const mu = process.memoryUsage();
  return { heapUsedBytes: mu.heapUsed, rssBytes: mu.rss };
}

console.log(JSON.stringify({
  benchmark: "T4-XP3 bounded benchmark",
  build: "source-built dist of the T4 working tree (npm run build); no external version fetched",
  platform: `${process.platform} ${process.version}`,
  warmups: WARMUPS,
  repetitions: REPS,
  corpus: "frozen synthetic: 200 notes (40 alpha-relevant) + 50 diary entries, fixed IDs/timestamps",
  queries: QUERIES.length
}, null, 2));

// ---- Workload 1: v0.3-compatible corpus, v1 vs v2 on identical queries ----
{
  const { notes, diary } = buildCorpusV3();
  const core = coreV3(notes, diary);
  const asOf = "2026-06-01T00:00:00Z";
  const heapBefore = heapSample();

  const v1Query = measure(() => {
    let out;
    for (const q of QUERIES) out = core.queryMemoriesDetailed(q.text ?? "", q.noteIds ? { explicitIds: q.noteIds } : {});
    return out;
  });
  const v1Context = measure(() => {
    let out;
    for (const q of QUERIES) {
      out = core.buildMemoryContext({
        purpose: "debug",
        query: { text: q.text, noteIds: q.noteIds, diaryIds: q.diaryIds, budget: q.budget }
      });
    }
    return out;
  });
  const v2 = measure(() => {
    let out;
    for (const q of QUERIES) {
      const result = core.buildMemoryContextV2({ asOf, ...q });
      if (!result.ok) throw new Error(`v2 query failed: ${result.error.code}`);
      out = result.value;
    }
    return out;
  });
  const heapAfter = heapSample();

  // Correctness spot-check on the frozen corpus (known expected evidence).
  const spot = core.buildMemoryContextV2({ asOf, text: "alpha topic" });
  const spotItems = spot.ok ? spot.value.items.length : -1;

  console.log(JSON.stringify({
    workload: "W1 v0.3-compatible mixed direct relevance",
    v1_queryMemoriesDetailed_10q: { medianMs: v1Query.medianMs, minMs: v1Query.minMs, maxMs: v1Query.maxMs },
    v1_buildMemoryContext_10q: { medianMs: v1Context.medianMs, minMs: v1Context.minMs, maxMs: v1Context.maxMs },
    v2_buildMemoryContextV2_10q: { medianMs: v2.medianMs, minMs: v2.minMs, maxMs: v2.maxMs },
    v2_lastResultBytesUtf8: utf8Bytes(v2.lastValue),
    v2_lastResultItems: v2.lastValue.items?.length,
    spotCheck_itemsForAlphaTopic: spotItems,
    heapBefore, heapAfter,
    heapDeltaBytes: heapAfter.heapUsedBytes - heapBefore.heapUsedBytes
  }, null, 2));
}

// ---- Workload 2: v0.4-specific correctness workload (revisions + temporal graph) ----
{
  const core = new EtherMemoriesCore({ userId: USER, schemaVersion: STORE_SCHEMA_VERSION_V04 });
  const hub = core.addMemory({ content: "benchmark evidence hub" });
  if (!hub.ok) throw new Error("hub failed");
  const ids = [];
  for (let i = 0; i < 100; i++) {
    const added = core.addMemory({ content: i % 4 === 0 ? `graph alpha node ${i}` : `graph filler ${i}` });
    if (!added.ok) throw new Error("add failed");
    ids.push(added.value.id);
  }
  // Supported temporal chain edges over the first 25 notes.
  for (let i = 0; i < 24; i++) {
    const edgeId = `bench-edge-${String(i).padStart(3, "0")}`;
    const added = core.graph.addEdgeWithId(edgeId, `memory:${ids[i]}`, `memory:${ids[i + 1]}`, "supports", {});
    if (!added.ok) throw new Error("edge failed");
    const temporal = core.setGraphEdgeTemporal(edgeId, {
      intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: hub.value.id, stance: "supports" }] }]
    });
    if (!temporal.ok) throw new Error("temporal failed");
  }
  const asOf = new Date(Date.now() + 1000).toISOString();
  const graphQueries = [
    { asOf, noteIds: [ids[0]], graph: { enabled: true, depth: 2 } },
    { asOf, text: "graph alpha", graph: { enabled: true, depth: 2 } },
    { asOf, text: "graph alpha", graph: { enabled: true, depth: 2 }, budget: { maxNodes: 8, maxEdges: 8 } },
    { asOf, text: "graph filler" },
    { asOf, noteIds: [ids[50]] }
  ];
  const heapBefore = heapSample();
  const v2Graph = measure(() => {
    let out;
    for (const q of graphQueries) {
      const result = core.buildMemoryContextV2(q);
      if (!result.ok) throw new Error(`v2 graph query failed: ${result.error.code}`);
      out = result.value;
    }
    return out;
  });
  const heapAfter = heapSample();
  const first = core.buildMemoryContextV2(graphQueries[0]);
  console.log(JSON.stringify({
    workload: "W2 v0.4-specific: 100 notes, 24 supported temporal edges, graph-enabled fusion",
    v2_graphQueries_5q: { medianMs: v2Graph.medianMs, minMs: v2Graph.minMs, maxMs: v2Graph.maxMs },
    v2_lastResultBytesUtf8: utf8Bytes(v2Graph.lastValue),
    firstQuery_items: first.ok ? first.value.items.length : -1,
    firstQuery_graphEdges: first.ok ? first.value.graph.edges.length : -1,
    firstQuery_evidenceRefs: first.ok ? first.value.evidenceRefs.length : -1,
    heapBefore, heapAfter,
    heapDeltaBytes: heapAfter.heapUsedBytes - heapBefore.heapUsedBytes
  }, null, 2));
}
