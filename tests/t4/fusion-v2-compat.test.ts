// tests/t4/fusion-v2-compat.test.ts — T4 CE-F01 (golden v1 no-new-options
// behavior unchanged) and CE-F10 (concurrent allowed/denied host contexts,
// no cross-request bleed, no implicit host call from v2).
//
// F01 expectations are independently reasoned from the frozen v1 source
// (MemoryRetriever/MemoryContext at the T3 base SHA; MemoryRetriever,
// LexicalIndex and Tokenizer are byte-identical to the v0.8.0 release) and
// verified against the running v1 implementation. The regression reference is
// v1 behavior at the immutable T3 SHA 24b3be9, per dossier §5-F01.
import { describe, it, expect, vi } from "vitest";
import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  EtherMemoriesCore, STORE_SCHEMA_VERSION_V04, DEFAULT_BUDGET, MEMORY_CONTEXT_SCHEMA_VERSION,
  RETRIEVAL_CLASS_WEIGHTS, summarizeWithHost
} from "../../src/index.js";
import type { Result } from "../../src/index.js";

const V04 = STORE_SCHEMA_VERSION_V04;
const AS_OF = "2026-06-01T00:00:00Z";
const USER = "t4-compat";

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}
const normalized = (v: unknown) => JSON.parse(JSON.stringify(v));

const craftedNote = (id: string, content: string, extra: Record<string, unknown> = {}) => ({
  id, content, tags: [] as string[], source: "user",
  provenance: { kind: "user_explicit" }, importance: 0.5, confidence: 0.75,
  pinned: false, status: "active",
  createdAt: "2026-02-01T00:00:00.000Z", updatedAt: "2026-02-01T00:00:00.000Z",
  metadata: {} as Record<string, unknown>, ...extra
});
const craftedDiary = (id: string, content: string, extra: Record<string, unknown> = {}) => ({
  id, content, tags: [] as string[], metadata: {} as Record<string, unknown>,
  createdAt: "2026-02-01T00:00:00.000Z", updatedAt: "2026-02-01T00:00:00.000Z", ...extra
});

function coreV3(input: { notes?: unknown[]; diary?: unknown[]; graph?: unknown }, storagePath?: string): EtherMemoriesCore {
  const core = new EtherMemoriesCore({ userId: USER, ...(storagePath ? { storagePath } : {}) });
  const imported = core.importData({
    schemaVersion: "ether.memory_store.v0.3",
    identity: { userId: USER, createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z", preferences: {} },
    memoryNotes: input.notes ?? [],
    diary: input.diary ?? [],
    graph: input.graph ?? { nodes: [], edges: [] }
  });
  if (!imported.ok) throw new Error(`v0.3 import failed: ${imported.error.code} ${imported.error.message}`);
  return core;
}

describe("T4 CE-F01: golden v1 no-new-options behavior is unchanged", () => {
  it("F01a: v1 constants and queryMemories scores/order match the frozen v1 formulas", () => {
    expect(MEMORY_CONTEXT_SCHEMA_VERSION).toBe("ether.memory_context.v1");
    expect(DEFAULT_BUDGET).toEqual({ maxNotes: 12, maxDiary: 4, maxNodes: 24, maxEdges: 32, maxChars: 12000 });
    expect(RETRIEVAL_CLASS_WEIGHTS).toEqual({
      explicit_id: 1, exact_phrase: 0.9, full_token_match: 0.7,
      partial_token_match: 0.5, tag_metadata_match: 0.3, graph_only: 0.2
    });
    const core = coreV3({
      notes: [
        craftedNote("n1", "alpha beta gamma", { updatedAt: "2026-02-01T00:00:00.000Z" }),
        craftedNote("n2", "alpha delta", { updatedAt: "2026-03-01T00:00:00.000Z" })
      ]
    });
    // v1 formula: exact_phrase 0.9 + hits*0.02 + importance*0.05 + confidence*0.025
    // = 0.9 + 0.02 + 0.025 + 0.01875 = 0.96375 for both; tie breaks by updatedAt desc.
    const matches = value(core.queryMemoriesDetailed("alpha"));
    expect(matches.map(m => m.memory.id)).toEqual(["n2", "n1"]);
    for (const match of matches) {
      expect(match.matchClass).toBe("exact_phrase");
      expect(match.score).toBeCloseTo(0.96375, 10);
    }
  });

  it("F01b: v1 buildMemoryContext keeps its schema, caps, shape and ranking", () => {
    const core = coreV3({
      notes: [
        craftedNote("n1", "alpha beta gamma", { updatedAt: "2026-02-01T00:00:00.000Z" }),
        craftedNote("n2", "alpha delta", { updatedAt: "2026-03-01T00:00:00.000Z" })
      ],
      diary: [craftedDiary("d1", "alpha entry")]
    });
    const ctx = value(core.buildMemoryContext({ purpose: "debug", query: { text: "alpha" } }));
    expect(ctx.schemaVersion).toBe("ether.memory_context.v1");
    expect(ctx.notes.map(n => n.note.id)).toEqual(["n2", "n1"]);
    expect(ctx.diary.map(d => d.entry.id)).toEqual(["d1"]);
    expect(ctx.query.budget).toEqual(DEFAULT_BUDGET);
    expect(ctx.truncation).toEqual({
      notesOmitted: 0, diaryOmitted: 0, nodesOmitted: 0, edgesOmitted: 0, charsOmitted: 0, hitBudget: false
    });
    expect(ctx.citations.map(c => c.ref)).toContain("note:n2");
    // The v1 context gains no v2 fields.
    expect((ctx as unknown as Record<string, unknown>).items).toBeUndefined();
    expect((ctx as unknown as Record<string, unknown>).evidenceRefs).toBeUndefined();
    // producedAt is the only volatile field; everything else is deterministic.
    const again = value(core.buildMemoryContext({ purpose: "debug", query: { text: "alpha" } }));
    const strip = (c: typeof ctx) => { const copy = normalized(c) as Record<string, unknown>; delete copy.producedAt; return copy; };
    expect(strip(again)).toEqual(strip(ctx));
  });

  it("F01c: v1 diary search order and v1 graph query goldens are unchanged", () => {
    const core = coreV3({
      diary: [
        craftedDiary("d1", "alpha entry", { updatedAt: "2026-02-01T00:00:00.000Z" }),
        craftedDiary("d2", "alpha entry", { updatedAt: "2026-03-01T00:00:00.000Z" })
      ]
    });
    // v1 searchDiaryDetailed: updatedAt desc, then id code-unit asc.
    const diaryHits = core.retriever.searchDiaryDetailed("alpha", 20);
    expect(diaryHits.map(h => h.entry.id)).toEqual(["d2", "d1"]);
    expect(diaryHits[0]!.matchedBy).toEqual(["exact_phrase", "token"]);

    // v1 temporal graph query golden on a live v0.4 core (untruncated diamond).
    const live = new EtherMemoriesCore({ userId: USER, schemaVersion: V04 });
    const hub = value(live.addMemory({ content: "golden hub" }));
    for (const id of ["node-r", "node-x", "node-y", "node-z"]) {
      value(live.graph.addNode({ id, type: "memory", data: {} }));
    }
    const edges: [string, string, string][] = [
      ["edge-d1", "node-r", "node-x"], ["edge-d2", "node-r", "node-y"],
      ["edge-d3", "node-x", "node-z"], ["edge-d4", "node-y", "node-z"]
    ];
    for (const [id, source, target] of edges) {
      value(live.graph.addEdgeWithId(id, source, target, "supports", {}));
      value(live.setGraphEdgeTemporal(id, {
        intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: hub.id, stance: "supports" }] }]
      }));
    }
    const query = value(live.queryGraphAtTime({ root: "node-r", asOf: AS_OF, depth: 2 }));
    expect(query.edges.map(e => e.id)).toEqual(["edge-d1", "edge-d2", "edge-d3"]);
    expect(query.nodes.map(n => n.id)).toEqual(["node-x", "node-y", "node-z"]);
    expect(query.truncation).toEqual({ nodesOmitted: 0, edgesOmitted: 0, candidatesExhausted: false });
    // v1 typed errors unchanged.
    const bad = live.queryGraphAtTime({ root: "node-r", asOf: AS_OF, depth: 3 } as never);
    expect(bad.ok).toBe(false);
    if (!bad.ok) expect(bad.error.code).toBe("INVALID_INPUT");
  });

  it("F01d: v0.3 read/write control — legacy save/load round-trip is byte-stable", async () => {
    const dir = mkdtempSync(join(tmpdir(), "em-t4-f01-"));
    try {
      const storagePath = join(dir, "legacy.json");
      const core = coreV3({ notes: [craftedNote("n1", "legacy round trip")] }, storagePath);
      const before = JSON.stringify(normalized(core.exportData()));
      expect((await core.save()).ok).toBe(true);
      const reloaded = new EtherMemoriesCore({ userId: USER, storagePath });
      expect((await reloaded.load()).ok).toBe(true);
      expect(JSON.stringify(normalized(reloaded.exportData()))).toBe(before);
      // v1 context over the reloaded store is identical (producedAt normalized).
      const strip = (c: unknown) => { const copy = normalized(c) as Record<string, unknown>; delete copy.producedAt; return copy; };
      expect(strip(value(reloaded.buildMemoryContext({ purpose: "debug", query: { text: "legacy" } }))))
        .toEqual(strip(value(core.buildMemoryContext({ purpose: "debug", query: { text: "legacy" } }))));
    } finally {
      rmSync(dir, { recursive: true, force: true });
    }
  });
});

describe("T4 CE-F10: concurrent allowed/denied contexts never mix; v2 never calls the host", () => {
  it("F10a: concurrent canary queries stay isolated and the spy host sees only explicitly authorized text", async () => {
    const coreA = coreV3({ notes: [craftedNote("a-canary", "canary alpha private content")] });
    const coreB = coreV3({ notes: [craftedNote("b-canary", "canary beta private content")] });
    const spy = vi.fn(async ({ text }: { text: string; maxChars: number }) => text.slice(0, 5));
    const capabilities = { summarize: spy };

    // Interleave v2 queries with overlapping host promises.
    const [resultA, resultB, deniedHost, allowedHost] = await Promise.all([
      Promise.resolve().then(() => coreA.buildMemoryContextV2({ asOf: AS_OF, text: "canary" })),
      Promise.resolve().then(() => coreB.buildMemoryContextV2({ asOf: AS_OF, text: "canary" })),
      summarizeWithHost({ text: "canary beta private content", maxChars: 5, allowHostDisclosure: false }, capabilities),
      summarizeWithHost({ text: "canary alpha private content", maxChars: 5, allowHostDisclosure: true }, capabilities)
    ]);
    const a = value(resultA);
    const b = value(resultB);
    // Query isolation: A's identifiers and content never appear in B, and vice versa.
    expect(a.items.map(i => i.id)).toEqual(["a-canary"]);
    expect(b.items.map(i => i.id)).toEqual(["b-canary"]);
    expect(JSON.stringify(a)).not.toContain("b-canary");
    expect(JSON.stringify(a)).not.toContain("beta private");
    expect(JSON.stringify(b)).not.toContain("a-canary");
    expect(JSON.stringify(b)).not.toContain("alpha private");
    // The v2 queries themselves never invoked the host: exactly ONE spy call,
    // from the explicitly authorized host promise with exactly the selected text.
    expect(spy).toHaveBeenCalledTimes(1);
    expect(spy).toHaveBeenCalledWith({ text: "canary alpha private content", maxChars: 5 });
    // Denied host context: zero calls, local fallback only.
    expect(value(deniedHost)).toEqual({ text: "canar", source: "local" });
    expect(value(allowedHost).source).toBe("host");
  });

  it("F10b: v2 output carries no digests, raw diagnostics, identity or query echo", () => {
    const live = new EtherMemoriesCore({ userId: USER, schemaVersion: V04 });
    const hub = value(live.addMemory({ content: "hygiene hub" }));
    const a = value(live.addMemory({ content: "hygiene alpha content" }));
    const b = value(live.addMemory({ content: "hygiene beta content" }));
    value(live.graph.addEdgeWithId("edge-hygiene", `memory:${a.id}`, `memory:${b.id}`, "supports", {}));
    value(live.setGraphEdgeTemporal("edge-hygiene", {
      intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: hub.id, stance: "supports" }] }]
    }));
    const asOf = new Date(Date.now() + 1000).toISOString();
    const result = value(live.buildMemoryContextV2({
      asOf, noteIds: [a.id], graph: { enabled: true, depth: 1 }
    }));
    const text = JSON.stringify(result);
    expect(text).not.toMatch(/[a-f0-9]{64}/); // no digests
    expect(text).not.toContain("missing_source");
    expect(text).not.toContain("digest_mismatch"); // no raw T3 reason strings
    expect(text).not.toContain(USER); // no identity/profile
    expect((result as unknown as Record<string, unknown>).query).toBeUndefined(); // no query echo
    expect((result as unknown as Record<string, unknown>).identity).toBeUndefined();
    expect((result as unknown as Record<string, unknown>).userId).toBeUndefined();
    // Graph descriptors are restricted: no labels or data anywhere.
    expect(text).not.toContain("hygiene hub"); // hub label/content never copied into graph nodes
  });
});
