// tests/t5/evidence-bridge-v2-durable.test.ts — T5 EAB v2 over the durable
// facade: generation/tip binding, conservative stale policy, CE-E09 durable
// read-only proof, historical selection, and the CE-E10 independent
// acceptance path through the existing reviseMemory mutation API.
import { describe, it, expect } from "vitest";
import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04
} from "../../src/index.js";
import type { Result, DurableEtherMemories, EvidenceBridgeV2 } from "../../src/index.js";

const V04 = STORE_SCHEMA_VERSION_V04;
const DG: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";
const USER = "t5-bridge-durable";

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}

const tmp = () => mkdtempSync(join(tmpdir(), "em-t5-bridge-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });

async function openStore(dir: string, openMode: "auto" | "existing" = "auto"): Promise<DurableEtherMemories> {
  return value(await openDurableEtherMemories({
    userId: USER, directory: join(dir, "store"), schemaVersion: V04,
    durabilityGuarantee: DG, openMode
  }));
}

const asOfNow = () => new Date(Date.now() + 1000).toISOString();
const AUTH_ALL = { allowOperation: true, allowHostDisclosure: true, allowDegradedFallback: false };

describe("T5 durable bridge binding: generation, tip, close and conservative stale policy", () => {
  it("D01: prepare/execute work over the committed generation; any mutation makes dispatch stale", async () => {
    const dir = tmp();
    const store = await openStore(dir);
    const note = value(await store.addMemory({ content: "durable bridge note" }, createMutationId()));
    const bridge = value(store.createEvidenceBridgeV2());
    const context = value(store.buildMemoryContextV2({ asOf: asOfNow(), noteIds: [note.id] }));
    const cite = context.items[0]!.cite;
    const plan = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [note.id] },
      selectedCitations: [cite]
    }));
    const result = value(await bridge.execute(plan, AUTH_ALL));
    expect(result.status).toBe("local_excerpt");
    expect(result.text).toBe("durable bridge note");
    // A committed mutation publishes a new generation -> honest stale rejection.
    const plan2 = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [note.id] },
      selectedCitations: [cite]
    }));
    value(await store.addMemory({ content: "second note" }, createMutationId()));
    const stale = value(await bridge.execute(plan2, AUTH_ALL));
    expect(stale.status).toBe("unavailable");
    expect(stale.reason).toBe("stale_evidence");
    value(await store.close());
    cleanup(dir);
  }, 60000);

  it("D02: rotation republishes the IDENTICAL generation+tip, so plans precisely survive it (recorded policy)", async () => {
    const dir = tmp();
    const store = await openStore(dir);
    const note = value(await store.addMemory({ content: "rotation note" }, createMutationId()));
    const bridge = value(store.createEvidenceBridgeV2());
    const before = JSON.stringify(value(store.exportData()));
    const plan = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [note.id] },
      selectedCitations: [`note:${note.id}`]
    }));
    const rotation = value(await store.rotate());
    expect(rotation.newCheckpointId).toBeDefined(); // a real rotation occurred
    const after = JSON.stringify(value(store.exportData()));
    expect(after).toBe(before); // published generation content is identical
    // Recorded precise policy: the bridge binds the published generation object
    // plus its committed tip; rotation republishes both identically (T7 contract),
    // so the plan remains valid. Any committed MUTATION publishes a new
    // generation and does invalidate plans (D01).
    const result = value(await bridge.execute(plan, AUTH_ALL));
    expect(result.status).toBe("local_excerpt");
    expect(result.text).toBe("rotation note");
    value(await store.close());
    cleanup(dir);
  }, 60000);

  it("D03: closed runtime rejects fresh plans and makes outstanding plans stale", async () => {
    const dir = tmp();
    const store = await openStore(dir);
    const note = value(await store.addMemory({ content: "closing note" }, createMutationId()));
    const bridge = value(store.createEvidenceBridgeV2());
    const plan = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [note.id] },
      selectedCitations: [`note:${note.id}`]
    }));
    value(await store.close());
    const fresh = bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [note.id] },
      selectedCitations: [`note:${note.id}`]
    });
    expect(fresh.ok).toBe(false);
    if (!fresh.ok) expect(fresh.error.code).toBe("CLOSED");
    const stale = value(await bridge.execute(plan, AUTH_ALL));
    expect(stale.reason).toBe("stale_evidence");
    cleanup(dir);
  }, 60000);

  it("D04: CE-E09 durable — tip and canonical state unchanged across all outcome classes", async () => {
    const dir = tmp();
    const store = await openStore(dir);
    const note = value(await store.addMemory({ content: "receipt note" }, createMutationId()));
    const bridge = value(store.createEvidenceBridgeV2());
    const tipBefore = JSON.stringify(value(store.tip));
    const stateBefore = JSON.stringify(value(store.exportData()));
    const cite = `note:${note.id}`;
    const prepareFor = (extra: Record<string, unknown>) => value(bridge.prepare({
      operation: "semantic_summary", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [note.id] },
      selectedCitations: [cite], ...extra
    }));
    // success
    value(await bridge.execute(prepareFor({ capability: { profile: "text", respondWith: "text", callback: () => "ok" } }), AUTH_ALL));
    // denial
    value(await bridge.execute(prepareFor({}), { allowOperation: false }));
    // timeout
    value(await bridge.execute(prepareFor({ timeoutMs: 100, capability: { profile: "text", respondWith: "text", callback: () => new Promise(() => {}) } }), AUTH_ALL));
    // fallback
    value(await bridge.execute(prepareFor({ capability: { profile: "text", respondWith: "text", callback: () => { throw new Error("x"); } } }), { ...AUTH_ALL, allowDegradedFallback: true }));
    // malformed output
    value(await bridge.execute(prepareFor({ capability: { profile: "structured", respondWith: "structured", callback: () => ({ bad: true }) } }), AUTH_ALL));
    expect(JSON.stringify(value(store.tip))).toBe(tipBefore);
    expect(JSON.stringify(value(store.exportData()))).toBe(stateBefore);
    value(await store.close());
    cleanup(dir);
  }, 60000);

  it("D05: historical revision selection is selectable; correction on it is refused", async () => {
    const dir = tmp();
    const store = await openStore(dir);
    // Revision model: addMemory stamps the lineage origin with NO revisions;
    // each reviseMemory appends one new postimage revision.
    const note = value(await store.addMemory({ content: "genesis content" }, createMutationId()));
    await new Promise(r => setTimeout(r, 25));
    value(await store.reviseMemory(note.id, { content: "second postimage" }, createMutationId()));
    await new Promise(r => setTimeout(r, 25));
    value(await store.reviseMemory(note.id, { content: "third postimage" }, createMutationId()));
    const head = value(store.getMemory(note.id));
    expect(head.revisions).toHaveLength(2);
    const rev1 = head.revisions![0]!;
    const rev2 = head.revisions![1]!;
    const rev1Time = new Date(rev1.createdAt).getTime();
    const rev2Time = new Date(rev2.createdAt).getTime();
    expect(rev2Time).toBeGreaterThan(rev1Time);
    // Historical query at a cutoff after rev1 but before rev2 selects rev1's postimage.
    const cutoff = new Date(rev1Time + 1).toISOString();
    const context = value(store.buildMemoryContextV2({
      asOf: asOfNow(), historyAt: cutoff, noteIds: [note.id]
    }));
    const historical = context.items.find(i => i.history === "historical_revision");
    expect(historical).toBeDefined();
    expect(historical!.cite).toBe(`note:${note.id}@${rev1.revisionId}`);
    expect(historical!.excerpt).toBe("second postimage");
    const bridge = value(store.createEvidenceBridgeV2());
    // Local excerpt over the historical selection returns the revision postimage.
    const plan = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), historyAt: cutoff, noteIds: [note.id] },
      selectedCitations: [historical!.cite]
    }));
    const result = value(await bridge.execute(plan, AUTH_ALL));
    expect(result.text).toBe("second postimage");
    // A note-correction proposal targeting the historical alias is refused.
    const correctionPlan = value(bridge.prepare({
      operation: "suggest_note_correction", allowOperation: true,
      query: { asOf: asOfNow(), historyAt: cutoff, noteIds: [note.id] },
      selectedCitations: [historical!.cite],
      capability: { profile: "structured", respondWith: "structured", callback: () => ({ note: "e1", content: "rewrite history" }) }
    }));
    const refused = value(await bridge.execute(correctionPlan, AUTH_ALL));
    expect(refused.reason).toBe("host_output_invalid");
    value(await store.close());
    cleanup(dir);
  }, 60000);
});

describe("T5 CE-E10: independent host acceptance through the existing mutation path", () => {
  it("E10: structured correction proposal -> explicit external acceptance -> exact retry and changed-intent refusal", async () => {
    const dir = tmp();
    const store = await openStore(dir);
    // 1. Real v0.4 active note with a KNOWN revision head: addMemory stamps the
    // lineage origin with no revisions; one reviseMemory establishes head rev1.
    const note = value(await store.addMemory({ content: "seed content" }, createMutationId()));
    value(await store.reviseMemory(note.id, { content: "original note content" }, createMutationId()));
    const headBefore = value(store.getMemory(note.id));
    expect(headBefore.revisions).toHaveLength(1);
    const headRevisionId = headBefore.revisions![0]!.revisionId;
    const tipBefore = JSON.stringify(value(store.tip));
    // 2. Bridge proposal: structured candidate correction bound to the captured head.
    const bridge = value(store.createEvidenceBridgeV2());
    const plan = value(bridge.prepare({
      operation: "suggest_note_correction", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [note.id] },
      selectedCitations: [`note:${note.id}`],
      capability: {
        profile: "structured", respondWith: "structured",
        callback: () => ({ note: "e1", content: "corrected content" })
      }
    }));
    const proposal = value(await bridge.execute(plan, AUTH_ALL));
    expect(proposal.status).toBe("host_structured");
    const correction = (proposal.structured as { kind: "note_correction"; correction: { note: string; content: string; expectedRevisionId: string; cite: string } }).correction;
    expect(correction.note).toBe("e1");
    expect(correction.content).toBe("corrected content");
    expect(correction.expectedRevisionId).toBe(headRevisionId);
    expect(correction.cite).toBe(`note:${note.id}`);
    // 3. The bridge itself changed NOTHING.
    expect(value(store.getMemory(note.id)).content).toBe("original note content");
    expect(JSON.stringify(value(store.tip))).toBe(tipBefore);
    // 4. EXTERNAL application explicitly accepts through the existing mutation API.
    const mutationId = createMutationId();
    const acceptedRaw = await store.reviseMemory(note.id, {
      content: correction.content, expectedRevisionId: correction.expectedRevisionId
    }, mutationId);
    expect(acceptedRaw.ok).toBe(true);
    const afterAccept = value(store.getMemory(note.id));
    expect(afterAccept.content).toBe("corrected content");
    expect(afterAccept.revisions).toHaveLength(2); // exactly one write
    // 5. Exact retry with the same mutation ID and intent returns the original effects.
    const retryRaw = await store.reviseMemory(note.id, {
      content: correction.content, expectedRevisionId: correction.expectedRevisionId
    }, mutationId);
    expect(retryRaw.ok).toBe(true);
    expect(value(store.getMemory(note.id)).revisions).toHaveLength(2); // no duplicate revision
    // 6. Changed intent under the same mutation ID fails closed. The existing
    // frozen mutation path reports incompatible identity reuse as
    // PERSISTENCE_CORRUPTION (T0 D2 receipt identities preserved; not changed here).
    const changed = await store.reviseMemory(note.id, {
      content: "different intent", expectedRevisionId: correction.expectedRevisionId
    }, mutationId);
    expect(changed.ok).toBe(false);
    if (!changed.ok) expect(changed.error.code).toBe("PERSISTENCE_CORRUPTION");
    // 7. A stale proposal cannot be rebased: prepare, intervene, then dispatch.
    const stalePlan = value(bridge.prepare({
      operation: "suggest_note_correction", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [note.id] },
      selectedCitations: [`note:${note.id}`],
      capability: {
        profile: "structured", respondWith: "structured",
        callback: () => ({ note: "e1", content: "stale correction" })
      }
    }));
    const currentHead = value(store.getMemory(note.id));
    const currentHeadId = currentHead.revisions![currentHead.revisions!.length - 1]!.revisionId;
    value(await store.reviseMemory(note.id, { content: "intervening edit", expectedRevisionId: currentHeadId }, createMutationId()));
    const staleResult = value(await bridge.execute(stalePlan, AUTH_ALL));
    expect(staleResult.reason).toBe("stale_evidence");
    // 8. The old expectedRevisionId guard refuses rather than rebasing.
    const guarded = await store.reviseMemory(note.id, {
      content: "rebase attempt", expectedRevisionId: correction.expectedRevisionId
    }, createMutationId());
    expect(guarded.ok).toBe(false);
    if (!guarded.ok) expect(guarded.error.code).toBe("CONFLICT");
    // 9. Reopen: exact retry of the ORIGINAL accepted mutation still returns its effects.
    value(await store.close());
    const reopened = await openStore(dir, "existing");
    const retryAfterReopenRaw = await reopened.reviseMemory(note.id, {
      content: correction.content, expectedRevisionId: correction.expectedRevisionId
    }, mutationId);
    expect(retryAfterReopenRaw.ok).toBe(true);
    expect(value(reopened.getMemory(note.id)).content).toBe("intervening edit"); // no re-application
    value(await reopened.close());
    cleanup(dir);
  }, 120000);
});
