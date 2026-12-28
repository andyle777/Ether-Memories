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
const work = await fs.mkdtemp(join(tmpdir(), "ether-packed-consumer-"));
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
    for (const name of ["captureDirectoryIO", "assertWindowsRecoverablePath", "acknowledgmentFor", "activationMatches", "windowsRecoverableDirectoryIO",
      "migrateStandaloneSnapshotInternal", "initializeSnapshot", "selectDirectoryIO"]) assert.equal(api[name], undefined, name);
    for (const name of ${JSON.stringify([...internalModules, `${pkg.name}/src/index.ts`])}) {
      assert.throws(() => import.meta.resolve(name), { code: "ERR_PACKAGE_PATH_NOT_EXPORTED" }, name);
    }
    assert.ok(import.meta.resolve("ether-memories/package.json"));
    console.log(JSON.stringify({ exports: Object.keys(api).sort(), durable, migration: "source unchanged/new lineage/reopen/reinitialization refusal passed",
      recoverable: "explicit option write/retry/rotation/GC/maintenance/reopen/T2/T3/T4 passed" }));
  `);
  const runtime = JSON.parse(run(["consumer.mjs"]).trim());
  const reference = await import(pathToFileURL(join(root, "dist", "index.js")).href);
  assert.deepEqual(runtime.exports, Object.keys(reference).sort(), "Installed named exports differ from the compiled package root.");
  assert.deepEqual(runtime.exports, ["CONDENSATION_RULE_VERSION", "CondensationEngine", "DEFAULT_BUDGET", "DEFAULT_PORTABLE_IMPORT_LIMITS",
    "DiarySystem", "EtherMemoriesCore", "FoundationLinker", "FsJsonStorage", "LIBRARY_VERSION", "MEMORY_CONTEXT_SCHEMA_VERSION",
    "MemoryContextBuilder", "MemoryNotes", "MemoryRetriever", "MindGraphManager", "PORTABLE_RECORD_SCHEMA_VERSION", "RETRIEVAL_CLASS_WEIGHTS",
    "STARTER_RELATIONS", "STORE_SCHEMA_VERSION", "STORE_SCHEMA_VERSION_V04", "createMutationId", "err", "getDurableOperations", "hydrateDate", "migrateStandaloneSnapshot", "ok",
    "openDurableEtherMemories", "parseTransactionSequenceId", "preflightPortableRecords", "preparePortableImport", "sameCommittedTip",
    "summarizeAdaptive", "summarizeWithHost", "toAgentToolResult", "toPlainJson", "toPortableRecords", "toRlmEnv"], "Preserve the frozen 35 runtime exports and add only the T1 v0.4 schema constant (36 total).");
  await fs.writeFile(join(work, "consumer.mts"), `
    import { EtherMemoriesCore, openDurableEtherMemories, createMutationId, type DurableEtherMemories, type DurableEtherMemoriesOptions,
      type MemoryExplanation, type MemoryHealthReport, type MemoryInspectionOptions,
      type DiaryEntry, type DiaryEventTimeQuery, type DiaryEntryPatch,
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
