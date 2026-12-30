// tests/t6/cognitive-lifecycle.test.ts — T6 P2 integrated cognitive lifecycle
// over ONE durable v0.4 store exercised through the public API only:
// planner -> notes + real revisions + diary event + temporal graph evidence ->
// Fusion v2 (current + historical) -> EAB v2 (preview/consent/stale/proposal) ->
// independent external acceptance through the existing mutation path ->
// rotate/GC/close/reopen determinism. T6-I01..I04; T6-I05 (installed-package
// composition smoke) lives in scripts/verify-packed-consumer.mjs.
// Existing T1–T5 suites remain the per-feature proof; this file closes only
// the cross-feature composition gaps. Synthetic facts, fixed IDs where the API
// allows, real returned IDs otherwise; no new runtime feature.
import { describe, it, expect, afterEach } from "vitest";
import { createHash } from "node:crypto";
import { mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  planLocalMemoryStore, openDurableEtherMemories, createMutationId,
  STORE_SCHEMA_VERSION_V04, MEMORY_CONTEXT_SCHEMA_VERSION,
  type DurableEtherMemories, type Result, type EvidenceBridgeV2Capability
} from "../../src/index.js";

const V04 = STORE_SCHEMA_VERSION_V04;
const USER = "t6-lifecycle";
const IS_WIN = process.platform === "win32";
const GUARANTEE: "strict" | "recoverable" = IS_WIN ? "recoverable" : "strict";
const asOfNow = () => new Date().toISOString();
const sleep = (ms: number) => new Promise((r) => setTimeout(r, ms));

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}

// Key-order-insensitive canonical form for complete normalized-result comparison.
const canon = (v: unknown): unknown => Array.isArray(v) ? v.map(canon)
  : v && typeof v === "object"
    ? Object.fromEntries(Object.keys(v as object).sort().map((k) => [k, canon((v as Record<string, unknown>)[k])]))
    : v;
const normalized = (v: unknown) => JSON.stringify(canon(v));

// Authoritative file identities (path -> sha256) for byte-change detection.
const treeHashes = (dir: string): Record<string, string> => {
  const out: Record<string, string> = {};
  const walk = (d: string, prefix: string) => {
    for (const e of readdirSync(d, { withFileTypes: true })) {
      const full = join(d, e.name);
      if (e.isDirectory()) walk(full, `${prefix}${e.name}/`);
      else out[`${prefix}${e.name}`] = createHash("sha256").update(readFileSync(full)).digest("hex");
    }
  };
  walk(dir, "");
  return out;
};

const roots: string[] = [];
const stores: DurableEtherMemories[] = [];
afterEach(async () => {
  for (const store of stores.splice(0)) value(await store.close());
  for (const root of roots.splice(0)) rmSync(root, { recursive: true, force: true });
});

interface Lifecycle {
  store: DurableEtherMemories;
  directory: string;
  noteA: string;      // revised twice: tea -> coffee -> oolong
  rev1Id: string;     // "coffee" revision
  rev2Id: string;     // "oolong" revision (current head)
  rev1At: string;
  rev2At: string;
  noteB: string;      // unrelated hobby note (graph target)
  noteArchived: string; // excluded by v2 eligibility defaults
  diary: string;      // eventAt claim
  edgeId: string;     // supported temporal edge A->B
  staleEdgeId: string; // evidence references a nonexistent note
}

async function lifecycleStore(): Promise<Lifecycle> {
  const root = mkdtempSync(join(realpathSync(tmpdir()), "ether-t6-lifecycle-"));
  roots.push(root);
  const plan = value(planLocalMemoryStore({ baseDirectory: root, storeName: "store", durabilityGuarantee: GUARANTEE }));
  expect(plan.supported).toBe(true);
  const store = value(await openDurableEtherMemories({
    userId: USER, directory: plan.directory, schemaVersion: V04,
    durabilityGuarantee: plan.recommendedGuarantee, openMode: "create"
  }));
  stores.push(store);

  const noteA = value(await store.addMemory({ content: "alpha preference: tea", tags: ["pref"] }, createMutationId()));
  const rev1 = value(await store.reviseMemory(noteA.id, { content: "alpha preference: coffee" }, createMutationId()));
  await sleep(10); // distinct revision timestamps for deterministic historyAt selection
  const rev2 = value(await store.reviseMemory(noteA.id, { content: "alpha preference: oolong" }, createMutationId()));
  const noteB = value(await store.addMemory({ content: "beta unrelated hobby note", tags: ["hobby"] }, createMutationId()));
  const noteArchived = value(await store.addMemory({ content: "gamma archived memory", tags: ["old"] }, createMutationId()));
  value(await store.updateMemory(noteArchived.id, { status: "archived" }, createMutationId()));
  const diary = value(await store.addDiaryEntry({
    content: "diary record about the alpha preference change", eventAt: "2026-05-01T00:00:00.000Z", tags: ["journal"]
  }, createMutationId()));
  const edgeId = "t6-edge-ab";
  value(await store.addGraphEdge(edgeId, `memory:${noteA.id}`, `memory:${noteB.id}`, "supports", {}, createMutationId(), {
    intervals: [{ from: "2026-01-01T00:00:00.000Z", to: null, evidence: [{ kind: "note", sourceId: noteA.id, stance: "supports" }] }]
  }));
  const staleEdgeId = "t6-edge-disputed";
  value(await store.addGraphEdge(staleEdgeId, `memory:${noteB.id}`, `memory:${noteA.id}`, "supports", {}, createMutationId(), {
    intervals: [{ from: "2026-01-01T00:00:00.000Z", to: null, evidence: [{ kind: "note", sourceId: noteA.id, stance: "supports" }] }]
  }));
  // Genuine non-traversable control: the link becomes DISPUTED (T3 classification),
  // counted honestly but never promoted into proof or traversed.
  value(await store.setGraphEdgeTemporal(staleEdgeId, {
    intervals: [{ from: "2026-01-01T00:00:00.000Z", to: null, evidence: [{ kind: "note", sourceId: noteA.id, stance: "disputes" }] }]
  }, createMutationId()));

  return {
    store, directory: plan.directory,
    noteA: noteA.id, rev1Id: rev1.revisionId, rev2Id: rev2.revisionId,
    rev1At: rev1.revision.createdAt.toISOString(), rev2At: rev2.revision.createdAt.toISOString(),
    noteB: noteB.id, noteArchived: noteArchived.id, diary: diary.id, edgeId, staleEdgeId
  };
}

const AUTH_ALL = { allowOperation: true, allowHostDisclosure: true, allowDegradedFallback: false };

describe("T6-I01: one durable cognitive lifecycle through planner -> Fusion v2", () => {
  it("I01: current view, historical revision selection, eligibility and supported graph evidence compose", async () => {
    const l = await lifecycleStore();
    // Current view: explicit IDs + graph expansion over the actual store.
    const current = value(l.store.buildMemoryContextV2({
      asOf: asOfNow(),
      noteIds: [l.noteA, l.noteB, l.noteArchived],
      diaryIds: [l.diary],
      graph: { enabled: true }
    }));
    expect(current.schemaVersion).toBe("ether.memory_context.v2");
    const ids = current.items.map((i) => i.cite);
    // Current head content is visible; the archived note is excluded by policy.
    const itemA = current.items.find((i) => i.cite === `note:${l.noteA}`);
    expect(itemA).toBeDefined();
    expect(itemA!.history).toBe("current");
    expect(itemA!.excerpt).toContain("oolong");
    expect(ids).toContain(`note:${l.noteB}`);
    expect(ids).toContain(`diary:${l.diary}`);
    expect(ids).not.toContain(`note:${l.noteArchived}`);
    // Supported graph path: the genuine edge with resolvable evidence appears;
    // the disputed link is counted honestly but never traversed or promoted.
    const edgeIds = current.graph.edges.map((e) => e.id);
    expect(edgeIds).toContain(l.edgeId);
    expect(edgeIds).not.toContain(l.staleEdgeId);
    expect(current.trace.graph.disputedEdges).toBe(1);
    const nodeIds = current.graph.nodes.map((n) => n.id);
    expect(nodeIds).toContain(`memory:${l.noteA}`);
    expect(nodeIds).toContain(`memory:${l.noteB}`);
    expect(current.citations).toContain(`note:${l.noteA}`);
    // Historical view: cutoff between the two revisions selects the real
    // prior postimage ("coffee"), never today's head relabeled.
    const historyAt = new Date((new Date(l.rev1At).getTime() + new Date(l.rev2At).getTime()) / 2).toISOString();
    const historical = value(l.store.buildMemoryContextV2({
      asOf: asOfNow(), noteIds: [l.noteA], historyAt
    }));
    // Historical selections carry note ID + revision ID identity in the cite.
    const histA = historical.items.find((i) => i.cite === `note:${l.noteA}@${l.rev1Id}`);
    expect(histA).toBeDefined();
    expect(histA!.history).toBe("historical_revision");
    expect(histA!.revisionId).toBe(l.rev1Id);
    expect(histA!.excerpt).toContain("coffee");
    expect(histA!.excerpt).not.toContain("oolong");
    // Pre-first-revision cutoff: honest absence, no inferred history.
    const preFirst = value(l.store.buildMemoryContextV2({
      asOf: asOfNow(), noteIds: [l.noteA],
      historyAt: new Date(new Date(l.rev1At).getTime() - 60000).toISOString()
    }));
    expect(preFirst.items.some((i) => i.id === l.noteA)).toBe(false);
  }, 60000);
});

describe("T6-I02: the same Fusion selection through EAB v2 consent gates", () => {
  it("I02: exact preview/alias binding, denied operation zero host access, stale refusal, concurrent canaries", async () => {
    const l = await lifecycleStore();
    const bridge = value(l.store.createEvidenceBridgeV2());
    const query = { asOf: asOfNow(), noteIds: [l.noteA, l.noteB] };
    // Exact preview/alias binding over the real Fusion selection.
    const plan = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query, selectedCitations: [`note:${l.noteA}`, `note:${l.noteB}`]
    }));
    expect(plan.preview.aliases).toHaveLength(2);
    expect(plan.preview.aliases[0]!.alias).toBe("e1");
    expect(plan.preview.aliases[0]!.cite).toBe(`note:${l.noteA}`);
    const excerpt = value(await bridge.execute(plan, AUTH_ALL));
    expect(excerpt.status).toBe("local_excerpt");
    expect(excerpt.text).toContain("oolong");
    expect(excerpt.text).toContain("beta unrelated hobby note");
    expect(excerpt.providedToHost).toEqual([]);
    // Denied operation: prepare requires allowOperation true; the denial is
    // expressed at execute time and is terminal with zero host callback access.
    let callbackCalls = 0;
    const spyCapability = {
      profile: "text", respondWith: "text",
      callback: () => { callbackCalls++; return "host text"; }
    } as unknown as EvidenceBridgeV2Capability;
    const deniedPlan = value(bridge.prepare({
      operation: "semantic_summary", allowOperation: true,
      query, selectedCitations: [`note:${l.noteA}`], capability: spyCapability
    }));
    const denied = value(await bridge.execute(deniedPlan, { allowOperation: false, allowHostDisclosure: true, allowDegradedFallback: true }));
    expect(denied.reason).toBe("operation_denied");
    expect(callbackCalls).toBe(0);
    // Accessor-bearing capabilities are rejected by defensive validation
    // WITHOUT invoking the accessor (own-data discipline).
    let getterReads = 0;
    const accessorCapability = {
      get profile() { getterReads++; return "text"; },
      respondWith: "text",
      callback: () => "host text"
    };
    const accessorResult = bridge.prepare({
      operation: "semantic_summary", allowOperation: true,
      query, selectedCitations: [`note:${l.noteA}`], capability: accessorCapability as unknown as EvidenceBridgeV2Capability
    });
    expect(accessorResult.ok).toBe(false);
    expect(getterReads).toBe(0);
    // Stale refusal: a committed mutation invalidates a prepared plan.
    const stalePlan = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [l.noteA] }, selectedCitations: [`note:${l.noteA}`]
    }));
    value(await l.store.reviseMemory(l.noteA, { content: "alpha preference: pu-erh" }, createMutationId()));
    const stale = value(await bridge.execute(stalePlan, AUTH_ALL));
    expect(stale.reason).toBe("stale_evidence");
    // Concurrent separate contexts: canary contents never cross.
    const planA = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [l.noteA] }, selectedCitations: [`note:${l.noteA}`]
    }));
    const planB = value(bridge.prepare({
      operation: "local_excerpt", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [l.noteB] }, selectedCitations: [`note:${l.noteB}`]
    }));
    const [resultA, resultB] = await Promise.all([
      bridge.execute(planA, AUTH_ALL), bridge.execute(planB, AUTH_ALL)
    ]);
    expect(value(resultA).text).toContain("pu-erh");
    expect(value(resultA).text).not.toContain("beta unrelated");
    expect(value(resultB).text).toContain("beta unrelated");
    expect(value(resultB).text).not.toContain("pu-erh");
  }, 60000);
});

describe("T6-I03: proposal-only bridge + independent external acceptance", () => {
  it("I03: structured correction proposal -> no bridge write -> external reviseMemory -> exact retry after rotate/reopen", async () => {
    const l = await lifecycleStore();
    const headBefore = value(l.store.getMemory(l.noteA));
    const headRevisionId = headBefore.revisions![headBefore.revisions!.length - 1]!.revisionId;
    expect(headRevisionId).toBe(l.rev2Id);
    const tipBefore = JSON.stringify(value(l.store.tip));
    // Bridge proposal only: structured capability returns a candidate correction.
    const bridge = value(l.store.createEvidenceBridgeV2());
    const plan = value(bridge.prepare({
      operation: "suggest_note_correction", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [l.noteA] },
      selectedCitations: [`note:${l.noteA}`],
      capability: { profile: "structured", respondWith: "structured", callback: () => ({ note: "e1", content: "alpha preference: jasmine" }) }
    }));
    const proposal = value(await bridge.execute(plan, AUTH_ALL));
    expect(proposal.status).toBe("host_structured");
    const correction = (proposal.structured as any).correction;
    expect(correction.note).toBe("e1");
    expect(correction.content).toBe("alpha preference: jasmine");
    expect(correction.expectedRevisionId).toBe(headRevisionId);
    // The bridge itself changed NOTHING (state and tip identical).
    expect(value(l.store.getMemory(l.noteA)).content).toBe("alpha preference: oolong");
    expect(JSON.stringify(value(l.store.tip))).toBe(tipBefore);
    // INDEPENDENT external acceptance through the existing mutation API.
    const mutationId = createMutationId();
    const accepted = await l.store.reviseMemory(l.noteA, {
      content: correction.content, expectedRevisionId: correction.expectedRevisionId
    }, mutationId);
    expect(accepted.ok).toBe(true);
    // F06: capture the original accepted result and revision identity.
    const acceptedResult = value(accepted);
    const acceptedNormalized = normalized(acceptedResult);
    const acceptedRevisionId = acceptedResult.revisionId;
    expect(value(l.store.getMemory(l.noteA)).content).toBe("alpha preference: jasmine");
    // Exact immediate retry returns the complete original normalized result.
    const retry = await l.store.reviseMemory(l.noteA, {
      content: correction.content, expectedRevisionId: correction.expectedRevisionId
    }, mutationId);
    expect(retry.ok).toBe(true);
    expect(normalized(value(retry))).toBe(acceptedNormalized);
    expect(value(retry).revisionId).toBe(acceptedRevisionId);
    const changed = await l.store.reviseMemory(l.noteA, {
      content: "different intent", expectedRevisionId: correction.expectedRevisionId
    }, mutationId);
    expect(changed.ok).toBe(false);
    // Unseen mutation ID + stale expectedRevisionId conflicts before no-op.
    const staleGuard = await l.store.reviseMemory(l.noteA, {
      content: "alpha preference: jasmine", expectedRevisionId: headRevisionId
    }, createMutationId());
    expect(staleGuard.ok).toBe(false);
    // Exact historical retry still returns original effects after rotate +
    // collectGarbage + close + reopen. F06: capture the authoritative state,
    // tip and file identities IMMEDIATELY BEFORE the retry — after maintenance,
    // whose legitimate file changes are already included in this baseline
    // (physical hashes are never compared across rotation/GC itself).
    value(await l.store.rotate());
    value(await l.store.collectGarbage());
    value(await l.store.close());
    stores.splice(stores.indexOf(l.store), 1);
    const reopened = value(await openDurableEtherMemories({
      userId: USER, directory: l.directory, schemaVersion: V04,
      durabilityGuarantee: GUARANTEE, openMode: "existing"
    }));
    stores.push(reopened);
    const stateBeforeRetry = normalized(value(reopened.exportData()));
    const tipBeforeRetry = normalized(value(reopened.tip));
    const filesBeforeRetry = normalized(treeHashes(l.directory));
    const revisionsBeforeRetry = value(reopened.getMemory(l.noteA)).revisions!.length;
    const retryAfterReopen = await reopened.reviseMemory(l.noteA, {
      content: correction.content, expectedRevisionId: correction.expectedRevisionId
    }, mutationId);
    expect(retryAfterReopen.ok).toBe(true);
    // Complete normalized result equals the originally accepted result.
    expect(normalized(value(retryAfterReopen))).toBe(acceptedNormalized);
    // Original revision identity returned; no duplicate semantic revision.
    expect(value(retryAfterReopen).revisionId).toBe(acceptedRevisionId);
    expect(value(reopened.getMemory(l.noteA)).revisions!.length).toBe(revisionsBeforeRetry);
    expect(value(reopened.getMemory(l.noteA)).content).toBe("alpha preference: jasmine");
    // No retry-induced tip movement, authoritative byte changes or new effects.
    expect(normalized(value(reopened.tip))).toBe(tipBeforeRetry);
    expect(normalized(treeHashes(l.directory))).toBe(filesBeforeRetry);
    expect(normalized(value(reopened.exportData()))).toBe(stateBeforeRetry);
    // Diary correction and graph evidence reflect changed state without
    // rewriting old hashes: update the diary record and re-query.
    value(await reopened.updateDiary(l.diary, { content: "diary record corrected after acceptance" }, createMutationId()));
    const ctx = value(reopened.buildMemoryContextV2({
      asOf: asOfNow(), noteIds: [l.noteA, l.noteB], diaryIds: [l.diary], graph: { enabled: true }
    }));
    expect(ctx.items.find((i) => i.cite === `note:${l.noteA}`)!.excerpt).toContain("jasmine");
    expect(ctx.items.find((i) => i.cite === `diary:${l.diary}`)!.excerpt).toContain("corrected after acceptance");
    // Graph evidence availability honestly reflects the changed state: the
    // accepted revision changed the evidence source's digest, so the once-
    // supported edge is now accounted as unavailable, never silently promoted.
    expect(ctx.graph.edges.map((e) => e.id)).not.toContain(l.edgeId);
    expect(ctx.trace.graph.unavailableEdges).toBeGreaterThanOrEqual(1);
    expect(ctx.trace.graph.supportedEdges).toBe(0);
  }, 60000);
});

describe("T6-I04: reopen determinism, v1 claim-free defaults, deleted evidence stays deleted", () => {
  it("I04: deterministic normalized Fusion result across reopen; v1 projections claim-free; deleted note does not reappear via historical retry", async () => {
    const l = await lifecycleStore();
    const query = { asOf: asOfNow(), noteIds: [l.noteA, l.noteB], diaryIds: [l.diary], graph: { enabled: true } };
    const first = JSON.stringify(value(l.store.buildMemoryContextV2(query)));
    // Delete noteB: its graph evidence must not reappear through any retry.
    const deleteMutationId = createMutationId();
    value(await l.store.deleteMemory(l.noteB, deleteMutationId));
    value(await l.store.close());
    stores.splice(stores.indexOf(l.store), 1);
    const reopened = value(await openDurableEtherMemories({
      userId: USER, directory: l.directory, schemaVersion: V04,
      durabilityGuarantee: GUARANTEE, openMode: "existing"
    }));
    stores.push(reopened);
    // Historical retry of the delete returns original effects without resurrecting.
    const retryDelete = await reopened.deleteMemory(l.noteB, deleteMutationId);
    expect(retryDelete.ok).toBe(true);
    expect(reopened.getMemory(l.noteB).ok).toBe(false);
    const after = value(reopened.buildMemoryContextV2({
      asOf: query.asOf, noteIds: [l.noteA, l.noteB], diaryIds: [l.diary], graph: { enabled: true }
    }));
    expect(after.items.find((i) => i.cite === `note:${l.noteB}`)).toBeUndefined();
    expect(after.graph.nodes.map((n) => n.id)).not.toContain(`memory:${l.noteB}`);
    // NoteA's own deterministic projection is unchanged by the deletion
    // (compared on stable fields; links to the deleted note legitimately vary).
    const stableProjection = (ctx: any) => JSON.stringify({
      asOf: ctx.asOf,
      items: ctx.items.filter((i: any) => i.cite === `note:${l.noteA}`)
        .map((i: any) => ({ cite: i.cite, excerpt: i.excerpt, history: i.history, revisionId: i.revisionId, retrievalClass: i.retrievalClass }))
    });
    const firstParsed = JSON.parse(first);
    expect(stableProjection(after)).toBe(stableProjection(firstParsed));
    // v1 context remains claim-free by default on the same store.
    const v1 = JSON.parse(JSON.stringify(value(reopened.buildMemoryContext({ purpose: "debug" }))));
    expect(v1.schemaVersion).toBe(MEMORY_CONTEXT_SCHEMA_VERSION);
    expect("trace" in v1).toBe(false);
    expect(JSON.stringify(v1)).not.toContain("revisions");
    // EAB local fallback without any capability: deterministic labeled excerpt.
    const bridge = value(reopened.createEvidenceBridgeV2());
    const plan = value(bridge.prepare({
      operation: "semantic_summary", allowOperation: true,
      query: { asOf: asOfNow(), noteIds: [l.noteA] }, selectedCitations: [`note:${l.noteA}`]
    }));
    const fallback = value(await bridge.execute(plan, { allowOperation: true, allowHostDisclosure: false, allowDegradedFallback: true }));
    expect(fallback.status).toBe("local_fallback");
    expect(fallback.text).toContain("oolong");
    expect(fallback.providedToHost).toEqual([]);
  }, 60000);
});
