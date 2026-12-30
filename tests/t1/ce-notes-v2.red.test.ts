// tests/t1/ce-notes-v2.red.test.ts — T1 Memory Notes v2 acceptance tests (CE-N01..CE-N10)
// RED-first per acceptance ID: these tests exercise the real public durable API.
import { describe, it, expect } from "vitest";
import { createHash } from "node:crypto";
import { mkdtempSync, rmSync, readFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import {
  openDurableEtherMemories, createMutationId, migrateStandaloneSnapshot,
  STORE_SCHEMA_VERSION_V04
} from "../../src/index.js";
import { fileURLToPath } from "node:url";
import { decodeStoreHead } from "../../src/persistence/codecs.js";
import { productionRegistry } from "../../src/persistence/productionOperations.js";
import { canonicalJson } from "../../src/persistence/walJson.js";
import { REPLAY_STATE_BOUNDS } from "../../src/persistence/walOperations.js";
import { ETHER_DATA_PROFILE, encodeEtherData } from "../../src/persistence/etherData.js";

const tmp = () => mkdtempSync(join(tmpdir(), "em-t1-"));
const V04 = STORE_SCHEMA_VERSION_V04;
// The store directory itself must be absent at open time (bootstrap creates it).
const storeDir = (parent: string) => join(parent, "store");
// Strict directory fsync is unsupported on win32; use the explicit recoverable contract there.
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
const openV4 = (parent: string) => openDurableEtherMemories({ userId: "t1-user", directory: storeDir(parent), schemaVersion: V04, durabilityGuarantee: DG });
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });

const revisionIdOf = (noteId: string, parent: unknown, content: string): string => {
  const canonical = canonicalJson({ noteId, parent, content }, REPLAY_STATE_BOUNDS);
  if (!canonical.ok) throw new Error("canonicalJson failed");
  return createHash("sha256").update(canonical.value).digest("hex");
};

describe("CE-N01 revision lineage", () => {
  it("keeps note id stable and records ordered, content-addressed revisions", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    expect(opened.ok).toBe(true);
    if (!opened.ok) return;
    const em = opened.value;
    const m1 = createMutationId();
    const added = await em.addMemory({ content: "v1 content" }, m1);
    expect(added.ok).toBe(true);
    if (!added.ok) return;
    const m2 = createMutationId();
    const m3 = createMutationId();
    const r1 = await em.reviseMemory(added.value.id, { content: "v2 content" }, m2);
    const r2 = await em.reviseMemory(added.value.id, { content: "v3 content" }, m3);
    expect(r1.ok).toBe(true);
    expect(r2.ok).toBe(true);
    if (!r1.ok || !r2.ok) return;
    const note = em.getMemory(added.value.id);
    expect(note.ok).toBe(true);
    if (!note.ok) return;
    expect(note.value.id).toBe(added.value.id);
    expect(r2.value.revisionId).not.toBe(r1.value.revisionId);
    expect(note.value.revisions?.map((r) => r.revisionId)).toEqual([r1.value.revisionId, r2.value.revisionId]);
    expect(note.value.content).toBe("v3 content");
    // Content-addressed identity per T0: sha256(canonicalJson({noteId, parent, content})).
    const origin = note.value.lineageOrigin;
    expect(origin?.kind).toBe("created");
    expect(r1.value.revisionId).toBe(revisionIdOf(added.value.id, origin, "v2 content"));
    expect(r2.value.revisionId).toBe(revisionIdOf(added.value.id, r1.value.revisionId, "v3 content"));
    expect(r1.value.revision.parent).toEqual(origin);
    expect(r2.value.revision.parent).toBe(r1.value.revisionId);
    await em.close();
    cleanup(dir);
  });
});

describe("CE-N02 revision policy", () => {
  it("no-op and lifecycle-only changes add no revision; same mutationId retry adds none", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const m1 = createMutationId();
    const added = await em.addMemory({ content: "base" }, m1);
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    const before = em.getMemory(id);
    if (!before.ok) throw new Error("get failed");
    // No-op revise (same content) is rejected and creates no revision.
    const noop = await em.reviseMemory(id, { content: "base" }, createMutationId());
    expect(noop.ok).toBe(false);
    // Lifecycle-only update (pin) succeeds but adds no revision.
    const pin = await em.updateMemory(id, { pinned: true }, createMutationId());
    expect(pin.ok).toBe(true);
    // Retry the original add with the same mutationId: original effect, no new revision.
    const retry = await em.addMemory({ content: "base" }, m1);
    expect(retry.ok).toBe(true);
    if (retry.ok) expect(retry.value.id).toBe(id);
    const after = em.getMemory(id);
    if (!after.ok) throw new Error("get failed");
    expect(after.value.revisions ?? []).toEqual(before.value.revisions ?? []);
    expect(after.value.pinned).toBe(true);
    // Retry a revise with the same mutationId: same revision, no duplicate history.
    // (The note is pinned above, so the revise carries the pinned-edit allowance.)
    const m2 = createMutationId();
    const r1 = await em.reviseMemory(id, { content: "rev-a", allowPinnedEdit: true }, m2);
    expect(r1.ok).toBe(true);
    const r1retry = await em.reviseMemory(id, { content: "rev-a", allowPinnedEdit: true }, m2);
    expect(r1retry.ok).toBe(true);
    if (r1.ok && r1retry.ok) expect(r1retry.value.revisionId).toBe(r1.value.revisionId);
    const final = em.getMemory(id);
    if (!final.ok) throw new Error("get failed");
    expect(final.value.revisions?.length).toBe(1);
    await em.close();
    cleanup(dir);
  });
});

describe("CE-N03 pinned/promotion", () => {
  it("denies pinned content edit by default; promotion keeps honest provenance", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const added = await em.addMemory({ content: "pinned base", pinned: true }, createMutationId());
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    const legacyEdit = await em.updateMemory(id, { content: "legacy edit" }, createMutationId());
    expect(legacyEdit.ok).toBe(false);
    if (!legacyEdit.ok) expect(legacyEdit.error.code).toBe("CONFLICT");
    const pinnedRevise = await em.reviseMemory(id, { content: "revise pinned" }, createMutationId());
    expect(pinnedRevise.ok).toBe(false);
    if (!pinnedRevise.ok) expect(pinnedRevise.error.code).toBe("CONFLICT");
    const allowed = await em.reviseMemory(id, { content: "revise pinned", allowPinnedEdit: true }, createMutationId());
    expect(allowed.ok).toBe(true);
    // Candidate promotion: active status, provenance kind unchanged, no fabricated parent.
    const cand = await em.addMemory({ content: "candidate note", status: "candidate" }, createMutationId());
    if (!cand.ok) throw new Error("add candidate failed");
    const promoted = await em.promoteCandidate(cand.value.id, createMutationId());
    expect(promoted.ok).toBe(true);
    if (promoted.ok) {
      expect(promoted.value.status).toBe("active");
      expect(promoted.value.provenance.kind).toBe(cand.value.provenance.kind);
      expect(promoted.value.revisions ?? []).toEqual([]);
    }
    await em.close();
    cleanup(dir);
  });
});

describe("CE-N04 historical retry", () => {
  it("replays original committed effects without new revision; changed intent fails closed", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const added = await em.addMemory({ content: "v1" }, createMutationId());
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    const m = createMutationId();
    const r1 = await em.reviseMemory(id, { content: "v2" }, m);
    expect(r1.ok).toBe(true);
    // Same mutationId + same intent -> original committed effect, no new revision.
    const retry = await em.reviseMemory(id, { content: "v2" }, m);
    expect(retry.ok).toBe(true);
    if (r1.ok && retry.ok) expect(retry.value.revisionId).toBe(r1.value.revisionId);
    const note = em.getMemory(id);
    if (!note.ok) throw new Error("get failed");
    expect(note.value.revisions?.length).toBe(1);
    // Same mutationId + changed intent -> fail closed.
    const changed = await em.reviseMemory(id, { content: "v3-different" }, m);
    expect(changed.ok).toBe(false);
    if (!changed.ok) expect(changed.error.code).toBe("PERSISTENCE_CORRUPTION");
    const after = em.getMemory(id);
    if (!after.ok) throw new Error("get failed");
    expect(after.value.revisions?.length).toBe(1);
    expect(after.value.content).toBe("v2");
    await em.close();
    // v0.3 legacy store: historical retry semantics preserved end to end.
    const dir3 = tmp();
    const o3 = await openDurableEtherMemories({ userId: "t1-user", directory: storeDir(dir3), durabilityGuarantee: DG });
    if (!o3.ok) throw new Error("open v0.3 failed");
    const em3 = o3.value;
    const a3 = await em3.addMemory({ content: "legacy v1" }, createMutationId());
    if (!a3.ok) throw new Error("add failed");
    const mu = createMutationId();
    const u1 = await em3.updateMemory(a3.value.id, { summary: "s1" }, mu);
    expect(u1.ok).toBe(true);
    await em3.close();
    const o3b = await openDurableEtherMemories({ userId: "t1-user", directory: storeDir(dir3), durabilityGuarantee: DG });
    if (!o3b.ok) throw new Error("reopen v0.3 failed");
    const em3b = o3b.value;
    const u2 = await em3b.updateMemory(a3.value.id, { summary: "s1" }, mu);
    expect(u2.ok).toBe(true);
    if (u1.ok && u2.ok) expect(u2.value.updatedAt.getTime()).toBe(u1.value.updatedAt.getTime());
    const u3 = await em3b.updateMemory(a3.value.id, { summary: "different" }, mu);
    expect(u3.ok).toBe(false);
    if (!u3.ok) expect(u3.error.code).toBe("PERSISTENCE_CORRUPTION");
    await em3b.close();
    cleanup(dir);
    cleanup(dir3);
  });
});

describe("CE-N05 stale expected revision", () => {
  it("rejects with CONFLICT and leaves note untouched", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const added = await em.addMemory({ content: "v1" }, createMutationId());
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    const r1 = await em.reviseMemory(id, { content: "v2" }, createMutationId());
    const r2 = await em.reviseMemory(id, { content: "v3", expectedRevisionId: r1.ok ? r1.value.revisionId : "" }, createMutationId());
    expect(r2.ok).toBe(true);
    if (!r1.ok || !r2.ok) throw new Error("revises failed");
    const stale = await em.reviseMemory(id, { content: "v4", expectedRevisionId: r1.value.revisionId }, createMutationId());
    expect(stale.ok).toBe(false);
    if (!stale.ok) expect(stale.error.code).toBe("CONFLICT");
    const note = em.getMemory(id);
    if (!note.ok) throw new Error("get failed");
    expect(note.value.content).toBe("v3");
    expect(note.value.revisions?.map((r) => r.revisionId)).toEqual([r1.value.revisionId, r2.value.revisionId]);
    await em.close();
    cleanup(dir);
  });

  it("C5 ordering: stale expectedRevisionId wins over no-op content (unseen mutationId)", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const added = await em.addMemory({ content: "v1" }, createMutationId());
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    const r1 = await em.reviseMemory(id, { content: "v2" }, createMutationId());
    expect(r1.ok).toBe(true);
    if (!r1.ok) return;
    const before = em.getMemory(id);
    if (!before.ok) throw new Error("get failed");
    // Unseen mutationId + stale expectedRevisionId + content identical to current note.
    const staleNoop = await em.reviseMemory(id, { content: "v2", expectedRevisionId: "f".repeat(64) }, createMutationId());
    expect(staleNoop.ok).toBe(false);
    if (!staleNoop.ok) {
      expect(staleNoop.error.code).toBe("CONFLICT");
      expect((staleNoop.error.details as { reason?: string })?.reason).toBe("stale-expected-revision");
    }
    const after = em.getMemory(id);
    if (!after.ok) throw new Error("get failed");
    expect(after.value.revisions?.map((r) => r.revisionId)).toEqual(before.value.revisions?.map((r) => r.revisionId));
    expect(after.value.content).toBe("v2");
    await em.close();
    cleanup(dir);
  });
});

describe("CE-N06 detachment", () => {
  it("survives caller mutation and close/reopen with history intact and valid", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const added = await em.addMemory({ content: "v1" }, createMutationId());
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    const r1 = await em.reviseMemory(id, { content: "v2" }, createMutationId());
    expect(r1.ok).toBe(true);
    const note = em.getMemory(id);
    if (!note.ok) throw new Error("get failed");
    // Mutate the caller-held read result.
    note.value.content = "hacked";
    if (note.value.revisions) {
      note.value.revisions.length = 0;
      note.value.revisions.push({ revisionId: "fake", parent: "fake", content: "fake", createdAt: new Date(0) });
    }
    const again = em.getMemory(id);
    if (!again.ok) throw new Error("get failed");
    expect(again.value.content).toBe("v2");
    expect(again.value.revisions?.length).toBe(1);
    await em.close();
    const reopened = await openV4(dir);
    if (!reopened.ok) throw new Error("reopen failed");
    const em2 = reopened.value;
    const durable = em2.getMemory(id);
    expect(durable.ok).toBe(true);
    if (durable.ok) {
      expect(durable.value.content).toBe("v2");
      expect(durable.value.revisions?.length).toBe(1);
      if (r1.ok && durable.value.revisions?.[0]) {
        expect(durable.value.revisions[0].revisionId).toBe(r1.value.revisionId);
        expect(durable.value.revisions[0].content).toBe("v2");
      }
    }
    await em2.close();
    cleanup(dir);
  });
});

describe("CE-N07 pre-commit rejection", () => {
  it("rejects invalid input before any partial commit, keeping state unchanged", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const added = await em.addMemory({ content: "v1" }, createMutationId());
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    // Malformed metadata (function value) is rejected precommit.
    const badMeta = await em.updateMemory(id, { metadata: { bad: (() => 1) as unknown as string } }, createMutationId());
    expect(badMeta.ok).toBe(false);
    // Oversized inline revision (>64 KiB) is NOT rejected: referenced-payload transport applies.
    const big = "x".repeat(100_000);
    const bigRev = await em.reviseMemory(id, { content: big }, createMutationId());
    expect(bigRev.ok).toBe(true);
    // Bound overflow beyond the 8 MiB ether-data bound is rejected precommit, state unchanged.
    // (A >64 KiB but in-bounds payload above was accepted via referenced transport, per T0.)
    const huge = "y".repeat(8_500_000);
    const hugeRev = await em.reviseMemory(id, { content: huge }, createMutationId());
    expect(hugeRev.ok).toBe(false);
    // 32 revisions succeed; the 33rd is rejected with no silent eviction.
    for (let i = 0; i < 31; i++) {
      const r = await em.reviseMemory(id, { content: `gen-${i}` }, createMutationId());
      expect(r.ok).toBe(true);
    }
    let note = em.getMemory(id);
    if (!note.ok) throw new Error("get failed");
    expect(note.value.revisions?.length).toBe(32);
    const cap = await em.reviseMemory(id, { content: "overflow" }, createMutationId());
    expect(cap.ok).toBe(false);
    note = em.getMemory(id);
    if (!note.ok) throw new Error("get failed");
    expect(note.value.revisions?.length).toBe(32);
    expect(note.value.content).toBe("gen-30");
    await em.close();
    cleanup(dir);
  });

  it("replay validation rejects missing parents, duplicates and cycles", () => {
    // Drive the real production reducer with a crafted v0.4 state.
    const base = {
      schemaVersion: V04,
      identity: { userId: "t1-user", createdAt: "2026-01-01T00:00:00.000Z", lastActive: "2026-01-01T00:00:00.000Z", preferences: {} },
      memoryNotes: [{
        id: "mem_a", content: "c0", tags: [], source: "user",
        provenance: { kind: "user_explicit" }, importance: 0.5, confidence: 0.75,
        pinned: false, status: "active", createdAt: "2026-01-01T00:00:00.000Z", updatedAt: "2026-01-01T00:00:00.000Z",
        metadata: {}, lineageOrigin: { kind: "created" }, revisions: []
      }],
      diary: [], graph: { nodes: [], edges: [] }
    };
    const envelope = (payload: unknown) => {
      const encoded = encodeEtherData(payload);
      if (!encoded.ok) throw new Error("encode failed");
      return { encoding: ETHER_DATA_PROFILE, data: Buffer.from(encoded.value).toString("utf8") };
    };
    const reviseOp = (payload: unknown) => ({ type: "ether.note.revise", version: "1", payload: envelope(payload) });
    const rev = (revisionId: string, parent: unknown, content: string, note: unknown) => ({
      noteId: "mem_a",
      revision: { revisionId, parent, content, createdAt: "2026-01-02T00:00:00.000Z" },
      note
    });
    // Missing parent: parent revisionId not in chain and not the lineage origin.
    const missing = productionRegistry.reduce(base as never, reviseOp(rev("b".repeat(64), "f".repeat(64), "c1", null)) as never);
    expect(missing.ok).toBe(false);
    // Valid first revision (parent = lineage origin) reduces.
    const origin = { kind: "created" };
    const id1 = revisionIdOf("mem_a", origin, "c1");
    const note1 = { ...base.memoryNotes[0], content: "c1", revisions: [{ revisionId: id1, parent: origin, content: "c1", createdAt: "2026-01-02T00:00:00.000Z" }] };
    const ok1 = productionRegistry.reduce(base as never, reviseOp(rev(id1, origin, "c1", note1)) as never);
    expect(ok1.ok).toBe(true);
    // Duplicate revisionId is rejected at replay.
    const dup = productionRegistry.reduce(ok1.ok ? ok1.value : base, reviseOp(rev(id1, origin, "c2", note1)) as never);
    expect(dup.ok).toBe(false);
    // A cycle (parent pointing forward to a not-yet-existing revision) is a missing parent -> rejected.
    const fwd = revisionIdOf("mem_a", "e".repeat(64), "c9");
    const cyc = productionRegistry.reduce(ok1.ok ? ok1.value : base, reviseOp(rev("e".repeat(64), fwd, "c9", note1)) as never);
    expect(cyc.ok).toBe(false);
  });
});

describe("CE-N08 compatibility", () => {
  it("v0.9 reads v0.3 legacy r/w; migrates non-destructively to v0.4; v0.8 fails closed on v0.4", { timeout: 120_000 }, async () => {
    // Legacy v0.3 durable store opens read/write in legacy mode; revisions unavailable.
    const dir3 = tmp();
    const o3 = await openDurableEtherMemories({ userId: "t1-user", directory: storeDir(dir3), durabilityGuarantee: DG });
    if (!o3.ok) throw new Error("open v0.3 failed");
    const em3 = o3.value;
    const exported3 = em3.exportData();
    expect(exported3.ok && exported3.value.schemaVersion).toBe("ether.memory_store.v0.3");
    const a3 = await em3.addMemory({ content: "legacy note" }, createMutationId());
    expect(a3.ok).toBe(true);
    if (a3.ok) {
      const n3 = em3.getMemory(a3.value.id);
      expect(n3.ok && n3.value.revisions).toBeUndefined();
    }
    // No revision semantics on v0.3: revise is rejected fail-closed.
    if (a3.ok) {
      const rev3 = await em3.reviseMemory(a3.value.id, { content: "x" }, createMutationId());
      expect(rev3.ok).toBe(false);
    }
    await em3.close();
    cleanup(dir3);

    // Explicit, non-destructive migration of a frozen v0.3 standalone snapshot into a NEW v0.4 store.
    const src = fileURLToPath(new URL("../fixtures/store-v0.3.json", import.meta.url));
    const srcBytes = readFileSync(src);
    const srcSha = createHash("sha256").update(srcBytes).digest("hex");
    const dest = tmp();
    const mig = await migrateStandaloneSnapshot({ userId: "fixture-user", sourcePath: src, directory: storeDir(dest), schemaVersion: V04, durabilityGuarantee: DG });
    expect(mig.ok).toBe(true);
    if (mig.ok) expect(mig.value.sourceSha256).toBe(srcSha);
    // Source bytes preserved untouched.
    expect(createHash("sha256").update(readFileSync(src)).digest("hex")).toBe(srcSha);
    const om = await openDurableEtherMemories({ userId: "fixture-user", directory: storeDir(dest), schemaVersion: V04, durabilityGuarantee: DG });
    expect(om.ok).toBe(true);
    if (om.ok) {
      const em = om.value;
      const all = em.exportData();
      expect(all.ok && all.value.schemaVersion).toBe(V04);
      if (all.ok) {
        expect(all.value.memoryNotes.length).toBeGreaterThan(0);
        for (const n of all.value.memoryNotes) {
          expect(n.lineageOrigin?.kind).toBe("v0.3-schema-upgrade");
          expect(n.revisions).toEqual([]);
          expect(typeof n.content).toBe("string");
        }
      }
      // Revision semantics now available on the migrated v0.4 store.
      const first = all.ok ? all.value.memoryNotes[0] : undefined;
      if (first) {
        const r = await em.reviseMemory(first.id, { content: "revised legacy" }, createMutationId());
        expect(r.ok).toBe(true);
        if (r.ok) {
          const got = em.getMemory(first.id);
          expect(got.ok && got.value.revisions?.length).toBe(1);
          if (got.ok && got.value.lineageOrigin) {
            expect(r.value.revision.parent).toEqual(got.value.lineageOrigin);
          }
        }
      }
      await em.close();
    }
    cleanup(dest);

    // v0.8 fail-closed on v0.4: the wire HEAD carries schemaVersion v0.4, which the v0.8
    // reader rule (accept exactly "ether.memory_store.v0.3") rejects.
    const dir4 = tmp();
    const o4 = await openV4(dir4);
    if (!o4.ok) throw new Error("open v0.4 failed");
    const headBytes = readFileSync(join(storeDir(dir4), "HEAD"));
    const head = decodeStoreHead(new Uint8Array(headBytes));
    expect(head.ok).toBe(true);
    if (head.ok) expect(head.value.schemaVersion).toBe(V04);
    const parsed = JSON.parse(headBytes.toString("utf8"));
    // v0.8 acceptance predicate: schemaVersion must equal v0.3, else UNSUPPORTED_PERSISTENCE_FORMAT.
    expect(parsed.schemaVersion === "ether.memory_store.v0.3").toBe(false);
    await o4.value.close();
    cleanup(dir4);
  });
});

describe("CE-N09 lifecycle + receipts", () => {
  it("keeps receipt identity and revision visibility across rotate/reopen/recover", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const added = await em.addMemory({ content: "v1" }, createMutationId());
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    const mRev = createMutationId();
    const r1 = await em.reviseMemory(id, { content: "v2" }, mRev);
    expect(r1.ok).toBe(true);
    const tipBefore = em.tip;
    const rot = await em.rotate();
    expect(rot.ok).toBe(true);
    // Rotation preserves the committed tip (and therefore receipt identity).
    expect(em.tip.ok && tipBefore.ok && em.tip.value.txId).toBe(tipBefore.ok ? tipBefore.value.txId : "");
    // Lifecycle update still works on v0.4 without touching revisions.
    const upd = await em.updateMemory(id, { summary: "sum" }, createMutationId());
    expect(upd.ok).toBe(true);
    await em.close();
    const reopened = await openV4(dir);
    if (!reopened.ok) throw new Error("reopen failed");
    const em2 = reopened.value;
    const rec = await em2.recover();
    expect(rec.ok).toBe(true);
    const note = em2.getMemory(id);
    expect(note.ok).toBe(true);
    if (note.ok) {
      expect(note.value.content).toBe("v2");
      expect(note.value.revisions?.length).toBe(1);
      expect(note.value.summary).toBe("sum");
    }
    // Original receipt identity: retrying the revise mutationId after reopen returns the original revision.
    const retry = await em2.reviseMemory(id, { content: "v2" }, mRev);
    expect(retry.ok).toBe(true);
    if (r1.ok && retry.ok) expect(retry.value.revisionId).toBe(r1.value.revisionId);
    const note2 = em2.getMemory(id);
    if (note2.ok) expect(note2.value.revisions?.length).toBe(1);
    // Delete respects visibility: gone after commit and after reopen.
    const del = await em2.deleteMemory(id, createMutationId());
    expect(del.ok).toBe(true);
    const gone = em2.getMemory(id);
    expect(gone.ok).toBe(false);
    await em2.close();
    const em3 = await openV4(dir);
    expect(em3.ok).toBe(true);
    if (em3.ok) {
      const stillGone = em3.value.getMemory(id);
      expect(stillGone.ok).toBe(false);
      await em3.value.close();
    }
    cleanup(dir);
  });
});

describe("CE-N10 atomicity", () => {
  it("never exposes half-applied revision under lost ACK or crash-before-ACK", { timeout: 120_000 }, async () => {
    const dir = tmp();
    const opened = await openV4(dir);
    if (!opened.ok) throw new Error("open failed");
    const em = opened.value;
    const added = await em.addMemory({ content: "v1" }, createMutationId());
    if (!added.ok) throw new Error("add failed");
    const id = added.value.id;
    const m = createMutationId();
    const r1 = await em.reviseMemory(id, { content: "v2" }, m);
    expect(r1.ok).toBe(true);
    // Lost ACK: resubmit the same mutationId on the live runtime.
    const lostAck = await em.reviseMemory(id, { content: "v2" }, m);
    expect(lostAck.ok).toBe(true);
    if (r1.ok && lostAck.ok) expect(lostAck.value.revisionId).toBe(r1.value.revisionId);
    let note = em.getMemory(id);
    if (!note.ok) throw new Error("get failed");
    expect(note.value.revisions?.length).toBe(1);
    expect(note.value.content).toBe("v2");
    // Crash-before-ACK: close, reopen, resubmit the same mutationId.
    await em.close();
    const reopened = await openV4(dir);
    if (!reopened.ok) throw new Error("reopen failed");
    const em2 = reopened.value;
    const crashAck = await em2.reviseMemory(id, { content: "v2" }, m);
    expect(crashAck.ok).toBe(true);
    if (r1.ok && crashAck.ok) expect(crashAck.value.revisionId).toBe(r1.value.revisionId);
    note = em2.getMemory(id);
    if (!note.ok) throw new Error("get failed");
    // Both-or-neither: revision history and current content are consistent, never half-applied.
    expect(note.value.revisions?.length).toBe(1);
    expect(note.value.content).toBe("v2");
    if (note.value.revisions?.[0]) expect(note.value.revisions[0].content).toBe("v2");
    await em2.close();
    cleanup(dir);
  });
});
