// tests/t3/graph-temporal-persistence.test.ts — T3 behavioral RED probes through
// EXISTING APIs only (no new T3 methods referenced), so the RED evidence below is
// genuine assertion failure on the pre-T3 baseline, not a compile error.
//
// Baseline behavior being probed (checkpoint b814fd8 + accepted Core closure repair):
// prepareSnapshot.cleanEdges projects a FIXED edge field set, so an edge "temporal"
// field in an imported snapshot is SILENTLY DROPPED on v0.4 (dishonest data loss)
// and SILENTLY ACCEPTED-then-dropped on v0.3 (should fail closed). T3 makes v0.4
// preserve validated temporal annotations and makes v0.3 reject them pre-write.
import { describe, it, expect } from "vitest";
import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  EtherMemoriesCore, openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04
} from "../../src/index.js";
import type { Result } from "../../src/index.js";

const tmp = () => mkdtempSync(join(tmpdir(), "em-t3-persist-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });
const V04 = STORE_SCHEMA_VERSION_V04;
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}
const normalized = (v: unknown) => JSON.parse(JSON.stringify(v));
const HEX64 = "a".repeat(64);

// Canonical stored temporal shape targeted by T3 (structural validation only at
// import time; digest re-verification happens at query time, not at rest).
const temporalAnnotation = (noteId: string) => ({
  intervals: [
    {
      from: "2026-01-01T00:00:00.000Z",
      to: null,
      evidence: [{ kind: "note", sourceId: noteId, digest: HEX64, stance: "supports" }]
    }
  ]
});

async function buildV04Export(dir: string) {
  const dur = value(await openDurableEtherMemories({
    userId: "t3-persist", directory: join(dir, "store"), schemaVersion: V04, durabilityGuarantee: DG
  }));
  const note = value(await dur.addMemory({ content: "evidence note" }, createMutationId()));
  const diary = value(await dur.addDiaryEntry({ content: "dated entry" }, createMutationId()));
  const edge = value(await dur.addGraphEdge(
    "edge-persist-1", `memory:${note.id}`, `diary:${diary.id}`, "supports", {}, createMutationId()
  ));
  const exported = value(dur.exportData());
  await dur.close();
  return { note, diary, edge, exported };
}

describe("T3 persistence RED probes (existing API paths)", { timeout: 60_000 }, () => {
  it("GT-P1: v0.4 import must PRESERVE a structurally valid edge temporal annotation (RED pre-T3: silently dropped)", async () => {
    const dir = tmp();
    try {
      const { note, exported } = await buildV04Export(dir);
      const injected = normalized(exported) as any;
      injected.graph.edges[0].temporal = temporalAnnotation(note.id);

      const core = new EtherMemoriesCore({ userId: "t3-persist", storagePath: join(dir, "s.json"), schemaVersion: V04 });
      const imported = core.importData(injected);
      expect(imported.ok).toBe(true);
      if (!imported.ok) return;
      const after = normalized(core.exportData()) as any;
      // Pre-T3 RED: cleanEdges drops the field -> this assertion fails.
      expect(after.graph.edges[0].temporal).toEqual(temporalAnnotation(note.id));
    } finally { cleanup(dir); }
  });

  it("GT-P2: v0.3 import must REJECT an edge temporal annotation fail-closed (RED pre-T3: silently accepted and dropped)", async () => {
    const dir = tmp();
    try {
      const core = new EtherMemoriesCore({ userId: "t3-persist", storagePath: join(dir, "s.json") });
      const a = value(core.addMemory({ content: "a" }));
      const b = value(core.addMemory({ content: "b" }));
      value(core.graph.addEdgeWithId("edge-v3", `memory:${a.id}`, `memory:${b.id}`, "related_to", {}));
      const exported = normalized(core.exportData()) as any;
      expect(exported.graph.edges.length).toBe(1);
      exported.graph.edges[0].temporal = temporalAnnotation(a.id);

      const fresh = new EtherMemoriesCore({ userId: "t3-persist", storagePath: join(dir, "s2.json") });
      const imported = fresh.importData(exported);
      // Pre-T3 RED: import succeeds and the field is dropped -> expect(!ok) fails.
      expect(imported.ok).toBe(false);
      if (!imported.ok) expect(imported.error.code).toBe("INVALID_INPUT");
    } finally { cleanup(dir); }
  });

  it("GT-P3: v0.4 import must REJECT malformed persisted temporal (overlap + bad digest shape) fail-closed (RED pre-T3: dropped)", async () => {
    const dir = tmp();
    try {
      const { note, exported } = await buildV04Export(dir);
      const injected = normalized(exported) as any;
      injected.graph.edges[0].temporal = {
        intervals: [
          { from: "2026-01-01T00:00:00.000Z", to: "2026-06-01T00:00:00.000Z", evidence: [] },
          { from: "2026-03-01T00:00:00.000Z", to: null, evidence: [{ kind: "note", sourceId: note.id, digest: "not-hex", stance: "supports" }] }
        ]
      };
      const core = new EtherMemoriesCore({ userId: "t3-persist", storagePath: join(dir, "s.json"), schemaVersion: V04 });
      const imported = core.importData(injected);
      // Pre-T3 RED: silently dropped -> import ok -> this fails.
      expect(imported.ok).toBe(false);
      if (!imported.ok) expect(imported.error.code).toBe("INVALID_INPUT");
    } finally { cleanup(dir); }
  });

  it("GT-P4: controls — temporal-free v0.3 and v0.4 round-trips are unchanged (GREEN pre and post T3)", async () => {
    const dir = tmp();
    try {
      const { exported } = await buildV04Export(dir);
      const core4 = new EtherMemoriesCore({ userId: "t3-persist", storagePath: join(dir, "a.json"), schemaVersion: V04 });
      expect(core4.importData(normalized(exported)).ok).toBe(true);
      expect(normalized(core4.exportData())).toEqual(normalized(exported));

      const core3 = new EtherMemoriesCore({ userId: "t3-persist", storagePath: join(dir, "b.json") });
      value(core3.addMemory({ content: "legacy" }));
      const exported3 = normalized(core3.exportData());
      const fresh3 = new EtherMemoriesCore({ userId: "t3-persist", storagePath: join(dir, "c.json") });
      expect(fresh3.importData(exported3).ok).toBe(true);
      expect(normalized(fresh3.exportData())).toEqual(exported3);
    } finally { cleanup(dir); }
  });
});
