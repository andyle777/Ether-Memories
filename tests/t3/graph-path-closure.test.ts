// tests/t3/graph-path-closure.test.ts — T4 P0 prerequisite (dossier §3):
// focused behavioral reproduction of the T3 graphQuery budget-truncation
// path-closure defect, then the path-closed selection repair proof.
//
// Defect (static inspection at T3 SHA 24b3be9, confirmed RED here): the query
// sorted all accepted node IDs and sliced nodes and edges INDEPENDENTLY, so a
// lexicographically-early leaf could survive trimming while its only
// intermediate node (and thus its supporting path) was omitted, and an edge
// cap could omit a required supporting edge while leaving its node citation.
//
// Repair contract (owner-authorized, dossier §3): admit COMPLETE paths in
// deterministic shortest-depth then edge-ID sequence then destination-ID
// order; atomically reserve all required missing nodes/edges before admitting
// a path; reuse shared prefixes; never emit orphan nodes or dangling
// citations; count omitted nodes/edges over the actually evaluated supported
// path set. Existing caps (256 candidates, depth 2, output caps) retained.
import { describe, it, expect } from "vitest";
import { EtherMemoriesCore, STORE_SCHEMA_VERSION_V04 } from "../../src/index.js";
import type { Result, GraphAtTimeResult } from "../../src/index.js";

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}

const AS_OF = "2026-06-01T00:00:00Z";
const V04 = STORE_SCHEMA_VERSION_V04;

const supportedBy = (noteId: string) => ({
  intervals: [{
    from: "2026-01-01T00:00:00Z", to: null,
    evidence: [{ kind: "note" as const, sourceId: noteId, stance: "supports" as const }]
  }]
});

/**
 * One standalone Core with caller-controlled node/edge identities (no generated
 * IDs) so lexicographic order is fully known. rebuild() reconstructs the same
 * graph on the SAME core (same evidence hub, so evidence digests are identical)
 * in a different edge insertion order — mirroring the T3 G07b part-2 pattern.
 */
function makeHarness(
  nodes: readonly string[],
  edges: readonly (readonly [string, string, string])[]
) {
  const core = new EtherMemoriesCore({ userId: "t3-path-closure", schemaVersion: V04 });
  const hub = value(core.addMemory({ content: "path-closure evidence hub" }));
  const byId = new Map(edges.map(e => [e[0], e] as const));
  const rebuild = (insertionOrder?: readonly string[]): void => {
    core.graph.clear();
    for (const id of nodes) value(core.graph.addNode({ id, type: "memory", data: {} }));
    for (const edgeId of insertionOrder ?? edges.map(e => e[0])) {
      const edge = byId.get(edgeId)!;
      value(core.graph.addEdgeWithId(edge[0], edge[1], edge[2], "supports", {}));
      value(core.setGraphEdgeTemporal(edge[0], supportedBy(hub.id)));
    }
  };
  rebuild();
  return { core, rebuild, root: nodes[0]! };
}

/**
 * Path-closure invariant: every returned non-root node must be reachable from
 * the root using ONLY returned edges and returned nodes, and every returned
 * edge's endpoints must be cited nodes. No orphan nodes, no dangling citations.
 */
function expectPathClosed(result: GraphAtTimeResult): void {
  const nodeIds = new Set(result.nodes.map(n => n.id));
  const citedNodes = new Set(result.citations.filter(c => c.startsWith("node:")).map(c => c.slice(5)));
  expect(citedNodes.has(result.root)).toBe(true);
  for (const id of nodeIds) expect(citedNodes.has(id)).toBe(true);
  for (const edge of result.edges) {
    expect(citedNodes.has(edge.source)).toBe(true);
    expect(citedNodes.has(edge.target)).toBe(true);
    expect(result.citations).toContain(`edge:${edge.id}`);
  }
  // Reachability over returned edges only.
  const adjacency = new Map<string, string[]>();
  for (const edge of result.edges) {
    const push = (from: string, to: string) => adjacency.set(from, [...(adjacency.get(from) ?? []), to]);
    push(edge.source, edge.target); push(edge.target, edge.source);
  }
  const reached = new Set<string>([result.root]);
  const queue = [result.root];
  while (queue.length) {
    const current = queue.shift()!;
    for (const next of adjacency.get(current) ?? []) {
      if (!reached.has(next)) { reached.add(next); queue.push(next); }
    }
  }
  for (const id of nodeIds) expect(reached.has(id)).toBe(true);
}

const normalized = (v: unknown) => JSON.parse(JSON.stringify(v));

describe("T4 P0: graph query path-closed budget admission (dossier §3)", () => {
  it("P0-1 RED->GREEN: two-hop root -> z-mid -> a-leaf with maxNodes=1 never emits the orphan leaf", () => {
    // Lexicographic order selects "a-leaf" BEFORE "z-mid"; the pre-repair code
    // sliced nodes independently and returned the leaf with NO supporting path.
    const { core, root } = makeHarness(
      ["node-root", "z-mid", "a-leaf"],
      [["edge-1", "node-root", "z-mid"], ["edge-2", "z-mid", "a-leaf"]]
    );
    const result = value(core.queryGraphAtTime({ root, asOf: AS_OF, depth: 2, maxNodes: 1 }));
    // Path-closed admission: the depth-1 path (root -> z-mid) is admitted
    // first; the leaf path cannot fit atomically and is omitted truthfully.
    expect(result.nodes.map(n => n.id)).toEqual(["z-mid"]);
    expect(result.edges.map(e => e.id)).toEqual(["edge-1"]);
    expect(result.truncation.nodesOmitted).toBe(1);
    // edge-2 belongs to the actually evaluated supported path set (the
    // omitted leaf path), so it is counted truthfully even though the node
    // budget — not the edge budget — caused the omission.
    expect(result.truncation.edgesOmitted).toBe(1);
    expect(result.truncation.candidatesExhausted).toBe(false);
    expectPathClosed(result);
  });

  it("P0-2 RED->GREEN: edge cap omits the whole dependent path, not just the edge", () => {
    const { core, root } = makeHarness(
      ["node-root", "z-mid", "a-leaf"],
      [["edge-1", "node-root", "z-mid"], ["edge-2", "z-mid", "a-leaf"]]
    );
    const result = value(core.queryGraphAtTime({ root, asOf: AS_OF, depth: 2, maxEdges: 1 }));
    // Pre-repair code kept BOTH nodes and sliced edges independently, leaving
    // "a-leaf" cited while its only supporting edge (edge-2) was omitted.
    expect(result.nodes.map(n => n.id)).toEqual(["z-mid"]);
    expect(result.edges.map(e => e.id)).toEqual(["edge-1"]);
    expect(result.truncation.nodesOmitted).toBe(1);
    expect(result.truncation.edgesOmitted).toBe(1);
    expectPathClosed(result);
  });

  it("P0-3 control: exact boundary maxNodes=2/maxEdges=2 admits the complete two-hop path unchanged", () => {
    const { core, root } = makeHarness(
      ["node-root", "z-mid", "a-leaf"],
      [["edge-1", "node-root", "z-mid"], ["edge-2", "z-mid", "a-leaf"]]
    );
    const result = value(core.queryGraphAtTime({ root, asOf: AS_OF, depth: 2, maxNodes: 2, maxEdges: 2 }));
    expect(result.nodes.map(n => n.id)).toEqual(["a-leaf", "z-mid"].sort());
    expect(result.edges.map(e => e.id)).toEqual(["edge-1", "edge-2"]);
    expect(result.truncation.nodesOmitted).toBe(0);
    expect(result.truncation.edgesOmitted).toBe(0);
    expectPathClosed(result);
  });

  it("P0-4 RED->GREEN: shared prefixes are reused and omission counts cover the evaluated supported path set", () => {
    // root -> mid -> t1 and root -> mid -> t2 share the prefix root -> mid.
    const { core, root } = makeHarness(
      ["node-root", "node-mid", "node-t1", "node-t2"],
      [
        ["edge-1", "node-root", "node-mid"],
        ["edge-2", "node-mid", "node-t1"],
        ["edge-3", "node-mid", "node-t2"]
      ]
    );
    const result = value(core.queryGraphAtTime({ root, asOf: AS_OF, depth: 2, maxNodes: 2 }));
    // mid admitted (depth 1); t1 admitted reusing the shared prefix (one new
    // node); t2 omitted atomically with its supporting edge edge-3.
    expect(result.nodes.map(n => n.id)).toEqual(["node-mid", "node-t1"]);
    expect(result.edges.map(e => e.id)).toEqual(["edge-1", "edge-2"]);
    expect(result.truncation.nodesOmitted).toBe(1);
    // edge-3 belongs to an actually evaluated supported path, so it is counted
    // (the pre-repair code reported 0 here because it only counted edges whose
    // endpoints both survived the independent node slice).
    expect(result.truncation.edgesOmitted).toBe(1);
    expectPathClosed(result);
  });

  it("P0-5 control: untruncated deterministic diamond behavior is unchanged", () => {
    const edges: readonly (readonly [string, string, string])[] = [
      ["edge-d1", "node-r", "node-x"], ["edge-d2", "node-r", "node-y"],
      ["edge-d3", "node-x", "node-z"], ["edge-d4", "node-y", "node-z"]
    ];
    const harness = makeHarness(["node-r", "node-x", "node-y", "node-z"], edges);
    const query = { root: "node-r", asOf: AS_OF, depth: 2 };
    const a = normalized(value(harness.core.queryGraphAtTime(query)));
    harness.rebuild(["edge-d4", "edge-d3", "edge-d2", "edge-d1"]);
    const b = normalized(value(harness.core.queryGraphAtTime(query)));
    // Insertion-order independent, shortest-path + edge-ID tie-break preserved.
    expect(b).toEqual(a);
    expect(a.edges.map((e: { id: string }) => e.id)).toEqual(["edge-d1", "edge-d2", "edge-d3"]);
    expect(a.truncation).toEqual({ nodesOmitted: 0, edgesOmitted: 0, candidatesExhausted: false });
    expectPathClosed(value(harness.core.queryGraphAtTime(query)));
  });

  it("P0-6 control: truncated results are insertion-order independent and repeat-deterministic", () => {
    const edges: readonly (readonly [string, string, string])[] = [
      ["edge-1", "node-root", "z-mid"], ["edge-2", "z-mid", "a-leaf"]
    ];
    const harness = makeHarness(["node-root", "z-mid", "a-leaf"], edges);
    const query = { root: "node-root", asOf: AS_OF, depth: 2, maxNodes: 1 };
    const a = normalized(value(harness.core.queryGraphAtTime(query)));
    harness.rebuild(["edge-2", "edge-1"]);
    const b = normalized(value(harness.core.queryGraphAtTime(query)));
    expect(b).toEqual(a);
    expect(normalized(value(harness.core.queryGraphAtTime(query)))).toEqual(a);
  });
});
