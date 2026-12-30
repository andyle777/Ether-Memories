// tests/t3/graph-query.test.ts — T3 Temporal Mind Graph v2 behavioral suite,
// part 2: CE-G07 (bounded traversal), CE-G08 (determinism/privacy/read-only/
// Core parity), CE-G10 (atomicity, capacity, replay gates), XP-01 (cross-
// platform paths, Windows-local; Linux = CI_PENDING) and XP-05 (focused input
// integrity negatives). Part 1 (G01–G06, G09) lives in graph-temporal.test.ts.
import { describe, it, expect } from "vitest";
import { mkdtempSync, rmSync, readdirSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04,
  EtherMemoriesCore, toPortableRecords
} from "../../src/index.js";
import type { Result, GraphEdgeTemporalInput } from "../../src/index.js";
import { STORE_SCHEMA_VERSION } from "../../src/version.js";
import { reduceProduction } from "../../src/persistence/productionOperations.js";
import { computeEvidenceDigest } from "../../src/core/graphTemporal.js";

const tmp = () => mkdtempSync(join(tmpdir(), "em-t3-query-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });
const V04 = STORE_SCHEMA_VERSION_V04;
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}
const normalized = (v: unknown) => JSON.parse(JSON.stringify(v));

async function openV04(dir: string, name = "store") {
  return value(await openDurableEtherMemories({
    userId: "t3-query", directory: join(dir, name), schemaVersion: V04, durabilityGuarantee: DG
  }));
}
const supportedBy = (noteId: string, from = "2026-01-01T00:00:00Z"): GraphEdgeTemporalInput => ({
  intervals: [{ from, to: null, evidence: [{ kind: "note", sourceId: noteId, stance: "supports" }] }]
});
const classificationOf = (result: { diagnostics: readonly { edgeId: string; classification: string }[] }, edgeId: string) =>
  result.diagnostics.find(d => d.edgeId === edgeId)?.classification;

describe("T3 CE-G07: bounded deterministic traversal", { timeout: 60_000 }, () => {
  it("G07a: cycles terminate; root revisitation is prevented", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const a = value(await dur.addMemory({ content: "a" }, createMutationId()));
      const b = value(await dur.addMemory({ content: "b" }, createMutationId()));
      value(await dur.addGraphEdge("edge-cycle-1", `memory:${a.id}`, `memory:${b.id}`, "supports", {}, createMutationId(), supportedBy(a.id)));
      value(await dur.addGraphEdge("edge-cycle-2", `memory:${b.id}`, `memory:${a.id}`, "supports", {}, createMutationId(), supportedBy(a.id)));
      const query = value(dur.queryGraphAtTime({ root: `memory:${a.id}`, asOf: "2026-06-01T00:00:00Z", depth: 2 }));
      expect(query.nodes.map(n => n.id)).toEqual([`memory:${b.id}`]);
      expect(query.nodes.map(n => n.id)).not.toContain(`memory:${a.id}`);
      expect(query.edges.map(e => e.id)).toEqual(["edge-cycle-1"]);
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G07b: diamond shortest-path + edge-ID tie-break is deterministic and insertion-order independent", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      // Part 1 (durable): two stores with opposite edge insertion order produce the
      // same accepted edge structure and repeat-query determinism. (Generated note
      // ids differ between stores, so raw citations are compared per store only.)
      const build = async (name: string, order: string[]) => {
        const dur = await openV04(dir, name);
        const r = value(await dur.addMemory({ content: "r" }, createMutationId()));
        const x = value(await dur.addMemory({ content: "x" }, createMutationId()));
        const y = value(await dur.addMemory({ content: "y" }, createMutationId()));
        const z = value(await dur.addMemory({ content: "z" }, createMutationId()));
        const edges: Record<string, [string, string]> = {
          "edge-d1": [`memory:${r.id}`, `memory:${x.id}`],
          "edge-d2": [`memory:${r.id}`, `memory:${y.id}`],
          "edge-d3": [`memory:${x.id}`, `memory:${z.id}`],
          "edge-d4": [`memory:${y.id}`, `memory:${z.id}`]
        };
        for (const id of order) {
          const [source, target] = edges[id]!;
          value(await dur.addGraphEdge(id, source, target, "supports", {}, createMutationId(), supportedBy(r.id)));
        }
        const input = { root: `memory:${r.id}`, asOf: "2026-06-01T00:00:00Z", depth: 2 };
        const query = normalized(value(dur.queryGraphAtTime(input)));
        const repeat = normalized(value(dur.queryGraphAtTime(input)));
        await dur.close();
        return { query, repeat, root: `memory:${r.id}` };
      };
      const first = await build("s1", ["edge-d1", "edge-d2", "edge-d3", "edge-d4"]);
      const second = await build("s2", ["edge-d4", "edge-d3", "edge-d2", "edge-d1"]);
      // Shortest-path + edge-ID tie-break: Z is reached via d1+d3, never d4.
      expect(first.query.edges.map((e: any) => e.id)).toEqual(["edge-d1", "edge-d2", "edge-d3"]);
      expect(second.query.edges.map((e: any) => e.id)).toEqual(["edge-d1", "edge-d2", "edge-d3"]);
      // Repeat query on the same generation: byte-identical result.
      expect(first.repeat).toEqual(first.query);
      expect(second.repeat).toEqual(second.query);

      // Part 2 (standalone Core, one note and explicit node/edge ids): rebuilding
      // the same graph in reverse insertion order cannot change ANY part of the
      // result, including citations and evidence digests.
      const core = new EtherMemoriesCore({ userId: "t3-query", schemaVersion: V04 });
      const hub = value(core.addMemory({ content: "hub" }));
      const nodes = { r: "node-r", x: "node-x", y: "node-y", z: "node-z" };
      const edges: Record<string, [string, string]> = {
        "edge-d1": [nodes.r, nodes.x], "edge-d2": [nodes.r, nodes.y],
        "edge-d3": [nodes.x, nodes.z], "edge-d4": [nodes.y, nodes.z]
      };
      const buildCore = (order: string[]) => {
        core.graph.clear();
        for (const id of Object.values(nodes)) value(core.graph.addNode({ id, type: "memory", data: {} }));
        for (const id of order) {
          const [source, target] = edges[id]!;
          value(core.graph.addEdgeWithId(id, source, target, "supports", {}));
          value(core.setGraphEdgeTemporal(id, supportedBy(hub.id)));
        }
        return normalized(value(core.queryGraphAtTime({ root: nodes.r, asOf: "2026-06-01T00:00:00Z", depth: 2 })));
      };
      const coreFirst = buildCore(["edge-d1", "edge-d2", "edge-d3", "edge-d4"]);
      const coreSecond = buildCore(["edge-d4", "edge-d3", "edge-d2", "edge-d1"]);
      expect(coreSecond).toEqual(coreFirst);
      expect(coreFirst.edges.map((e: any) => e.id)).toEqual(["edge-d1", "edge-d2", "edge-d3"]);
    } finally { cleanup(dir); }
  });

  it("G07c: direction filters (in/out/both) select candidates honestly", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const a = value(await dur.addMemory({ content: "a" }, createMutationId()));
      const b = value(await dur.addMemory({ content: "b" }, createMutationId()));
      const c = value(await dur.addMemory({ content: "c" }, createMutationId()));
      value(await dur.addGraphEdge("edge-out", `memory:${a.id}`, `memory:${b.id}`, "supports", {}, createMutationId(), supportedBy(a.id)));
      value(await dur.addGraphEdge("edge-in", `memory:${c.id}`, `memory:${a.id}`, "supports", {}, createMutationId(), supportedBy(a.id)));
      const root = `memory:${a.id}`;
      const asOf = "2026-06-01T00:00:00Z";
      expect(value(dur.queryGraphAtTime({ root, asOf, direction: "out" })).nodes.map(n => n.id)).toEqual([`memory:${b.id}`]);
      expect(value(dur.queryGraphAtTime({ root, asOf, direction: "in" })).nodes.map(n => n.id)).toEqual([`memory:${c.id}`]);
      expect(value(dur.queryGraphAtTime({ root, asOf, direction: "both" })).nodes.map(n => n.id))
        .toEqual([`memory:${b.id}`, `memory:${c.id}`].sort());
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G07d: relation allowlist filters candidates; empty allowlist matches nothing", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const a = value(await dur.addMemory({ content: "a" }, createMutationId()));
      const b = value(await dur.addMemory({ content: "b" }, createMutationId()));
      const c = value(await dur.addMemory({ content: "c" }, createMutationId()));
      value(await dur.addGraphEdge("edge-rel-1", `memory:${a.id}`, `memory:${b.id}`, "supports", {}, createMutationId(), supportedBy(a.id)));
      value(await dur.addGraphEdge("edge-rel-2", `memory:${a.id}`, `memory:${c.id}`, "mentions", {}, createMutationId(), supportedBy(a.id)));
      const root = `memory:${a.id}`;
      const asOf = "2026-06-01T00:00:00Z";
      expect(value(dur.queryGraphAtTime({ root, asOf, relations: ["supports"] })).edges.map(e => e.id)).toEqual(["edge-rel-1"]);
      expect(value(dur.queryGraphAtTime({ root, asOf, relations: ["mentions"] })).edges.map(e => e.id)).toEqual(["edge-rel-2"]);
      expect(value(dur.queryGraphAtTime({ root, asOf, relations: [] })).edges).toEqual([]);
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G07e: budgets truncate truthfully; invalid query inputs are typed INVALID_INPUT; absent root is NOT_FOUND", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const a = value(await dur.addMemory({ content: "a" }, createMutationId()));
      const targets = [];
      for (let i = 0; i < 4; i++) targets.push(value(await dur.addMemory({ content: `t${i}` }, createMutationId())));
      for (let i = 0; i < 4; i++) {
        value(await dur.addGraphEdge(`edge-budget-${i}`, `memory:${a.id}`, `memory:${targets[i]!.id}`, "supports", {}, createMutationId(), supportedBy(a.id)));
      }
      const root = `memory:${a.id}`;
      const asOf = "2026-06-01T00:00:00Z";
      // maxNodes excludes the root and reports truthful omission counts.
      const limited = value(dur.queryGraphAtTime({ root, asOf, maxNodes: 2 }));
      expect(limited.nodes).toHaveLength(2);
      expect(limited.truncation.nodesOmitted).toBe(2);
      expect(limited.truncation.candidatesExhausted).toBe(false);
      // maxEdges truncates deterministically after ordering.
      const edgeLimited = value(dur.queryGraphAtTime({ root, asOf, maxEdges: 1 }));
      expect(edgeLimited.edges).toHaveLength(1);
      expect(edgeLimited.truncation.edgesOmitted).toBe(3);
      // depth 0 returns no traversal.
      expect(value(dur.queryGraphAtTime({ root, asOf, depth: 0 })).nodes).toEqual([]);
      // Invalid inputs: typed INVALID_INPUT, never clamped or widened.
      const badInputs: unknown[] = [
        { root, asOf, depth: 3 }, { root, asOf, depth: 1.5 }, { root, asOf, depth: -1 },
        { root, asOf, maxNodes: 0 }, { root, asOf, maxNodes: 33 }, { root, asOf, maxNodes: 2.5 },
        { root, asOf, maxEdges: 0 }, { root, asOf, maxEdges: 65 },
        { root, asOf, direction: "sideways" }, { root, asOf: "2026-06-01" },
        { root, asOf, bogus: true }, { asOf }, { root: "", asOf }
      ];
      for (const input of badInputs) {
        const result = dur.queryGraphAtTime(input as never);
        expect(result.ok).toBe(false);
        if (!result.ok) expect(result.error.code).toBe("INVALID_INPUT");
      }
      const missing = dur.queryGraphAtTime({ root: "memory:absent", asOf });
      expect(missing.ok).toBe(false);
      if (!missing.ok) expect(missing.error.code).toBe("NOT_FOUND");
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G07f: the 256-candidate evaluation cap is enforced with truthful truncation (standalone Core, in-memory)", () => {
    const core = new EtherMemoriesCore({ userId: "t3-query", schemaVersion: V04 });
    const note = value(core.addMemory({ content: "hub" }));
    const root = `memory:${note.id}`;
    for (let i = 0; i < 300; i++) {
      value(core.graph.addNode({ id: `memory:leaf-${String(i).padStart(3, "0")}`, type: "memory", data: {} }));
      value(core.graph.addEdgeWithId(`edge-cap-${String(i).padStart(3, "0")}`, root, `memory:leaf-${String(i).padStart(3, "0")}`, "supports", {}));
      value(core.setGraphEdgeTemporal(`edge-cap-${String(i).padStart(3, "0")}`, supportedBy(note.id)));
    }
    const query = value(core.queryGraphAtTime({ root, asOf: "2026-06-01T00:00:00Z", depth: 1 }));
    expect(query.truncation.candidatesExhausted).toBe(true);
    expect(query.nodes).toHaveLength(8); // default maxNodes
    expect(query.truncation.nodesOmitted).toBe(256 - 8);
  });
});

describe("T3 CE-G08: determinism after reopen/rotation/reimport; detached read-only results; privacy", { timeout: 60_000 }, () => {
  it("G08a: same asOf + same canonical state give identical paths/citations after reopen, rotate and Core reimport", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-g08a", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId(), supportedBy(note.id)));
      const input = { root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" };
      const first = normalized(value(dur.queryGraphAtTime(input)));
      await dur.close();
      const reopened = await openV04(dir);
      expect(normalized(value(reopened.queryGraphAtTime(input)))).toEqual(first);
      value(await reopened.rotate());
      expect(normalized(value(reopened.queryGraphAtTime(input)))).toEqual(first);
      // Reimport into a standalone v0.4 Core: identical query result.
      const exported = value(reopened.exportData());
      const core = new EtherMemoriesCore({ userId: "t3-query", storagePath: join(dir, "core.json"), schemaVersion: V04 });
      expect(core.importData(normalized(exported)).ok).toBe(true);
      expect(normalized(value(core.queryGraphAtTime(input)))).toEqual(first);
      await reopened.close();
    } finally { cleanup(dir); }
  });

  it("G08b: returned results are detached; mutating them changes nothing on re-query", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-g08b", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId(), supportedBy(note.id)));
      const input = { root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" };
      const first = value(dur.queryGraphAtTime(input));
      // Mutate the returned objects.
      (first.nodes[0] as any).data = { tampered: true };
      (first.edges[0] as any).temporal.intervals[0].from = "1999-01-01T00:00:00.000Z";
      (first.citations as string[]).push("node:tampered");
      const second = value(dur.queryGraphAtTime(input));
      expect(second.nodes[0]!.data).not.toEqual({ tampered: true });
      expect(second.edges[0]!.temporal?.intervals[0]?.from).toBe("2026-01-01T00:00:00.000Z");
      expect(second.citations).not.toContain("node:tampered");
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G08c: default context, portable transport and text recall never leak temporal claims, digests or evidence refs", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "uniqueprivacyprobe" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const edge = value(await dur.addGraphEdge("edge-g08c-secret", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        createMutationId(), supportedBy(note.id)));
      const digest = edge.temporal?.intervals[0]?.evidence[0]?.digest ?? "";
      // Default MemoryContext (no opt-in exists for temporal graph claims in T3).
      const ctx = value(dur.buildMemoryContext({ purpose: "debug", query: { text: "uniqueprivacyprobe" } }));
      const ctxText = JSON.stringify(normalized(ctx));
      expect(ctxText).not.toContain("edge-g08c-secret");
      expect(ctxText).not.toContain("temporal");
      expect(ctxText).not.toContain(digest);
      expect(ctxText).not.toContain("graph-evidence");
      // Portable v1 transport of that context: unchanged contract, no leakage.
      const portableText = JSON.stringify(normalized(toPortableRecords(ctx)));
      expect(portableText).not.toContain("edge-g08c-secret");
      expect(portableText).not.toContain(digest);
      expect(portableText).not.toContain("temporal");
      // Ordinary text recall: temporal edges are excluded from recall traversal.
      const recall = value(dur.queryMemories("uniqueprivacyprobe"));
      const recallText = JSON.stringify(normalized(recall));
      expect(recallText).not.toContain("edge-g08c-secret");
      expect(recallText).not.toContain(digest);
      // Full internal state export DOES preserve the annotation (honest full fidelity).
      const exportedText = JSON.stringify(normalized(value(dur.exportData())));
      expect(exportedText).toContain("edge-g08c-secret");
      expect(exportedText).toContain(digest);
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G08d: queries are read-only — tip and canonical export are byte-identical before and after", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-g08d", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId(), supportedBy(note.id)));
      const tipBefore = normalized(value(dur.tip));
      const exportBefore = JSON.stringify(normalized(value(dur.exportData())));
      value(dur.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" }));
      value(dur.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2027-01-01T00:00:00Z" }));
      value(dur.buildGraphEvidenceRef({ kind: "note", sourceId: note.id, stance: "supports" }));
      expect(normalized(value(dur.tip))).toEqual(tipBefore);
      expect(JSON.stringify(normalized(value(dur.exportData())))).toBe(exportBefore);
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G08e: standalone Core achieves the same semantics; v0.3 Core fails closed; Core save/load preserves annotations", async () => {
    const dir = tmp();
    try {
      // v0.3 default Core: temporal semantics rejected, queries still work (all unknown).
      const legacy = new EtherMemoriesCore({ userId: "t3-query", storagePath: join(dir, "legacy.json") });
      const la = value(legacy.addMemory({ content: "a" }));
      const lb = value(legacy.addMemory({ content: "b" }));
      value(legacy.graph.addEdgeWithId("edge-legacy-core", `memory:${la.id}`, `memory:${lb.id}`, "mentions", {}));
      const rejected = legacy.setGraphEdgeTemporal("edge-legacy-core", supportedBy(la.id));
      expect(rejected.ok).toBe(false);
      if (!rejected.ok) expect(rejected.error.code).toBe("INVALID_INPUT");
      const legacyQuery = value(legacy.queryGraphAtTime({ root: `memory:${la.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(classificationOf(legacyQuery, "edge-legacy-core")).toBe("unknown");

      // Explicit v0.4 Core: full flow plus save/load round-trip.
      const storagePath = join(dir, "core-v04.json");
      const core = new EtherMemoriesCore({ userId: "t3-query", storagePath, schemaVersion: V04 });
      const note = value(core.addMemory({ content: "evidence" }));
      const diary = value(core.addDiaryEntry({ content: "entry" }));
      value(core.graph.addEdgeWithId("edge-core", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}));
      const annotated = value(core.setGraphEdgeTemporal("edge-core", supportedBy(note.id)));
      expect(annotated.temporal?.intervals[0]?.from).toBe("2026-01-01T00:00:00.000Z");
      const before = normalized(value(core.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" })));
      expect(before.edges.map((e: { id: string }) => e.id)).toContain("edge-core");
      value(await core.save());
      const reloaded = new EtherMemoriesCore({ userId: "t3-query", storagePath, schemaVersion: V04 });
      value(await reloaded.load());
      const after = normalized(value(reloaded.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" })));
      expect(after).toEqual(before);
    } finally { cleanup(dir); }
  });
});

describe("T3 CE-G10 + XP-05: atomicity, capacity and replay-time fail-closed gates", { timeout: 60_000 }, () => {
  it("G10a: aggregate evidence capacity (32/edge, 8/interval) is enforced atomically with no partial state", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      // Durable part: an over-capacity annotation is rejected before commit and
      // leaves no partial state (tip and canonical export unchanged). Nine
      // intervals need no evidence sources, keeping this check cheap.
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-g10a", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId()));
      const tipBefore = normalized(value(dur.tip));
      const exportBefore = JSON.stringify(normalized(value(dur.exportData())));
      const nineIntervals = await dur.setGraphEdgeTemporal("edge-g10a", { intervals: Array.from({ length: 9 }, (_, i) => ({
        from: `2026-0${i + 1}-01T00:00:00Z`, to: `2026-0${i + 1}-15T00:00:00Z`, evidence: []
      })) }, createMutationId());
      expect(nineIntervals.ok).toBe(false);
      if (!nineIntervals.ok) expect(nineIntervals.error.code).toBe("INVALID_INPUT");
      expect(normalized(value(dur.tip))).toEqual(tipBefore);
      expect(JSON.stringify(normalized(value(dur.exportData())))).toBe(exportBefore);
      await dur.close();

      // Capacity boundaries over the SAME shared normalization policy, exercised
      // in-memory on the standalone Core (identical code path, no WAL replay cost).
      const core = new EtherMemoriesCore({ userId: "t3-query", schemaVersion: V04 });
      const notes: { id: string }[] = [];
      for (let i = 0; i < 40; i++) notes.push(value(core.addMemory({ content: `n${i}` })));
      value(core.graph.addNode({ id: "node-a", type: "memory", data: {} }));
      value(core.graph.addNode({ id: "node-b", type: "memory", data: {} }));
      value(core.graph.addEdgeWithId("edge-cap", "node-a", "node-b", "supports", {}));
      const refs = (count: number) => notes.slice(0, count).map(n => ({ kind: "note" as const, sourceId: n.id, stance: "supports" as const }));
      // 9 evidence refs in ONE interval (> 8) rejected.
      const tooManyInInterval = core.setGraphEdgeTemporal("edge-cap",
        { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: refs(9) }] });
      expect(tooManyInInterval.ok).toBe(false);
      // 5 intervals x 7 refs = 35 aggregate (> 32) rejected.
      const tooManyAggregate = core.setGraphEdgeTemporal("edge-cap", { intervals: Array.from({ length: 5 }, (_, i) => ({
        from: `2026-0${i + 1}-01T00:00:00Z`, to: `2026-0${i + 1}-15T00:00:00Z`, evidence: refs(7)
      })) });
      expect(tooManyAggregate.ok).toBe(false);
      // Exactly at capacity: 4 intervals x 8 refs = 32 aggregate accepted.
      const atCapacity = core.setGraphEdgeTemporal("edge-cap", { intervals: Array.from({ length: 4 }, (_, i) => ({
        from: `2026-0${i + 1}-01T00:00:00Z`, to: `2026-0${i + 1}-15T00:00:00Z`, evidence: refs(8)
      })) });
      expect(atCapacity.ok).toBe(true);
      if (atCapacity.ok) expect(atCapacity.value.temporal?.intervals).toHaveLength(4);
      // The rejected attempts left the edge untouched until the accepted one.
      const stored = core.graph.getAllEdges().find(e => e.id === "edge-cap")!;
      expect(stored.temporal?.intervals).toHaveLength(4);
    } finally { cleanup(dir); }
  });

  it("G10b: replay-time reduction fails closed on v0.3 temporal, digest mismatch, absent sources, self-reference and malformed annotations", () => {
    const noteId = "note-replay-1";
    const digest = value(computeEvidenceDigest("note", { id: noteId, content: "abc", status: "active" }));
    const makeState = (schemaVersion: string) => ({
      schemaVersion,
      identity: { userId: "t3-query" },
      memoryNotes: [{ id: noteId, content: "abc", status: "active" }],
      diary: [],
      graph: {
        nodes: [{ id: "memory:x", type: "memory", data: {} }, { id: "memory:y", type: "memory", data: {} }],
        edges: [] as Record<string, unknown>[]
      }
    });
    const temporal = (overrides: Record<string, unknown> = {}) => ({
      intervals: [{ from: "2026-01-01T00:00:00.000Z", to: null,
        evidence: [{ kind: "note", sourceId: noteId, digest, stance: "supports" }], ...overrides }]
    });
    const payload = (t: unknown) => ({
      id: "edge-replay-1", source: "memory:x", target: "memory:y", relationship: "supports", data: {}, temporal: t
    });
    // Valid annotation verifies against its preceding state and is stored.
    const okResult = reduceProduction(makeState(V04) as never, "ether.graph-edge.put", payload(temporal()) as never);
    expect(okResult.ok).toBe(true);
    if (okResult.ok) {
      const edges = (okResult.value as any).graph.edges;
      expect(edges[0].temporal.intervals[0].evidence[0].digest).toBe(digest);
    }
    // v0.3 store can never carry temporal annotations.
    const v03 = reduceProduction(makeState(STORE_SCHEMA_VERSION) as never, "ether.graph-edge.put", payload(temporal()) as never);
    expect(v03.ok).toBe(false);
    if (!v03.ok) expect(v03.error.code).toBe("PERSISTENCE_CORRUPTION");
    // Digest mismatch against the preceding state fails closed.
    const mismatched = reduceProduction(makeState(V04) as never, "ether.graph-edge.put",
      payload(temporal({ evidence: [{ kind: "note", sourceId: noteId, digest: "0".repeat(64), stance: "supports" }] })) as never);
    expect(mismatched.ok).toBe(false);
    if (!mismatched.ok) expect(mismatched.error.code).toBe("PERSISTENCE_CORRUPTION");
    // Absent evidence source in the preceding state fails closed.
    const absent = reduceProduction(makeState(V04) as never, "ether.graph-edge.put",
      payload(temporal({ evidence: [{ kind: "note", sourceId: "note-absent", digest, stance: "supports" }] })) as never);
    expect(absent.ok).toBe(false);
    if (!absent.ok) expect(absent.error.code).toBe("PERSISTENCE_CORRUPTION");
    // Self-reference fails closed.
    const selfRef = reduceProduction(makeState(V04) as never, "ether.graph-edge.put",
      payload(temporal({ evidence: [{ kind: "graph_edge", sourceId: "edge-replay-1", digest, stance: "supports" }] })) as never);
    expect(selfRef.ok).toBe(false);
    if (!selfRef.ok) expect(selfRef.error.code).toBe("PERSISTENCE_CORRUPTION");
    // Structurally malformed annotation (overlapping intervals) is INVALID_INPUT.
    const malformed = reduceProduction(makeState(V04) as never, "ether.graph-edge.put", payload({
      intervals: [
        { from: "2026-01-01T00:00:00.000Z", to: "2026-06-01T00:00:00.000Z", evidence: [] },
        { from: "2026-03-01T00:00:00.000Z", to: null, evidence: [] }
      ]
    }) as never);
    expect(malformed.ok).toBe(false);
    if (!malformed.ok) expect(malformed.error.code).toBe("INVALID_INPUT");
    // Non-canonical instant form in a stored annotation is rejected.
    const nonCanonical = reduceProduction(makeState(V04) as never, "ether.graph-edge.put",
      payload({ intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [] }] }) as never);
    expect(nonCanonical.ok).toBe(false);
    if (!nonCanonical.ok) expect(nonCanonical.error.code).toBe("INVALID_INPUT");
  });

  it("G10c: lost-ACK reconciliation — commit, close, reopen, retry with the same identity returns the original effect exactly once", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      // Creation and annotation are two documented commits when done separately.
      value(await dur.addGraphEdge("edge-g10c", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId()));
      const mutationId = createMutationId();
      const committed = value(await dur.setGraphEdgeTemporal("edge-g10c", supportedBy(note.id), mutationId));
      await dur.close();
      const reopened = await openV04(dir);
      // Retry after reopen (the lost-ACK reconciliation path): original result, no duplicate effect.
      const retried = value(await reopened.setGraphEdgeTemporal("edge-g10c", supportedBy(note.id), mutationId));
      expect(normalized(retried)).toEqual(normalized(committed));
      const edges = normalized(value(reopened.exportData())).graph.edges.filter((e: any) => e.id === "edge-g10c");
      expect(edges).toHaveLength(1);
      await reopened.close();
    } finally { cleanup(dir); }
  });
});

describe("T3 XP-01: cross-platform persistence with spaces and Unicode in paths (Windows-local; Linux CI_PENDING)", { timeout: 60_000 }, () => {
  it("XP-01: temporal graph round-trip and receipt retry in a path containing spaces and Unicode", { timeout: 60_000 }, async () => {
    const dir = mkdtempSync(join(tmpdir(), "em t3 grüße ünïcode "));
    try {
      const storeDir = join(dir, "store with spaces");
      const open = () => openDurableEtherMemories({
        userId: "t3-xp", directory: storeDir, schemaVersion: V04, durabilityGuarantee: DG
      });
      const dur = value(await open());
      const note = value(await dur.addMemory({ content: "unicode evidence ✓" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const mutationId = createMutationId();
      const edge = value(await dur.addGraphEdge("edge-xp1", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, mutationId, supportedBy(note.id)));
      const input = { root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" };
      const first = normalized(value(dur.queryGraphAtTime(input)));
      await dur.close();
      const reopened = value(await open());
      // Reopen: canonical result comparison.
      expect(normalized(value(reopened.queryGraphAtTime(input)))).toEqual(first);
      // Receipt retry in the same Unicode path.
      const retried = value(await reopened.addGraphEdge("edge-xp1", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, mutationId, supportedBy(note.id)));
      expect(normalized(retried)).toEqual(normalized(edge));
      await reopened.close();
      // Checked cleanup.
      rmSync(dir, { recursive: true, force: true });
      expect(() => readdirSync(dir)).toThrow();
    } finally { cleanup(dir); }
  });
});
