// tests/t4/fusion-v2-altpath.test.ts — T5 P0 (owner-authorized, T5 dossier §3):
// discriminating alternate-path reproduction for the T4 fusion graph traversal.
//
// Finding (independent source review at the T4 SHA): contextFusionV2 invoked
// traverseGraphPaths over ALL graph nodes/edges and checked node eligibility
// only AFTER shortest-path selection. A supported path through an ineligible
// ("hidden") intermediate could win a deterministic edge-ID tie over an equally
// short entirely-eligible path; the hidden result was then post-filtered and
// the valid alternative was lost with it.
//
// Expected results below are reasoned from the T4 policy "eligibility precedes
// ranking, expansion and disclosure" (T4 dossier §4.3), not from the
// implementation. Pre-repair this file is RED on the discriminating
// assertions; the authorized repair prefilters ineligible nodes BEFORE
// expansion through an internal optional predicate on GraphQueryState
// (T3 public behavior unchanged; the post-check stays as a defensive net).
import { describe, it, expect } from "vitest";
import { EtherMemoriesCore, STORE_SCHEMA_VERSION_V04 } from "../../src/index.js";
import type { Result, MemoryContextV2 } from "../../src/index.js";
import { computeRevisionId } from "../../src/persistence/productionOperations.js";

const V04 = STORE_SCHEMA_VERSION_V04;
const AS_OF = "2026-06-01T00:00:00Z";
const USER = "t4-altpath";

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}

const craftedNote = (id: string, content: string, extra: Record<string, unknown> = {}) => ({
  id, content, tags: [] as string[], source: "user",
  provenance: { kind: "user_explicit" }, importance: 0.5, confidence: 0.75,
  pinned: false, status: "active",
  createdAt: "2026-02-01T00:00:00.000Z", updatedAt: "2026-02-01T00:00:00.000Z",
  metadata: {} as Record<string, unknown>, ...extra
});

/** Proper v0.4 note: one real content-addressed revision on a created lineage. */
function v04Note(id: string, content: string, extra: Record<string, unknown> = {}) {
  const createdAt = "2026-02-01T00:00:00.000Z";
  const lineageOrigin = { kind: "created" };
  const revisionId = value(computeRevisionId(id, lineageOrigin, content));
  return {
    ...craftedNote(id, content, { createdAt, updatedAt: createdAt, ...extra }),
    revisions: [{ revisionId, parent: lineageOrigin, content, createdAt }],
    lineageOrigin
  };
}

// ---- Alternate-path fixture: origin -> veiled -> leaf AND origin -> bridge -> leaf.
// Equal depth (2); the hidden route's edge IDs (edge-a*) win the deterministic
// code-unit tie-break over the eligible route (edge-b*). Every edge's temporal
// support evidence resolves to the separately ELIGIBLE hub note, so resolver
// gating alone cannot prevent hidden-endpoint traversal (dossier precondition).
// Note ids deliberately avoid every serialized result key ("target", "seeds", ...).
type Order = "forward" | "reverse";
function buildAlternatePath(hidden: Record<string, unknown>, order: Order = "forward", withTags = false) {
  const core = new EtherMemoriesCore({ userId: USER, schemaVersion: V04 });
  const tag = (t: string) => (withTags ? { tags: [t] } : {});
  const notes = [
    v04Note("hub", "altpath evidence hub", tag("visible")),
    v04Note("origin", "altpath origin alpha", tag("visible")),
    v04Note("veiled", "altpath veiled gamma", { ...tag("concealed"), ...hidden }),
    v04Note("bridge", "altpath bridge beta", tag("visible")),
    v04Note("leaf", "altpath leaf delta", tag("visible"))
  ];
  const orderedNotes = order === "forward" ? notes : [...notes].reverse();
  const imported = core.importData({
    schemaVersion: V04,
    identity: { userId: USER, createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z", preferences: {} },
    memoryNotes: orderedNotes,
    diary: [],
    graph: { nodes: [], edges: [] }
  });
  if (!imported.ok) throw new Error(`v0.4 import failed: ${imported.error.code} ${imported.error.message}`);
  for (const id of ["origin", "veiled", "bridge", "leaf"]) {
    value(core.graph.ensureNode({ id: `memory:${id}`, type: "memory", label: id, data: {} }));
  }
  const supportedByHub = {
    intervals: [{
      from: "2026-01-01T00:00:00Z", to: null,
      evidence: [{ kind: "note" as const, sourceId: "hub", stance: "supports" as const }]
    }]
  };
  const edges: [string, string, string][] = [
    ["edge-a1", "memory:origin", "memory:veiled"],
    ["edge-a2", "memory:veiled", "memory:leaf"],
    ["edge-b1", "memory:origin", "memory:bridge"],
    ["edge-b2", "memory:bridge", "memory:leaf"]
  ];
  const orderedEdges = order === "forward" ? edges : [...edges].reverse();
  for (const [id, source, target] of orderedEdges) {
    value(core.graph.addEdgeWithId(id, source, target, "supports", {}));
    value(core.setGraphEdgeTemporal(id, supportedByHub as never));
  }
  return core;
}

const itemIds = (r: MemoryContextV2) => r.items.map(i => `${i.kind}:${i.id}`);
const expectValidCitations = (r: MemoryContextV2) => {
  const itemCites = new Set(r.items.map(i => i.cite));
  const nodeCites = new Set(r.graph.nodes.map(n => `node:${n.id}`));
  const edgeCites = new Set(r.graph.edges.map(e => `edge:${e.id}`));
  const evidenceCites = new Set(r.evidenceRefs.map(e => e.cite));
  for (const cite of r.citations) {
    const known = itemCites.has(cite) || nodeCites.has(cite) || edgeCites.has(cite) || evidenceCites.has(cite);
    expect(known, `dangling citation ${cite}`).toBe(true);
  }
  for (const item of r.items) {
    expect(r.citations).toContain(item.cite);
    for (const link of item.links) expect(itemCites.has(link.target)).toBe(true);
  }
};

const query = (extra: Record<string, unknown> = {}) => ({
  asOf: AS_OF, noteIds: ["origin"], graph: { enabled: true, depth: 2 }, ...extra
});

describe("T5 P0: alternate-path eligibility must precede expansion (T4 repair)", () => {
  it("P0a: the eligible alternate route is retained when the hidden route wins the edge-ID tie (archived middle)", () => {
    const core = buildAlternatePath({ status: "archived" });
    const result = value(core.buildMemoryContextV2(query()));
    // The eligible route origin->bridge->leaf is retained; the hidden route is absent.
    expect(itemIds(result)).toEqual(["note:origin", "note:bridge", "note:leaf"]);
    expect(result.items.map(i => i.retrievalClass)).toEqual(["explicit_id", "graph_only", "graph_only"]);
    expect(result.graph.nodes.map(n => n.id).sort()).toEqual(["memory:bridge", "memory:leaf", "memory:origin"]);
    expect(result.graph.edges.map(e => e.id).sort()).toEqual(["edge-b1", "edge-b2"]);
    // No hidden identity, hidden edge or raw digest anywhere in the projection.
    const serialized = JSON.stringify(result);
    expect(serialized).not.toContain("veiled");
    expect(serialized).not.toContain("edge-a");
    expect(serialized).not.toMatch(/[a-f0-9]{64}/);
    // Exclusion is counted honestly at the pre-expansion gate; the defensive
    // post-check never fires; candidate accounting stays exact.
    expect(result.trace.graph.excludedNodesIneligible).toBe(1);
    expect(result.trace.graph.excludedPathsIneligible).toBe(0);
    expect(result.trace.graph.candidatesEvaluated).toBe(4);
    expectValidCitations(result);
  });

  it("P0b: same retention when the hidden middle is expired at asOf", () => {
    const core = buildAlternatePath({ expiresAt: "2026-03-01T00:00:00.000Z" });
    const result = value(core.buildMemoryContextV2(query()));
    expect(itemIds(result)).toEqual(["note:origin", "note:bridge", "note:leaf"]);
    expect(result.graph.edges.map(e => e.id).sort()).toEqual(["edge-b1", "edge-b2"]);
    expect(JSON.stringify(result)).not.toContain("veiled");
    expect(result.trace.graph.excludedNodesIneligible).toBe(1);
    expectValidCitations(result);
  });

  it("P0c: same retention when the hidden middle is excluded by an explicit tag filter", () => {
    const core = buildAlternatePath({}, "forward", true);
    const result = value(core.buildMemoryContextV2(query({ filters: { tags: ["visible"] } })));
    expect(itemIds(result)).toEqual(["note:origin", "note:bridge", "note:leaf"]);
    expect(result.graph.edges.map(e => e.id).sort()).toEqual(["edge-b1", "edge-b2"]);
    expect(JSON.stringify(result)).not.toContain("veiled");
    expect(result.trace.graph.excludedNodesIneligible).toBe(1);
    expectValidCitations(result);
  });

  it("P0d: identical normalized output across note and edge insertion order", () => {
    const forward = value(buildAlternatePath({ status: "archived" }, "forward").buildMemoryContextV2(query()));
    const reverse = value(buildAlternatePath({ status: "archived" }, "reverse").buildMemoryContextV2(query()));
    expect(JSON.parse(JSON.stringify(reverse))).toEqual(JSON.parse(JSON.stringify(forward)));
  });

  it("P0e: depth and path-closed budget caps behave normally with the pre-expansion gate", () => {
    const core = buildAlternatePath({ status: "archived" });
    // Depth 1: the leaf (depth 2) is unreachable; only the bridge is recalled.
    const shallow = value(core.buildMemoryContextV2(query({ graph: { enabled: true, depth: 1 } })));
    expect(itemIds(shallow)).toEqual(["note:origin", "note:bridge"]);
    expect(shallow.graph.edges.map(e => e.id)).toEqual(["edge-b1"]);
    expect(shallow.trace.graph.excludedNodesIneligible).toBe(1);
    expect(shallow.trace.graph.candidatesEvaluated).toBe(2);
    // Tight node budget (v2 counts roots): origin+bridge fit; the leaf path omits whole.
    const capped = value(core.buildMemoryContextV2(query({ budget: { maxNodes: 2 } })));
    expect(itemIds(capped)).toEqual(["note:origin", "note:bridge"]);
    expect(capped.graph.edges.map(e => e.id)).toEqual(["edge-b1"]);
    expect(capped.trace.graph.omittedPathsBudgetLimited).toBe(1);
    expect(capped.truncation.nodesOmitted).toBe(1);
    expect(capped.truncation.edgesOmitted).toBe(1);
    expect(JSON.stringify(capped)).not.toContain("leaf");
    expectValidCitations(capped);
  });
});
