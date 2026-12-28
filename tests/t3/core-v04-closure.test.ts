// tests/t3/core-v04-closure.test.ts — bounded T2 Core compatibility closure check
// (owner-authorized under the T3 execution prompt, item 1: "Reproduce and, if
// demonstrated, repair the standalone v0.4 Core save/load compatibility defect").
//
// RED evidence (checkpoint b814fd8, pre-repair): reproduced at runtime with a
// disposable script — the explicit v0.4-opt-in Core SAVES its snapshot but LOAD
// fails with UNSUPPORTED_SCHEMA ("Unsupported snapshot schema: ether.memory_store.v0.4").
// CL-01 and CL-03 fail on that baseline; CL-02/CL-04 controls hold and must stay green.
//
// Repair (bounded): importData threads the EXPLICIT v0.4 opt-in into
// prepareSnapshot with an exact schema-match gate (no in-place conversion).
// The default v0.3 legacy import path is byte-for-byte unchanged and still
// fails closed on v0.4 (T0 reader matrix).
import { describe, it, expect } from "vitest";
import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  EtherMemoriesCore, openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04
} from "../../src/index.js";
import type { Result } from "../../src/index.js";

const tmp = () => mkdtempSync(join(tmpdir(), "em-t3-closure-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });
const V04 = STORE_SCHEMA_VERSION_V04;
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}
const normalized = (v: unknown) => JSON.parse(JSON.stringify(v));

describe("bounded T2 Core compatibility closure (T3 prompt item 1)", () => {
  it("CL-01: v0.4 opt-in Core round-trips its own save with T1 revisions and T2 event time intact", async () => {
    const dir = tmp();
    // Build revision-bearing v0.4 state through the durable path (where revisions are created).
    const dur = value(await openDurableEtherMemories({
      userId: "closure", directory: join(dir, "store"), schemaVersion: V04, durabilityGuarantee: DG
    }));
    const note = value(await dur.addMemory({ content: "v1" }, createMutationId()));
    const rev = value(await dur.reviseMemory(note.id, { content: "v2" }, createMutationId()));
    const diary = value(await dur.addDiaryEntry({ content: "dated", eventAt: "2026-12-10T00:00:00+10:00" }, createMutationId()));
    const undated = value(await dur.addDiaryEntry({ content: "undated" }, createMutationId()));
    const exported = value(dur.exportData());
    await dur.close();

    // Import into a standalone v0.4-opt-in Core, save, reload with a fresh Core.
    const storagePath = join(dir, "snapshot.json");
    const core = new EtherMemoriesCore({ userId: "closure", storagePath, schemaVersion: V04 });
    const imported = core.importData(exported);
    expect(imported.ok).toBe(true);
    if (!imported.ok) { cleanup(dir); return; }
    const saved = await core.save();
    expect(saved.ok).toBe(true);
    const core2 = new EtherMemoriesCore({ userId: "closure", storagePath, schemaVersion: V04 });
    const loaded = await core2.load();
    expect(loaded.ok).toBe(true); // RED on b814fd8: UNSUPPORTED_SCHEMA
    if (!loaded.ok) { cleanup(dir); return; }

    const after = core2.exportData();
    expect(normalized(after)).toEqual(normalized(exported));
    // T1 invariants: revision chain and lineage origin survive the round trip.
    const noteAfter = after.memoryNotes.find(n => n.id === note.id)!;
    expect(noteAfter.content).toBe("v2");
    expect(noteAfter.revisions?.map(r => r.revisionId)).toEqual([rev.revisionId]);
    expect(noteAfter.lineageOrigin?.kind).toBe("created");
    // T2 semantics: event claim + provenance survive; unknown stays unknown.
    const diaryAfter = after.diary.find(d => d.id === diary.id)!;
    expect(diaryAfter.eventAt?.toISOString()).toBe("2026-12-09T14:00:00.000Z");
    expect(diaryAfter.eventTimeProvenance).toEqual({ kind: "caller_claimed" });
    const undatedAfter = after.diary.find(d => d.id === undated.id)!;
    expect(undatedAfter.eventAt).toBeUndefined();
    expect("eventAt" in undatedAfter).toBe(false);
    cleanup(dir);
  });

  it("CL-02: reader matrix preserved — default Core fails closed on v0.4; v0.3 round-trip unchanged (control)", async () => {
    const dir = tmp();
    const storagePath = join(dir, "snapshot.json");
    const core4 = new EtherMemoriesCore({ userId: "closure", storagePath, schemaVersion: V04 });
    value(core4.addDiaryEntry({ content: "v04 file", eventAt: "2026-12-10T00:00:00Z" }));
    const saved = await core4.save();
    expect(saved.ok).toBe(true);
    // Default legacy Core must refuse the v0.4 file (T0 reader matrix).
    const legacy = new EtherMemoriesCore({ userId: "closure", storagePath });
    const refused = await legacy.load();
    expect(refused.ok).toBe(false);
    if (!refused.ok) expect(refused.error.code).toBe("UNSUPPORTED_SCHEMA");
    // Default v0.3 round-trip unchanged (control).
    const p3 = join(dir, "v3.json");
    const c3 = new EtherMemoriesCore({ userId: "closure", storagePath: p3 });
    value(c3.addMemory({ content: "legacy" }));
    expect((await c3.save()).ok).toBe(true);
    const c3b = new EtherMemoriesCore({ userId: "closure", storagePath: p3 });
    const l3 = await c3b.load();
    expect(l3.ok).toBe(true);
    expect(c3b.exportData().memoryNotes[0]?.content).toBe("legacy");
    cleanup(dir);
  });

  it("CL-03: no in-place schema conversion — v0.4 opt-in Core refuses a v0.3 file", async () => {
    const dir = tmp();
    const p3 = join(dir, "v3.json");
    const c3 = new EtherMemoriesCore({ userId: "closure", storagePath: p3 });
    value(c3.addMemory({ content: "legacy file" }));
    expect((await c3.save()).ok).toBe(true);
    const core4 = new EtherMemoriesCore({ userId: "closure", storagePath: p3, schemaVersion: V04 });
    const res = await core4.load();
    expect(res.ok).toBe(false); // RED on b814fd8: pre-repair this load SUCCEEDS (silent upgrade)
    if (!res.ok) expect(res.error.code).toBe("UNSUPPORTED_SCHEMA");
    cleanup(dir);
  });

  it("CL-04: loaded state is detached (control)", async () => {
    const dir = tmp();
    const storagePath = join(dir, "snapshot.json");
    const core = new EtherMemoriesCore({ userId: "closure", storagePath, schemaVersion: V04 });
    value(core.addDiaryEntry({ content: "detach", eventAt: "2026-12-10T00:00:00Z" }));
    expect((await core.save()).ok).toBe(true);
    const core2 = new EtherMemoriesCore({ userId: "closure", storagePath, schemaVersion: V04 });
    const loaded = await core2.load();
    expect(loaded.ok).toBe(true);
    if (!loaded.ok) { cleanup(dir); return; }
    const exported = core2.exportData();
    const entry = exported.diary[0]!;
    if (entry.eventAt) entry.eventAt.setTime(0);
    entry.content = "hacked";
    const again = core2.exportData();
    expect(again.diary[0]!.content).toBe("detach");
    expect(again.diary[0]!.eventAt?.toISOString()).toBe("2026-12-10T00:00:00.000Z");
    cleanup(dir);
  });
});
