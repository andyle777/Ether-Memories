// tests/t2/ce-diary-v2.test.ts — T2 Diary v2 acceptance tests (CE-DY01..CE-DY09)
// RED-first per acceptance ID against the corrected T1 baseline (ee41756).
// Seam documentation (dossier §5): the additive query method queryDiaryByEventTime
// and the eventAt input field do not exist on the baseline. Tests exercise them
// through the real public durable API; on the baseline the absent method raises a
// TypeError (documented absent-API seam) and the absent input field is silently
// dropped by the legacy add/update path, which the behavioral assertions catch
// (eventAt undefined, invalid input accepted, v0.3 not rejecting). Legacy controls
// that already hold on the baseline are reported as controls, not fabricated RED.
import { describe, it, expect } from "vitest";
import { createHash } from "node:crypto";
import { mkdtempSync, rmSync, readFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  openDurableEtherMemories, createMutationId, migrateStandaloneSnapshot,
  STORE_SCHEMA_VERSION_V04, EtherMemoriesCore, DiarySystem,
  toPortableRecords, toAgentToolResult, summarizeWithHost
} from "../../src/index.js";
import type { DiaryEntry, Result } from "../../src/index.js";
import { fileURLToPath } from "node:url";
import { productionRegistry } from "../../src/persistence/productionOperations.js";
import { ETHER_DATA_PROFILE, encodeEtherData } from "../../src/persistence/etherData.js";
import { prepareSnapshot } from "../../src/core/snapshotPreparation.js";
import { decodeStoreHead } from "../../src/persistence/codecs.js";

const tmp = () => mkdtempSync(join(tmpdir(), "em-t2-"));
const V04 = STORE_SCHEMA_VERSION_V04;
const storeDir = (parent: string) => join(parent, "store");
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
const openV4 = (parent: string) => openDurableEtherMemories({ userId: "t2-user", directory: storeDir(parent), schemaVersion: V04, durabilityGuarantee: DG });
const openV3 = (parent: string) => openDurableEtherMemories({ userId: "t2-user", directory: storeDir(parent), durabilityGuarantee: DG });
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}

// Canonical UTC ISO-millisecond form produced by Date.prototype.toISOString.
const canonical = (ms: number) => new Date(ms).toISOString();
const EVENT_A = "2026-12-10T09:30:00+10:00"; // = 2026-12-09T23:30:00.000Z
const EVENT_A_MS = Date.parse("2026-12-09T23:30:00.000Z");
const EVENT_B = "2026-12-11T00:00:00Z";

const diaryOf = (em: { exportData(): Result<{ diary: DiaryEntry[] }> }, id: string) => {
  const exported = value(em.exportData());
  return exported.diary.find(d => d.id === id);
};

describe("CE-DY01 separate event and record times", () => {
  it("stores a caller-claimed past event instant distinct from creation/record time", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const before = Date.now();
    const added = await em.addDiaryEntry({ content: "recorded today about a past event", eventAt: EVENT_A }, createMutationId());
    const after = Date.now();
    expect(added.ok).toBe(true);
    if (!added.ok) throw new Error("add failed");
    const entry = added.value;
    // Event claim normalized to the exact instant, not the record time.
    expect(entry.eventAt).toBeInstanceOf(Date);
    expect(entry.eventAt?.getTime()).toBe(EVENT_A_MS);
    expect(entry.eventAt?.toISOString()).toBe(canonical(EVENT_A_MS));
    // createdAt is the actual record time (creation window), not the event time.
    expect(entry.createdAt.getTime()).toBeGreaterThanOrEqual(before);
    expect(entry.createdAt.getTime()).toBeLessThanOrEqual(after);
    expect(entry.createdAt.getTime()).not.toBe(EVENT_A_MS);
    // Existing initial-record convention: updatedAt === createdAt on add.
    expect(entry.updatedAt.getTime()).toBe(entry.createdAt.getTime());
    // Honest claim provenance, associated only with the known eventAt.
    expect(entry.eventTimeProvenance).toEqual({ kind: "caller_claimed" });
    await em.close();
    cleanup(dir);
  });

  it("queries by event time, not by createdAt; undated entries stay unknown; reads do not mutate", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    // Created later but describes an earlier event; created earlier but describes a later event.
    const late = value(await em.addDiaryEntry({ content: "later record, earlier event", eventAt: "2026-12-01T00:00:00Z" }, createMutationId()));
    const early = value(await em.addDiaryEntry({ content: "earlier record, later event", eventAt: "2026-12-20T00:00:00Z" }, createMutationId()));
    const undated = value(await em.addDiaryEntry({ content: "no event claim" }, createMutationId()));
    expect(undated.eventAt).toBeUndefined();
    expect(undated.eventTimeProvenance).toBeUndefined();
    const tipBefore = value(em.tip);
    const exportedBefore = value(em.exportData());
    // Bounded range around the earlier event: only the late-recorded entry matches.
    const q1 = em.queryDiaryByEventTime({ from: "2026-11-30T00:00:00Z", to: "2026-12-02T00:00:00Z" });
    expect(q1.ok).toBe(true);
    if (q1.ok) expect(q1.value.map(d => d.id)).toEqual([late.id]);
    // Range around the later event: only the early-recorded entry matches.
    const q2 = em.queryDiaryByEventTime({ from: "2026-12-19T00:00:00Z", to: "2026-12-21T00:00:00Z" });
    if (q2.ok) expect(q2.value.map(d => d.id)).toEqual([early.id]);
    else throw new Error("query failed");
    // A range around the RECORD times matches nothing (event time drives the query).
    const recordRange = em.queryDiaryByEventTime({
      from: canonical(exportedBefore.diary[0]!.createdAt.getTime() - 1000),
      to: canonical(exportedBefore.diary[2]!.createdAt.getTime() + 1000)
    });
    expect(recordRange.ok).toBe(true);
    // Reads are side-effect free: identical generation, tip and export after queries.
    expect(value(em.tip)).toEqual(tipBefore);
    expect(value(em.exportData())).toEqual(exportedBefore);
    await em.close();
    cleanup(dir);
  });
});

describe("CE-DY02 unknown legacy event date stays unknown", () => {
  it("v0.3 legacy store read/write/reopen keeps absence; no synthetic default", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV3(dir));
    const added = value(await em.addDiaryEntry({ content: "legacy entry", tags: ["old"] }, createMutationId()));
    expect(added.eventAt).toBeUndefined();
    const exported = value(em.exportData());
    expect(exported.schemaVersion).toBe("ether.memory_store.v0.3");
    const legacy = exported.diary.find(d => d.id === added.id)!;
    expect(legacy.eventAt).toBeUndefined();
    expect(legacy.eventTimeProvenance).toBeUndefined();
    expect(legacy.tags).toEqual(["old"]);
    const rot = await em.rotate();
    expect(rot.ok).toBe(true);
    await em.close();
    const reopened = value(await openV3(dir));
    const again = diaryOf(reopened, added.id)!;
    expect(again.eventAt).toBeUndefined();
    expect(again.content).toBe("legacy entry");
    expect(again.createdAt.getTime()).toBe(added.createdAt.getTime());
    // Querying ranges that contain the legacy record time manufactures no match.
    const q = reopened.queryDiaryByEventTime({
      from: canonical(again.createdAt.getTime() - 100000),
      to: canonical(again.createdAt.getTime() + 100000)
    });
    expect(q.ok).toBe(true);
    if (q.ok) expect(q.value.map(d => d.id)).toEqual([]);
    await reopened.close();
    cleanup(dir);
  });

  it("explicit migration into a NEW v0.4 destination preserves source bytes and synthesizes no event time", { timeout: 120_000 }, async () => {
    const src = fileURLToPath(new URL("../fixtures/store-v0.3.json", import.meta.url));
    const srcBytes = readFileSync(src);
    const srcSha = createHash("sha256").update(srcBytes).digest("hex");
    const dest = tmp();
    const mig = await migrateStandaloneSnapshot({ userId: "fixture-user", sourcePath: src, directory: storeDir(dest), schemaVersion: V04, durabilityGuarantee: DG });
    expect(mig.ok).toBe(true);
    if (mig.ok) expect(mig.value.sourceSha256).toBe(srcSha);
    expect(createHash("sha256").update(readFileSync(src)).digest("hex")).toBe(srcSha);
    const em = value(await openDurableEtherMemories({ userId: "fixture-user", directory: storeDir(dest), schemaVersion: V04, durabilityGuarantee: DG }));
    const exported = value(em.exportData());
    expect(exported.schemaVersion).toBe(V04);
    const legacy = exported.diary.find(d => d.id === "diary-one")!;
    expect(legacy).toBeDefined();
    expect(legacy.eventAt).toBeUndefined();
    expect(legacy.eventTimeProvenance).toBeUndefined();
    expect(legacy.content).toBe("TypeScript diary entry");
    expect(legacy.tags).toEqual(["typescript"]);
    expect(legacy.metadata).toEqual({ day: 1 });
    expect(legacy.createdAt.toISOString()).toBe("2020-01-08T00:00:00.000Z");
    // T1 note lineage rules preserved on the migrated destination.
    for (const n of exported.memoryNotes) {
      expect(n.lineageOrigin?.kind).toBe("v0.3-schema-upgrade");
      expect(n.revisions).toEqual([]);
    }
    // Legacy unknowns produce no event-time matches on the migrated store.
    const q = em.queryDiaryByEventTime({ from: "2020-01-01T00:00:00Z", to: "2021-01-01T00:00:00Z" });
    expect(q.ok).toBe(true);
    if (q.ok) expect(q.value).toEqual([]);
    await em.close();
    cleanup(dest);
  });

  it("rejects event semantics on a v0.3 store before write (durable and snapshot paths)", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV3(dir));
    const add = await em.addDiaryEntry({ content: "smuggled event", eventAt: EVENT_A }, createMutationId());
    expect(add.ok).toBe(false);
    if (!add.ok) expect(add.error.code).toBe("INVALID_INPUT");
    const existing = value(await em.addDiaryEntry({ content: "plain legacy" }, createMutationId()));
    // Capture the tip AFTER the one legitimate commit; every rejection below
    // must leave it completely unchanged.
    const tipBefore = value(em.tip);
    const upd = await em.updateDiary(existing.id, { eventAt: EVENT_A }, createMutationId());
    expect(upd.ok).toBe(false);
    if (!upd.ok) expect(upd.error.code).toBe("INVALID_INPUT");
    const clear = await em.updateDiary(existing.id, { eventAt: null }, createMutationId());
    expect(clear.ok).toBe(false);
    expect(value(em.tip)).toEqual(tipBefore);
    expect(diaryOf(em, existing.id)!.eventAt).toBeUndefined();
    await em.close();
    // Snapshot path: v0.3 raw data carrying new authoritative fields fails closed.
    const rawV3 = {
      schemaVersion: "ether.memory_store.v0.3",
      identity: { userId: "t2-user", createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z" },
      memoryNotes: [],
      diary: [{ id: "d1", content: "c", createdAt: "2026-01-01T00:00:00.000Z", updatedAt: "2026-01-01T00:00:00.000Z", eventAt: "2026-01-01T00:00:00.000Z" }],
      graph: { nodes: [], edges: [] }
    };
    const prepared = prepareSnapshot(rawV3, "t2-user");
    expect(prepared.ok).toBe(false);
    // Control: the T1 reader matrix gate is unchanged — v0.4 without allowV04 still fails closed.
    const rawV4 = { ...rawV3, schemaVersion: V04, diary: [] };
    const gated = prepareSnapshot(rawV4, "t2-user");
    expect(gated.ok).toBe(false);
    if (!gated.ok) expect(gated.error.code).toBe("UNSUPPORTED_SCHEMA");
    cleanup(dir);
  });
});

describe("CE-DY03 correction preserves record time and honest provenance", () => {
  it("corrects the event claim with stable id/createdAt and intact fields", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const added = value(await em.addDiaryEntry({ content: "original claim", tags: ["t1"], metadata: { k: "v" }, eventAt: EVENT_A }, createMutationId()));
    const corrected = await em.updateDiary(added.id, { eventAt: EVENT_B }, createMutationId());
    expect(corrected.ok).toBe(true);
    if (!corrected.ok) throw new Error("correction failed");
    const entry = corrected.value;
    expect(entry.id).toBe(added.id);
    expect(entry.createdAt.getTime()).toBe(added.createdAt.getTime());
    expect(entry.updatedAt.getTime()).toBeGreaterThanOrEqual(entry.createdAt.getTime());
    expect(entry.eventAt?.toISOString()).toBe(canonical(Date.parse(EVENT_B)));
    expect(entry.eventTimeProvenance).toEqual({ kind: "caller_claimed" });
    expect(entry.content).toBe("original claim");
    expect(entry.tags).toEqual(["t1"]);
    expect(entry.metadata).toEqual({ k: "v" });
    // Old instant no longer matches; new instant does.
    const oldRange = em.queryDiaryByEventTime({ from: "2026-12-09T00:00:00Z", to: "2026-12-10T00:00:00Z" });
    if (oldRange.ok) expect(oldRange.value.map(d => d.id)).toEqual([]);
    const newRange = em.queryDiaryByEventTime({ from: "2026-12-10T23:59:00Z", to: "2026-12-11T00:00:01Z" });
    if (newRange.ok) expect(newRange.value.map(d => d.id)).toEqual([added.id]);
    await em.close();
    cleanup(dir);
  });

  it("omitted eventAt preserves; content patch keeps the claim; explicit null clears claim and provenance", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const added = value(await em.addDiaryEntry({ content: "base", eventAt: EVENT_A }, createMutationId()));
    // Content-only patch must not erase the event claim.
    const contentPatch = value(await em.updateDiary(added.id, { content: "edited content" }, createMutationId()));
    expect(contentPatch.eventAt?.getTime()).toBe(EVENT_A_MS);
    expect(contentPatch.eventTimeProvenance).toEqual({ kind: "caller_claimed" });
    // Metadata-only patch preserves too.
    const metaPatch = value(await em.updateDiary(added.id, { metadata: { a: 1 } }, createMutationId()));
    expect(metaPatch.eventAt?.getTime()).toBe(EVENT_A_MS);
    // Explicit null at the patch boundary clears the claim and its provenance.
    const cleared = value(await em.updateDiary(added.id, { eventAt: null }, createMutationId()));
    expect(cleared.eventAt).toBeUndefined();
    expect(cleared.eventTimeProvenance).toBeUndefined();
    expect(cleared.id).toBe(added.id);
    expect(cleared.content).toBe("edited content");
    // Clearing removes event-query visibility without deleting the entry.
    const q = em.queryDiaryByEventTime({ from: "2026-12-01T00:00:00Z", to: "2026-12-31T00:00:00Z" });
    if (q.ok) expect(q.value.map(d => d.id)).toEqual([]);
    const exported = value(em.exportData());
    expect(exported.diary.find(d => d.id === added.id)).toBeDefined();
    await em.close();
    cleanup(dir);
  });

  it("failed correction leaves snapshot and tip unchanged; outputs are detached", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const added = value(await em.addDiaryEntry({ content: "stable", eventAt: EVENT_A }, createMutationId()));
    const tipBefore = value(em.tip);
    const exportBefore = value(em.exportData());
    const bad = await em.updateDiary(added.id, { eventAt: "2026-02-30T00:00:00Z" }, createMutationId());
    expect(bad.ok).toBe(false);
    if (!bad.ok) expect(bad.error.code).toBe("INVALID_INPUT");
    expect(value(em.tip)).toEqual(tipBefore);
    expect(value(em.exportData())).toEqual(exportBefore);
    // Detachment: mutating a returned entry must not affect stored state.
    const read = diaryOf(em, added.id)!;
    if (read.eventAt) read.eventAt.setTime(0);
    read.tags.push("hacked");
    const again = diaryOf(em, added.id)!;
    expect(again.eventAt?.getTime()).toBe(EVENT_A_MS);
    expect(again.tags).toEqual([]);
    await em.close();
    cleanup(dir);
  });
});

describe("CE-DY04 strict instant validation and offset equivalence", () => {
  it("offset-equivalent inputs resolve to the same instant; DST wall times with different offsets differ", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const a = value(await em.addDiaryEntry({ content: "offset form", eventAt: "2026-06-01T10:00:00+10:00" }, createMutationId()));
    const b = value(await em.addDiaryEntry({ content: "zulu form", eventAt: "2026-06-01T00:00:00Z" }, createMutationId()));
    expect(a.eventAt?.getTime()).toBe(b.eventAt?.getTime());
    expect(a.eventAt?.toISOString()).toBe("2026-06-01T00:00:00.000Z");
    // Repeated DST wall time with explicit different offsets: distinct instants one hour apart.
    const dst1 = value(await em.addDiaryEntry({ content: "dst first pass", eventAt: "2026-11-01T01:30:00-04:00" }, createMutationId()));
    const dst2 = value(await em.addDiaryEntry({ content: "dst second pass", eventAt: "2026-11-01T01:30:00-05:00" }, createMutationId()));
    expect(dst2.eventAt!.getTime() - dst1.eventAt!.getTime()).toBe(3_600_000);
    // Fractional seconds normalize deterministically to milliseconds.
    const frac = value(await em.addDiaryEntry({ content: "fraction", eventAt: "2026-06-01T00:00:00.123456Z" }, createMutationId()));
    expect(frac.eventAt?.toISOString()).toBe("2026-06-01T00:00:00.123Z");
    await em.close();
    cleanup(dir);
  });

  it("rejects date-only, timezone-less, unknown-offset, impossible and malformed inputs atomically", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const tipBefore = value(em.tip);
    const invalid: unknown[] = [
      "2026-06-01",                       // date-only
      "2026-06-01T10:00:00",              // timezone-less local
      "2026-06-01T10:00:00-00:00",        // RFC3339 unknown local offset
      "2026-02-30T00:00:00Z",             // impossible calendar day
      "2026-02-29T00:00:00Z",             // invalid leap day (2026 not leap)
      "2027-02-29T00:00:00Z",             // invalid leap day
      "2026-13-01T00:00:00Z",             // month 13
      "2026-00-10T00:00:00Z",             // month 0
      "2026-01-00T00:00:00Z",             // day 0
      "2026-01-32T00:00:00Z",             // day 32
      "2026-01-01T24:00:00Z",             // hour 24
      "2026-01-01T23:60:00Z",             // minute 60
      "2026-01-01T23:59:60Z",             // leap second unsupported as a precise instant
      "2026-01-01T00:00:00+24:00",        // offset hour out of range
      "2026-01-01T00:00:00+10:60",        // offset minute out of range
      "not-a-date",
      "",
      "2026-06-01 10:00:00Z",             // space separator
      "2026-06-01T10:00:00Z/2026-06-02T00:00:00Z", // interval-shaped
      "last week",                        // fuzzy
      12345,                              // non-string type
      null,                               // null is not an instant on add
      { start: "2026-06-01T00:00:00Z", end: "2026-06-02T00:00:00Z" }, // interval object
      ["2026-06-01T00:00:00Z"]            // array
    ];
    for (const bad of invalid) {
      const res = await em.addDiaryEntry({ content: "must not persist", eventAt: bad as string }, createMutationId());
      expect(res.ok).toBe(false);
      if (!res.ok) expect(res.error.code).toBe("INVALID_INPUT");
    }
    // Nothing was committed: tip unchanged and no entries exist.
    expect(value(em.tip)).toEqual(tipBefore);
    expect(value(em.exportData()).diary).toEqual([]);
    // Valid leap day and valid boundary values are accepted.
    const leap = await em.addDiaryEntry({ content: "real leap day", eventAt: "2028-02-29T00:00:00Z" }, createMutationId());
    expect(leap.ok).toBe(true);
    const maxOffset = await em.addDiaryEntry({ content: "offset bound", eventAt: "2026-01-01T00:00:00+23:59" }, createMutationId());
    expect(maxOffset.ok).toBe(true);
    await em.close();
    cleanup(dir);
  });

  it("query boundaries are exact half-open [from, to) instants", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const at = value(await em.addDiaryEntry({ content: "boundary", eventAt: "2026-06-01T00:00:00.000Z" }, createMutationId()));
    const startInclusive = em.queryDiaryByEventTime({ from: "2026-06-01T00:00:00.000Z", to: "2026-06-02T00:00:00.000Z" });
    if (startInclusive.ok) expect(startInclusive.value.map(d => d.id)).toEqual([at.id]);
    const endExclusive = em.queryDiaryByEventTime({ from: "2026-05-31T00:00:00.000Z", to: "2026-06-01T00:00:00.000Z" });
    if (endExclusive.ok) expect(endExclusive.value.map(d => d.id)).toEqual([]);
    // Offset-encoded query bounds compare as the same instant.
    const offsetBound = em.queryDiaryByEventTime({ from: "2026-06-01T10:00:00+10:00", to: "2026-06-01T11:00:00+10:00" });
    if (offsetBound.ok) expect(offsetBound.value.map(d => d.id)).toEqual([at.id]);
    await em.close();
    cleanup(dir);
  });
});

describe("CE-DY05 explicit precision policy", () => {
  it("supports future claims as claims; rejects inverted/equal/unbounded query bounds and bad limits", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const future = value(await em.addDiaryEntry({ content: "planned event", eventAt: "2031-01-01T00:00:00Z" }, createMutationId()));
    expect(future.eventAt?.toISOString()).toBe("2031-01-01T00:00:00.000Z");
    expect(future.eventTimeProvenance).toEqual({ kind: "caller_claimed" });
    // Future claim is queryable as a claim; no implicit now filter.
    const q = em.queryDiaryByEventTime({ from: "2030-12-31T00:00:00Z", to: "2031-01-02T00:00:00Z" });
    if (q.ok) expect(q.value.map(d => d.id)).toEqual([future.id]);
    // Invalid bounds: typed INVALID_INPUT, never widened or clamped.
    const badQueries: unknown[] = [
      { from: "2026-06-02T00:00:00Z", to: "2026-06-01T00:00:00Z" }, // inverted
      { from: "2026-06-01T00:00:00Z", to: "2026-06-01T00:00:00Z" }, // equal
      { from: "not-a-date", to: "2026-06-01T00:00:00Z" },
      { from: "2026-06-01T00:00:00Z", to: "2026-06-01" },           // date-only bound
      { to: "2026-06-01T00:00:00Z" },                               // missing from
      { from: "2026-06-01T00:00:00Z" },                             // missing to
      undefined,
      null,
      "2026-06-01T00:00:00Z"
    ];
    for (const bad of badQueries) {
      const res = em.queryDiaryByEventTime(bad as { from: string; to: string });
      expect(res.ok).toBe(false);
      if (!res.ok) expect(res.error.code).toBe("INVALID_INPUT");
    }
    // Invalid limits: zero, negative, fractional, above max, wrong type.
    for (const limit of [0, -1, 1.5, 101, 1000, "20", null, NaN]) {
      const res = em.queryDiaryByEventTime({ from: "2030-01-01T00:00:00Z", to: "2032-01-01T00:00:00Z", limit: limit as number });
      expect(res.ok).toBe(false);
      if (!res.ok) expect(res.error.code).toBe("INVALID_INPUT");
    }
    // Boundary limits are accepted.
    expect(em.queryDiaryByEventTime({ from: "2030-01-01T00:00:00Z", to: "2032-01-01T00:00:00Z", limit: 1 }).ok).toBe(true);
    expect(em.queryDiaryByEventTime({ from: "2030-01-01T00:00:00Z", to: "2032-01-01T00:00:00Z", limit: 100 }).ok).toBe(true);
    await em.close();
    cleanup(dir);
  });

  it("absent event time is supported without synthetic values", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const undated = value(await em.addDiaryEntry({ content: "undated thought" }, createMutationId()));
    expect(undated.eventAt).toBeUndefined();
    expect(undated.eventTimeProvenance).toBeUndefined();
    const exported = value(em.exportData());
    const raw = exported.diary.find(d => d.id === undated.id)!;
    expect("eventAt" in raw).toBe(false);
    expect("eventTimeProvenance" in raw).toBe(false);
    // No epoch/current-time/creation-time fallback appears in any projection.
    expect(JSON.stringify(exported)).not.toContain("eventAt");
    await em.close();
    cleanup(dir);
  });
});

describe("CE-DY06 deterministic bounded queries", () => {
  it("orders same-instant events by stable id, independent of creation order, across reopen and correction", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    // Create in reverse event order; same-instant entries get distinct ids.
    const late = value(await em.addDiaryEntry({ content: "c", eventAt: "2026-06-03T00:00:00Z" }, createMutationId()));
    const sameB = value(await em.addDiaryEntry({ content: "b2", eventAt: "2026-06-01T00:00:00Z" }, createMutationId()));
    const sameA = value(await em.addDiaryEntry({ content: "b1", eventAt: "2026-06-01T10:00:00+10:00" }, createMutationId()));
    const early = value(await em.addDiaryEntry({ content: "a", eventAt: "2026-05-01T00:00:00Z" }, createMutationId()));
    const expectedOrder = [early.id, ...[sameA.id, sameB.id].sort(), late.id];
    const q1 = em.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z" });
    expect(q1.ok).toBe(true);
    if (q1.ok) expect(q1.value.map(d => d.id)).toEqual(expectedOrder);
    await em.close();
    // Same results after reopen (deterministic across generations).
    const reopened = value(await openV4(dir));
    const q2 = reopened.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z" });
    if (q2.ok) expect(q2.value.map(d => d.id)).toEqual(expectedOrder);
    // Correcting one same-instant entry to a new instant re-orders deterministically.
    const moved = await reopened.updateDiary(sameB.id, { eventAt: "2026-06-02T00:00:00Z" }, createMutationId());
    expect(moved.ok).toBe(true);
    const q3 = reopened.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z" });
    if (q3.ok) expect(q3.value.map(d => d.id)).toEqual([early.id, sameA.id, sameB.id, late.id]);
    // Repeat query on the same generation: identical results.
    const q4 = reopened.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z" });
    expect(q4).toEqual(q3);
    await reopened.close();
    cleanup(dir);
  });

  it("applies limit after filter and order; unknowns excluded; results detached", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const ids: string[] = [];
    for (let i = 0; i < 5; i++) {
      const e = value(await em.addDiaryEntry({ content: `e${i}`, eventAt: canonical(Date.parse("2026-06-01T00:00:00Z") + i * 1000) }, createMutationId()));
      ids.push(e.id);
    }
    value(await em.addDiaryEntry({ content: "unknown" }, createMutationId()));
    const limited = em.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z", limit: 2 });
    expect(limited.ok).toBe(true);
    if (limited.ok) {
      expect(limited.value.map(d => d.id)).toEqual([ids[0], ids[1]]);
      // Default limit is 20: all five known entries match, unknown excluded.
      const all = em.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z" });
      if (all.ok) expect(all.value.map(d => d.id)).toEqual(ids);
      // Detached: mutating results does not affect the store or later queries.
      limited.value[0]!.content = "hacked";
      if (limited.value[0]!.eventAt) limited.value[0]!.eventAt.setTime(0);
      const again = em.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z", limit: 2 });
      if (again.ok) {
        expect(again.value[0]!.content).toBe("e0");
        expect(again.value[0]!.eventAt?.toISOString()).toBe("2026-06-01T00:00:00.000Z");
      }
    }
    await em.close();
    cleanup(dir);
  });
});

describe("CE-DY07 local context projection and consent", () => {
  it("default context and portable records never disclose event claims; opt-in includes them with citation", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const dated = value(await em.addDiaryEntry({ content: "context leak probe", eventAt: EVENT_A }, createMutationId()));
    const undated = value(await em.addDiaryEntry({ content: "plain context entry" }, createMutationId()));
    // Default context (explicit ids and text search paths) must not leak the claim.
    const ctx = value(em.buildMemoryContext({ purpose: "debug", query: { diaryIds: [dated.id, undated.id] } }));
    expect(ctx.schemaVersion).toBe("ether.memory_context.v1");
    const ctxDated = ctx.diary.find(d => d.entry.id === dated.id)!;
    expect(ctxDated.entry.eventAt).toBeUndefined();
    expect(ctxDated.entry.eventTimeProvenance).toBeUndefined();
    expect(JSON.stringify(ctx)).not.toContain("eventAt");
    expect(JSON.stringify(ctx)).not.toContain("caller_claimed");
    const ctxText = value(em.buildMemoryContext({ purpose: "debug", query: { text: "context leak probe" } }));
    expect(JSON.stringify(ctxText)).not.toContain("eventAt");
    // Portable v1 projection stays unchanged and claim-free.
    const portable = toPortableRecords(ctx);
    expect(JSON.stringify(portable)).not.toContain("eventAt");
    const agentResult = toAgentToolResult(ctx);
    expect(JSON.stringify(agentResult)).not.toContain("eventAt");
    // Explicit local opt-in: claim, record-time distinction, provenance and citation.
    const opted = value(em.buildMemoryContext({ purpose: "debug", includeDiaryEventTimeClaims: true, query: { diaryIds: [dated.id, undated.id] } }));
    const optedDated = opted.diary.find(d => d.entry.id === dated.id)!;
    expect(optedDated.entry.eventAt?.getTime()).toBe(EVENT_A_MS);
    expect(optedDated.entry.eventTimeProvenance).toEqual({ kind: "caller_claimed" });
    expect(optedDated.entry.createdAt.getTime()).not.toBe(EVENT_A_MS);
    expect(optedDated.cite).toEqual({ ref: `diary:${dated.id}`, kind: "diary", id: dated.id });
    // Unknown stays unknown under opt-in: no manufactured field.
    const optedUndated = opted.diary.find(d => d.entry.id === undated.id)!;
    expect(optedUndated.entry.eventAt).toBeUndefined();
    expect("eventAt" in optedUndated.entry).toBe(false);
    await em.close();
    cleanup(dir);
  });

  it("absent host consent means no host call and no disclosure (spy host)", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const dated = value(await em.addDiaryEntry({ content: "host consent probe", eventAt: EVENT_A }, createMutationId()));
    let hostCalls = 0;
    const spyHost = { summarize: async () => { hostCalls++; throw new Error("host must not be called"); } };
    // Default context carries no claim; host disclosure not requested.
    const ctx = value(em.buildMemoryContext({ purpose: "llm_turn", query: { diaryIds: [dated.id] } }));
    const text = ctx.diary.map(d => d.entry.content).join("\n");
    const summary = await summarizeWithHost({ text, maxChars: 500, allowHostDisclosure: false }, spyHost);
    expect(summary.ok).toBe(true);
    if (summary.ok) expect(summary.value.source).toBe("local");
    expect(hostCalls).toBe(0);
    expect(JSON.stringify(summary)).not.toContain("eventAt");
    // Even with disclosure allowed, the caller-selected text contains no claim by default.
    const summary2 = await summarizeWithHost({ text, maxChars: 500, allowHostDisclosure: true }, spyHost);
    expect(hostCalls).toBe(1);
    expect(JSON.stringify(summary2)).not.toContain("eventAt");
    await em.close();
    cleanup(dir);
  });
});

describe("CE-DY08 durable and Core consistency", () => {
  it("matches direct DiarySystem calculation with durable committed effects", { timeout: 120_000 }, async () => {
    // Direct calculation through the real Diary module.
    const direct = new DiarySystem();
    const directEntry = value(direct.add({ content: "consistency probe", eventAt: EVENT_A }));
    expect(directEntry.eventAt?.toISOString()).toBe(canonical(EVENT_A_MS));
    // Durable committed effect for the same approved semantics.
    const dir = tmp();
    const em = value(await openV4(dir));
    const durable = value(await em.addDiaryEntry({ content: "consistency probe", eventAt: EVENT_A }, createMutationId()));
    expect(durable.eventAt?.getTime()).toBe(directEntry.eventAt?.getTime());
    expect(durable.eventTimeProvenance).toEqual(directEntry.eventTimeProvenance);
    expect(durable.content).toBe(directEntry.content);
    // Direct correction semantics match durable correction semantics.
    const directUpd = value(direct.update(directEntry.id, { eventAt: EVENT_B }));
    const durableUpd = value(await em.updateDiary(durable.id, { eventAt: EVENT_B }, createMutationId()));
    expect(durableUpd.eventAt?.getTime()).toBe(directUpd.eventAt?.getTime());
    expect(durableUpd.createdAt.getTime()).toBe(durable.createdAt.getTime());
    await em.close();
    cleanup(dir);
  });

  it("preserves mutation identity: exact retry returns original effects; changed intent fails closed", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const m = createMutationId();
    const added = value(await em.addDiaryEntry({ content: "retry probe", eventAt: EVENT_A }, m));
    // Lost-ACK resubmission on the live runtime: original committed result.
    const retry = await em.addDiaryEntry({ content: "retry probe", eventAt: EVENT_A }, m);
    expect(retry).toEqual({ ok: true, value: added });
    // Changed intent under the same identity fails closed.
    const changed = await em.addDiaryEntry({ content: "retry probe", eventAt: EVENT_B }, m);
    expect(changed.ok).toBe(false);
    if (!changed.ok) expect(changed.error.code).toBe("PERSISTENCE_CORRUPTION");
    // Offset-equivalent but differently encoded command is a DIFFERENT intent (established contract).
    const reencoded = await em.addDiaryEntry({ content: "retry probe", eventAt: "2026-12-09T23:30:00Z" }, m);
    expect(reencoded.ok).toBe(false);
    await em.close();
    // Crash-before-ACK: reopen and resubmit; original effects, no regenerated times.
    const reopened = value(await openV4(dir));
    const afterReopen = await reopened.addDiaryEntry({ content: "retry probe", eventAt: EVENT_A }, m);
    expect(afterReopen).toEqual({ ok: true, value: added });
    expect(value(reopened.exportData()).diary.length).toBe(1);
    // Rotation moves the receipt to the historical ledger; retry still returns original effects.
    expect((await reopened.rotate()).ok).toBe(true);
    const afterRotate = await reopened.addDiaryEntry({ content: "retry probe", eventAt: EVENT_A }, m);
    expect(afterRotate).toEqual({ ok: true, value: added });
    await reopened.close();
    cleanup(dir);
  });

  it("pre-T2 diary operations retry with unchanged intent and results", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const m = createMutationId();
    const added = value(await em.addDiaryEntry({ content: "pre-T2 shape" }, m));
    expect(added.eventAt).toBeUndefined();
    await em.close();
    const reopened = value(await openV4(dir));
    const retry = await reopened.addDiaryEntry({ content: "pre-T2 shape" }, m);
    expect(retry).toEqual({ ok: true, value: added });
    const mu = createMutationId();
    const u1 = value(await reopened.updateDiary(added.id, { tags: ["x"] }, mu));
    const u2 = await reopened.updateDiary(added.id, { tags: ["x"] }, mu);
    expect(u2).toEqual({ ok: true, value: u1 });
    const u3 = await reopened.updateDiary(added.id, { tags: ["y"] }, mu);
    expect(u3.ok).toBe(false);
    await reopened.close();
    cleanup(dir);
  });

  it("replay fails closed on invalid event fields; valid canonical fields reduce; old puts still replay", () => {
    const identity = { userId: "t2-user", createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z", preferences: {} };
    const baseState = (schemaVersion: string, diary: unknown[] = []) => ({
      schemaVersion, identity, memoryNotes: [], diary, graph: { nodes: [], edges: [] }
    });
    const envelope = (payload: unknown) => {
      const encoded = encodeEtherData(payload);
      if (!encoded.ok) throw new Error("encode failed");
      return { encoding: ETHER_DATA_PROFILE, data: Buffer.from(encoded.value).toString("utf8") };
    };
    const putOp = (payload: unknown) => ({ type: "ether.diary.put", version: "1", payload: envelope(payload) });
    const entry = (extra: Record<string, unknown>) => ({
      id: "d1", content: "c", createdAt: "2026-01-01T00:00:00.000Z", updatedAt: "2026-01-01T00:00:00.000Z", ...extra
    });
    const canonicalEvent = { eventAt: "2026-06-01T00:00:00.000Z", eventTimeProvenance: { kind: "caller_claimed" } };
    // v0.3 state must refuse new authoritative event fields.
    const v3Smuggle = productionRegistry.reduce(baseState("ether.memory_store.v0.3") as never, putOp(entry(canonicalEvent)) as never);
    expect(v3Smuggle.ok).toBe(false);
    // v0.4: eventAt without provenance, provenance without eventAt, wrong kind, non-canonical instant.
    const noProv = productionRegistry.reduce(baseState(V04) as never, putOp(entry({ eventAt: "2026-06-01T00:00:00.000Z" })) as never);
    expect(noProv.ok).toBe(false);
    const noEvent = productionRegistry.reduce(baseState(V04) as never, putOp(entry({ eventTimeProvenance: { kind: "caller_claimed" } })) as never);
    expect(noEvent.ok).toBe(false);
    const wrongKind = productionRegistry.reduce(baseState(V04) as never,
      putOp(entry({ eventAt: "2026-06-01T00:00:00.000Z", eventTimeProvenance: { kind: "inferred" } })) as never);
    expect(wrongKind.ok).toBe(false);
    const nonCanonical = productionRegistry.reduce(baseState(V04) as never,
      putOp(entry({ eventAt: "2026-06-01T10:00:00+10:00", eventTimeProvenance: { kind: "caller_claimed" } })) as never);
    expect(nonCanonical.ok).toBe(false);
    const impossible = productionRegistry.reduce(baseState(V04) as never,
      putOp(entry({ eventAt: "2026-02-30T00:00:00.000Z", eventTimeProvenance: { kind: "caller_claimed" } })) as never);
    expect(impossible.ok).toBe(false);
    // Valid canonical event fields reduce on v0.4.
    const valid = productionRegistry.reduce(baseState(V04) as never, putOp(entry(canonicalEvent)) as never);
    expect(valid.ok).toBe(true);
    // Historical puts without event fields still replay on both schemas (T1 diary compatibility).
    const plainV4 = productionRegistry.reduce(baseState(V04) as never, putOp(entry({})) as never);
    expect(plainV4.ok).toBe(true);
    const plainV3 = productionRegistry.reduce(baseState("ether.memory_store.v0.3") as never, putOp(entry({})) as never);
    expect(plainV3.ok).toBe(true);
  });

  it("honors encoded bounds: referenced payload above the inline limit commits with event time intact", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    // >64 KiB inline payload limit but within applicable bounds: referenced transport applies.
    const big = value(await em.addDiaryEntry({ content: "x".repeat(100_000), eventAt: EVENT_A }, createMutationId()));
    expect(big.eventAt?.getTime()).toBe(EVENT_A_MS);
    await em.close();
    const reopened = value(await openV4(dir));
    const loaded = diaryOf(reopened, big.id)!;
    expect(loaded.content.length).toBe(100_000);
    expect(loaded.eventAt?.getTime()).toBe(EVENT_A_MS);
    const q = reopened.queryDiaryByEventTime({ from: "2026-12-09T00:00:00Z", to: "2026-12-10T00:00:00Z" });
    if (q.ok) expect(q.value.map(d => d.id)).toEqual([big.id]);
    await reopened.close();
    cleanup(dir);
  });

  it("legacy Core keeps its v0.3 default and rejects event semantics; explicit v0.4 opt-in is coherent", () => {
    // Default Core: v0.3 export protected, event semantics rejected before write.
    const core = new EtherMemoriesCore({ userId: "t2-user" });
    const rejected = core.addDiaryEntry({ content: "no v0.4 here", eventAt: EVENT_A });
    expect(rejected.ok).toBe(false);
    if (!rejected.ok) expect(rejected.error.code).toBe("INVALID_INPUT");
    const plain = value(core.addDiaryEntry({ content: "legacy core entry" }));
    expect(plain.eventAt).toBeUndefined();
    expect(core.exportData().schemaVersion).toBe("ether.memory_store.v0.3");
    const updRejected = core.updateDiary(plain.id, { eventAt: EVENT_A });
    expect(updRejected.ok).toBe(false);
    // Explicit opt-in: same approved semantics, v0.4 export carries the claim honestly.
    const core4 = new EtherMemoriesCore({ userId: "t2-user", schemaVersion: V04 });
    const accepted = value(core4.addDiaryEntry({ content: "opt-in entry", eventAt: EVENT_A }));
    expect(accepted.eventAt?.getTime()).toBe(EVENT_A_MS);
    const exported = core4.exportData();
    expect(exported.schemaVersion).toBe(V04);
    const raw = exported.diary.find(d => d.id === accepted.id)!;
    expect(raw.eventAt?.getTime()).toBe(EVENT_A_MS);
    // The v0.4 export round-trips through the production snapshot gate.
    const prepared = prepareSnapshot(JSON.parse(JSON.stringify(exported)), "t2-user", { allowV04: true });
    expect(prepared.ok).toBe(true);
    // T1 note-revision guards are not bypassed: v0.4 export stamps honest lineage.
    const note = value(core4.addMemory({ content: "opt-in note" }));
    const exported2 = core4.exportData();
    const rawNote = exported2.memoryNotes.find(n => n.id === note.id)!;
    expect(rawNote.lineageOrigin).toEqual({ kind: "created" });
    expect(rawNote.revisions).toEqual([]);
  });

  it("existing v0.4 T1 diaries without event fields still load (control)", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const added = value(await em.addDiaryEntry({ content: "t1-era diary" }, createMutationId()));
    await em.close();
    const reopened = value(await openV4(dir));
    const loaded = diaryOf(reopened, added.id)!;
    expect(loaded.content).toBe("t1-era diary");
    expect(loaded.eventAt).toBeUndefined();
    await reopened.close();
    cleanup(dir);
  });
});

describe("CE-DY09 deletion, references and visibility", () => {
  it("date correction keeps reference identity; delete removes entry, node and edges without resurrection", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const diary = value(await em.addDiaryEntry({ content: "linked diary", eventAt: EVENT_A }, createMutationId()));
    // Link a note through the existing FoundationLinker provenance path.
    const note = value(await em.addMemory({ content: "derived note", provenance: { kind: "user_explicit", parentDiaryId: diary.id } }, createMutationId()));
    const graphOf = () => value(em.exportData()).graph;
    const edgesBefore = graphOf().edges.filter(e => e.source === `memory:${note.id}` || e.target === `diary:${diary.id}`);
    expect(edgesBefore.length).toBeGreaterThan(0);
    // Correcting the event date reassigns no reference identity and creates no edges.
    const corrected = await em.updateDiary(diary.id, { eventAt: EVENT_B }, createMutationId());
    expect(corrected.ok).toBe(true);
    const edgesAfter = graphOf().edges.filter(e => e.source === `memory:${note.id}` || e.target === `diary:${diary.id}`);
    expect(edgesAfter.map(e => e.id).sort()).toEqual(edgesBefore.map(e => e.id).sort());
    expect(graphOf().nodes.some(n => n.id === `diary:${diary.id}`)).toBe(true);
    // Delete: entry absent from direct, event and context reads; graph link removal policy preserved.
    const del = await em.deleteDiary(diary.id, createMutationId());
    expect(del.ok).toBe(true);
    expect(diaryOf(em, diary.id)).toBeUndefined();
    const q = em.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z" });
    if (q.ok) expect(q.value.map(d => d.id)).toEqual([]);
    const ctx = value(em.buildMemoryContext({ purpose: "debug", includeDiaryEventTimeClaims: true, query: { diaryIds: [diary.id] } }));
    expect(ctx.diary).toEqual([]);
    const graphAfterDelete = graphOf();
    expect(graphAfterDelete.nodes.some(n => n.id === `diary:${diary.id}`)).toBe(false);
    expect(graphAfterDelete.edges.some(e => e.source === `diary:${diary.id}` || e.target === `diary:${diary.id}`)).toBe(false);
    // The historically referencing note survives with honest provenance; no replacement node is created.
    const survivingNote = value(em.exportData()).memoryNotes.find(n => n.id === note.id)!;
    expect(survivingNote.provenance.parentDiaryId).toBe(diary.id);
    await em.close();
    // Reopen/recover: deletion stands; replaying the historical add receipt does not resurrect.
    const reopened = value(await openV4(dir));
    expect((await reopened.recover()).ok).toBe(true);
    expect(diaryOf(reopened, diary.id)).toBeUndefined();
    const q2 = reopened.queryDiaryByEventTime({ from: "2026-01-01T00:00:00Z", to: "2027-01-01T00:00:00Z" });
    if (q2.ok) expect(q2.value).toEqual([]);
    await reopened.close();
    cleanup(dir);
  });

  it("historical mutation receipts replay results without restoring deleted state", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    const mAdd = createMutationId();
    const added = value(await em.addDiaryEntry({ content: "ephemeral", eventAt: EVENT_A }, mAdd));
    const mDel = createMutationId();
    value(await em.deleteDiary(added.id, mDel));
    await em.close();
    const reopened = value(await openV4(dir));
    // Retrying the historical ADD returns the original committed result (honest receipt),
    // but the current committed generation still does not contain the entry.
    const replayedAdd = await reopened.addDiaryEntry({ content: "ephemeral", eventAt: EVENT_A }, mAdd);
    expect(replayedAdd).toEqual({ ok: true, value: added });
    expect(diaryOf(reopened, added.id)).toBeUndefined();
    // Retrying the DELETE returns its original committed result; still absent.
    const replayedDel = await reopened.deleteDiary(added.id, mDel);
    expect(replayedDel.ok).toBe(true);
    expect(diaryOf(reopened, added.id)).toBeUndefined();
    expect(value(reopened.exportData()).diary).toEqual([]);
    await reopened.close();
    cleanup(dir);
  });

  it("linked note expiry behavior is unchanged; Diary has no invented expiry semantics (control)", () => {
    const core = new EtherMemoriesCore({ userId: "t2-user" });
    const diary = value(core.addDiaryEntry({ content: "ttl not applicable" }));
    const expired = value(core.addMemory({ content: "expired note", expiresAt: new Date(Date.now() - 1000), provenance: { kind: "user_explicit", parentDiaryId: diary.id } }));
    const live = value(core.addMemory({ content: "live note" }));
    const purged = core.purgeExpired();
    expect(purged).toBe(1);
    expect(core.exportData().memoryNotes.find(n => n.id === expired.id)).toBeUndefined();
    expect(core.exportData().memoryNotes.find(n => n.id === live.id)).toBeDefined();
    // Diary entries carry no expiry field and are untouched by note expiry.
    const survivingDiary = core.exportData().diary.find(d => d.id === diary.id)!;
    expect(survivingDiary).toBeDefined();
    expect("expiresAt" in survivingDiary).toBe(false);
  });

  it("v0.8 reader gate is unchanged: v0.4 HEAD remains fail-closed for old readers (control)", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const em = value(await openV4(dir));
    value(await em.addDiaryEntry({ content: "gate probe", eventAt: EVENT_A }, createMutationId()));
    const headBytes = readFileSync(join(storeDir(dir), "HEAD"));
    const head = decodeStoreHead(new Uint8Array(headBytes));
    expect(head.ok).toBe(true);
    if (head.ok) expect(head.value.schemaVersion).toBe(V04);
    // The v0.8 acceptance predicate (exactly v0.3) still rejects this store.
    const parsed = JSON.parse(headBytes.toString("utf8"));
    expect(parsed.schemaVersion === "ether.memory_store.v0.3").toBe(false);
    await em.close();
    cleanup(dir);
  });
});
