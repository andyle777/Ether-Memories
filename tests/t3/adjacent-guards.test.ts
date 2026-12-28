// tests/t3/adjacent-guards.test.ts — owner-requested adjacent guard checks (T3 prompt section 1):
// "check that supported direct diary mutations cannot bypass the v0.3 event-field
// restriction and that supported Core note content updates cannot bypass T1 revision
// requirements on v0.4. Repair only demonstrated defects."
//
// RED evidence is recorded per probe; controls that already hold are reported as controls.
import { describe, it, expect } from "vitest";
import { mkdtempSync, rmSync, readFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  EtherMemoriesCore, openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04
} from "../../src/index.js";
import type { Result } from "../../src/index.js";
import { computeRevisionId } from "../../src/persistence/productionOperations.js";

const tmp = () => mkdtempSync(join(tmpdir(), "em-t3-guards-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });
const V04 = STORE_SCHEMA_VERSION_V04;
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}

describe("adjacent guard: diary mutations cannot bypass the v0.3 event-field restriction", () => {
  it("AG-D1: supported Core diary methods reject event fields on a default v0.3 Core (control)", () => {
    const core = new EtherMemoriesCore({ userId: "guards" });
    const add = core.addDiaryEntry({ content: "x", eventAt: "2026-12-10T00:00:00Z" });
    expect(add.ok).toBe(false);
    if (!add.ok) expect(add.error.code).toBe("INVALID_INPUT");
    const plain = value(core.addDiaryEntry({ content: "plain" }));
    const upd = core.updateDiary(plain.id, { eventAt: "2026-12-10T00:00:00Z" });
    expect(upd.ok).toBe(false);
    const clear = core.updateDiary(plain.id, { eventAt: null });
    expect(clear.ok).toBe(false);
  });

  it("AG-D2: durable v0.3 store rejects event semantics (control)", async () => {
    const dir = tmp();
    const em = value(await openDurableEtherMemories({ userId: "guards", directory: join(dir, "store"), durabilityGuarantee: DG }));
    const add = await em.addDiaryEntry({ content: "x", eventAt: "2026-12-10T00:00:00Z" }, createMutationId());
    expect(add.ok).toBe(false);
    const plain = value(await em.addDiaryEntry({ content: "plain" }, createMutationId()));
    const upd = await em.updateDiary(plain.id, { eventAt: "2026-12-10T00:00:00Z" }, createMutationId());
    expect(upd.ok).toBe(false);
    await em.close();
    cleanup(dir);
  });

  it("AG-D3: importData of a v0.3 snapshot carrying event fields fails closed (control)", () => {
    const core = new EtherMemoriesCore({ userId: "guards" });
    const raw = {
      schemaVersion: "ether.memory_store.v0.3",
      identity: { userId: "guards", createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z" },
      memoryNotes: [],
      diary: [{ id: "d1", content: "c", createdAt: "2026-01-01T00:00:00.000Z", updatedAt: "2026-01-01T00:00:00.000Z", eventAt: "2026-01-01T00:00:00.000Z", eventTimeProvenance: { kind: "caller_claimed" } }],
      graph: { nodes: [], edges: [] }
    };
    const res = core.importData(raw);
    expect(res.ok).toBe(false);
  });

  it("AG-D4: portable import rejects unknown fields instead of smuggling event fields (control)", async () => {
    const dir = tmp();
    const storagePath = join(dir, "s.json");
    const core = new EtherMemoriesCore({ userId: "guards", storagePath });
    const receipt = await core.importPortableRecords({
      records: [{
        schema: "ether.portable_record.v1", id: "p1", kind: "diary", text: "portable diary",
        citation: { ref: "diary:p1", kind: "diary", id: "p1" }, tags: [],
        createdAt: "2026-01-01T00:00:00.000Z", updatedAt: "2026-01-01T00:00:00.000Z",
        // Probing smuggling of an unknown field through portable transport:
        // accepted by the input type, rejected at runtime as MALFORMED_RECORD.
        eventAt: "2026-12-10T00:00:00.000Z"
      }]
    });
    // Portable validation is fail-closed on unknown fields: blocking issue, nothing imported.
    expect(receipt.issues.some(i => i.blocking && i.code === "MALFORMED_RECORD")).toBe(true);
    expect(receipt.imported).toBe(0);
    expect(core.exportData().diary).toEqual([]);
    cleanup(dir);
  });

  it("AG-D5: direct diary-module manipulation must not persist event fields into a v0.3 file", async () => {
    const dir = tmp();
    const storagePath = join(dir, "s.json");
    const core = new EtherMemoriesCore({ userId: "guards", storagePath });
    // Legacy Core exposes the diary module directly; probe whether save() persists
    // event semantics into a v0.3 file through that unsupported path.
    const added = core.diary.add({ content: "smuggled", eventAt: "2026-12-10T00:00:00Z" });
    expect(added.ok).toBe(true); // module is schema-agnostic; the persist boundary must refuse
    const saved = await core.save();
    expect(saved.ok).toBe(false); // RED pre-repair: save succeeds and writes a dishonest v0.3 file
    if (!saved.ok) expect(saved.error.code).toBe("INVALID_INPUT");
    cleanup(dir);
  });
});

describe("adjacent guard: Core note content updates cannot bypass T1 revision requirements on v0.4", () => {
  it("AG-N1: durable v0.4 updateMemory with changed content is refused (control)", async () => {
    const dir = tmp();
    const em = value(await openDurableEtherMemories({ userId: "guards", directory: join(dir, "store"), schemaVersion: V04, durabilityGuarantee: DG }));
    const note = value(await em.addMemory({ content: "v1" }, createMutationId()));
    const upd = await em.updateMemory(note.id, { content: "v2" }, createMutationId());
    expect(upd.ok).toBe(false);
    if (!upd.ok) expect(upd.error.code).toBe("CONFLICT");
    await em.close();
    cleanup(dir);
  });

  it("AG-N2: supported Core updateMemory cannot change content on a v0.4 opt-in Core", () => {
    const core = new EtherMemoriesCore({ userId: "guards", schemaVersion: V04 });
    const note = value(core.addMemory({ content: "v1" }));
    const upd = core.updateMemory(note.id, { content: "v2" });
    expect(upd.ok).toBe(false); // RED pre-repair: standalone Core changes content with no revision
    if (!upd.ok) expect(upd.error.code).toBe("CONFLICT");
    // Same-content no-op remains allowed (mirrors the durable guard semantics).
    const noop = core.updateMemory(note.id, { content: "v1" });
    expect(noop.ok).toBe(true);
    // Lifecycle-only updates remain allowed.
    const pin = core.updateMemory(note.id, { pinned: true });
    expect(pin.ok).toBe(true);
    // Default v0.3 Core legacy semantics unchanged (control).
    const legacy = new EtherMemoriesCore({ userId: "guards" });
    const legacyNote = value(legacy.addMemory({ content: "v1" }));
    expect(legacy.updateMemory(legacyNote.id, { content: "v2" }).ok).toBe(true);
  });

  it("AG-N3: importData refuses a v0.4 note whose content contradicts its revision chain head", () => {
    const core = new EtherMemoriesCore({ userId: "guards", schemaVersion: V04 });
    const origin = { kind: "created" };
    const headContent = "honest head";
    const revisionId = value(computeRevisionId("mem_a", origin, headContent));
    const raw = {
      schemaVersion: V04,
      identity: { userId: "guards", createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z" },
      memoryNotes: [{
        id: "mem_a", content: "DISHONEST content", tags: [], source: "user",
        provenance: { kind: "user_explicit" }, importance: 0.5, confidence: 0.75,
        pinned: false, status: "active",
        createdAt: "2026-01-01T00:00:00.000Z", updatedAt: "2026-01-01T00:00:00.000Z", metadata: {},
        lineageOrigin: origin,
        revisions: [{ revisionId, parent: origin, content: headContent, createdAt: "2026-01-02T00:00:00.000Z" }]
      }],
      diary: [], graph: { nodes: [], edges: [] }
    };
    const res = core.importData(raw);
    expect(res.ok).toBe(false); // RED pre-repair: structurally valid chain with contradictory content imports
  });

  it("AG-N4: opt-in Core save fails closed on structurally dishonest v0.4 state", async () => {
    const dir = tmp();
    const storagePath = join(dir, "s.json");
    // Build a chained note through the durable path, import it, then smuggle a
    // content change through the direct notes module (unsupported path).
    const dur = value(await openDurableEtherMemories({ userId: "guards", directory: join(dir, "store"), schemaVersion: V04, durabilityGuarantee: DG }));
    const dNote = value(await dur.addMemory({ content: "v1" }, createMutationId()));
    value(await dur.reviseMemory(dNote.id, { content: "v2" }, createMutationId()));
    const exported = value(dur.exportData());
    await dur.close();
    const core2 = new EtherMemoriesCore({ userId: "guards", storagePath, schemaVersion: V04 });
    expect(core2.importData(exported).ok).toBe(true);
    const smuggled = core2.notes.update(dNote.id, { content: "smuggled" });
    expect(smuggled.ok).toBe(true);
    const saved = await core2.save();
    expect(saved.ok).toBe(false); // RED pre-repair: dishonest v0.4 state persists
    cleanup(dir);
  });
});
