// scripts/t6-compare-benchmarks.mjs — T6 P3 same-host comparative performance
// review. Compares the EXACT released ether-memories@0.8.0 npm artifact (isolated
// install prepared out-of-band) against the candidate build (dist/) on one
// machine, one Node, one guarantee mode, equivalent synthetic data, separate
// owned processes per side (both identify as version 0.8.0 pre-release, so
// identity is established by explicit path + artifact SHA-256, verified here).
//
// Usage (parent):  node scripts/t6-compare-benchmarks.mjs <isolated-v080-install-dir> [candidate-dist-dir]
// Worker mode (internal): node scripts/t6-compare-benchmarks.mjs --worker <side> <moduleEntryPath> <workload>
//
// Workloads:
//   legacy  — v1-public-API-only operations both sides support (open, 8 unique
//             mutations, rotate, reopen, 100 queries). Comparable like-for-like.
//   v2      — candidate-only bounded new-feature workload (32 notes / 8 diaries /
//             8 temporal edges, Fusion v2 top-k, EAB local excerpt). Reported
//             separately; no legacy speedup is claimed or implied.
// Two paired rounds with alternating A/B order; individual samples, median,
// min/max and ratios are reported. Timings are observations, not SLAs.
import { createHash } from "node:crypto";
import { mkdtempSync, readFileSync, realpathSync, rmSync } from "node:fs";
import { tmpdir, cpus, totalmem, platform, arch } from "node:os";
import { join, resolve } from "node:path";
import { pathToFileURL } from "node:url";
import { spawnSync } from "node:child_process";

const sha256 = (bytes) => createHash("sha256").update(bytes).digest("hex");
const CANONICAL_BASE = realpathSync(tmpdir());

// ---------------------------------------------------------------- worker mode
if (process.argv[2] === "--worker") {
  const [, , , side, entryPath, workload] = process.argv;
  const api = await import(pathToFileURL(resolve(entryPath)).href);
  const value = (r, what) => { if (!r || r.ok !== true) throw new Error(`${what}: ${r && r.error ? r.error.code + " " + r.error.message : "no result"}`); return r.value; };
  const guarantee = platform() === "win32" ? "recoverable" : "strict";
  const work = mkdtempSync(join(CANONICAL_BASE, `ether-t6-bench-${side}-`));
  const samples = {};
  const mem = () => { const m = process.memoryUsage(); return { rss: m.rss, heapUsed: m.heapUsed, external: m.external, arrayBuffers: m.arrayBuffers }; };
  try {
    if (workload === "legacy") {
      // v1-public-API-only comparable workload (both sides support these calls).
      const t0 = performance.now();
      let store = value(await api.openDurableEtherMemories({
        userId: "t6-bench", directory: join(work, "store"),
        durabilityGuarantee: guarantee, openMode: "create"
      }), "open");
      samples.open = performance.now() - t0;
      const t1 = performance.now();
      const ids = [];
      for (let i = 0; i < 8; i++) {
        const note = value(await store.addMemory({ content: `bench legacy note ${i} Café 測試`, tags: ["bench", `t${i}`] }, api.createMutationId()), "addMemory");
        ids.push(note.id);
      }
      samples.mutations8 = performance.now() - t1;
      const t2 = performance.now();
      value(await store.rotate(), "rotate");
      samples.rotate = performance.now() - t2;
      value(await store.close(), "close");
      const t3 = performance.now();
      store = value(await api.openDurableEtherMemories({
        userId: "t6-bench", directory: join(work, "store"),
        durabilityGuarantee: guarantee, openMode: "existing"
      }), "reopen");
      samples.reopen = performance.now() - t3;
      const t4 = performance.now();
      let hits = 0;
      for (let i = 0; i < 100; i++) hits += value(store.queryMemories("bench legacy"), "query").length;
      samples.queries100 = performance.now() - t4;
      samples.queryHits = hits;
      const exported = value(store.exportData(), "exportData");
      samples.exportBytes = JSON.stringify(exported).length;
      samples.noteCount = exported.memoryNotes.length;
      value(await store.close(), "final close");
    } else if (workload === "v2") {
      // Candidate-only bounded new-feature workload (declared counts up front).
      const store = value(await api.openDurableEtherMemories({
        userId: "t6-bench", directory: join(work, "store"), schemaVersion: api.STORE_SCHEMA_VERSION_V04,
        durabilityGuarantee: guarantee, openMode: "create"
      }), "open v4");
      const noteIds = [];
      for (let i = 0; i < 32; i++) {
        const note = value(await store.addMemory({ content: `bench v2 note ${i} apple banana cherry`, tags: ["bench", `group${i % 4}`] }, api.createMutationId()), "addMemory v2");
        noteIds.push(note.id);
        if (i % 4 === 0) value(await store.reviseMemory(note.id, { content: `bench v2 note ${i} revised durian` }, api.createMutationId()), "revise");
      }
      const diaryIds = [];
      for (let i = 0; i < 8; i++) {
        const entry = value(await store.addDiaryEntry({ content: `bench v2 diary ${i} apple`, eventAt: "2026-05-01T00:00:00.000Z" }, api.createMutationId()), "addDiary");
        diaryIds.push(entry.id);
      }
      for (let i = 0; i < 8; i++) {
        value(await store.addGraphEdge(`bench-edge-${i}`, `memory:${noteIds[i]}`, `memory:${noteIds[(i + 1) % 32]}`, "supports", {}, api.createMutationId(), {
          intervals: [{ from: "2026-01-01T00:00:00.000Z", to: null, evidence: [{ kind: "note", sourceId: noteIds[i], stance: "supports" }] }]
        }), "addGraphEdge");
      }
      const asOf = new Date(Date.now() + 1000).toISOString();
      const t0 = performance.now();
      let items = 0, edges = 0, diaryItems = 0;
      for (let i = 0; i < 10; i++) {
        // Graph query over notes only: known-correct supported-path traversal
        // (probe-verified; diary admission interacts with graph candidate
        // budgets deterministically and is pinned by the T4/T5 suites).
        const ctx = value(store.buildMemoryContextV2({ asOf, text: "apple", noteIds: noteIds.slice(0, 16), graph: { enabled: true }, budget: { maxItems: 32 } }), "fusion v2");
        items += ctx.items.length; edges += ctx.graph.edges.length;
        // Diary/event-range filtering query: known-correct half-open bounds.
        const dctx = value(store.buildMemoryContextV2({
          asOf, diaryIds, eventRange: { from: "2026-04-01T00:00:00.000Z", to: "2026-06-01T00:00:00.000Z" }, budget: { maxItems: 32 }
        }), "fusion diary");
        diaryItems += dctx.items.length;
      }
      samples.fusionV2x10 = performance.now() - t0;
      samples.fusionItemsTotal = items; samples.fusionEdgesTotal = edges; samples.diaryItemsTotal = diaryItems;
      const bridge = value(store.createEvidenceBridgeV2(), "bridge");
      const t1 = performance.now();
      let excerptChars = 0;
      for (let i = 0; i < 10; i++) {
        const plan = value(bridge.prepare({
          operation: "local_excerpt", allowOperation: true,
          query: { asOf, noteIds: [noteIds[i]] }, selectedCitations: [`note:${noteIds[i]}`]
        }), "prepare");
        const result = value(await bridge.execute(plan, { allowOperation: true, allowHostDisclosure: false, allowDegradedFallback: false }), "execute");
        excerptChars += result.text.length;
      }
      samples.eabLocalExcerptX10 = performance.now() - t1;
      samples.excerptCharsTotal = excerptChars;
      value(await store.close(), "final close");
    } else throw new Error(`unknown workload ${workload}`);
    samples.memory = mem();
    samples.side = side;
    samples.libraryVersion = api.LIBRARY_VERSION;
    console.log(JSON.stringify(samples));
  } finally {
    rmSync(work, { recursive: true, force: true });
  }
  process.exit(0);
}

// ---------------------------------------------------------------- parent mode
const installDir = process.argv[2] ? resolve(process.argv[2]) : null;
if (!installDir) {
  console.error("usage: node scripts/t6-compare-benchmarks.mjs <isolated-v080-install-dir> [candidate-dist-dir]");
  process.exit(1);
}
const candidateDist = process.argv[3] ? resolve(process.argv[3]) : resolve(import.meta.dirname, "..", "dist");
const v080Entry = join(installDir, "node_modules", "ether-memories", "dist", "index.js");
const candidateEntry = join(candidateDist, "index.js");

// Identity: both sides report LIBRARY_VERSION 0.8.0 pre-release; distinguish by
// explicit path + artifact SHA-256, recorded in the output.
const identities = {
  v080: { entry: v080Entry, entrySha256: sha256(readFileSync(v080Entry)), installDir },
  candidate: { entry: candidateEntry, entrySha256: sha256(readFileSync(candidateEntry)), distDir: candidateDist }
};

const runSide = (side, entry, workload) => {
  const child = spawnSync(process.execPath, [resolve(import.meta.filename), "--worker", side, entry, workload], { encoding: "utf8", timeout: 300000 });
  if (child.status !== 0) throw new Error(`${side}/${workload} worker failed: ${child.stderr}`);
  return JSON.parse(child.stdout.trim().split("\n").pop());
};

const median = (xs) => { const s = [...xs].sort((a, b) => a - b); const m = s.length >> 1; return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2; };
const stats = (xs) => ({ samples: xs.map((x) => Number(x.toFixed(3))), medianMs: Number(median(xs).toFixed(3)), minMs: Number(Math.min(...xs).toFixed(3)), maxMs: Number(Math.max(...xs).toFixed(3)) });

const report = {
  script: "scripts/t6-compare-benchmarks.mjs",
  scriptSha256: sha256(readFileSync(resolve(import.meta.filename))),
  generatedUtc: new Date().toISOString(),
  host: {
    node: process.version, platform: platform(), arch: arch(),
    cpuModel: cpus()[0]?.model ?? "unknown", logicalCores: cpus().length,
    ramBytes: totalmem(), guarantee: platform() === "win32" ? "recoverable" : "strict",
    canonicalTempBase: CANONICAL_BASE,
    note: "Uncontrolled laptop host; timings are observations, not SLAs. memoryUsage samples are point-in-time RSS/heapUsed/external/arrayBuffers, not peak or kernel charges."
  },
  identities,
  rounds: 2,
  samplesPerSidePerRound: 2,
  workloads: {}
};

for (const workload of ["legacy", "v2"]) {
  const sides = workload === "legacy" ? ["v080", "candidate"] : ["candidate"];
  const acc = { v080: {}, candidate: {} };
  const memory = { v080: null, candidate: null };
  for (let round = 0; round < report.rounds; round++) {
    // Alternate A/B order between rounds to reduce systematic drift.
    const order = round % 2 === 0 ? sides : [...sides].reverse();
    for (const side of order) {
      const entry = side === "v080" ? v080Entry : candidateEntry;
      for (let s = 0; s < report.samplesPerSidePerRound; s++) {
        const result = runSide(side, entry, workload);
        if (result.libraryVersion !== "0.8.0") throw new Error(`${side} identity mismatch: ${result.libraryVersion}`);
        for (const [key, val] of Object.entries(result)) {
          if (typeof val === "number" && key !== "queryHits" && key !== "exportBytes" && key !== "noteCount" && key !== "fusionItemsTotal" && key !== "fusionEdgesTotal" && key !== "excerptCharsTotal" && key !== "diaryItemsTotal") {
            (acc[side][key] ??= []).push(val);
          }
        }
        memory[side] = result.memory;
        acc[side].libraryVersion = result.libraryVersion;
        for (const key of ["queryHits", "exportBytes", "noteCount", "fusionItemsTotal", "fusionEdgesTotal", "excerptCharsTotal", "diaryItemsTotal"]) {
          if (typeof result[key] === "number") acc[side][key] = result[key];
        }
      }
    }
  }
  const workloadReport = { sides: {} };
  for (const side of sides) {
    const sideReport = { libraryVersion: acc[side].libraryVersion, memorySample: memory[side], metrics: {} };
    for (const [key, xs] of Object.entries(acc[side])) {
      if (Array.isArray(xs)) sideReport.metrics[key] = stats(xs);
      else sideReport[key] = xs;
    }
    workloadReport.sides[side] = sideReport;
  }
  if (workload === "legacy" && workloadReport.sides.v080 && workloadReport.sides.candidate) {
    workloadReport.ratios = {};
    for (const key of Object.keys(workloadReport.sides.v080.metrics)) {
      const a = workloadReport.sides.v080.metrics[key]?.medianMs;
      const b = workloadReport.sides.candidate.metrics[key]?.medianMs;
      if (typeof a === "number" && typeof b === "number" && a > 0) {
        workloadReport.ratios[key] = { candidateOverV080: Number((b / a).toFixed(3)), denominator: "median ms, same host/Node/guarantee/workload" };
      }
    }
  }
  report.workloads[workload] = workloadReport;
}

console.log(JSON.stringify(report, null, 2));
