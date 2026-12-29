// tests/t4/fusion-v2.test.ts — T4 Retrieval Fusion v2 behavioral suite:
// CE-F02..F09, CE-F11 and the T4-XP1 cross-platform fixture.
// CE-F01 (v1 golden) and CE-F10 (host/concurrency) live in fusion-v2-compat.test.ts.
//
// Expected results are independently reasoned from the owner-approved T4 policy
// card (dossier §4), not generated from the implementation.
import { describe, it, expect } from "vitest";
import { mkdtempSync, rmSync, readdirSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  EtherMemoriesCore, openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04
} from "../../src/index.js";
import type { Result, MemoryContextV2 } from "../../src/index.js";
import { computeRevisionId } from "../../src/persistence/productionOperations.js";

const V04 = STORE_SCHEMA_VERSION_V04;
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
const AS_OF = "2026-06-01T00:00:00Z";
const USER = "t4-fusion";

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}
const normalized = (v: unknown) => JSON.parse(JSON.stringify(v));
const sleep = (ms: number) => new Promise(resolve => setTimeout(resolve, ms));

// ---- Crafted fixed-ID snapshot helpers (deterministic goldens) ----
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

function coreV3(input: { notes?: unknown[]; diary?: unknown[]; graph?: unknown }): EtherMemoriesCore {
  const core = new EtherMemoriesCore({ userId: USER });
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

/** Crafted v0.4 note with a REAL content-addressed revision chain. */
function v04NoteWithRevisions(id: string, chain: { content: string; createdAt: string }[]) {
  const lineageOrigin = { kind: "created" };
  const revisions: unknown[] = [];
  let parent: unknown = lineageOrigin;
  for (const link of chain) {
    const revisionId = value(computeRevisionId(id, parent, link.content));
    revisions.push({ revisionId, parent, content: link.content, createdAt: link.createdAt });
    parent = revisionId;
  }
  return {
    ...craftedNote(id, chain[chain.length - 1]!.content, {
      createdAt: chain[0]!.createdAt,
      updatedAt: chain[chain.length - 1]!.createdAt
    }),
    revisions,
    lineageOrigin
  };
}

function coreV4(input: { notes?: unknown[]; diary?: unknown[]; graph?: unknown }): EtherMemoriesCore {
  const core = new EtherMemoriesCore({ userId: USER, schemaVersion: V04 });
  const imported = core.importData({
    schemaVersion: V04,
    identity: { userId: USER, createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z", preferences: {} },
    memoryNotes: input.notes ?? [],
    diary: input.diary ?? [],
    graph: input.graph ?? { nodes: [], edges: [] }
  });
  if (!imported.ok) throw new Error(`v0.4 import failed: ${imported.error.code} ${imported.error.message}`);
  return core;
}

// ---- Live v0.4 Core harness for temporal-graph tests (P0 pattern) ----
const supportedBy = (noteId: string) => ({
  intervals: [{
    from: "2026-01-01T00:00:00Z", to: null,
    evidence: [{ kind: "note" as const, sourceId: noteId, stance: "supports" as const }]
  }]
});
function liveV4() {
  const core = new EtherMemoriesCore({ userId: USER, schemaVersion: V04 });
  const hub = value(core.addMemory({ content: "fusion evidence hub" }));
  const asOf = () => new Date(Date.now() + 1000).toISOString();
  const addNote = (content: string, extra: Record<string, unknown> = {}) =>
    value(core.addMemory({ content, ...extra }));
  const addEdge = (id: string, source: string, target: string, temporal?: unknown) => {
    value(core.graph.addEdgeWithId(id, source, target, "supports", {}));
    value(core.setGraphEdgeTemporal(id, (temporal ?? supportedBy(hub.id)) as never));
  };
  return { core, hub, asOf, addNote, addEdge };
}

// ---- Durable v0.4 helper ----
const tmp = () => mkdtempSync(join(tmpdir(), "em-t4-fusion-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });
async function openV4(dir: string, name = "store") {
  return value(await openDurableEtherMemories({
    userId: USER, directory: join(dir, name), schemaVersion: V04, durabilityGuarantee: DG
  }));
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

describe("T4 CE-F02: typed identity, dedup and cross-pillar links", () => {
  it("F02a: real diary provenance links note and diary without duplicate inflation or false merges", () => {
    const core = coreV3({
      notes: [
        craftedNote("n-parent", "derived insight alpha", { provenance: { kind: "diary_extract", parentDiaryId: "d-source" } }),
        craftedNote("n-unrelated", "derived insight alpha", {}) // same text, NO provenance
      ],
      diary: [craftedDiary("d-source", "source entry alpha")]
    });
    const result = value(core.buildMemoryContextV2({ asOf: AS_OF, text: "alpha" }));
    // All three match lexically; identities stay distinct; no text-similarity merge.
    expect(itemIds(result).sort()).toEqual(["diary:d-source", "note:n-parent", "note:n-unrelated"]);
    const parent = result.items.find(i => i.id === "n-parent")!;
    const unrelated = result.items.find(i => i.id === "n-unrelated")!;
    const diaryItem = result.items.find(i => i.id === "d-source")!;
    // Actual local provenance creates the link; mere text similarity does not.
    expect(parent.links).toEqual([{ kind: "provenance", target: "diary:d-source" }]);
    expect(diaryItem.links).toEqual([{ kind: "provenance", target: "note:n-parent" }]);
    expect(unrelated.links).toEqual([]);
    // One item per typed identity — no duplicate ranking boost.
    expect(result.items.filter(i => i.id === "n-parent")).toHaveLength(1);
    expectValidCitations(result);
  });

  it("F02b: note and diary sharing one raw ID string remain distinct typed identities", () => {
    const core = coreV3({
      notes: [craftedNote("shared-id", "shared content note")],
      diary: [craftedDiary("shared-id", "shared content diary")]
    });
    const result = value(core.buildMemoryContextV2({ asOf: AS_OF, text: "shared" }));
    expect(itemIds(result).sort()).toEqual(["diary:shared-id", "note:shared-id"]);
    expect(new Set(result.items.map(i => i.cite)).size).toBe(2);
  });

  it("F02c: graph + lexical double discovery yields one item at its best class with an honest link", () => {
    const { core, asOf, addNote, addEdge } = liveV4();
    const a = addNote("seed alpha topic");
    const b = addNote("alpha target topic");
    addEdge("edge-ab", `memory:${a.id}`, `memory:${b.id}`);
    const result = value(core.buildMemoryContextV2({
      asOf: asOf(), text: "alpha", graph: { enabled: true, depth: 1 }
    }));
    // Both match lexically (exact phrase on the single token); B is also graph-reachable.
    const bItems = result.items.filter(i => i.id === b.id);
    expect(bItems).toHaveLength(1);
    expect(bItems[0]!.retrievalClass).toBe("exact_phrase"); // best class retained, no graph downgrade
    // The admitted supported path links the two EMITTED items honestly.
    const aItem = result.items.find(i => i.id === a.id)!;
    expect(aItem.links).toContainEqual({ kind: "verified_temporal", target: `note:${b.id}` });
    expect(bItems[0]!.links).toContainEqual({ kind: "verified_temporal", target: `note:${a.id}` });
    expectValidCitations(result);
  });
});

describe("T4 CE-F03: current vs historical revision semantics", () => {
  it("F03a: durable T1 chain — current query sees head content, history query selects the real prior postimage", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV4(dir);
      const added = value(await dur.addMemory({ content: "prefers tea" }, createMutationId()));
      await sleep(25);
      const rev1 = value(await dur.reviseMemory(added.id, { content: "prefers coffee" }, createMutationId()));
      await sleep(25);
      const rev2 = value(await dur.reviseMemory(added.id, { content: "prefers oat milk" }, createMutationId()));
      const note = value(dur.getMemory(added.id));
      const asOf = new Date(Math.max(...note.revisions!.map(r => r.createdAt.getTime()), note.updatedAt.getTime()) + 1000).toISOString();
      const rev1At = note.revisions![0]!.createdAt.toISOString();
      const rev2At = note.revisions![1]!.createdAt.toISOString();

      // Current view: head content only.
      const current = value(dur.buildMemoryContextV2({ asOf, text: "oat milk" }));
      expect(current.items).toHaveLength(1);
      expect(current.items[0]!.excerpt).toBe("prefers oat milk");
      expect(current.items[0]!.history).toBe("current");
      expect(current.items[0]!.revisionId).toBeUndefined();

      // Historical view at rev1 time: the REAL prior postimage (the first
      // revision), typed by note+revision. Creation itself is not a revision.
      const historical = value(dur.buildMemoryContextV2({ asOf, historyAt: rev1At, text: "coffee" }));
      expect(historical.items).toHaveLength(1);
      expect(historical.items[0]!.excerpt).toBe("prefers coffee");
      expect(historical.items[0]!.history).toBe("historical_revision");
      expect(historical.items[0]!.revisionId).toBe(note.revisions![0]!.revisionId);
      expect(historical.items[0]!.cite).toBe(`note:${added.id}@${note.revisions![0]!.revisionId}`);
      // No current-summary bleed: head text does not match at the old cutoff.
      const bleed = value(dur.buildMemoryContextV2({ asOf, historyAt: rev1At, text: "oat milk" }));
      expect(bleed.items).toHaveLength(0);
      // Boundary: cutoff exactly at rev2 time selects rev2 (<= cutoff, chain order).
      const atRev2 = value(dur.buildMemoryContextV2({ asOf, historyAt: rev2At, text: "oat milk" }));
      expect(atRev2.items[0]!.revisionId).toBe(rev2.revisionId);
      expect(atRev2.items[0]!.excerpt).toBe("prefers oat milk");
      expect(rev1.revisionId).not.toBe(rev2.revisionId);
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("F03b: pre-first-revision and v0.3 legacy history are honestly unavailable, never fabricated", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV4(dir);
      const added = value(await dur.addMemory({ content: "version one" }, createMutationId()));
      await sleep(25);
      value(await dur.reviseMemory(added.id, { content: "version two" }, createMutationId()));
      const note = value(dur.getMemory(added.id));
      const firstAt = note.revisions![0]!.createdAt.getTime();
      const asOf = new Date(note.updatedAt.getTime() + 1000).toISOString();
      // Cutoff before the first revision: honest unavailable, no invented memory.
      const before = value(dur.buildMemoryContextV2({
        asOf, historyAt: new Date(firstAt - 1000).toISOString(), text: "version"
      }));
      expect(before.items).toHaveLength(0);
      expect(before.trace.historyUnavailable).toBe(1);
      await dur.close();
    } finally { cleanup(dir); }

    // v0.3 legacy note: no revision chain exists at all.
    const legacy = coreV3({ notes: [craftedNote("legacy-1", "legacy content")] });
    const legacyResult = value(legacy.buildMemoryContextV2({ asOf: AS_OF, historyAt: "2026-03-01T00:00:00Z", text: "legacy" }));
    expect(legacyResult.items).toHaveLength(0);
    expect(legacyResult.trace.historyUnavailable).toBe(1);
  });

  it("F03c: equal-timestamp revisions break ties by chain order; history+graph is explicitly refused", () => {
    const note = v04NoteWithRevisions("tie-note", [
      { content: "first postimage", createdAt: "2026-02-01T00:00:00.000Z" },
      { content: "second postimage", createdAt: "2026-02-01T00:00:00.000Z" } // equal timestamp
    ]);
    const core = coreV4({ notes: [note] });
    // Chain order breaks the equal-timestamp tie: the LATER revision wins at the cutoff.
    const result = value(core.buildMemoryContextV2({
      asOf: AS_OF, historyAt: "2026-02-01T00:00:00.000Z", text: "postimage"
    }));
    expect(result.items).toHaveLength(1);
    expect(result.items[0]!.excerpt).toBe("second postimage");
    expect(result.items[0]!.revisionId).toBe((note.revisions as { revisionId: string }[])[1]!.revisionId);
    // Historical mode refuses graph expansion with an explicit machine-readable reason.
    const withGraph = value(core.buildMemoryContextV2({
      asOf: AS_OF, historyAt: "2026-02-01T00:00:00.000Z", text: "postimage",
      graph: { enabled: true, depth: 1 }
    }));
    expect(withGraph.graph.policy).toBe("none");
    expect(withGraph.trace.graph.historyExpansionRefused).toBe(true);
    expect(withGraph.trace.graph.enabled).toBe(true);
  });

  it("F03d: diary history honors record-time cutoffs without reconstruction", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV4(dir);
      const entry = value(await dur.addDiaryEntry({ content: "diary v1" }, createMutationId()));
      await sleep(25);
      value(await dur.updateDiary(entry.id, { content: "diary v2" }, createMutationId()));
      const exported = value(dur.exportData());
      const record = exported.diary.find(d => d.id === entry.id)!;
      const asOf = new Date(record.updatedAt.getTime() + 1000).toISOString();
      // Cutoff between create and update: updatedAt > cutoff => honestly unavailable.
      const between = value(dur.buildMemoryContextV2({
        asOf, historyAt: new Date(record.createdAt.getTime() + 1).toISOString(), diaryIds: [entry.id]
      }));
      expect(between.items).toHaveLength(0);
      expect(between.trace.historyUnavailable).toBe(1);
      // Cutoff at/after the update: the current recorded content is honestly returned.
      const after = value(dur.buildMemoryContextV2({
        asOf, historyAt: record.updatedAt.toISOString(), diaryIds: [entry.id]
      }));
      expect(after.items).toHaveLength(1);
      expect(after.items[0]!.excerpt).toBe("diary v2");
      await dur.close();
    } finally { cleanup(dir); }
  });
});

describe("T4 CE-F04: conflicts stay visible; confidence is descriptive", () => {
  it("F04a: duplicate claimKey alternatives remain visible with pinned shield; nothing is overwritten", () => {
    const core = coreV3({
      notes: [
        craftedNote("c1", "shared claim alpha", { metadata: { claimKey: "k" }, pinned: true, confidence: 0.9 }),
        craftedNote("c2", "shared claim alpha", { metadata: { claimKey: "k" }, confidence: 0.1 })
      ]
    });
    const before = JSON.stringify(normalized(core.exportData()));
    const result = value(core.buildMemoryContextV2({ asOf: AS_OF, text: "shared claim" }));
    expect(itemIds(result).sort()).toEqual(["note:c1", "note:c2"]); // lower confidence still visible
    expect(result.trace.conflicts).toHaveLength(1);
    const conflict = result.trace.conflicts[0]!;
    expect(conflict.claimKey).toBe("k");
    expect([...conflict.memberCites].sort()).toEqual(["note:c1", "note:c2"]);
    expect(conflict.pinnedShieldCites).toEqual(["note:c1"]);
    expect(conflict.omittedAlternatives).toBe(0);
    // Read-only: the query mutated nothing.
    expect(JSON.stringify(normalized(core.exportData()))).toBe(before);
  });

  it("F04b: under budget pressure only emitted members are cited and omissions are counted", () => {
    const core = coreV3({
      notes: [
        craftedNote("c1", "shared claim alpha", { metadata: { claimKey: "k" }, confidence: 0.9 }),
        craftedNote("c2", "shared claim alpha", { metadata: { claimKey: "k" }, confidence: 0.8 }),
        craftedNote("c3", "shared claim alpha", { metadata: { claimKey: "k" }, confidence: 0.7 })
      ]
    });
    const result = value(core.buildMemoryContextV2({
      asOf: AS_OF, text: "shared claim", budget: { maxNotes: 2 }
    }));
    expect(result.items).toHaveLength(2);
    const conflict = result.trace.conflicts[0]!;
    expect(conflict.memberCites).toHaveLength(2); // only actually emitted members
    expect(conflict.omittedAlternatives).toBe(1); // counted, never hidden IDs
    expect(result.truncation.notesOmitted).toBe(1);
    expect(JSON.stringify(result)).not.toContain("note:c3");
  });

  it("F04c: a disputed temporal link is counted as disputed, never traversed, never a textual conflict", () => {
    const { core, hub, asOf, addNote } = liveV4();
    const a = addNote("dispute seed alpha");
    const b = addNote("dispute target beta");
    value(core.graph.addEdgeWithId("edge-disputed", `memory:${a.id}`, `memory:${b.id}`, "supports", {}));
    value(core.setGraphEdgeTemporal("edge-disputed", {
      intervals: [{
        from: "2026-01-01T00:00:00Z", to: null,
        evidence: [{ kind: "note", sourceId: hub.id, stance: "disputes" }]
      }]
    }));
    const result = value(core.buildMemoryContextV2({
      asOf: asOf(), noteIds: [a.id], graph: { enabled: true, depth: 1 }
    }));
    expect(result.trace.graph.disputedEdges).toBe(1);
    expect(itemIds(result)).toEqual([`note:${a.id}`]); // target not promoted into proof
    expect(result.graph.edges).toHaveLength(0);
    expect(result.trace.conflicts).toHaveLength(0); // distinct from textual conflicts
  });
});

describe("T4 CE-F05: transparent class order — importance never leapfrogs a better class", () => {
  it("F05a: irrelevant high-importance pinned note loses to lexical and explicit classes", () => {
    const core = coreV3({
      notes: [
        craftedNote("exact", "quantum banana recipe", { importance: 0.1 }),
        craftedNote("tagged", "unrelated words here", { tags: ["quantum"], importance: 1, pinned: true })
      ]
    });
    const lexical = value(core.buildMemoryContextV2({ asOf: AS_OF, text: "quantum" }));
    expect(itemIds(lexical)).toEqual(["note:exact", "note:tagged"]);
    expect(lexical.items.map(i => i.retrievalClass)).toEqual(["exact_phrase", "tag_metadata_match"]);
    // Explicit ID class outranks every lexical class.
    const explicit = value(core.buildMemoryContextV2({
      asOf: AS_OF, text: "quantum", noteIds: ["tagged"]
    }));
    expect(itemIds(explicit)).toEqual(["note:tagged", "note:exact"]);
    expect(explicit.items.map(i => i.retrievalClass)).toEqual(["explicit_id", "exact_phrase"]);
  });

  it("F05b: equal-class ties break deterministically by source-local order then typed ID", () => {
    const core = coreV3({
      notes: [
        craftedNote("b-note", "tie break content"),
        craftedNote("a-note", "tie break content")
      ]
    });
    const first = value(core.buildMemoryContextV2({ asOf: AS_OF, text: "tie break" }));
    expect(itemIds(first)).toEqual(["note:a-note", "note:b-note"]);
    expect(first.items.map(i => i.classRank)).toEqual([1, 2]);
    const second = value(core.buildMemoryContextV2({ asOf: AS_OF, text: "tie break" }));
    expect(normalized(second)).toEqual(normalized(first));
  });
});

describe("T4 CE-F06: eligibility precedes ranking; filters and temporal boundaries", () => {
  it("F06a: expired/candidate/archived/rejected notes are ineligible — pins and explicit IDs never bypass", () => {
    const core = coreV3({
      notes: [
        craftedNote("active-1", "status probe alpha"),
        craftedNote("expired-1", "status probe alpha", { expiresAt: "2026-05-01T00:00:00.000Z", pinned: true }),
        craftedNote("candidate-1", "status probe alpha", { status: "candidate" }),
        craftedNote("archived-1", "status probe alpha", { status: "archived" }),
        craftedNote("rejected-1", "status probe alpha", { status: "rejected" })
      ]
    });
    const result = value(core.buildMemoryContextV2({
      asOf: AS_OF, text: "status probe",
      noteIds: ["active-1", "expired-1", "archived-1", "missing-1"]
    }));
    expect(itemIds(result)).toEqual(["note:active-1"]);
    // Missing/ineligible explicit IDs are not evidence and are never echoed.
    expect(JSON.stringify(result)).not.toContain("missing-1");
    expect(JSON.stringify(result)).not.toContain("expired-1");
  });

  it("F06b: eventRange is half-open over known claims; undated entries and claim disclosure obey policy", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV4(dir);
      const e1 = value(await dur.addDiaryEntry({ content: "range entry one", eventAt: "2026-03-01T00:00:00Z" }, createMutationId()));
      const e2 = value(await dur.addDiaryEntry({ content: "range entry two", eventAt: "2026-03-05T00:00:00Z" }, createMutationId()));
      const e3 = value(await dur.addDiaryEntry({ content: "range entry three" }, createMutationId()));
      const exported = value(dur.exportData());
      const asOf = new Date(Math.max(...exported.diary.map(d => d.updatedAt.getTime())) + 1000).toISOString();
      const range = { from: "2026-03-01T00:00:00Z", to: "2026-03-05T00:00:00Z" };
      // Half-open [from, to): e1 (== from) in, e2 (== to) out, undated e3 out.
      const ranged = value(dur.buildMemoryContextV2({ asOf, diaryIds: [e1.id, e2.id, e3.id], eventRange: range }));
      expect(itemIds(ranged)).toEqual([`diary:${e1.id}`]);
      // Without a range, ordinary eligible explicit matches appear; unknown time stays unknown.
      const unranged = value(dur.buildMemoryContextV2({ asOf, diaryIds: [e1.id, e2.id, e3.id] }));
      expect(itemIds(unranged).sort()).toEqual([`diary:${e1.id}`, `diary:${e2.id}`, `diary:${e3.id}`].sort());
      expect(unranged.items.every(i => i.eventTimeClaim === undefined)).toBe(true); // default strips claims
      // Explicit opt-in discloses the claim with its honest provenance.
      const opted = value(dur.buildMemoryContextV2({
        asOf, diaryIds: [e1.id, e3.id], includeDiaryEventTimeClaims: true
      }));
      const claimed = opted.items.find(i => i.id === e1.id)!;
      expect(claimed.eventTimeClaim).toEqual({ eventAt: "2026-03-01T00:00:00.000Z", provenance: "caller_claimed" });
      expect(opted.items.find(i => i.id === e3.id)!.eventTimeClaim).toBeUndefined();
      await dur.close();
    } finally { cleanup(dir); }
  });

  it("F06c: malformed dates, inverted ranges, bad limits and unknown fields are typed INVALID_INPUT", () => {
    const core = coreV3({ notes: [craftedNote("n1", "invalid input probe")] });
    const bad: unknown[] = [
      null, 42, "text",
      { asOf: "2026-06-01" },                                   // no timezone
      { asOf: AS_OF, bogus: true },                             // unknown field
      { asOf: AS_OF, historyAt: "2027-01-01T00:00:00Z" },       // historyAt > asOf
      { asOf: AS_OF, historyAt: "not-a-date" },
      { asOf: AS_OF, eventRange: { from: "2026-03-05T00:00:00Z", to: "2026-03-01T00:00:00Z" } }, // inverted
      { asOf: AS_OF, eventRange: { from: "2026-03-01T00:00:00Z", to: "2026-03-01T00:00:00Z" } }, // equal
      { asOf: AS_OF, budget: { maxNotes: -1 } },
      { asOf: AS_OF, budget: { maxNotes: 1.5 } },
      { asOf: AS_OF, budget: { maxNotes: 33 } },                // oversized
      { asOf: AS_OF, budget: { maxChars: 12001 } },
      { asOf: AS_OF, budget: { unknownBudget: 1 } },
      { asOf: AS_OF, text: "x".repeat(12001) },                 // over text bound
      { asOf: AS_OF, noteIds: Array.from({ length: 33 }, (_, i) => `id-${i}`) }, // over ID bound
      { asOf: AS_OF, graph: { depth: 3 } },
      { asOf: AS_OF, graph: { direction: "sideways" } },
      { asOf: AS_OF, filters: { pinnedOnly: "yes" } }
    ];
    for (const input of bad) {
      const result = core.buildMemoryContextV2(input as never);
      expect(result.ok, JSON.stringify(input)?.slice(0, 80)).toBe(false);
      if (!result.ok) expect(result.error.code).toBe("INVALID_INPUT");
    }
  });

  it("F06d: eligibility runs before the shortlist — excluded high-ranked fixtures never crowd out eligible matches", () => {
    const many = Array.from({ length: 70 }, (_, i) =>
      craftedNote(`archived-${String(i).padStart(3, "0")}`, "crowd probe apple", { status: "archived" }));
    const core = coreV3({ notes: [...many, craftedNote("survivor", "crowd probe apple")] });
    const result = value(core.buildMemoryContextV2({ asOf: AS_OF, text: "crowd probe" }));
    expect(itemIds(result)).toEqual(["note:survivor"]);
    expect(result.trace.evaluated.notes).toBe(1);
    expect(result.trace.shortlistExhausted.notes).toBe(false);

    // 70 ELIGIBLE matches exceed the 64 direct shortlist: honest exhaustion reporting.
    const active = Array.from({ length: 70 }, (_, i) =>
      craftedNote(`active-${String(i).padStart(3, "0")}`, "crowd probe apple"));
    const core2 = coreV3({ notes: active });
    const result2 = value(core2.buildMemoryContextV2({ asOf: AS_OF, text: "crowd probe" }));
    expect(result2.trace.evaluated.notes).toBe(70);
    expect(result2.trace.shortlistExhausted.notes).toBe(true);
    expect(result2.items).toHaveLength(12); // default maxNotes
    expect(result2.truncation.notesOmitted).toBe(58);
    expect(result2.truncation.hitBudget).toBe(true);
  });
});

describe("T4 CE-F07: supported-only bounded traversal with path-closed budgets", () => {
  it("F07a: supported two-hop path recalls the target with valid citations and digest-free descriptors", () => {
    const { core, asOf, addNote, addEdge } = liveV4();
    const a = addNote("graph seed alpha");
    const m = addNote("graph middle gamma");
    const b = addNote("graph leaf delta");
    addEdge("edge-am", `memory:${a.id}`, `memory:${m.id}`);
    addEdge("edge-mb", `memory:${m.id}`, `memory:${b.id}`);
    const result = value(core.buildMemoryContextV2({
      asOf: asOf(), noteIds: [a.id], graph: { enabled: true, depth: 2 }
    }));
    expect(itemIds(result)).toEqual([`note:${a.id}`, `note:${m.id}`, `note:${b.id}`]);
    expect(result.items.map(i => i.retrievalClass)).toEqual(["explicit_id", "graph_only", "graph_only"]);
    expect(result.items[1]!.excerpt).toBe("graph middle gamma");
    expect(result.items[2]!.excerpt).toBe("graph leaf delta");
    expect(result.graph.policy).toBe("supported_paths");
    expect(result.graph.nodes.map(n => n.id).sort()).toEqual(
      [`memory:${a.id}`, `memory:${m.id}`, `memory:${b.id}`].sort());
    expect(result.graph.edges.map(e => e.id).sort()).toEqual(["edge-am", "edge-mb"]);
    // Restricted descriptors: ID/type only, no labels or data.
    for (const node of result.graph.nodes) expect(Object.keys(node).sort()).toEqual(["id", "type"]);
    for (const edge of result.graph.edges) expect(Object.keys(edge).sort()).toEqual(["id", "relationship", "source", "target"]);
    // Evidence descriptors: bounded typed identities/stances, never raw digests.
    expect(result.evidenceRefs.length).toBeGreaterThan(0);
    expect(JSON.stringify(result)).not.toMatch(/[a-f0-9]{64}/);
    expectValidCitations(result);
  });

  it("F07b: direction and relation filters select candidates honestly", () => {
    const { core, asOf, addNote, addEdge } = liveV4();
    const a = addNote("direction seed alpha");
    const b = addNote("direction target beta");
    addEdge("edge-out", `memory:${a.id}`, `memory:${b.id}`);
    const base = { asOf: asOf(), noteIds: [a.id], graph: { enabled: true, depth: 1 } };
    const out = value(core.buildMemoryContextV2({ ...base, graph: { enabled: true, depth: 1, direction: "out" } }));
    expect(itemIds(out)).toEqual([`note:${a.id}`, `note:${b.id}`]);
    const inn = value(core.buildMemoryContextV2({ ...base, graph: { enabled: true, depth: 1, direction: "in" } }));
    expect(itemIds(inn)).toEqual([`note:${a.id}`]); // nothing points INTO the seed
    const relMismatch = value(core.buildMemoryContextV2({
      ...base, graph: { enabled: true, depth: 1, relations: ["mentions"] }
    }));
    expect(itemIds(relMismatch)).toEqual([`note:${a.id}`]);
    const relMatch = value(core.buildMemoryContextV2({
      ...base, graph: { enabled: true, depth: 1, relations: ["supports"] }
    }));
    expect(itemIds(relMatch)).toEqual([`note:${a.id}`, `note:${b.id}`]);
  });

  it("F07c: an ineligible intermediate is never traversed as a bridge", () => {
    const { core, asOf, addNote, addEdge } = liveV4();
    const a = addNote("bridge seed alpha");
    const hidden = addNote("bridge hidden gamma", { status: "archived" });
    const b = addNote("bridge leaf delta");
    addEdge("edge-ah", `memory:${a.id}`, `memory:${hidden.id}`);
    addEdge("edge-hb", `memory:${hidden.id}`, `memory:${b.id}`);
    const result = value(core.buildMemoryContextV2({
      asOf: asOf(), noteIds: [a.id], graph: { enabled: true, depth: 2 }
    }));
    expect(itemIds(result)).toEqual([`note:${a.id}`]);
    // T5 P0 repair: exclusion now happens BEFORE expansion, so the honest count
    // is excluded nodes at the gate (the defensive post-filter never fires and
    // excludedPathsIneligible stays 0). Previously this asserted the post-filter
    // path count; the behavioral expectations (no bridge, no leaf, no hidden IDs)
    // are unchanged.
    expect(result.trace.graph.excludedNodesIneligible).toBeGreaterThanOrEqual(1);
    expect(result.trace.graph.excludedPathsIneligible).toBe(0);
    expect(result.graph.nodes).toHaveLength(0);
    expect(JSON.stringify(result)).not.toContain(hidden.id);
    expect(JSON.stringify(result)).not.toContain(b.id);
  });

  it("F07d: path-closed budgets omit whole paths atomically — no orphan nodes, no dangling citations", () => {
    const { core, asOf, addNote, addEdge } = liveV4();
    const a = addNote("cap seed alpha");
    const m = addNote("cap middle gamma");
    const b = addNote("cap leaf delta");
    addEdge("edge-am", `memory:${a.id}`, `memory:${m.id}`);
    addEdge("edge-mb", `memory:${m.id}`, `memory:${b.id}`);
    // maxNodes counts roots in v2: root + mid fit, the leaf path cannot.
    const capped = value(core.buildMemoryContextV2({
      asOf: asOf(), noteIds: [a.id], graph: { enabled: true, depth: 2 },
      budget: { maxNodes: 2 }
    }));
    expect(itemIds(capped)).toEqual([`note:${a.id}`, `note:${m.id}`]);
    expect(capped.graph.nodes.map(n => n.id).sort()).toEqual([`memory:${a.id}`, `memory:${m.id}`].sort());
    expect(capped.graph.edges.map(e => e.id)).toEqual(["edge-am"]);
    expect(capped.trace.graph.omittedPathsBudgetLimited).toBe(1);
    expect(capped.truncation.nodesOmitted).toBe(1);
    expect(capped.truncation.edgesOmitted).toBe(1);
    expect(JSON.stringify(capped)).not.toContain(b.id);
    expectValidCitations(capped);
    // Zero evidence budget: every supported edge carries descriptors, so all paths omit honestly.
    const noEvidence = value(core.buildMemoryContextV2({
      asOf: asOf(), noteIds: [a.id], graph: { enabled: true, depth: 2 },
      budget: { maxEvidenceRefs: 0 }
    }));
    expect(itemIds(noEvidence)).toEqual([`note:${a.id}`]);
    expect(noEvidence.trace.graph.omittedPathsBudgetLimited).toBe(2);
    expect(noEvidence.truncation.evidenceRefsOmitted).toBeGreaterThanOrEqual(1);
    expectValidCitations(noEvidence);
  });
});

describe("T4 CE-F08: exact budgets, Unicode safety and truthful accounting", () => {
  it("F08a: exact maxItems and per-pillar caps with precise omission counts", () => {
    const notes = Array.from({ length: 5 }, (_, i) => craftedNote(`n${i + 1}`, "budget probe apple"));
    const core = coreV3({ notes });
    const result = value(core.buildMemoryContextV2({
      asOf: AS_OF, text: "budget probe", budget: { maxItems: 3 }
    }));
    expect(itemIds(result)).toEqual(["note:n1", "note:n2", "note:n3"]); // deterministic tie-break by ID
    expect(result.truncation.notesOmitted).toBe(2);
    expect(result.truncation.itemsOmitted).toBe(2);
    expect(result.truncation.hitBudget).toBe(true);
    const pillar = value(core.buildMemoryContextV2({
      asOf: AS_OF, text: "budget probe", budget: { maxNotes: 1 }
    }));
    expect(pillar.items).toHaveLength(1);
    const disabled = value(core.buildMemoryContextV2({
      asOf: AS_OF, text: "budget probe", budget: { maxNotes: 0 }
    }));
    expect(disabled.items).toHaveLength(0);
    expect(disabled.truncation.notesOmitted).toBe(5);
  });

  it("F08b: character budget truncates at safe Unicode scalar boundaries with exact accounting", () => {
    const core = coreV3({ notes: [craftedNote("unicode-1", "a😀bcd")] }); // 6 UTF-16 units, surrogate pair
    // Ellipsis branch: head must never split the surrogate pair.
    const truncated = value(core.buildMemoryContextV2({
      asOf: AS_OF, noteIds: ["unicode-1"], budget: { maxChars: 5 }
    }));
    expect(truncated.items).toHaveLength(1);
    expect(truncated.items[0]!.excerpt).toBe("a...");
    expect(truncated.items[0]!.excerpt).not.toMatch(/[\uD800-\uDFFF]/);
    expect(truncated.truncation.charsOmitted).toBe(2); // 6 content units - 4 emitted units ("a...")
    // Exact-fit branch: whole content emits unchanged.
    const exact = value(core.buildMemoryContextV2({
      asOf: AS_OF, noteIds: ["unicode-1"], budget: { maxChars: 6 }
    }));
    expect(exact.items[0]!.excerpt).toBe("a😀bcd");
    expect(exact.truncation.charsOmitted).toBe(0);
    // Exhausted budget: the item is omitted completely (counted as item, not chars).
    const exhausted = value(core.buildMemoryContextV2({
      asOf: AS_OF, noteIds: ["unicode-1"], budget: { maxChars: 0 }
    }));
    expect(exhausted.items).toHaveLength(0);
    expect(exhausted.truncation.itemsOmitted).toBe(1);
    expect(exhausted.truncation.charsOmitted).toBe(0);
    // No lone surrogate at a pair boundary in the plain-cut branch.
    const pairCut = value(core.buildMemoryContextV2({
      asOf: AS_OF, noteIds: ["unicode-1"], budget: { maxChars: 2 }
    }));
    expect(pairCut.items[0]!.excerpt).toBe("a");
    expect(pairCut.items[0]!.excerpt).not.toMatch(/[\uD800-\uDFFF]/);
  });
});

describe("T4 CE-F09: determinism across repeats, insertion order, reopen, rotate and Core parity", () => {
  it("F09a: repeat queries and insertion order produce identical normalized results; results are detached", () => {
    const notes = [
      craftedNote("n1", "determinism alpha", { tags: ["x"] }),
      craftedNote("n2", "determinism beta"),
      craftedNote("n3", "unrelated gamma")
    ];
    const diary = [craftedDiary("d1", "determinism delta entry")];
    const forward = coreV3({ notes, diary });
    const reverse = coreV3({ notes: [...notes].reverse(), diary: [...diary].reverse() });
    const input = { asOf: AS_OF, text: "determinism" };
    const a1 = value(forward.buildMemoryContextV2(input));
    const a2 = value(forward.buildMemoryContextV2(input));
    const b1 = value(reverse.buildMemoryContextV2(input));
    expect(normalized(a2)).toEqual(normalized(a1));
    expect(normalized(b1)).toEqual(normalized(a1)); // insertion-order independent
    // Caller mutation of the result changes nothing on re-query.
    (a1.items[0] as { excerpt: string }).excerpt = "tampered";
    (a1.citations as string[]).push("note:tampered");
    const a3 = value(forward.buildMemoryContextV2(input));
    expect(normalized(a3)).toEqual(normalized(a2));
  });

  it("F09b: durable reopen/rotate preserve the exact result; tip and canonical state are untouched; Core parity", { timeout: 60_000 }, async () => {
    const dir = tmp();
    try {
      const dur = await openV4(dir);
      const note = value(await dur.addMemory({ content: "parity alpha content" }, createMutationId()));
      const entry = value(await dur.addDiaryEntry({ content: "parity beta entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-parity", `memory:${note.id}`, `diary:${entry.id}`, "supports", {},
        createMutationId(), supportedBy(note.id)));
      const exported = value(dur.exportData());
      const asOf = new Date(Math.max(
        ...exported.memoryNotes.map(n => n.updatedAt.getTime()),
        ...exported.diary.map(d => d.updatedAt.getTime())
      ) + 1000).toISOString();
      const input = { asOf, text: "parity", graph: { enabled: true, depth: 1 } };
      const tipBefore = normalized(value(dur.tip));
      const exportBefore = JSON.stringify(normalized(value(dur.exportData())));
      const first = normalized(value(dur.buildMemoryContextV2(input)));
      expect(normalized(value(dur.tip))).toEqual(tipBefore);
      expect(JSON.stringify(normalized(value(dur.exportData())))).toBe(exportBefore);
      await dur.close();
      const reopened = await openV4(dir);
      expect(normalized(value(reopened.buildMemoryContextV2(input)))).toEqual(first);
      value(await reopened.rotate());
      expect(normalized(value(reopened.buildMemoryContextV2(input)))).toEqual(first);
      expect(normalized(value(reopened.tip))).toEqual(tipBefore);
      // Core parity: the same canonical state imported into a standalone v0.4 Core.
      const core = new EtherMemoriesCore({ userId: USER, schemaVersion: V04 });
      const imported = core.importData(normalized(value(reopened.exportData())));
      expect(imported.ok).toBe(true);
      expect(normalized(value(core.buildMemoryContextV2(input)))).toEqual(first);
      await reopened.close();
    } finally { cleanup(dir); }
  });
});

describe("T4 CE-F11: honest empty, unavailable and limited results — never invented memory", () => {
  it("F11a: empty/whitespace queries and missing explicit refs produce honest empty results", () => {
    const core = coreV3({ notes: [craftedNote("n1", "empty probe alpha")] });
    const empty = value(core.buildMemoryContextV2({ asOf: AS_OF }));
    expect(empty.items).toHaveLength(0);
    expect(empty.trace.mode).toBe("empty");
    expect(empty.graph.policy).toBe("none"); // graph expansion defaults to disabled
    const whitespace = value(core.buildMemoryContextV2({ asOf: AS_OF, text: "   " }));
    expect(whitespace.items).toHaveLength(0);
    const missing = value(core.buildMemoryContextV2({ asOf: AS_OF, noteIds: ["ghost-1", "ghost-2"] }));
    expect(missing.items).toHaveLength(0);
    expect(JSON.stringify(missing)).not.toContain("ghost-1"); // missing IDs are not evidence, never echoed
    // No eligible evidence at all.
    const noneEligible = coreV3({ notes: [craftedNote("arch", "empty probe alpha", { status: "archived" })] });
    const honest = value(noneEligible.buildMemoryContextV2({ asOf: AS_OF, text: "empty probe" }));
    expect(honest.items).toHaveLength(0);
    expect(honest.trace.mode).toBe("query");
    expect(honest.truncation.hitBudget).toBe(false);
  });

  it("F11b: graph enabled with no eligible seeds performs no expansion and invents nothing", () => {
    const { core, asOf, addNote, addEdge } = liveV4();
    const a = addNote("seedless alpha");
    const b = addNote("seedless beta");
    addEdge("edge-sl", `memory:${a.id}`, `memory:${b.id}`);
    // Text matches nothing; no explicit IDs => no seeds => no traversal.
    const result = value(core.buildMemoryContextV2({
      asOf: asOf(), text: "nonexistent token zzz", graph: { enabled: true, depth: 2 }
    }));
    expect(result.items).toHaveLength(0);
    expect(result.trace.graph.seeds).toBe(0);
    expect(result.trace.graph.candidatesEvaluated).toBe(0);
    expect(result.graph.policy).toBe("none");
    expect(result.graph.nodes).toHaveLength(0);
  });
});

describe("T4-XP1: cross-platform durable fixture with Unicode/space paths (Windows local; Linux CI)", () => {
  it("XP1: same synthetic read fixture gives deterministic expected output after reopen", { timeout: 60_000 }, async () => {
    const dir = mkdtempSync(join(tmpdir(), "em t4 grüße ünïcode "));
    try {
      const storeDir = join(dir, "store with spaces");
      const open = () => openDurableEtherMemories({
        userId: USER, directory: storeDir, schemaVersion: V04, durabilityGuarantee: DG
      });
      const dur = value(await open());
      const note = value(await dur.addMemory({ content: "unicode café alpha ✓" }, createMutationId()));
      const entry = value(await dur.addDiaryEntry({ content: "diary beta entry" }, createMutationId()));
      value(await dur.addGraphEdge("edge-xp1", `memory:${note.id}`, `diary:${entry.id}`, "supports", {},
        createMutationId(), supportedBy(note.id)));
      const exported = value(dur.exportData());
      const asOf = new Date(Math.max(
        ...exported.memoryNotes.map(n => n.updatedAt.getTime()),
        ...exported.diary.map(d => d.updatedAt.getTime())
      ) + 1000).toISOString();
      const input = { asOf, text: "unicode", graph: { enabled: true, depth: 1 } };
      const first = normalized(value(dur.buildMemoryContextV2(input)));
      // Exact expected ranking: note matches lexically; diary is recalled via the supported path.
      expect(first.items.map((i: { kind: string; retrievalClass: string }) => `${i.kind}:${i.retrievalClass}`))
        .toEqual(["note:exact_phrase", "diary:graph_only"]);
      expect(first.graph.edges.map((e: { id: string }) => e.id)).toEqual(["edge-xp1"]);
      expect(first.schemaVersion).toBe("ether.memory_context.v2");
      await dur.close();
      const reopened = value(await open());
      expect(normalized(value(reopened.buildMemoryContextV2(input)))).toEqual(first);
      await reopened.close();
      rmSync(dir, { recursive: true, force: true });
      expect(() => readdirSync(dir)).toThrow();
    } finally { cleanup(dir); }
  });
});
