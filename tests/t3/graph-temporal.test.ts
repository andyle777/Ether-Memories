// tests/t3/graph-temporal.test.ts — T3 Temporal Mind Graph v2 behavioral suite,
// part 1: CE-G01–CE-G06 and CE-G09 (identity, legacy unknowns, interval
// boundaries, directed uniqueness, evidence references, visibility/trust,
// lineage/retry/deletion). Part 2 (traversal/determinism/atomicity/XP) lives in
// graph-query.test.ts.
//
// RED evidence: the persistence-layer behavioral REDs (silent drop on v0.4
// import, silent accept on v0.3, malformed accepted) are captured in
// graph-temporal-persistence.test.ts (GT-P1..P3 failed pre-implementation with
// genuine assertion failures). The additive API methods (setGraphEdgeTemporal,
// queryGraphAtTime, buildGraphEvidenceRef, addGraphEdge trailing temporal) are
// documented absent-API seams pre-T3 (TypeError), per the owner contract §6.
// Legacy controls (undated edges, duplicate pair/ID rejection, reverse direction,
// migration without fabrication) were GREEN pre-T3 and must stay green.
import { describe, it, expect } from "vitest";
import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04,
  EtherMemoriesCore, migrateStandaloneSnapshot
} from "../../src/index.js";
import type { Result, GraphEdgeTemporalInput } from "../../src/index.js";
import { createHash } from "node:crypto";
import { readFileSync } from "node:fs";

const tmp = () => mkdtempSync(join(tmpdir(), "em-t3-graph-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });
const V04 = STORE_SCHEMA_VERSION_V04;
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}
const normalized = (v: unknown) => JSON.parse(JSON.stringify(v));
const HEX64 = /^[a-f0-9]{64}$/;

async function openV04(dir: string, name = "store") {
  return value(await openDurableEtherMemories({
    userId: "t3-graph", directory: join(dir, name), schemaVersion: V04, durabilityGuarantee: DG
  }));
}
async function openV03(dir: string, name = "store") {
  return value(await openDurableEtherMemories({
    userId: "t3-graph", directory: join(dir, name), durabilityGuarantee: DG
  }));
}
/** One open interval supported by one note reference. */
const supportedBy = (noteId: string, from = "2026-01-01T00:00:00Z"): GraphEdgeTemporalInput => ({
  intervals: [{ from, to: null, evidence: [{ kind: "note", sourceId: noteId, stance: "supports" }] }]
});
const classificationOf = (result: { diagnostics: readonly { edgeId: string; classification: string }[] }, edgeId: string) =>
  result.diagnostics.find(d => d.edgeId === edgeId)?.classification;

describe("T3 CE-G01: edge identity, normalized relation and annotation correction", { timeout: 60_000 }, () => {
  it("G01a: annotate preserves edge identity/fields, canonicalizes instants, computes digests, survives reopen", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const edge = value(await dur.addGraphEdge("edge-g01", `memory:${note.id}`, `diary:${diary.id}`,
        "supports", { weight: 1 }, createMutationId()));
      // Fresh edges are UNDATED: absence stays absence (no synthesized claim).
      expect("temporal" in edge).toBe(false);
      const before = normalized(value(dur.exportData())).graph.edges.find((e: any) => e.id === "edge-g01");
      expect("temporal" in before).toBe(false);

      const annotated = value(await dur.setGraphEdgeTemporal("edge-g01",
        { intervals: [{ from: "2026-06-01T10:00:00+10:00", to: null, evidence: [{ kind: "note", sourceId: note.id, stance: "supports" }] }] },
        createMutationId()));
      // Identity, endpoints, relationship and data are untouched.
      expect(annotated.id).toBe("edge-g01");
      expect(annotated.source).toBe(`memory:${note.id}`);
      expect(annotated.target).toBe(`diary:${diary.id}`);
      expect(annotated.relationship).toBe("supports");
      expect(annotated.data).toEqual({ weight: 1 });
      // Offset input normalized to canonical UTC milliseconds; digest computed by the library.
      expect(annotated.temporal?.intervals[0]?.from).toBe("2026-06-01T00:00:00.000Z");
      expect(annotated.temporal?.intervals[0]?.to).toBeNull();
      expect(annotated.temporal?.intervals[0]?.evidence[0]?.digest).toMatch(HEX64);
      expect(annotated.temporal?.intervals[0]?.evidence[0]?.kind).toBe("note");

      await dur.close();
      const reopened = await openV04(dir);
      const after = normalized(value(reopened.exportData())).graph.edges.find((e: any) => e.id === "edge-g01");
      expect(after.temporal).toEqual(normalized(annotated.temporal));
      // Deterministic as-of query over the reopened generation.
      const hit = value(reopened.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(hit.edges.map(e => e.id)).toContain("edge-g01");
      await reopened.close();
    } finally { cleanup(dir); }
  });

  it("G01b: non-starter relationship keeps rawRelation through annotation (normalized relation semantics preserved)", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const a = value(await dur.addMemory({ content: "a" }, createMutationId()));
      const b = value(await dur.addMemory({ content: "b" }, createMutationId()));
      const edge = value(await dur.addGraphEdge("edge-g01b", `memory:${a.id}`, `memory:${b.id}`,
        "custom_rel", {}, createMutationId()));
      expect(edge.relationship).toBe("related_to");
      expect(edge.data.rawRelation).toBe("custom_rel");
      const annotated = value(await dur.setGraphEdgeTemporal("edge-g01b", supportedBy(a.id), createMutationId()));
      expect(annotated.relationship).toBe("related_to");
      expect(annotated.data.rawRelation).toBe("custom_rel");
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G01c: atomic create+annotate via the trailing temporal argument commits once and retries return the original result", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const mutationId = createMutationId();
      const created = value(await dur.addGraphEdge("edge-g01c", `memory:${note.id}`, `diary:${diary.id}`,
        "supports", {}, mutationId, supportedBy(note.id)));
      expect(created.temporal?.intervals[0]?.from).toBe("2026-01-01T00:00:00.000Z");
      // Exact retry with the same stable mutation identity returns the original committed result.
      const retry = value(await dur.addGraphEdge("edge-g01c", `memory:${note.id}`, `diary:${diary.id}`,
        "supports", {}, mutationId, supportedBy(note.id)));
      expect(normalized(retry)).toEqual(normalized(created));
      // Same identity with CHANGED intent fails closed.
      const changed = await dur.addGraphEdge("edge-g01c", `memory:${note.id}`, `diary:${diary.id}`,
        "supports", {}, mutationId, supportedBy(note.id, "2027-01-01T00:00:00Z"));
      expect(changed.ok).toBe(false);
      await dur.close();
    } finally { cleanup(dir); }
  });
});

describe("T3 CE-G02: legacy undated edges remain unknown; no fabricated history", { timeout: 60_000 }, () => {
  it("G02a: v0.3 store rejects temporal semantics pre-write and classifies legacy edges unknown", async () => {
    const dir = tmp();
    try {
      const dur = await openV03(dir);
      const a = value(await dur.addMemory({ content: "a" }, createMutationId()));
      const b = value(await dur.addMemory({ content: "b" }, createMutationId()));
      value(await dur.addGraphEdge("edge-legacy", `memory:${a.id}`, `memory:${b.id}`, "mentions", {}, createMutationId()));
      // v0.3 pre-commit gates: annotation command and create+annotate both rejected.
      const annotate = await dur.setGraphEdgeTemporal("edge-legacy", supportedBy(a.id), createMutationId());
      expect(annotate.ok).toBe(false);
      if (!annotate.ok) expect(annotate.error.code).toBe("INVALID_INPUT");
      const createAnnotated = await dur.addGraphEdge("edge-legacy-2", `memory:${a.id}`, `memory:${b.id}`,
        "mentions", {}, createMutationId(), supportedBy(a.id));
      expect(createAnnotated.ok).toBe(false);
      // Legacy edge classifies as unknown (never a dated observation); accepted paths empty.
      const query = value(dur.queryGraphAtTime({ root: `memory:${a.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(query.edges).toEqual([]);
      expect(classificationOf(query, "edge-legacy")).toBe("unknown");
      // v0.3 export carries no temporal field anywhere.
      expect(JSON.stringify(normalized(value(dur.exportData())))).not.toContain("temporal");
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G02b: explicit migration into a NEW v0.4 destination fabricates no temporal history and preserves source bytes", async () => {
    const dir = tmp();
    try {
      // Build a standalone v0.3 Core snapshot with an undated edge.
      const sourcePath = join(dir, "legacy.json");
      const core = new EtherMemoriesCore({ userId: "t3-graph", storagePath: sourcePath });
      const a = value(core.addMemory({ content: "legacy a" }));
      const b = value(core.addMemory({ content: "legacy b" }));
      value(core.graph.addEdgeWithId("edge-mig", `memory:${a.id}`, `memory:${b.id}`, "mentions", {}));
      value(await core.save());
      const sourceHashBefore = createHash("sha256").update(readFileSync(sourcePath)).digest("hex");

      const receipt = value(await migrateStandaloneSnapshot({
        userId: "t3-graph", sourcePath, directory: join(dir, "migrated"), schemaVersion: V04, durabilityGuarantee: DG
      }));
      expect(receipt.targetSchemaVersion).toBe(V04);
      expect(receipt.history).toBe("snapshot-only");
      // Source bytes unchanged (non-destructive migration).
      expect(createHash("sha256").update(readFileSync(sourcePath)).digest("hex")).toBe(sourceHashBefore);

      const migrated = value(await openDurableEtherMemories({
        userId: "t3-graph", directory: join(dir, "migrated"), schemaVersion: V04, durabilityGuarantee: DG
      }));
      const edges = normalized(value(migrated.exportData())).graph.edges;
      const migrated83 = edges.find((e: any) => e.id === "edge-mig");
      expect(migrated83).toBeDefined();
      expect("temporal" in migrated83).toBe(false); // no fabricated observation
      const query = value(migrated.queryGraphAtTime({ root: `memory:${a.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(classificationOf(query, "edge-mig")).toBe("unknown");
      await migrated.close();
    } finally { cleanup(dir); }
  });
});

describe("T3 CE-G03: half-open interval boundaries, equivalent offsets, strict validation", { timeout: 60_000 }, () => {
  it("G03a: before/start/inside/end/after and open-interval boundaries follow [from, to)", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-g03", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId(),
        { intervals: [{ from: "2026-01-01T00:00:00Z", to: "2026-06-01T00:00:00Z", evidence: [{ kind: "note", sourceId: note.id, stance: "supports" }] }] }));
      const root = `memory:${note.id}`;
      const at = (asOf: string) => value(dur.queryGraphAtTime({ root, asOf }));
      // Before start: inactive.
      expect(classificationOf(at("2025-12-31T23:59:59Z"), "edge-g03")).toBe("inactive");
      // Start inclusive: supported.
      const start = at("2026-01-01T00:00:00Z");
      expect(start.edges.map(e => e.id)).toContain("edge-g03");
      // Inside: supported.
      expect(at("2026-03-01T00:00:00Z").edges.map(e => e.id)).toContain("edge-g03");
      // End exclusive: exactly at `to` the interval no longer matches.
      expect(classificationOf(at("2026-06-01T00:00:00Z"), "edge-g03")).toBe("inactive");
      expect(classificationOf(at("2026-07-01T00:00:00Z"), "edge-g03")).toBe("inactive");
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G03b: open intervals and offset-equivalent instants compare as the same instant", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const edge = value(await dur.addGraphEdge("edge-g03b", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        createMutationId(), supportedBy(note.id, "2026-06-01T10:00:00+10:00")));
      expect(edge.temporal?.intervals[0]?.from).toBe("2026-06-01T00:00:00.000Z");
      const root = `memory:${note.id}`;
      // Same instant expressed with Z and with a numeric offset query equally.
      expect(value(dur.queryGraphAtTime({ root, asOf: "2026-06-01T00:00:00Z" })).edges.map(e => e.id)).toContain("edge-g03b");
      expect(value(dur.queryGraphAtTime({ root, asOf: "2026-06-01T10:00:00+10:00" })).edges.map(e => e.id)).toContain("edge-g03b");
      expect(value(dur.queryGraphAtTime({ root, asOf: "2026-06-01T09:59:59+10:00" })).edges.map(e => e.id)).not.toContain("edge-g03b");
      // Open interval: far-future asOf still matches.
      expect(value(dur.queryGraphAtTime({ root, asOf: "2099-01-01T00:00:00Z" })).edges.map(e => e.id)).toContain("edge-g03b");
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G03c: malformed, overlapping, reversed, equal-bound and imprecise intervals are rejected atomically with no state change", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-g03c", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId()));
      const tipBefore = normalized(value(dur.tip));
      const exportBefore = JSON.stringify(normalized(value(dur.exportData())));
      const bad: Array<[string, unknown]> = [
        ["overlap", { intervals: [
          { from: "2026-01-01T00:00:00Z", to: "2026-06-01T00:00:00Z", evidence: [] },
          { from: "2026-03-01T00:00:00Z", to: null, evidence: [] }] }],
        ["reversed", { intervals: [{ from: "2026-06-01T00:00:00Z", to: "2026-01-01T00:00:00Z", evidence: [] }] }],
        ["equal bounds", { intervals: [{ from: "2026-01-01T00:00:00Z", to: "2026-01-01T00:00:00Z", evidence: [] }] }],
        ["missing to", { intervals: [{ from: "2026-01-01T00:00:00Z" }] }],
        ["date-only", { intervals: [{ from: "2026-01-01", to: null, evidence: [] }] }],
        ["timezone-less", { intervals: [{ from: "2026-01-01T00:00:00", to: null, evidence: [] }] }],
        ["unknown offset -00:00", { intervals: [{ from: "2026-01-01T00:00:00-00:00", to: null, evidence: [] }] }],
        ["impossible day", { intervals: [{ from: "2026-02-30T00:00:00Z", to: null, evidence: [] }] }],
        ["invalid leap day", { intervals: [{ from: "2026-02-29T00:00:00Z", to: null, evidence: [] }] }],
        ["bad offset", { intervals: [{ from: "2026-01-01T00:00:00+25:00", to: null, evidence: [] }] }],
        ["two open intervals", { intervals: [
          { from: "2026-01-01T00:00:00Z", to: null, evidence: [] },
          { from: "2027-01-01T00:00:00Z", to: null, evidence: [] }] }],
        ["empty intervals", { intervals: [] }],
        ["nine intervals", { intervals: Array.from({ length: 9 }, (_, i) => ({
          from: `2026-0${(i % 8) + 1}-01T00:00:00Z`, to: `2026-0${(i % 8) + 1}-02T00:00:00Z`, evidence: [] })) }]
      ];
      for (const [label, temporal] of bad) {
        const result = await dur.setGraphEdgeTemporal("edge-g03c", temporal as GraphEdgeTemporalInput, createMutationId());
        expect(result.ok, label).toBe(false);
        if (!result.ok) expect(result.error.code, label).toBe("INVALID_INPUT");
      }
      // No partial state: tip, export and the edge's (absent) annotation are unchanged.
      expect(normalized(value(dur.tip))).toEqual(tipBefore);
      expect(JSON.stringify(normalized(value(dur.exportData())))).toBe(exportBefore);
      const edge = normalized(value(dur.exportData())).graph.edges.find((e: any) => e.id === "edge-g03c");
      expect("temporal" in edge).toBe(false);
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G03d: adjacent half-open intervals are allowed and canonically ordered at input", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      // Deliberately UNSORTED input with adjacent intervals: normalized to canonical order.
      const edge = value(await dur.addGraphEdge("edge-g03d", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        createMutationId(), { intervals: [
          { from: "2026-06-01T00:00:00Z", to: "2026-09-01T00:00:00Z", evidence: [{ kind: "note", sourceId: note.id, stance: "supports" }] },
          { from: "2026-01-01T00:00:00Z", to: "2026-06-01T00:00:00Z", evidence: [{ kind: "note", sourceId: note.id, stance: "supports" }] }
        ] }));
      expect(edge.temporal?.intervals.map(i => i.from)).toEqual(["2026-01-01T00:00:00.000Z", "2026-06-01T00:00:00.000Z"]);
      const root = `memory:${note.id}`;
      // The shared boundary instant belongs to the SECOND interval (half-open).
      expect(value(dur.queryGraphAtTime({ root, asOf: "2026-06-01T00:00:00Z" })).edges.map(e => e.id)).toContain("edge-g03d");
      expect(value(dur.queryGraphAtTime({ root, asOf: "2026-09-01T00:00:00Z" })).edges.map(e => e.id)).not.toContain("edge-g03d");
      await dur.close();
    } finally { cleanup(dir); }
  });
});

describe("T3 CE-G04: directed edge uniqueness, opposite direction, no multigraph", { timeout: 60_000 }, () => {
  it("G04a: duplicate ID and duplicate ordered pair are rejected; the reverse direction remains valid and independent", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const a = value(await dur.addMemory({ content: "a" }, createMutationId()));
      const b = value(await dur.addMemory({ content: "b" }, createMutationId()));
      value(await dur.addGraphEdge("edge-fwd", `memory:${a.id}`, `memory:${b.id}`, "supports", {}, createMutationId()));
      // Duplicate edge identity.
      const dupId = await dur.addGraphEdge("edge-fwd", `memory:${a.id}`, `memory:${b.id}`, "mentions", {}, createMutationId());
      expect(dupId.ok).toBe(false);
      // Duplicate ordered pair under a different identity (no multigraph conversion).
      const dupPair = await dur.addGraphEdge("edge-fwd-2", `memory:${a.id}`, `memory:${b.id}`, "mentions", {}, createMutationId());
      expect(dupPair.ok).toBe(false);
      // Opposite direction is a distinct valid edge.
      const reverse = value(await dur.addGraphEdge("edge-rev", `memory:${b.id}`, `memory:${a.id}`, "mentions", {}, createMutationId()));
      expect(reverse.id).toBe("edge-rev");
      // Annotations are independent per directed edge.
      value(await dur.setGraphEdgeTemporal("edge-fwd", supportedBy(a.id), createMutationId()));
      const query = value(dur.queryGraphAtTime({ root: `memory:${a.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(query.edges.map(e => e.id)).toContain("edge-fwd");
      // The reverse edge is a candidate (incoming) but undated: unknown, never traversed.
      expect(query.edges.map(e => e.id)).not.toContain("edge-rev");
      expect(classificationOf(query, "edge-rev")).toBe("unknown");
      await dur.close();
    } finally { cleanup(dir); }
  });
});

describe("T3 CE-G05: evidence references resolve real local sources; invented/substituted/foreign fail", { timeout: 60_000 }, () => {
  it("G05a: genuine note/diary/revision/edge references resolve with library-computed digests", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "v1" }, createMutationId()));
      const revised = value(await dur.reviseMemory(note.id, { content: "v2" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const other = value(await dur.addMemory({ content: "other" }, createMutationId()));
      value(await dur.addGraphEdge("edge-plain", `memory:${other.id}`, `diary:${diary.id}`, "mentions", {}, createMutationId()));
      value(await dur.addGraphEdge("edge-g05a", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId()));

      // The typed construction helper resolves and digests against current state.
      const noteRef = value(dur.buildGraphEvidenceRef({ kind: "note", sourceId: note.id, stance: "supports" }));
      expect(noteRef.digest).toMatch(HEX64);
      const diaryRef = value(dur.buildGraphEvidenceRef({ kind: "diary", sourceId: diary.id, stance: "supports" }));
      const revRef = value(dur.buildGraphEvidenceRef({ kind: "note_revision", sourceId: note.id, revisionId: revised.revisionId, stance: "supports" }));
      expect(revRef.revisionId).toBe(revised.revisionId);
      const edgeRef = value(dur.buildGraphEvidenceRef({ kind: "graph_edge", sourceId: "edge-plain", stance: "supports" }));

      const annotated = value(await dur.setGraphEdgeTemporal("edge-g05a", { intervals: [{
        from: "2026-01-01T00:00:00Z", to: null,
        evidence: [
          { kind: "note", sourceId: note.id, stance: "supports" },
          { kind: "diary", sourceId: diary.id, stance: "supports" },
          { kind: "note_revision", sourceId: note.id, revisionId: revised.revisionId, stance: "supports" },
          { kind: "graph_edge", sourceId: "edge-plain", stance: "supports" }
        ]
      }] }, createMutationId()));
      const refs = annotated.temporal?.intervals[0]?.evidence ?? [];
      expect(refs.map(r => r.digest)).toEqual([noteRef.digest, diaryRef.digest, revRef.digest, edgeRef.digest]);
      // All four eligible supports, no dispute, no unresolved: supported.
      const query = value(dur.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(query.edges.map(e => e.id)).toContain("edge-g05a");
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G05b: invented IDs, substituted digests, foreign revisions, self-reference, temporal-edge dependency and duplicates are rejected atomically", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "v1" }, createMutationId()));
      const other = value(await dur.addMemory({ content: "other" }, createMutationId()));
      const revisedOther = value(await dur.reviseMemory(other.id, { content: "other v2" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-g05b", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId()));
      value(await dur.addGraphEdge("edge-annotated", `memory:${other.id}`, `diary:${diary.id}`, "mentions", {}, createMutationId(),
        supportedBy(other.id)));
      const goodDigest = value(dur.buildGraphEvidenceRef({ kind: "note", sourceId: note.id, stance: "supports" })).digest;
      const tipBefore = normalized(value(dur.tip));

      const cases: Array<[string, GraphEdgeTemporalInput]> = [
        ["invented note id", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: "note-does-not-exist", stance: "supports" }] }] }],
        ["invented diary id", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "diary", sourceId: "diary-nope", stance: "supports" }] }] }],
        ["substituted digest", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: note.id, stance: "supports", digest: "0".repeat(64) }] }] }],
        ["foreign revision", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note_revision", sourceId: note.id, revisionId: revisedOther.revisionId, stance: "supports" }] }] }],
        ["self-reference", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "graph_edge", sourceId: "edge-g05b", stance: "supports" }] }] }],
        ["temporal-edge dependency", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "graph_edge", sourceId: "edge-annotated", stance: "supports" }] }] }],
        ["duplicate identity+stance", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [
          { kind: "note", sourceId: note.id, stance: "supports" },
          { kind: "note", sourceId: note.id, stance: "supports" }] }] }],
        ["bad stance", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: note.id, stance: "proves" as never }] }] }],
        ["bad kind", { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "web" as never, sourceId: note.id, stance: "supports" }] }] }]
      ];
      for (const [label, temporal] of cases) {
        const result = await dur.setGraphEdgeTemporal("edge-g05b", temporal, createMutationId());
        expect(result.ok, label).toBe(false);
        if (!result.ok) expect(result.error.code, label).toBe("INVALID_INPUT");
      }
      // A caller-supplied digest that MATCHES the recomputed digest is accepted.
      const okResult = await dur.setGraphEdgeTemporal("edge-g05b", { intervals: [{
        from: "2026-01-01T00:00:00Z", to: null,
        evidence: [{ kind: "note", sourceId: note.id, stance: "supports", digest: goodDigest }]
      }] }, createMutationId());
      expect(okResult.ok).toBe(true);
      // No partial state from the rejected attempts beyond the one accepted annotation.
      expect(normalized(value(dur.tip))).not.toEqual(tipBefore); // exactly the accepted commit advanced it
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G05c: the same evidence identity with opposite stances is a preserved conflict, not a duplicate", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const edge = value(await dur.addGraphEdge("edge-g05c", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        createMutationId(), { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [
          { kind: "note", sourceId: note.id, stance: "supports" },
          { kind: "note", sourceId: note.id, stance: "disputes" }
        ] }] }));
      expect(edge.temporal?.intervals[0]?.evidence).toHaveLength(2);
      // Simultaneous support and dispute classifies as disputed, never endorsed.
      const query = value(dur.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(query.edges.map(e => e.id)).not.toContain("edge-g05c");
      expect(classificationOf(query, "edge-g05c")).toBe("disputed");
      await dur.close();
    } finally { cleanup(dir); }
  });
});

describe("T3 CE-G06: conflicting evidence, missing/changed/expired sources have honest visibility", { timeout: 60_000 }, () => {
  it("G06a: support-only is supported; dispute-only is disputed; empty evidence is unverified", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const d1 = value(await dur.addDiaryEntry({ content: "d1" }, createMutationId()));
      const d2 = value(await dur.addDiaryEntry({ content: "d2" }, createMutationId()));
      const d3 = value(await dur.addDiaryEntry({ content: "d3" }, createMutationId()));
      value(await dur.addGraphEdge("edge-sup", `memory:${note.id}`, `diary:${d1.id}`, "supports", {}, createMutationId(),
        { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: note.id, stance: "supports" }] }] }));
      value(await dur.addGraphEdge("edge-dis", `memory:${note.id}`, `diary:${d2.id}`, "supports", {}, createMutationId(),
        { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: note.id, stance: "disputes" }] }] }));
      value(await dur.addGraphEdge("edge-empty", `memory:${note.id}`, `diary:${d3.id}`, "supports", {}, createMutationId(),
        { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [] }] }));
      const query = value(dur.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(query.edges.map(e => e.id)).toContain("edge-sup");
      expect(query.edges.map(e => e.id)).not.toContain("edge-dis");
      expect(query.edges.map(e => e.id)).not.toContain("edge-empty");
      expect(classificationOf(query, "edge-dis")).toBe("disputed");
      expect(classificationOf(query, "edge-empty")).toBe("unverified");
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G06b: a deleted evidence source becomes unavailable with an honest reason; the store stays recoverable and history is not rewritten", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const a = value(await dur.addMemory({ content: "a" }, createMutationId()));
      const b = value(await dur.addMemory({ content: "b" }, createMutationId()));
      // The evidence source is a diary entry that is NOT an edge endpoint, so
      // deleting it removes its own node but leaves the annotated edge intact.
      const evidenceDiary = value(await dur.addDiaryEntry({ content: "evidence entry" }, createMutationId()));
      const edge = value(await dur.addGraphEdge("edge-g06b", `memory:${a.id}`, `memory:${b.id}`, "supports", {},
        createMutationId(), { intervals: [{ from: "2026-01-01T00:00:00Z", to: null,
          evidence: [{ kind: "diary", sourceId: evidenceDiary.id, stance: "supports" }] }] }));
      const originalDigest = edge.temporal?.intervals[0]?.evidence[0]?.digest;
      value(await dur.deleteDiary(evidenceDiary.id, createMutationId()));
      const query = value(dur.queryGraphAtTime({ root: `memory:${a.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(query.edges.map(e => e.id)).not.toContain("edge-g06b");
      expect(classificationOf(query, "edge-g06b")).toBe("unavailable");
      const diagnostic = query.diagnostics.find(d => d.edgeId === "edge-g06b");
      expect(diagnostic?.reasons.some(r => r.startsWith("missing_source:"))).toBe(true);
      // The committed annotation is NOT retroactively rewritten.
      const stored = normalized(value(dur.exportData())).graph.edges.find((e: any) => e.id === "edge-g06b");
      expect(stored.temporal.intervals[0].evidence[0].digest).toBe(originalDigest);
      // The store remains structurally recoverable across reopen.
      await dur.close();
      const reopened = await openV04(dir);
      const again = value(reopened.queryGraphAtTime({ root: `memory:${a.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(classificationOf(again, "edge-g06b")).toBe("unavailable");
      await reopened.close();
    } finally { cleanup(dir); }
  });

  it("G06c: a changed source invalidates the reference at query time (digest_mismatch) without rewriting the committed digest", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "v1" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const edge = value(await dur.addGraphEdge("edge-g06c", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        createMutationId(), supportedBy(note.id)));
      const originalDigest = edge.temporal?.intervals[0]?.evidence[0]?.digest;
      value(await dur.reviseMemory(note.id, { content: "v2 changed" }, createMutationId()));
      const query = value(dur.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(classificationOf(query, "edge-g06c")).toBe("unavailable");
      expect(query.diagnostics.find(d => d.edgeId === "edge-g06c")?.reasons.some(r => r.startsWith("digest_mismatch:"))).toBe(true);
      const stored = normalized(value(dur.exportData())).graph.edges.find((e: any) => e.id === "edge-g06c");
      expect(stored.temporal.intervals[0].evidence[0].digest).toBe(originalDigest);
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G06d: non-active and expired sources cannot silently confer support at the as-of instant", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const candidate = value(await dur.addMemory({ content: "candidate", status: "candidate" }, createMutationId()));
      // The durable command domain is plain JSON: an ISO string hydrates through
      // MemoryNotes' new Date(...) exactly like a Date instance would in Core.
      const expiring = value(await dur.addMemory({ content: "expiring",
        expiresAt: "2026-03-01T00:00:00.000Z" as unknown as Date }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-cand", `memory:${candidate.id}`, `diary:${diary.id}`, "supports", {}, createMutationId(),
        supportedBy(candidate.id)));
      value(await dur.addGraphEdge("edge-exp", `memory:${expiring.id}`, `diary:${diary.id}`, "supports", {}, createMutationId(),
        supportedBy(expiring.id)));
      // Before expiry the active expiring note supports; the candidate never does.
      const before = value(dur.queryGraphAtTime({ root: `diary:${diary.id}`, asOf: "2026-02-01T00:00:00Z", direction: "in" }));
      expect(before.edges.map(e => e.id)).toContain("edge-exp");
      expect(classificationOf(before, "edge-cand")).toBe("unavailable");
      expect(before.diagnostics.find(d => d.edgeId === "edge-cand")?.reasons.some(r => r.startsWith("excluded_status:"))).toBe(true);
      // At/after expiry the expiring note no longer confers support at that as-of.
      const after = value(dur.queryGraphAtTime({ root: `diary:${diary.id}`, asOf: "2026-06-01T00:00:00Z", direction: "in" }));
      expect(classificationOf(after, "edge-exp")).toBe("unavailable");
      expect(after.diagnostics.find(d => d.edgeId === "edge-exp")?.reasons.some(r => r.startsWith("expired:"))).toBe(true);
      await dur.close();
    } finally { cleanup(dir); }
  });
});

describe("T3 CE-G09: correction preserves lineage; exact historical retries; deletion is honest", { timeout: 60_000 }, () => {
  it("G09a: correction replaces the complete annotation, keeps edge identity, and exact retry returns the ORIGINAL committed result", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const firstMutation = createMutationId();
      const first = value(await dur.addGraphEdge("edge-g09a", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        firstMutation, supportedBy(note.id, "2026-01-01T00:00:00Z")));
      // Correction with a distinct stable mutation identity.
      const corrected = value(await dur.setGraphEdgeTemporal("edge-g09a", supportedBy(note.id, "2027-01-01T00:00:00Z"), createMutationId()));
      expect(corrected.id).toBe("edge-g09a");
      expect(corrected.source).toBe(first.source);
      expect(corrected.target).toBe(first.target);
      expect(corrected.temporal?.intervals[0]?.from).toBe("2027-01-01T00:00:00.000Z");
      // Exact historical retry of the ORIGINAL mutation returns its original committed
      // effects even though later state differs — never a fresh result.
      const retry = value(await dur.addGraphEdge("edge-g09a", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        firstMutation, supportedBy(note.id, "2026-01-01T00:00:00Z")));
      expect(normalized(retry)).toEqual(normalized(first));
      // ...and the retry does not roll back the correction.
      const stored = normalized(value(dur.exportData())).graph.edges.find((e: any) => e.id === "edge-g09a");
      expect(stored.temporal.intervals[0].from).toBe("2027-01-01T00:00:00.000Z");
      // Same identity with changed intent fails closed.
      const changed = await dur.addGraphEdge("edge-g09a", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        firstMutation, supportedBy(note.id, "2028-01-01T00:00:00Z"));
      expect(changed.ok).toBe(false);
      await dur.close();
      // Retry still reconciles after reopen.
      const reopened = await openV04(dir);
      const retryAfterReopen = value(await reopened.addGraphEdge("edge-g09a", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        firstMutation, supportedBy(note.id, "2026-01-01T00:00:00Z")));
      expect(normalized(retryAfterReopen)).toEqual(normalized(first));
      await reopened.close();
    } finally { cleanup(dir); }
  });

  it("G09b: clearing with explicit null returns the edge to unknown without deleting it", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-g09b", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId(),
        supportedBy(note.id)));
      const cleared = value(await dur.setGraphEdgeTemporal("edge-g09b", null, createMutationId()));
      expect(cleared.id).toBe("edge-g09b");
      expect("temporal" in cleared).toBe(false);
      const query = value(dur.queryGraphAtTime({ root: `memory:${note.id}`, asOf: "2026-06-01T00:00:00Z" }));
      expect(classificationOf(query, "edge-g09b")).toBe("unknown");
      expect(query.edges.map(e => e.id)).not.toContain("edge-g09b");
      // The edge itself still exists in full state export.
      const stored = normalized(value(dur.exportData())).graph.edges.find((e: any) => e.id === "edge-g09b");
      expect(stored).toBeDefined();
      expect("temporal" in stored).toBe(false);
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("G09c: deleting a diary entry removes its node and edges; replaying a historical mutation result never resurrects them", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const edgeMutation = createMutationId();
      const edge = value(await dur.addGraphEdge("edge-g09c", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        edgeMutation, supportedBy(note.id)));
      value(await dur.deleteDiary(diary.id, createMutationId()));
      // Entry absent from direct reads; its node and incident edges are gone.
      const exported = normalized(value(dur.exportData()));
      expect(exported.diary.find((d: any) => d.id === diary.id)).toBeUndefined();
      expect(exported.graph.nodes.find((n: any) => n.id === `diary:${diary.id}`)).toBeUndefined();
      expect(exported.graph.edges.find((e: any) => e.id === "edge-g09c")).toBeUndefined();
      // Replaying the historical mutation result returns the original committed
      // effect but does NOT resurrect the diary, node or edge.
      const replayed = value(await dur.addGraphEdge("edge-g09c", `memory:${note.id}`, `diary:${diary.id}`, "supports", {},
        edgeMutation, supportedBy(note.id)));
      expect(normalized(replayed)).toEqual(normalized(edge));
      const after = normalized(value(dur.exportData()));
      expect(after.graph.edges.find((e: any) => e.id === "edge-g09c")).toBeUndefined();
      expect(after.diary.find((d: any) => d.id === diary.id)).toBeUndefined();
      await dur.close();
      const reopened = await openV04(dir);
      const afterReopen = normalized(value(reopened.exportData()));
      expect(afterReopen.graph.edges.find((e: any) => e.id === "edge-g09c")).toBeUndefined();
      await reopened.close();
    } finally { cleanup(dir); }
  });

  it("G09d: offset-equivalent but differently encoded commands are distinct intents (mutation-ID/intent-byte contract preserved)", async () => {
    const dir = tmp();
    try {
      const dur = await openV04(dir);
      const note = value(await dur.addMemory({ content: "evidence" }, createMutationId()));
      const diary = value(await dur.addDiaryEntry({ content: "entry" }, createMutationId()));
      const mutationId = createMutationId();
      value(await dur.addGraphEdge("edge-g09d", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, mutationId,
        supportedBy(note.id, "2026-06-01T00:00:00Z")));
      // Same instant, different encoding, SAME mutation identity: changed intent bytes fail closed.
      const reencoded = await dur.addGraphEdge("edge-g09d", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, mutationId,
        supportedBy(note.id, "2026-06-01T10:00:00+10:00"));
      expect(reencoded.ok).toBe(false);
      // A DIFFERENT mutation identity with the offset-equivalent encoding succeeds and
      // stores the identical canonical instant (same instant, distinct intent).
      const diary2 = value(await dur.addDiaryEntry({ content: "second entry" }, createMutationId()));
      const distinct = value(await dur.addGraphEdge("edge-g09d-2", `memory:${note.id}`, `diary:${diary2.id}`, "mentions", {},
        createMutationId(), supportedBy(note.id, "2026-06-01T10:00:00+10:00")));
      expect(distinct.temporal?.intervals[0]?.from).toBe("2026-06-01T00:00:00.000Z");
      await dur.close();
    } finally { cleanup(dir); }
  });
});
