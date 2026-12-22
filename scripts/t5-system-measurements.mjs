import assert from "node:assert/strict";
import * as fs from "node:fs/promises";
import { createHash } from "node:crypto";
import { execFileSync } from "node:child_process";
import { arch, cpus, platform, release, tmpdir, totalmem } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { performance } from "node:perf_hooks";
import * as api from "../dist/index.js";

// Observational baseline over the existing public API. No timing/heap SLA.
const failureControl = process.argv.length === 3 && process.argv[2] === "--failure-control";
assert.ok(process.argv.length === 2 || failureControl, "Usage: node scripts/t5-system-measurements.mjs [--failure-control]");
const repo = fileURLToPath(new URL("../", import.meta.url));
const hash = bytes => createHash("sha256").update(bytes).digest("hex");
const value = result => { assert.equal(result.ok, true, JSON.stringify(result)); return result.value; };
const plain = v => JSON.parse(JSON.stringify(v));
const samples = {}, memory = [];
const observeMemory = stage => memory.push({ stage, ...process.memoryUsage() });
const timed = async (name, work) => {
  const start = performance.now();
  const result = await work();
  (samples[name] ??= []).push(performance.now() - start);
  return result;
};
const identity = async path => ({ path, sha256: hash(await fs.readFile(join(repo, path))) });
const original = JSON.parse(await fs.readFile(new URL("../tests/fixtures/t4-v070/expected-snapshot.json", import.meta.url), "utf8"));
// Synthetic scale-up of a disposable snapshot, never a historical fixture master.
const snapshot = structuredClone(original);
for (let i = 0; i < 64; i++) snapshot.memoryNotes.push({ ...structuredClone(original.memoryNotes[0]),
  id: `t5-baseline-note-${i}`, content: `Synthetic baseline note ${i}: ` + "Café local memory. ".repeat(24) });
for (let i = 0; i < 16; i++) snapshot.diary.push({ ...structuredClone(original.diary[0]),
  id: `t5-baseline-diary-${i}`, content: `Synthetic baseline diary ${i}: ` + "bounded diary ".repeat(24) });
const source = Buffer.from(JSON.stringify(snapshot), "utf8");
assert.ok(source.length <= 8 * 1024 * 1024, "Existing standalone/checkpoint byte ceiling");
const root = await fs.mkdtemp(join(tmpdir(), "ether-t5-measurements-"));
const sourcePath = join(root, "snapshot.json");
const owned = new Set();
const closeAttempted = new WeakSet();
let checkedClosures = 0;
const own = r => { const runtime = value(r); owned.add(runtime); return runtime; };
const close = async runtime => {
  assert.equal(closeAttempted.has(runtime), false, "Do not repeat an uncertain close");
  closeAttempted.add(runtime);
  value(await runtime.close()); owned.delete(runtime); checkedClosures++;
};
let report, failure, fixtureRemoved = false;
observeMemory("before-workload");
try {
  await fs.writeFile(sourcePath, source);
  let deniedHostAccesses = 0;
  const deniedHost = new Proxy({}, {
    get() { deniedHostAccesses++; throw Error("Denied host inspected"); },
    getOwnPropertyDescriptor() { deniedHostAccesses++; throw Error("Denied host inspected"); }
  });
  const request = { operation: "semantic_summary", text: "x".repeat(12000), maxChars: 64, allowDegradedFallback: true };
  const route = async () => {
    const r = value(await api.summarizeAdaptive(request, { host: deniedHost }));
    assert.equal(r.route, "local-deterministic"); assert.equal(r.text, "x".repeat(64));
    assert.equal(r.reason, "disclosure_denied"); assert.equal(deniedHostAccesses, 0);
    assert.equal(r.hostMayStillBeProcessing, false);
  };
  for (let i = 0; i < 25; i++) await route();
  for (let batch = 0; batch < 5; batch++) await timed("100-denied-routing-calls", async () => {
    for (let i = 0; i < 100; i++) await route();
  });
  assert.equal((await api.summarizeAdaptive({ ...request, text: "x".repeat(12001) }, { host: deniedHost })).ok, false);
  observeMemory("after-routing");
  for (let sample = 0; sample < 3; sample++) {
    const options = { sourcePath, userId: snapshot.identity.userId, directory: join(root, `store-${sample}`), durabilityGuarantee: "recoverable" };
    const receipt = value(await timed("migration", () => api.migrateStandaloneSnapshot(options)));
    assert.equal(receipt.history, "snapshot-only");
    const runtime = own(await timed("open-existing", () => api.openDurableEtherMemories({ ...options, openMode: "existing" })));
    if (failureControl) throw Error("T5_INJECTED_AFTER_OPEN");
    assert.deepEqual(plain(value(runtime.exportData())), snapshot);
    let last;
    await timed("8-mutations-with-concurrent-retries", async () => {
      for (let i = 0; i < 8; i++) {
        const input = { content: `Measured stable mutation ${i}` };
        const [a, b] = await Promise.all([runtime.addMemory(input, `t5-measure-${i}`), runtime.addMemory(input, `t5-measure-${i}`)]);
        last = value(a); assert.deepEqual(value(b), last);
      }
    });
    assert.equal(value(runtime.exportData()).memoryNotes.length, snapshot.memoryNotes.length + 8);
    const rotation = value(await timed("rotation", () => runtime.rotate()));
    assert.equal(rotation.receiptCount, 8);
    const before = plain(value(runtime.exportData()));
    await close(runtime);
    const reopened = own(await timed("reopen-after-rotation", () => api.openDurableEtherMemories({ ...options, openMode: "existing" })));
    assert.deepEqual(plain(value(reopened.exportData())), before);
    assert.deepEqual(value(await reopened.addMemory({ content: "Measured stable mutation 7" }, "t5-measure-7")), last);
    assert.deepEqual(plain(value(reopened.exportData())), before);
    await close(reopened);
    assert.deepEqual(await fs.readFile(sourcePath), source);
    observeMemory(`after-sample-${sample}-close`);
  }
  const durations = Object.fromEntries(Object.entries(samples).map(([name, values]) => {
    const sorted = [...values].sort((a, b) => a - b);
    return [name, { samplesMs: values, count: values.length, minMs: sorted[0], medianMs: sorted[Math.floor(sorted.length / 2)], maxMs: sorted.at(-1) }];
  }));
  report = {
    schema: "ether.t5.system-baseline.v1", result: "PASS_EXISTING_CONTRACTS", recordedUtc: new Date().toISOString(),
    environment: { node: process.version, platform: platform(), release: release(), arch: arch(), cpuModel: cpus()[0]?.model, logicalCpus: cpus().length, systemMemoryBytes: totalmem(), filesystem: "NOT_INDEPENDENTLY_DETECTED" },
    identity: { head: execFileSync("git", ["rev-parse", "HEAD"], { cwd: repo, encoding: "utf8" }).trim(),
      acceptedRuntimeTree: execFileSync("git", ["rev-parse", "HEAD:src"], { cwd: repo, encoding: "utf8" }).trim(),
      inputs: await Promise.all(["package-lock.json", "scripts/t5-system-measurements.mjs", "tests/t5-system-integration.test.ts", "tests/fixtures/t4-v070/expected-snapshot.json"].map(identity)) },
    workload: { origin: "SYNTHETIC_SCALE_UP_FROM_SEALED_V070_EXPECTED_STATE; not a historical durable producer", sourceBytes: source.length,
      sourceSha256: hash(source), notes: snapshot.memoryNotes.length, diary: snapshot.diary.length, graphNodes: snapshot.graph.nodes.length, graphEdges: snapshot.graph.edges.length,
      routingWarmupCalls: 25, measuredRoutingCalls: 500, routingInputUtf16Units: 12000, routingOutputUtf16Units: 64,
      durableSamples: 3, uniqueMutationsPerSample: 8, concurrentSubmissionsPerMutation: 2 },
    timings: durations, sampledMemoryBytes: memory,
    interpretation: "Elapsed observations and named process-memory samples only, not a peak-memory proof, native kernel measurement, throughput SLA or new acceptance threshold. No forced GC or machine/OS power-loss test.",
    assertions: { sourcePreserved: true, canonicalFidelity: true, input12001Rejected: true, output64Bounded: true,
      deniedHostUntouched: true, exactRetryEffects: true, receiptCount8: true, reopenedStateStable: true, historicalTransactionsManufactured: false },
    resourceOwnership: { runtimesStillOwned: owned.size, checkedClosures }
  };
} catch (error) {
  failure = error;
} finally {
  const closeFailures = [];
  for (const runtime of owned) {
    if (closeAttempted.has(runtime)) closeFailures.push("Prior close failed; no blind retry");
    else try { await close(runtime); } catch (error) { closeFailures.push(String(error)); }
  }
  if (closeFailures.length) {
    console.error(JSON.stringify({ cleanup: "UNCONFIRMED_RETAINED", retainedFixture: root, closeFailures }));
    failure ??= Error("Runtime closure unconfirmed; fixture retained");
  } else {
    await fs.rm(root, { recursive: true, force: true });
    fixtureRemoved = await fs.lstat(root).then(() => false, error => { if (error.code === "ENOENT") return true; throw error; });
    assert.equal(fixtureRemoved, true, "Fixture removal must be observed before reporting confirmation");
    if (report) report.resourceOwnership.fixtureCleanup = "CONFIRMED_REMOVED_AFTER_CLOSE";
  }
}
if (failureControl) console.error(JSON.stringify({ failureControl: "AFTER_OPEN", observedError: failure?.message,
  checkedClosures, retainedRuntimes: owned.size, fixtureRemoved }));
if (failure) throw failure;
assert.equal(owned.size, 0);
console.log(JSON.stringify(report, null, 2));
