import assert from "node:assert/strict";
import { existsSync } from "node:fs";
import * as fs from "node:fs/promises";
import { spawnSync } from "node:child_process";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const root = fileURLToPath(new URL("../", import.meta.url));
const pkg = JSON.parse(await fs.readFile(join(root, "package.json"), "utf8"));
assert.ok(process.argv.length <= 3, "Usage: npm run verify:packed -- [tarball]");
const candidates = (await fs.readdir(root)).filter(name => name.startsWith(`${pkg.name}-`) && name.endsWith(".tgz"));
if (!process.argv[2]) assert.deepEqual(candidates, [`${pkg.name}-${pkg.version}.tgz`], "Run npm pack first; remove stale tarballs or supply an explicit path.");
const tarball = process.argv[2] ? resolve(process.argv[2]) : join(root, candidates[0]);
assert.ok(existsSync(tarball), `Missing tarball: ${tarball}`);
assert.ok(process.env.npm_execpath, "Run this gate through npm run verify:packed.");
// Trusted test-owned allocation on an explicit canonical basis: realpath of the
// OS temporary BASE (never of a caller-supplied store path), so OS alias
// temporary paths (e.g. macOS /var -> /private/var) cannot fail durable-store
// ancestor admission. Cleanup below targets exactly this allocated child.
const work = await fs.mkdtemp(join(await fs.realpath(tmpdir()), "ether-packed-consumer-"));
const run = (args) => {
  const result = spawnSync(process.execPath, args, { cwd: work, encoding: "utf8" });
  assert.equal(result.status, 0, `${args.join(" ")}\n${result.error ?? ""}\n${result.stdout}\n${result.stderr}`);
  return result.stdout;
};
const files = async (directory, prefix = "") => {
  const result = [];
  for (const entry of await fs.readdir(directory, { withFileTypes: true })) {
    const name = `${prefix}${entry.name}`;
    if (entry.isDirectory()) result.push(...await files(join(directory, entry.name), `${name}/`));
    else { assert.ok(entry.isFile(), `Unexpected package entry: ${name}`); result.push(name); }
  }
  return result.sort();
};

try {
  await fs.writeFile(join(work, "package.json"), JSON.stringify({ name: "ether-packed-consumer", private: true, type: "module" }));
  run([process.env.npm_execpath, "install", "--ignore-scripts", "--prefer-offline", "--no-audit", "--no-fund", tarball]);
  const installed = join(work, "node_modules", pkg.name);
  const dist = await files(join(root, "dist"), "dist/");
  const expected = [...dist, "package.json", "README.md", "LICENSE", "CONTRIBUTORS.md"].sort();
  assert.deepEqual(await files(installed), expected, "Packed contents must contain only emitted dist and the published metadata/docs.");
  for (const name of expected) {
    assert.deepEqual(await fs.readFile(join(installed, name)), await fs.readFile(join(root, name)), `Packed file differs: ${name}`);
  }
  const internalModules = dist.filter(name => name.endsWith(".js")).map(name => `${pkg.name}/${name}`);
  await fs.writeFile(join(work, "consumer.mjs"), `
    import assert from "node:assert/strict";
    import * as fs from "node:fs/promises";
    import { join } from "node:path";
    import * as api from "ether-memories";
    import { EtherMemoriesCore, openDurableEtherMemories, createMutationId, migrateStandaloneSnapshot } from "ether-memories";
    const summary = await api.summarizeWithHost({ text: "abcdef", maxChars: 3, allowHostDisclosure: false });
    assert.deepEqual(summary, { ok: true, value: { text: "abc", source: "local" } });
    const adaptive = await api.summarizeAdaptive({ operation: "local_excerpt", text: "abcdef", maxChars: 3 });
    assert.equal(adaptive.ok, true); assert.equal(adaptive.value.text, "abc"); assert.equal(adaptive.value.route, "local-deterministic");
    const snapshotPath = join(process.cwd(), "snapshot.json");
    const core = new EtherMemoriesCore({ userId: "packed-consumer", storagePath: snapshotPath });
    const note = core.addMemory({ content: "package consumer" });
    assert.ok(note.ok);
    const explanation = core.explainMemory(note.value.id, { asOf: 1893456000000 });
    assert.ok(explanation.ok);
    assert.equal(explanation.value.note.id, note.value.id);
    assert.equal(explanation.value.asOf, 1893456000000);
    assert.equal(explanation.value.note.content, undefined);
    const health = core.inspectMemoryHealth({ asOf: 1893456000000 });
    assert.ok(health.ok);
    assert.equal(health.value.coverage.inspectedCount, 1);
    const dream = core.previewDreamCycle({ kind: "ids", ids: [note.value.id] }, { asOf: 1893456000000 });
    assert.ok(dream.ok, JSON.stringify(dream));
    assert.equal(dream.value.algorithm, "ether.dream.v1");
    assert.deepEqual(dream.value.selectedSourceIds, [note.value.id]);
    assert.equal(JSON.stringify(dream.value).includes("package consumer"), false);
    const logicalBeforeDream = core.exportData();
    const analysis = core.runDreamCycle(dream.value);
    assert.ok(analysis.ok, JSON.stringify(analysis));
    assert.equal(analysis.value.sourceCount, 1);
    assert.equal(analysis.value.proposalCount, 0, "Exact source output is suppressed.");
    assert.deepEqual(core.runDreamCycle(dream.value), analysis);
    const emptyPlan = core.previewDreamCycle({ kind: "tags", tags: ["missing"] }, { asOf: 1893456000000 });
    assert.ok(emptyPlan.ok);
    const emptyDream = core.runDreamCycle(emptyPlan.value);
    assert.ok(emptyDream.ok); assert.deepEqual(emptyDream.value.proposals, []);
    assert.deepEqual(core.exportData(), logicalBeforeDream);
    for (const name of ["runDreamCycle", "validateDreamPlan", "captureDreamDependencies", "buildDreamPlan", "analyzeDreamContent", "analyzeDreamSnapshot", "buildDreamResult", "admitDreamProposals",
      "DreamCycleResult", "DreamProposal", "DreamProposalEvidence", "DreamAnalysisSnapshot", "DreamCapturedDependencies", "DreamAnalysisBinding"]) assert.equal(api[name], undefined, name);
    assert.equal(api.previewDreamCycle, undefined, "Pure planning implementation must stay internal.");
    assert.equal(api.canonicalJson, undefined, "Hash encoding internals must stay internal.");
    assert.ok((await core.save()).ok);
    const loaded = new EtherMemoriesCore({ userId: "packed-consumer", storagePath: snapshotPath });
    assert.ok((await loaded.load()).ok);
    // Legacy JSON snapshots omit undefined optional fields by design.
    assert.deepEqual(JSON.parse(JSON.stringify(loaded.exportData())), JSON.parse(JSON.stringify(core.exportData())));
    const sourceBytes = await fs.readFile(snapshotPath);
    const migrationOptions = { userId: "packed-consumer", sourcePath: snapshotPath,
      directory: join(process.cwd(), "migrated-store"), durabilityGuarantee: "recoverable" };
    const migrated = await migrateStandaloneSnapshot(migrationOptions);
    assert.equal(migrated.ok, true, JSON.stringify(migrated));
    assert.equal(migrated.value.history, "snapshot-only");
    const migratedRuntime = await openDurableEtherMemories({ ...migrationOptions, openMode: "existing" });
    assert.equal(migratedRuntime.ok, true, JSON.stringify(migratedRuntime));
    try {
      assert.deepEqual(JSON.parse(JSON.stringify(migratedRuntime.value.exportData().value)), JSON.parse(JSON.stringify(core.exportData())));
      assert.equal((await migrateStandaloneSnapshot(migrationOptions)).ok, false);
      assert.deepEqual(await fs.readFile(snapshotPath), sourceBytes);
    } finally { assert.equal((await migratedRuntime.value.close()).ok, true); }
    const options = { userId: "packed-consumer", directory: join(process.cwd(), "durable-store") };
    const opened = await openDurableEtherMemories(options);
    let durable;
    if (process.platform === "win32") {
      assert.equal(opened.ok, false);
      assert.equal(opened.error.code, "DURABILITY_UNAVAILABLE");
      durable = "strict fails closed: DURABILITY_UNAVAILABLE";
    } else {
      assert.ok(opened.ok, JSON.stringify(opened));
      try { assert.ok((await opened.value.addMemory({ content: "durable consumer" }, createMutationId())).ok); }
      finally { assert.ok((await opened.value.close()).ok); }
      const reopened = await openDurableEtherMemories({ ...options, openMode: "existing" });
      assert.ok(reopened.ok, JSON.stringify(reopened));
      try {
        const exported = reopened.value.exportData();
        assert.ok(exported.ok);
        assert.ok(exported.value.memoryNotes.some(note => note.content === "durable consumer"));
        const logical = new EtherMemoriesCore({ userId: "packed-consumer" });
        assert.ok(logical.importData(exported.value).ok);
        assert.deepEqual(reopened.value.inspectMemoryHealth({ asOf: 1893456000000 }), logical.inspectMemoryHealth({ asOf: 1893456000000 }));
        assert.deepEqual(reopened.value.previewDreamCycle({ kind: "all_active" }, { asOf: 1893456000000 }), logical.previewDreamCycle({ kind: "all_active" }, { asOf: 1893456000000 }));
        const durableDreamPlan = reopened.value.previewDreamCycle({ kind: "all_active" }, { asOf: 1893456000000 });
        assert.ok(durableDreamPlan.ok);
        assert.deepEqual(reopened.value.runDreamCycle(durableDreamPlan.value), logical.runDreamCycle(durableDreamPlan.value));
        assert.deepEqual(reopened.value.runDreamCycle(durableDreamPlan.value), reopened.value.runDreamCycle(durableDreamPlan.value));
        const durableEmptyPlan = reopened.value.previewDreamCycle({ kind: "tags", tags: ["missing"] }, { asOf: 1893456000000 });
        assert.ok(durableEmptyPlan.ok);
        assert.deepEqual(reopened.value.runDreamCycle(durableEmptyPlan.value), logical.runDreamCycle(durableEmptyPlan.value));
        assert.deepEqual(reopened.value.exportData(), exported);
        for (const note of exported.value.memoryNotes) {
          assert.deepEqual(reopened.value.explainMemory(note.id, { asOf: 1893456000000 }), logical.explainMemory(note.id, { asOf: 1893456000000 }));
        }
      } finally { assert.ok((await reopened.value.close()).ok); }
      durable = "native strict write/reopen passed";
    }
    const recoverableOptions = { userId: "packed-consumer", directory: join(process.cwd(), "recoverable-store"), durabilityGuarantee: "recoverable" };
    const recoverable = await openDurableEtherMemories(recoverableOptions);
    assert.ok(recoverable.ok, JSON.stringify(recoverable));
    const retained = await recoverable.value.addMemory({ content: "  Packed recoverable facts remain authoritative.  " }, "packed-t5-stable");
    assert.ok(retained.ok, JSON.stringify(retained));
    assert.ok((await recoverable.value.rotate()).ok);
    assert.ok((await recoverable.value.collectGarbage()).ok);
    assert.ok((await recoverable.value.runMaintenance()).ok);
    assert.ok((await recoverable.value.close()).ok);
    const recoverableReopen = await openDurableEtherMemories({ ...recoverableOptions, openMode: "existing" });
    assert.ok(recoverableReopen.ok, JSON.stringify(recoverableReopen));
    try {
      const retry = await recoverableReopen.value.addMemory({ content: "  Packed recoverable facts remain authoritative.  " }, "packed-t5-stable");
      assert.deepEqual(retry, retained);
      const snapshot = recoverableReopen.value.exportData(), tip = recoverableReopen.value.tip;
      assert.ok(snapshot.ok);
      assert.equal(snapshot.value.memoryNotes.length, 1);
      const logical = new EtherMemoriesCore({ userId: "packed-consumer" }); assert.ok(logical.importData(snapshot.value).ok);
      assert.deepEqual(recoverableReopen.value.explainMemory(retained.value.id, { asOf: 1893456000000 }), logical.explainMemory(retained.value.id, { asOf: 1893456000000 }));
      assert.deepEqual(recoverableReopen.value.inspectMemoryHealth({ asOf: 1893456000000 }), logical.inspectMemoryHealth({ asOf: 1893456000000 }));
      const plan = recoverableReopen.value.previewDreamCycle({ kind: "all_active" }, { asOf: 1893456000000 }); assert.ok(plan.ok);
      assert.deepEqual(plan, logical.previewDreamCycle({ kind: "all_active" }, { asOf: 1893456000000 }));
      assert.deepEqual(recoverableReopen.value.runDreamCycle(plan.value), logical.runDreamCycle(plan.value));
      assert.deepEqual(recoverableReopen.value.runDreamCycle(plan.value), logical.runDreamCycle(plan.value));
      assert.deepEqual(recoverableReopen.value.exportData(), snapshot); assert.deepEqual(recoverableReopen.value.tip, tip);
    } finally { assert.ok((await recoverableReopen.value.close()).ok); }
    // T2 Diary v2 installed-package consumption proof (additive). The temporal
    // API is a facade method plus type-only exports: the frozen 36 root runtime
    // exports are unchanged and asserted below.
    const t2Options = { userId: "packed-consumer", directory: join(process.cwd(), "t2-store"), durabilityGuarantee: "recoverable", schemaVersion: api.STORE_SCHEMA_VERSION_V04 };
    const t2 = await openDurableEtherMemories(t2Options);
    assert.ok(t2.ok, JSON.stringify(t2));
    try {
      const added = await t2.value.addDiaryEntry({ content: "packed t2 temporal", eventAt: "2026-12-10T00:00:00+10:00" }, createMutationId());
      assert.ok(added.ok, JSON.stringify(added));
      assert.equal(added.value.eventAt.toISOString(), "2026-12-09T14:00:00.000Z");
      assert.deepEqual(added.value.eventTimeProvenance, { kind: "caller_claimed" });
      const hit = t2.value.queryDiaryByEventTime({ from: "2026-12-09T00:00:00Z", to: "2026-12-10T00:00:00Z" });
      assert.ok(hit.ok && hit.value.length === 1 && hit.value[0].id === added.value.id, JSON.stringify(hit));
      const miss = t2.value.queryDiaryByEventTime({ from: "2026-12-10T00:00:00Z", to: "2026-12-11T00:00:00Z" });
      assert.ok(miss.ok && miss.value.length === 0, JSON.stringify(miss));
      const invalid = await t2.value.addDiaryEntry({ content: "bad instant", eventAt: "2026-02-30T00:00:00Z" }, createMutationId());
      assert.equal(invalid.ok, false);
      const ctx = t2.value.buildMemoryContext({ purpose: "debug", query: { diaryIds: [added.value.id] } });
      assert.ok(ctx.ok, JSON.stringify(ctx));
      assert.equal(JSON.stringify(ctx.value).includes("eventAt"), false, "default context must not disclose event claims");
    } finally { assert.ok((await t2.value.close()).ok); }
    // T1 carry-forward (XP-03 optional, completed within budget): installed-package
    // v0.4 revision/reopen/retry smoke proof.
    const t1Options = { userId: "packed-consumer", directory: join(process.cwd(), "t1-store"), durabilityGuarantee: "recoverable", schemaVersion: api.STORE_SCHEMA_VERSION_V04 };
    const t1 = await openDurableEtherMemories(t1Options);
    assert.ok(t1.ok, JSON.stringify(t1));
    let t1NoteId = "", t1RevisionId = "", t1ReviseMutation = "";
    try {
      const added = await t1.value.addMemory({ content: "packed t1 v1" }, createMutationId());
      assert.ok(added.ok, JSON.stringify(added));
      t1NoteId = added.value.id;
      t1ReviseMutation = createMutationId();
      const revised = await t1.value.reviseMemory(t1NoteId, { content: "packed t1 v2" }, t1ReviseMutation);
      assert.ok(revised.ok, JSON.stringify(revised));
      t1RevisionId = revised.value.revisionId;
      const got = t1.value.getMemory(t1NoteId);
      assert.ok(got.ok && got.value.content === "packed t1 v2", JSON.stringify(got));
      assert.deepEqual(got.value.revisions.map(r => r.revisionId), [t1RevisionId]);
    } finally { assert.ok((await t1.value.close()).ok); }
    const t1Reopen = await openDurableEtherMemories({ ...t1Options, openMode: "existing" });
    assert.ok(t1Reopen.ok, JSON.stringify(t1Reopen));
    try {
      // Exact retry after reopen returns the original committed revision result.
      const retry = await t1Reopen.value.reviseMemory(t1NoteId, { content: "packed t1 v2" }, t1ReviseMutation);
      assert.ok(retry.ok, JSON.stringify(retry));
      assert.equal(retry.value.revisionId, t1RevisionId);
      const got = t1Reopen.value.getMemory(t1NoteId);
      assert.ok(got.ok && got.value.content === "packed t1 v2", JSON.stringify(got));
      assert.deepEqual(got.value.revisions.map(r => r.revisionId), [t1RevisionId]);
      // Changed intent with the same identity fails closed.
      const changed = await t1Reopen.value.reviseMemory(t1NoteId, { content: "packed t1 v3" }, t1ReviseMutation);
      assert.equal(changed.ok, false);
    } finally { assert.ok((await t1Reopen.value.close()).ok); }
    // T3 Temporal Mind Graph installed-package consumption proof (additive).
    // Facade methods plus type-only exports: the frozen 36 root runtime exports
    // are unchanged and asserted below.
    const t3Options = { userId: "packed-consumer", directory: join(process.cwd(), "t3-store"), durabilityGuarantee: "recoverable", schemaVersion: api.STORE_SCHEMA_VERSION_V04 };
    const t3 = await openDurableEtherMemories(t3Options);
    assert.ok(t3.ok, JSON.stringify(t3));
    let t3Root = "", t3Digest = "";
    try {
      const note = await t3.value.addMemory({ content: "packed t3 evidence" }, createMutationId());
      assert.ok(note.ok, JSON.stringify(note));
      const diary = await t3.value.addDiaryEntry({ content: "packed t3 entry" }, createMutationId());
      assert.ok(diary.ok, JSON.stringify(diary));
      t3Root = "memory:" + note.value.id;
      const mutationId = createMutationId();
      const temporal = { intervals: [{ from: "2026-01-01T00:00:00Z", to: null,
        evidence: [{ kind: "note", sourceId: note.value.id, stance: "supports" }] }] };
      const edge = await t3.value.addGraphEdge("packed-edge-t3", "memory:" + note.value.id, "diary:" + diary.value.id,
        "supports", {}, mutationId, temporal);
      assert.ok(edge.ok, JSON.stringify(edge));
      assert.equal(edge.value.temporal.intervals[0].from, "2026-01-01T00:00:00.000Z");
      assert.match(edge.value.temporal.intervals[0].evidence[0].digest, /^[a-f0-9]{64}$/);
      t3Digest = edge.value.temporal.intervals[0].evidence[0].digest;
      // Explicit as-of query: hit inside the open interval, miss before it.
      const hit = t3.value.queryGraphAtTime({ root: t3Root, asOf: "2026-06-01T00:00:00Z" });
      assert.ok(hit.ok, JSON.stringify(hit));
      assert.deepEqual(hit.value.edges.map(e => e.id), ["packed-edge-t3"]);
      const miss = t3.value.queryGraphAtTime({ root: t3Root, asOf: "2025-01-01T00:00:00Z" });
      assert.ok(miss.ok && miss.value.edges.length === 0, JSON.stringify(miss));
      assert.equal(miss.value.diagnostics.find(d => d.edgeId === "packed-edge-t3").classification, "inactive");
      // Typed local evidence-reference construction helper.
      const ref = t3.value.buildGraphEvidenceRef({ kind: "note", sourceId: note.value.id, stance: "supports" });
      assert.ok(ref.ok && ref.value.digest === t3Digest, JSON.stringify(ref));
      // Correction replaces the complete annotation; exact retry of the original
      // create+annotate mutation returns the ORIGINAL committed result.
      const corrected = await t3.value.setGraphEdgeTemporal("packed-edge-t3",
        { intervals: [{ from: "2027-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: note.value.id, stance: "supports" }] }] },
        createMutationId());
      assert.ok(corrected.ok, JSON.stringify(corrected));
      assert.equal(corrected.value.temporal.intervals[0].from, "2027-01-01T00:00:00.000Z");
      const retry = await t3.value.addGraphEdge("packed-edge-t3", "memory:" + note.value.id, "diary:" + diary.value.id,
        "supports", {}, mutationId, temporal);
      assert.deepEqual(JSON.parse(JSON.stringify(retry)), JSON.parse(JSON.stringify(edge)));
      // Default context must not leak temporal claims, edge ids or digests.
      const ctx = t3.value.buildMemoryContext({ purpose: "debug", query: { text: "packed t3 evidence" } });
      assert.ok(ctx.ok, JSON.stringify(ctx));
      const ctxText = JSON.stringify(ctx.value);
      assert.equal(ctxText.includes("packed-edge-t3"), false, "default context must not disclose temporal edges");
      assert.equal(ctxText.includes(t3Digest), false, "default context must not disclose evidence digests");
      assert.equal(ctxText.includes("temporal"), false);
    } finally { assert.ok((await t3.value.close()).ok); }
    const t3Reopen = await openDurableEtherMemories({ ...t3Options, openMode: "existing" });
    assert.ok(t3Reopen.ok, JSON.stringify(t3Reopen));
    try {
      // Reopen: the corrected annotation and deterministic query results persist.
      const hit = t3Reopen.value.queryGraphAtTime({ root: t3Root, asOf: "2027-06-01T00:00:00Z" });
      assert.ok(hit.ok && hit.value.edges.map(e => e.id).includes("packed-edge-t3"), JSON.stringify(hit));
      const exported = t3Reopen.value.exportData();
      assert.ok(exported.ok, JSON.stringify(exported));
      const stored = exported.value.graph.edges.find(e => e.id === "packed-edge-t3");
      assert.ok(stored && stored.temporal && stored.temporal.intervals[0].from === "2027-01-01T00:00:00.000Z",
        "reopened store must preserve the temporal annotation");
      assert.equal(stored.temporal.intervals[0].evidence[0].digest, t3Digest);
    } finally { assert.ok((await t3Reopen.value.close()).ok); }
    // T4 Retrieval Fusion v2 installed-package consumption proof (additive).
    // Facade method plus type-only exports: the frozen 36 root runtime exports
    // are unchanged and asserted below.
    const t4Options = { userId: "packed-consumer", directory: join(process.cwd(), "t4-store"), durabilityGuarantee: "recoverable", schemaVersion: api.STORE_SCHEMA_VERSION_V04 };
    const t4 = await openDurableEtherMemories(t4Options);
    assert.ok(t4.ok, JSON.stringify(t4));
    let t4AsOf = "", t4CtxJson = "";
    try {
      const note = await t4.value.addMemory({ content: "packed t4 alpha content" }, createMutationId());
      assert.ok(note.ok, JSON.stringify(note));
      const entry = await t4.value.addDiaryEntry({ content: "diary beta entry" }, createMutationId());
      assert.ok(entry.ok, JSON.stringify(entry));
      const edge = await t4.value.addGraphEdge("packed-edge-t4", "memory:" + note.value.id, "diary:" + entry.value.id,
        "supports", {}, createMutationId(),
        { intervals: [{ from: "2026-01-01T00:00:00Z", to: null, evidence: [{ kind: "note", sourceId: note.value.id, stance: "supports" }] }] });
      assert.ok(edge.ok, JSON.stringify(edge));
      const exported = t4.value.exportData();
      assert.ok(exported.ok, JSON.stringify(exported));
      const times = [...exported.value.memoryNotes.map(n => new Date(n.updatedAt).getTime()),
        ...exported.value.diary.map(d => new Date(d.updatedAt).getTime())];
      t4AsOf = new Date(Math.max(...times) + 1000).toISOString();
      const ctx = t4.value.buildMemoryContextV2({ asOf: t4AsOf, text: "packed t4", graph: { enabled: true, depth: 1 } });
      assert.ok(ctx.ok, JSON.stringify(ctx));
      assert.equal(ctx.value.schemaVersion, "ether.memory_context.v2");
      // Exact expected fusion: note matches lexically; diary is recalled via the supported path.
      assert.deepEqual(ctx.value.items.map(i => i.kind + ":" + i.retrievalClass),
        ["note:exact_phrase", "diary:graph_only"]);
      assert.deepEqual(ctx.value.graph.edges.map(e => e.id), ["packed-edge-t4"]);
      assert.equal(/[a-f0-9]{64}/.test(JSON.stringify(ctx.value)), false, "v2 must not emit digests");
      t4CtxJson = JSON.stringify(ctx.value);
      // v1 defaults are unchanged alongside v2.
      const v1 = t4.value.buildMemoryContext({ purpose: "debug", query: { text: "packed t4" } });
      assert.ok(v1.ok, JSON.stringify(v1));
      assert.equal(v1.value.schemaVersion, "ether.memory_context.v1");
      // Typed invalid input through the installed package.
      const bad = t4.value.buildMemoryContextV2({ asOf: "2026-06-01" });
      assert.equal(bad.ok, false);
      assert.equal(bad.error.code, "INVALID_INPUT");
    } finally { assert.ok((await t4.value.close()).ok); }
    const t4Reopen = await openDurableEtherMemories({ ...t4Options, openMode: "existing" });
    assert.ok(t4Reopen.ok, JSON.stringify(t4Reopen));
    try {
      // Reopen: the deterministic v2 result is byte-identical after normalization.
      const again = t4Reopen.value.buildMemoryContextV2({ asOf: t4AsOf, text: "packed t4", graph: { enabled: true, depth: 1 } });
      assert.ok(again.ok, JSON.stringify(again));
      assert.equal(JSON.stringify(again.value), t4CtxJson);
    } finally { assert.ok((await t4Reopen.value.close()).ok); }
    // Standalone Core v2 method through the package root (any schema; v0.3 state
    // simply has no revisions or temporal annotations).
    const coreV2 = new EtherMemoriesCore({ userId: "packed-consumer" });
    const coreNote = coreV2.addMemory({ content: "core v2 probe" });
    assert.ok(coreNote.ok, JSON.stringify(coreNote));
    const coreCtx = coreV2.buildMemoryContextV2({ asOf: new Date(Date.now() + 1000).toISOString(), noteIds: [coreNote.value.id] });
    assert.ok(coreCtx.ok, JSON.stringify(coreCtx));
    assert.equal(coreCtx.value.schemaVersion, "ether.memory_context.v2");
    assert.equal(coreCtx.value.items.length, 1);
    assert.equal(coreCtx.value.items[0].retrievalClass, "explicit_id");
    // T5 EAB v2 + platform planner installed-package consumption proof (additive).
    // Root runtime exports grow 36 -> 37 (planLocalMemoryStore only); the bridge
    // factory and fingerprint helper remain internal (asserted undefined below).
    const t5Plan = api.planLocalMemoryStore({ baseDirectory: process.cwd(), storeName: "t5-planned-store", durabilityGuarantee: "recoverable" });
    assert.ok(t5Plan.ok, JSON.stringify(t5Plan));
    assert.equal(t5Plan.value.storeName, "t5-planned-store");
    assert.equal(typeof t5Plan.value.directory, "string");
    assert.equal(t5Plan.value.platform, process.platform);
    const t5BadPlan = api.planLocalMemoryStore({ baseDirectory: "relative/path", storeName: "x" });
    assert.equal(t5BadPlan.ok, false);
    assert.equal(t5BadPlan.error.code, "INVALID_INPUT");
    const t5BadName = api.planLocalMemoryStore({ baseDirectory: process.cwd(), storeName: "../escape" });
    assert.equal(t5BadName.ok, false);
    // Bridge through the Core root API: preview, denied host zero calls, approved
    // fallback, structured response with local citation mapping, stale refusal.
    const t5Core = new EtherMemoriesCore({ userId: "packed-consumer", schemaVersion: api.STORE_SCHEMA_VERSION_V04 });
    const t5Note = t5Core.addMemory({ content: "packed t5 bridge note" });
    assert.ok(t5Note.ok, JSON.stringify(t5Note));
    const t5Bridge = t5Core.createEvidenceBridgeV2();
    assert.ok(t5Bridge.ok, JSON.stringify(t5Bridge));
    const t5AsOf = new Date(Date.now() + 1000).toISOString();
    const t5Ctx = t5Core.buildMemoryContextV2({ asOf: t5AsOf, noteIds: [t5Note.value.id] });
    assert.ok(t5Ctx.ok, JSON.stringify(t5Ctx));
    const t5Cite = t5Ctx.value.items[0].cite;
    let t5HostCalls = 0;
    const t5Input = {
      operation: "semantic_summary", allowOperation: true,
      query: { asOf: t5AsOf, noteIds: [t5Note.value.id] },
      selectedCitations: [t5Cite],
      capability: { profile: "structured", respondWith: "structured",
        callback: () => { t5HostCalls++; return { summary: "packed summary", aliases: ["e1"] }; } }
    };
    const t5Prepared = t5Bridge.value.prepare(t5Input);
    assert.ok(t5Prepared.ok, JSON.stringify(t5Prepared));
    assert.equal(t5Prepared.value.preview.aliases[0].cite, t5Cite);
    assert.equal(JSON.stringify(t5Prepared.value.preview.payload).includes(t5Note.value.id), false,
      "host payload must not carry raw note ids");
    // Denied operation: terminal, zero host calls, no fallback even when allowed.
    const t5Denied = await t5Bridge.value.execute(t5Prepared.value,
      { allowOperation: false, allowHostDisclosure: true, allowDegradedFallback: true });
    assert.ok(t5Denied.ok, JSON.stringify(t5Denied));
    assert.equal(t5Denied.value.reason, "operation_denied");
    assert.equal(t5HostCalls, 0);
    // Approved structured response: aliases re-resolve to local citations only.
    const t5Prepared2 = t5Bridge.value.prepare(t5Input);
    assert.ok(t5Prepared2.ok, JSON.stringify(t5Prepared2));
    const t5Result = await t5Bridge.value.execute(t5Prepared2.value,
      { allowOperation: true, allowHostDisclosure: true, allowDegradedFallback: false });
    assert.ok(t5Result.ok, JSON.stringify(t5Result));
    assert.equal(t5Result.value.status, "host_structured");
    assert.deepEqual(t5Result.value.citations, [t5Cite]);
    assert.equal(t5HostCalls, 1);
    // Approved local fallback when the capability is absent.
    const t5FallbackPlan = t5Bridge.value.prepare({
      operation: "semantic_summary", allowOperation: true,
      query: { asOf: t5AsOf, noteIds: [t5Note.value.id] },
      selectedCitations: [t5Cite]
    });
    assert.ok(t5FallbackPlan.ok, JSON.stringify(t5FallbackPlan));
    const t5Fallback = await t5Bridge.value.execute(t5FallbackPlan.value,
      { allowOperation: true, allowHostDisclosure: true, allowDegradedFallback: true });
    assert.ok(t5Fallback.ok, JSON.stringify(t5Fallback));
    assert.equal(t5Fallback.value.status, "local_fallback");
    assert.equal(t5Fallback.value.reason, "capability_absent");
    assert.equal(t5Fallback.value.text, "packed t5 bridge note");
    // Stale source refusal: a mutation after prepare invalidates the plan.
    const t5StalePlan = t5Bridge.value.prepare(t5Input);
    assert.ok(t5StalePlan.ok, JSON.stringify(t5StalePlan));
    t5Core.addMemory({ content: "mutated after prepare" });
    const t5Stale = await t5Bridge.value.execute(t5StalePlan.value,
      { allowOperation: true, allowHostDisclosure: true, allowDegradedFallback: false });
    assert.ok(t5Stale.ok, JSON.stringify(t5Stale));
    assert.equal(t5Stale.value.reason, "stale_evidence");
    // Durable facade bridge member through the installed package.
    const t5Options = { userId: "packed-consumer", directory: join(process.cwd(), "t5-store"), durabilityGuarantee: "recoverable", schemaVersion: api.STORE_SCHEMA_VERSION_V04 };
    const t5Store = await openDurableEtherMemories(t5Options);
    assert.ok(t5Store.ok, JSON.stringify(t5Store));
    try {
      const t5DurableNote = await t5Store.value.addMemory({ content: "durable t5 note" }, createMutationId());
      assert.ok(t5DurableNote.ok, JSON.stringify(t5DurableNote));
      const t5DurableBridge = t5Store.value.createEvidenceBridgeV2();
      assert.ok(t5DurableBridge.ok, JSON.stringify(t5DurableBridge));
      const t5DurableAsOf = new Date(Date.now() + 1000).toISOString();
      const t5DurablePlan = t5DurableBridge.value.prepare({
        operation: "local_excerpt", allowOperation: true,
        query: { asOf: t5DurableAsOf, noteIds: [t5DurableNote.value.id] },
        selectedCitations: ["note:" + t5DurableNote.value.id]
      });
      assert.ok(t5DurablePlan.ok, JSON.stringify(t5DurablePlan));
      const t5DurableResult = await t5DurableBridge.value.execute(t5DurablePlan.value,
        { allowOperation: true, allowHostDisclosure: false, allowDegradedFallback: false });
      assert.ok(t5DurableResult.ok, JSON.stringify(t5DurableResult));
      assert.equal(t5DurableResult.value.status, "local_excerpt");
      assert.equal(t5DurableResult.value.text, "durable t5 note");
    } finally { assert.ok((await t5Store.value.close()).ok); }
    // T6-I05: combined cognitive lifecycle smoke through the installed package:
    // planner -> durable v0.4 -> note + revision + diary event + temporal edge ->
    // Fusion v2 (current + supported graph) -> EAB local_excerpt over the same
    // selection. Additive composition proof; per-feature installed cases above.
    const t6Plan = api.planLocalMemoryStore({ baseDirectory: process.cwd(), storeName: "t6-store", durabilityGuarantee: "recoverable" });
    assert.ok(t6Plan.ok, JSON.stringify(t6Plan));
    const t6Store = await openDurableEtherMemories({ userId: "packed-consumer", directory: t6Plan.value.directory, schemaVersion: api.STORE_SCHEMA_VERSION_V04, durabilityGuarantee: "recoverable", openMode: "create" });
    assert.ok(t6Store.ok, JSON.stringify(t6Store));
    try {
      const t6Note = await t6Store.value.addMemory({ content: "t6 packed lifecycle note" }, createMutationId());
      assert.ok(t6Note.ok, JSON.stringify(t6Note));
      const t6NoteB = await t6Store.value.addMemory({ content: "t6 packed second note" }, createMutationId());
      assert.ok(t6NoteB.ok, JSON.stringify(t6NoteB));
      const t6Rev = await t6Store.value.reviseMemory(t6Note.value.id, { content: "t6 packed lifecycle note revised" }, createMutationId());
      assert.ok(t6Rev.ok, JSON.stringify(t6Rev));
      const t6Diary = await t6Store.value.addDiaryEntry({ content: "t6 packed diary", eventAt: "2026-05-01T00:00:00.000Z" }, createMutationId());
      assert.ok(t6Diary.ok, JSON.stringify(t6Diary));
      const t6Edge = await t6Store.value.addGraphEdge("t6-packed-edge", "memory:" + t6Note.value.id, "memory:" + t6NoteB.value.id, "supports", {}, createMutationId(),
        { intervals: [{ from: "2026-01-01T00:00:00.000Z", to: null, evidence: [{ kind: "note", sourceId: t6Note.value.id, stance: "supports" }] }] });
      assert.ok(t6Edge.ok, JSON.stringify(t6Edge));
      const t6AsOf = new Date(Date.now() + 1000).toISOString();
      const t6Ctx = t6Store.value.buildMemoryContextV2({ asOf: t6AsOf, noteIds: [t6Note.value.id, t6NoteB.value.id], diaryIds: [t6Diary.value.id], graph: { enabled: true } });
      assert.ok(t6Ctx.ok, JSON.stringify(t6Ctx));
      assert.equal(t6Ctx.value.schemaVersion, "ether.memory_context.v2");
      assert.ok(t6Ctx.value.items.some((i) => i.cite === "note:" + t6Note.value.id && i.excerpt.includes("revised")), "current head content visible");
      assert.ok(t6Ctx.value.graph.edges.some((e) => e.id === "t6-packed-edge"), "supported temporal edge traversed");
      const t6Bridge = t6Store.value.createEvidenceBridgeV2();
      assert.ok(t6Bridge.ok, JSON.stringify(t6Bridge));
      const t6Prepared = t6Bridge.value.prepare({ operation: "local_excerpt", allowOperation: true, query: { asOf: t6AsOf, noteIds: [t6Note.value.id] }, selectedCitations: ["note:" + t6Note.value.id] });
      assert.ok(t6Prepared.ok, JSON.stringify(t6Prepared));
      const t6Result = await t6Bridge.value.execute(t6Prepared.value, { allowOperation: true, allowHostDisclosure: false, allowDegradedFallback: false });
      assert.ok(t6Result.ok, JSON.stringify(t6Result));
      assert.equal(t6Result.value.status, "local_excerpt");
      assert.equal(t6Result.value.text, "t6 packed lifecycle note revised");
    } finally { assert.ok((await t6Store.value.close()).ok); }
    for (const name of ["buildMemoryContextV2", "traverseGraphPaths", "admitPathsPathClosed", "pathMissingResources",
      "parseGraphQueryInput", "classifyLexical", "documentForNote", "documentForDiary", "containsPhrase",
      "createEvidenceBridgeV2", "fingerprintSnapshot"])
      assert.equal(api[name], undefined, name);
    for (const name of ["captureDirectoryIO", "assertWindowsRecoverablePath", "acknowledgmentFor", "activationMatches", "windowsRecoverableDirectoryIO",
      "migrateStandaloneSnapshotInternal", "initializeSnapshot", "selectDirectoryIO"]) assert.equal(api[name], undefined, name);
    for (const name of ${JSON.stringify([...internalModules, `${pkg.name}/src/index.ts`])}) {
      assert.throws(() => import.meta.resolve(name), { code: "ERR_PACKAGE_PATH_NOT_EXPORTED" }, name);
    }
    assert.ok(import.meta.resolve("ether-memories/package.json"));
    console.log(JSON.stringify({ exports: Object.keys(api).sort(), durable, migration: "source unchanged/new lineage/reopen/reinitialization refusal passed",
      recoverable: "explicit option write/retry/rotation/GC/maintenance/reopen/T2/T3/T4/T5/T6 passed" }));
  `);
  const runtime = JSON.parse(run(["consumer.mjs"]).trim());
  const reference = await import(pathToFileURL(join(root, "dist", "index.js")).href);
  assert.deepEqual(runtime.exports, Object.keys(reference).sort(), "Installed named exports differ from the compiled package root.");
  assert.deepEqual(runtime.exports, ["CONDENSATION_RULE_VERSION", "CondensationEngine", "DEFAULT_BUDGET", "DEFAULT_PORTABLE_IMPORT_LIMITS",
    "DiarySystem", "EtherMemoriesCore", "FoundationLinker", "FsJsonStorage", "LIBRARY_VERSION", "MEMORY_CONTEXT_SCHEMA_VERSION",
    "MemoryContextBuilder", "MemoryNotes", "MemoryRetriever", "MindGraphManager", "PORTABLE_RECORD_SCHEMA_VERSION", "RETRIEVAL_CLASS_WEIGHTS",
    "STARTER_RELATIONS", "STORE_SCHEMA_VERSION", "STORE_SCHEMA_VERSION_V04", "createMutationId", "err", "getDurableOperations", "hydrateDate", "migrateStandaloneSnapshot", "ok",
    "openDurableEtherMemories", "parseTransactionSequenceId", "planLocalMemoryStore", "preflightPortableRecords", "preparePortableImport", "sameCommittedTip",
    "summarizeAdaptive", "summarizeWithHost", "toAgentToolResult", "toPlainJson", "toPortableRecords", "toRlmEnv"], "Preserve the frozen runtime exports and add only the approved additive constants/helpers (T1 schema constant, T5 planLocalMemoryStore: 37 total).");
  await fs.writeFile(join(work, "consumer.mts"), `
    import { EtherMemoriesCore, openDurableEtherMemories, createMutationId, planLocalMemoryStore, type DurableEtherMemories, type DurableEtherMemoriesOptions,
      type MemoryExplanation, type MemoryHealthReport, type MemoryInspectionOptions,
      type BuildMemoryContextV2Input, type MemoryContextV2, type MemoryContextV2Budget, type MemoryContextV2Item,
      type PlanLocalMemoryStoreInput, type LocalMemoryStorePlan,
      type EvidenceBridgeV2, type EvidenceBridgeV2Plan, type EvidenceBridgeV2PlanPreview, type EvidenceBridgeV2Result,
      type EvidenceBridgeV2Status, type EvidenceBridgeV2Capability, type EvidenceBridgeV2Operation, type EvidenceBridgeV2Profile,
      type DiaryEntry, type DiaryEventTimeQuery, type DiaryEntryPatch,
      type GraphEdgeTemporalInput, type GraphAtTimeQuery, type GraphAtTimeResult,
      type GraphEvidenceRef, type GraphEvidenceRefInput, type TemporalClassification,
      type DreamSelector, type DreamBudgets, type DreamCyclePreviewOptions, type DreamPlan,
      type DreamCycleResult, type DreamProposal, type DreamProposalEvidence,
      type InspectionCoverage, type MemoryRelationshipEvidence, type MemoryHealthFinding,
      type MemoryHealthSuggestion, type Result } from "ether-memories";
    import { summarizeWithHost, type HostCapabilities, type HostSummaryRequest, type HostSummaryResult } from "ether-memories";
    import { summarizeAdaptive, type AdaptiveSummaryRequest, type AdaptiveSummary, type AdaptiveDependencies, type AdaptiveCapabilities, type AdaptiveEvidenceTrace, type EvidenceLookup, type EvidenceResolver, type AdaptiveOperation, type AdaptiveRoute, type AdaptiveResultKind, type AdaptiveReason } from "ether-memories";
    import { migrateStandaloneSnapshot, type SnapshotMigrationOptions, type SnapshotMigrationReceipt } from "ether-memories";
    const migrationOptions: SnapshotMigrationOptions = { userId: "types", sourcePath: "./snapshot.json", directory: "./migrated", durabilityGuarantee: "recoverable" };
    const migrated: Result<SnapshotMigrationReceipt> = await migrateStandaloneSnapshot(migrationOptions);
    if (migrated.ok) { const history: "snapshot-only" = migrated.value.history; const store: string = migrated.value.storeId; }
    // @ts-expect-error Migration has no public dependency-injection parameter.
    await migrateStandaloneSnapshot(migrationOptions, { io: {} });
    // @ts-expect-error Migration initialization/capability helpers remain internal.
    import { migrateStandaloneSnapshotInternal, initializeSnapshot, selectDirectoryIO } from "ether-memories";
    const adaptiveRequest: AdaptiveSummaryRequest = { operation: "local_excerpt", text: "example", maxChars: 3 };
    const adaptiveResult: Result<AdaptiveSummary> = await summarizeAdaptive(adaptiveRequest);
    if (adaptiveResult.ok) { const route: AdaptiveRoute = adaptiveResult.value.route; }
    const summaryRequest: HostSummaryRequest = { text: "example", maxChars: 3, allowHostDisclosure: true };
    const capabilities: HostCapabilities = { summarize: async ({ text, maxChars }) => text.slice(0, maxChars) };
    const summary: Result<HostSummaryResult> = await summarizeWithHost(summaryRequest, capabilities);
    if (summary.ok) { const source: "host" | "local" = summary.value.source; }
    const core = new EtherMemoriesCore({ userId: "types" });
    core.addMemory({ content: "typed consumer" });
    const inspect: MemoryInspectionOptions = { asOf: 1893456000000 };
    const explanation: Result<MemoryExplanation> = core.explainMemory("note", inspect);
    const health: Result<MemoryHealthReport> = core.inspectMemoryHealth(inspect);
    const selector: DreamSelector = { kind: "all_active" };
    const dreamOptions: DreamCyclePreviewOptions = { asOf: 1893456000000, budgets: { maxSources: 1 } };
    const dream: Result<DreamPlan> = core.previewDreamCycle(selector, dreamOptions);
    if (dream.ok) { const budgets: DreamBudgets = dream.value.budgets; const ids: string[] = dream.value.selectedSourceIds; }
    if (dream.ok) {
      const analyzed: Result<DreamCycleResult> = core.runDreamCycle(dream.value);
      if (analyzed.ok) { const proposals: DreamProposal[] = analyzed.value.proposals; const evidence: DreamProposalEvidence | undefined = proposals[0]?.evidence; }
    }
    // @ts-expect-error Execution requires a complete DreamPlan.
    core.runDreamCycle();
    if (explanation.ok) { const edges: MemoryRelationshipEvidence[] = explanation.value.relationships.entries; }
    if (health.ok) {
      const coverage: InspectionCoverage = health.value.coverage;
      const findings: MemoryHealthFinding[] = health.value.invariantFailures;
      const suggestions: MemoryHealthSuggestion[] = health.value.suggestions;
    }
    const recoverableOptions: DurableEtherMemoriesOptions = { userId: "types", directory: "./recoverable-store", durabilityGuarantee: "recoverable" };
    await openDurableEtherMemories(recoverableOptions);
    // @ts-expect-error The option cannot promise power-loss durability.
    const invalidGuarantee: DurableEtherMemoriesOptions = { userId: "types", directory: "./store", durabilityGuarantee: "power-loss" };
    const opened = await openDurableEtherMemories({ userId: "types", directory: "./store" });
    if (opened.ok) {
      const runtime: DurableEtherMemories = opened.value;
      await runtime.addMemory({ content: "typed durable consumer" }, createMutationId());
      // T2 temporal API type consumption: facade method, query and patch types.
      const t2Query: DiaryEventTimeQuery = { from: "2026-01-01T00:00:00Z", to: "2026-01-02T00:00:00Z", limit: 20 };
      const t2Result = runtime.queryDiaryByEventTime(t2Query);
      if (t2Result.ok) { const entries: DiaryEntry[] = t2Result.value; }
      const t2Patch: DiaryEntryPatch = { content: "typed", eventAt: null };
      // T3 temporal graph API type consumption: facade methods and input/result types.
      const t3Temporal: GraphEdgeTemporalInput = { intervals: [{ from: "2026-01-01T00:00:00Z", to: null,
        evidence: [{ kind: "note", sourceId: "note", stance: "supports" }] }] };
      const t3Edge = await runtime.setGraphEdgeTemporal("edge", t3Temporal, createMutationId());
      if (t3Edge.ok) { const intervals = t3Edge.value.temporal?.intervals; const from: string | undefined = intervals?.[0]?.from; }
      const t3Cleared = await runtime.setGraphEdgeTemporal("edge", null, createMutationId());
      const t3Query: GraphAtTimeQuery = { root: "node", asOf: "2026-06-01T00:00:00Z", depth: 1, direction: "both", relations: ["supports"], maxNodes: 8, maxEdges: 16 };
      const t3Result: Result<GraphAtTimeResult> = runtime.queryGraphAtTime(t3Query);
      if (t3Result.ok) {
        const citations: readonly string[] = t3Result.value.citations;
        const classification: TemporalClassification | undefined = t3Result.value.diagnostics[0]?.classification;
        const omitted: number = t3Result.value.truncation.nodesOmitted;
      }
      const t3RefInput: GraphEvidenceRefInput = { kind: "diary", sourceId: "diary", stance: "disputes" };
      const t3Ref: Result<GraphEvidenceRef> = runtime.buildGraphEvidenceRef(t3RefInput);
      if (t3Ref.ok) { const digest: string = t3Ref.value.digest; const stance: "supports" | "disputes" = t3Ref.value.stance; }
      // T4 fusion v2 API type consumption: facade method, input/result/budget/item types.
      const t4Input: BuildMemoryContextV2Input = { asOf: "2026-06-01T00:00:00Z", text: "typed", budget: { maxNotes: 12 } };
      const t4Result: Result<MemoryContextV2> = runtime.buildMemoryContextV2(t4Input);
      if (t4Result.ok) {
        const schema: "ether.memory_context.v2" = t4Result.value.schemaVersion;
        const items: readonly MemoryContextV2Item[] = t4Result.value.items;
        const asOf: string = t4Result.value.asOf;
      }
      const t4Budget: MemoryContextV2Budget = { maxNotes: 12, maxDiary: 4, maxItems: 16, maxNodes: 24, maxEdges: 32, maxChars: 12000, maxEvidenceRefs: 32 };
      const coreT4 = new EtherMemoriesCore({ userId: "types" });
      const coreT4Result: Result<MemoryContextV2> = coreT4.buildMemoryContextV2({ asOf: "2026-06-01T00:00:00Z" });
      // T5 platform planner + EAB bridge type consumption through the root.
      const t5PlanInput: PlanLocalMemoryStoreInput = { baseDirectory: "./base", storeName: "store_1", durabilityGuarantee: "recoverable" };
      const t5Planned: Result<LocalMemoryStorePlan> = planLocalMemoryStore(t5PlanInput);
      if (t5Planned.ok) {
        const plannedDir: string = t5Planned.value.directory;
        const recommended: "strict" | "recoverable" | undefined = t5Planned.value.recommendedGuarantee;
        const supported: boolean = t5Planned.value.supported;
      }
      const t5BridgeResult: Result<EvidenceBridgeV2> = runtime.createEvidenceBridgeV2();
      if (t5BridgeResult.ok) {
        const bridge: EvidenceBridgeV2 = t5BridgeResult.value;
        const capability: EvidenceBridgeV2Capability = { profile: "text", respondWith: "text", callback: () => "summary" };
        const operation: EvidenceBridgeV2Operation = "semantic_summary";
        const profile: EvidenceBridgeV2Profile = "structured";
        const prepared = bridge.prepare({
          operation, allowOperation: true,
          query: { asOf: "2026-06-01T00:00:00Z", text: "typed" },
          selectedCitations: ["note:x"], capability
        });
        if (prepared.ok) {
          const plan: EvidenceBridgeV2Plan = prepared.value;
          const preview: EvidenceBridgeV2PlanPreview = plan.preview;
          const status: EvidenceBridgeV2Status = bridge.status();
          const executed: Promise<Result<EvidenceBridgeV2Result>> = bridge.execute(plan, { allowOperation: true, allowHostDisclosure: true });
          const discarded: Result<{ readonly discarded: boolean }> = bridge.discard(plan);
        }
      }
      await runtime.addGraphEdge("edge", "a", "b", "supports", {}, createMutationId(), t3Temporal);
      const e: Result<MemoryExplanation> = runtime.explainMemory("note", inspect);
      const h: Result<MemoryHealthReport> = runtime.inspectMemoryHealth(inspect);
      const p: Result<DreamPlan> = runtime.previewDreamCycle(selector, dreamOptions);
      if (p.ok) { const analyzed: Result<DreamCycleResult> = runtime.runDreamCycle(p.value); }
      await runtime.rotate(); await runtime.collectGarbage(); await runtime.runMaintenance(); await runtime.close();
    }
    // @ts-expect-error Internal weak acknowledgements are not public root types.
    import type { InternalAcknowledgment, RecoverableCommitResult, InternalCommitResult, RecoverableHeadActivationResult, InternalHeadActivationResult } from "ether-memories";
    // @ts-expect-error Backend/capability selection helpers are not public.
    import { captureDirectoryIO, assertWindowsRecoverablePath, acknowledgmentFor, activationMatches, windowsRecoverableDirectoryIO } from "ether-memories";
    // @ts-expect-error Internal backend is not a public root type.
    type IO = import("ether-memories").DirectoryIO;
    // @ts-expect-error Internal dependency injection is not public.
    type Dependencies = import("ether-memories").DurableDependencies;
    // @ts-expect-error Internal receipt type is not public.
    type Receipt = import("ether-memories").CommitReceipt;
    // @ts-expect-error Internal WAL implementation is not public.
    type WalStore = import("ether-memories").FsWalStore;
    // @ts-expect-error Internal activation receipt is not public.
    type Activation = import("ether-memories").HeadActivationReceipt;
    // @ts-expect-error Test instrumentation is not public.
    type Instrumentation = import("ether-memories").GcInstrumentation;
    // @ts-expect-error Internal factory is not public.
    import { openDurableEtherMemoriesInternal } from "ether-memories";
    // @ts-expect-error Snapshot builders are internal, not public root symbols.
    import { explanationSnapshot, healthSnapshot } from "ether-memories";
    // @ts-expect-error Trusted-state registration is internal.
    import { registerInspectionNotes, registerInspectionGraph } from "ether-memories";
    // @ts-expect-error Pure planning and hashing are not public root functions.
    import { previewDreamCycle, normalizeDreamRequest, canonicalJson } from "ether-memories";
    // @ts-expect-error Captured dependency snapshots are not public types.
    import type { DreamNoteDependency, DreamRequest } from "ether-memories";
    // @ts-expect-error New capture and analysis snapshot types are internal.
    import type { DreamAnalysisSnapshot, DreamCapturedDependencies, DreamAnalysisBinding } from "ether-memories";
    // @ts-expect-error Execution, validation, capture and proposal helpers are internal.
    import { runDreamCycle, validateDreamPlan, captureDreamDependencies, buildDreamPlan, analyzeDreamContent, analyzeDreamSnapshot, buildDreamResult, admitDreamProposals } from "ether-memories";
    // @ts-expect-error Pure analysis implementation is internal.
    import { analyzeHealth, analyzeExplanation } from "ether-memories";
    // @ts-expect-error Package exports block internal declarations too.
    import type { DirectoryIO } from "ether-memories/dist/persistence/directoryIO.js";
    // @ts-expect-error T3 internal temporal policy helpers are not public root symbols.
    import { normalizeTemporalInput, validateStoredTemporal, computeEvidenceDigest, classifyEdgeTemporal, verifyTemporalAgainstPrecedingState, resolveEvidenceRef } from "ether-memories";
    // @ts-expect-error T3 internal query implementation is not a public root export.
    import { queryGraphAtTime } from "ether-memories";
    // @ts-expect-error T4 internal fusion implementation is not a public root export.
    import { buildMemoryContextV2 } from "ether-memories";
    // @ts-expect-error T4 internal traversal, admission and lexical helpers are not public root exports.
    import { traverseGraphPaths, admitPathsPathClosed, pathMissingResources, classifyLexical, documentForNote } from "ether-memories";
    // @ts-expect-error T5 internal bridge factory and fingerprint helper are not public root exports.
    import { createEvidenceBridgeV2, fingerprintSnapshot } from "ether-memories";
    // @ts-expect-error T5 internal bridge source binding types are not public root exports.
    import type { EvidenceBridgeV2Source, EvidenceBridgeV2SourceView } from "ether-memories";
    // @ts-expect-error T1/T2 internal schema helpers are not public root symbols (T6 carry-forward negative declarations, now proven).
    import { SUPPORTED_STORE_SCHEMAS, isSupportedStoreSchema, computeRevisionId } from "ether-memories";
    // @ts-expect-error T1 internal revision planning types are not public.
    type RevisionPlan = import("ether-memories").RevisionPlan;
  `);
  run([join(root, "node_modules", "typescript", "lib", "tsc.js"), "--noEmit", "--strict",
    "--module", "nodenext", "--moduleResolution", "nodenext", "--target", "es2022",
    "--typeRoots", join(root, "node_modules", "@types"), "consumer.mts"]);
  console.log(JSON.stringify({ package: `${pkg.name}@${pkg.version}`, files: expected.length,
    namedExports: runtime.exports.length, blockedModules: internalModules.length + 1,
    snapshot: "passed", migration: runtime.migration, durable: runtime.durable, recoverable: runtime.recoverable, declarations: "passed" }));
} finally {
  await fs.rm(work, { recursive: true, force: true });
}
