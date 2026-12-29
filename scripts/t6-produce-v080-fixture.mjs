// scripts/t6-produce-v080-fixture.mjs — T6 P1 opt-in producer for the missing
// exact v0.8.0 npm-produced historical durable fixture (tests/fixtures/t6-v080).
//
// OPT-IN: default tests consume the sealed bytes offline. This script never
// downloads anything; it consumes an EXISTING isolated install of the exact
// released artifact that the operator prepared and verified out-of-band:
//
//   npm pack ether-memories@0.8.0 --json --registry=https://registry.npmjs.org
//   npm install --ignore-scripts --no-audit --no-fund <tarball>   (owned dir)
//
// Usage: node scripts/t6-produce-v080-fixture.mjs <isolated-install-dir> [out-dir]
//
// The script verifies the installed artifact identity (version, LIBRARY_VERSION,
// STORE_SCHEMA_VERSION, dist hashes) before use, creates a small synthetic
// portable v0.3 durable store through the RELEASED package's actual public API
// under a trusted canonical temporary base (Windows explicit recoverable;
// POSIX strict), records exact operation inputs/results/tip/rotation, performs
// one honest lost-ACK simulation (result recorded by producer, marked as
// discarded by the simulated caller), closes checked, reopens with the same
// released package to verify producer identity/tip/state, and only then seals
// the fixture. No fabricated receipts, times or historical events.
import { createHash } from "node:crypto";
import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, relative, resolve, sep } from "node:path";
import { pathToFileURL } from "node:url";

const sha256 = (bytes) => createHash("sha256").update(bytes).digest("hex");
const json = (value) => JSON.parse(JSON.stringify(value));
// Key-order-insensitive canonical form: released runtimes may emit object keys
// in different orders across open/reopen; data equality must not depend on it.
const canon = (value) => {
  if (Array.isArray(value)) return value.map(canon);
  if (value && typeof value === "object") {
    return Object.fromEntries(Object.keys(value).sort().map((key) => [key, canon(value[key])]));
  }
  return value;
};
const sameData = (a, b) => JSON.stringify(canon(a)) === JSON.stringify(canon(b));
const fail = (message) => { console.error(`t6-produce-v080: ${message}`); process.exit(1); };

const installDir = process.argv[2] ? resolve(process.argv[2]) : null;
if (!installDir) fail("usage: node scripts/t6-produce-v080-fixture.mjs <isolated-install-dir> [out-dir] [tarball-path]");
const outDir = process.argv[3] ? resolve(process.argv[3]) : resolve(import.meta.dirname, "..", "tests", "fixtures", "t6-v080");

// The exact fetched tarball must be identifiable so its SHA-256 can be sealed.
const tarballCandidates = [
  process.argv[4] ? resolve(process.argv[4]) : null,
  join(installDir, "..", "ether-memories-0.8.0.tgz"),
  join(installDir, "ether-memories-0.8.0.tgz")
].filter(Boolean);
const tarballPath = tarballCandidates.find((candidate) => existsSync(candidate));
if (!tarballPath) fail("exact ether-memories-0.8.0.tgz not found; pass its path as the third argument so archiveSha256 can be sealed");

// --- Verify the installed released artifact identity before any use. ---
const pkgDir = join(installDir, "node_modules", "ether-memories");
let pkg;
try { pkg = JSON.parse(readFileSync(join(pkgDir, "package.json"), "utf8")); }
catch { fail(`no isolated ether-memories install at ${pkgDir}`); }
if (pkg.name !== "ether-memories" || pkg.version !== "0.8.0") fail(`unexpected installed identity ${pkg.name}@${pkg.version}`);

const entryPath = join(pkgDir, "dist", "index.js");
const entryBytes = readFileSync(entryPath);
const released = await import(pathToFileURL(entryPath).href);
if (released.LIBRARY_VERSION !== "0.8.0") fail(`LIBRARY_VERSION ${released.LIBRARY_VERSION} != 0.8.0`);
if (released.STORE_SCHEMA_VERSION !== "ether.memory_store.v0.3") fail(`unexpected store schema ${released.STORE_SCHEMA_VERSION}`);
for (const name of ["openDurableEtherMemories", "createMutationId"]) {
  if (typeof released[name] !== "function") fail(`released public API missing ${name}`);
}

const artifactIdentities = [
  "dist/index.js",
  "dist/core/DurableEtherMemories.js",
  "dist/persistence/FsDurableStore.js",
  "dist/persistence/snapshotPayload.js"
].map((path) => {
  const bytes = readFileSync(join(pkgDir, path));
  return { path, bytes: bytes.length, sha256: sha256(bytes) };
});

// Actual resolved dependencies of the isolated install (no registry access).
let resolvedDependencies = {};
try {
  const lock = JSON.parse(readFileSync(join(installDir, "package-lock.json"), "utf8"));
  for (const [path, info] of Object.entries(lock.packages ?? {})) {
    if (path.startsWith("node_modules/") && info.version) resolvedDependencies[path.slice("node_modules/".length)] = info.version;
  }
} catch { resolvedDependencies = { note: "package-lock.json not present in install dir" }; }

// --- Trusted canonical temporary base (never a raw OS alias path). ---
const canonicalBase = realpathSync(tmpdir());
const work = mkdtempSync(join(canonicalBase, "ether-t6-v080-producer-"));
const directory = join(work, "store");
const guarantee = process.platform === "win32" ? "recoverable" : "strict";
const userId = "t6-historical-user";

const value = (result, what) => {
  if (!result || result.ok !== true) fail(`${what} failed: ${result && result.error ? result.error.code + " " + result.error.message : "no result"}`);
  return result.value;
};

let runtime;
try {
  runtime = value(await released.openDurableEtherMemories({
    userId, displayName: "T6 v0.8 historical fixture",
    preferences: { exact: [false, null, "Café 測試"] },
    directory, durabilityGuarantee: guarantee
  }), "initial open");

  const operations = [];
  const record = (method, args, mutationId, result, extra = {}) => {
    operations.push({ method, args: json(args), mutationId, result: json(result), ...extra });
  };

  // 1. Diary entry (actual returned id feeds later provenance/edge args).
  const diary = value(await runtime.addDiaryEntry(
    { content: "T6 historical diary source Café 測試", tags: ["journal"], metadata: { original: true } },
    "t6-v080-diary"), "addDiaryEntry");
  record("addDiaryEntry", [{ content: "T6 historical diary source Café 測試", tags: ["journal"], metadata: { original: true } }], "t6-v080-diary", diary);

  // 2. Rich note with diary provenance, pin, status, expiry and nested metadata.
  const noteAInput = {
    content: "T6 historical source note Café 測試", summary: "Original summary", category: "project",
    tags: ["historic", "測試"], source: "diary",
    provenance: { kind: "diary_extract", parentDiaryId: diary.id, detail: "Original provenance", lastEditKind: "import" },
    importance: 0.2, confidence: 0.9, pinned: true, status: "active",
    // Released v0.8.0 runtime accepts expiresAt as an ISO string (its d.ts
    // declares Date but the production encoder rejects Date objects — observed
    // released-artifact behavior, matching the sealed v0.7 fixture convention).
    expiresAt: "2035-01-01T00:00:00.000Z",
    metadata: { nested: { nil: null, keep: false }, count: 0 }
  };
  const noteA = value(await runtime.addMemory(noteAInput, "t6-v080-note-a"), "addMemory note A");
  record("addMemory", [noteAInput], "t6-v080-note-a", noteA);

  // 3. Second, simpler note (unpinned; later updated post-rotation ordering).
  const noteBInput = { content: "T6 historical second note", tags: ["other"], importance: 0.5, confidence: 0.5 };
  const noteB = value(await runtime.addMemory(noteBInput, "t6-v080-note-b"), "addMemory note B");
  record("addMemory", [noteBInput], "t6-v080-note-b", noteB);

  // 4. Graph edge between the two memory: nodes (released public convention).
  const edgeArgs = ["t6-v080-edge", `memory:${noteA.id}`, `memory:${noteB.id}`, "supports", { weight: 0, rawRelation: "source-owned" }];
  const edge = value(await runtime.addGraphEdge(...edgeArgs, "t6-v080-edge-mutation"), "addGraphEdge");
  record("addGraphEdge", edgeArgs, "t6-v080-edge-mutation", edge);

  // 5. Update of the unpinned note (active effect before rotation).
  const updateArgs = [noteB.id, { summary: "T6 updated summary", tags: ["other", "updated"] }];
  const updated = value(await runtime.updateMemory(...updateArgs, "t6-v080-update-b"), "updateMemory");
  record("updateMemory", updateArgs, "t6-v080-update-b", updated);

  // 6. Rotate once: retires the committed records above into a new checkpoint.
  const rotation = value(await runtime.rotate(), "rotate");

  // 7. Post-rotation active effect; honest LOST-ACK SIMULATION: the producer
  //    records the true committed result, while the simulated caller discarded
  //    the acknowledgment. The consumer must recover the exact original result
  //    on retry (same mutation ID + same intent) even after its own rotation.
  const noteCInput = { content: "T6 post-rotation active note (lost-ACK simulation)", tags: ["active"] };
  const noteC = value(await runtime.addMemory(noteCInput, "t6-v080-note-c"), "addMemory note C");
  record("addMemory", [noteCInput], "t6-v080-note-c", noteC, {
    lostAckSimulation: true,
    lostAckNote: "Producer observed the committed result; the simulated caller discarded the ACK. Retry must return this exact original result. Not a native interruption claim."
  });

  const tip = value(runtime.tip, "tip");
  const snapshot = json(value(runtime.exportData(), "exportData"));
  value(await runtime.close(), "close");
  runtime = null;

  // Reopen with the SAME released package to verify producer identity/tip/state
  // before sealing (seal only after a checked close and verified reopen).
  const reopened = value(await released.openDurableEtherMemories({
    userId, directory, openMode: "existing", durabilityGuarantee: guarantee
  }), "producer reopen");
  const reopenedSnapshot = json(value(reopened.exportData(), "reopen exportData"));
  const reopenedTip = value(reopened.tip, "reopen tip");
  const producerReopenVerified = sameData(reopenedSnapshot, snapshot) && sameData(reopenedTip, tip);
  if (!producerReopenVerified) {
    // Discriminating diagnostics: name the exact varying fields, then refuse.
    const diffs = [];
    for (const key of new Set([...Object.keys(snapshot), ...Object.keys(reopenedSnapshot)])) {
      if (JSON.stringify(snapshot[key]) !== JSON.stringify(reopenedSnapshot[key])) diffs.push(`snapshot.${key}`);
    }
    if (JSON.stringify(snapshot.identity) !== JSON.stringify(reopenedSnapshot.identity)) {
      for (const key of new Set([...Object.keys(snapshot.identity), ...Object.keys(reopenedSnapshot.identity)])) {
        if (JSON.stringify(snapshot.identity[key]) !== JSON.stringify(reopenedSnapshot.identity[key])) diffs.push(`identity.${key}: ${JSON.stringify(snapshot.identity[key])} -> ${JSON.stringify(reopenedSnapshot.identity[key])}`);
      }
    }
    if (JSON.stringify(tip) !== JSON.stringify(reopenedTip)) diffs.push(`tip: ${JSON.stringify(tip)} -> ${JSON.stringify(reopenedTip)}`);
    if (JSON.stringify(snapshot.memoryNotes) !== JSON.stringify(reopenedSnapshot.memoryNotes)) {
      const a = snapshot.memoryNotes, b = reopenedSnapshot.memoryNotes;
      diffs.push(`memoryNotes lengths ${a.length} -> ${b.length}`);
      for (let i = 0; i < Math.max(a.length, b.length); i++) {
        if (JSON.stringify(a[i]) === JSON.stringify(b[i])) continue;
        if (!a[i] || !b[i]) { diffs.push(`note[${i}] presence differs`); continue; }
        for (const key of new Set([...Object.keys(a[i]), ...Object.keys(b[i])])) {
          if (JSON.stringify(a[i][key]) !== JSON.stringify(b[i][key])) diffs.push(`note[${i}].${key}: ${JSON.stringify(a[i][key])} -> ${JSON.stringify(b[i][key])}`);
        }
      }
    }
    console.error("reopen diff fields:", diffs.join(" | "));
  }
  value(await reopened.close(), "reopen close");
  if (!producerReopenVerified) fail("producer reopen did not reproduce recorded snapshot/tip; refusing to seal");

  // --- Seal the fixture. ---
  rmSync(outDir, { recursive: true, force: true });
  mkdirSync(join(outDir, "store"), { recursive: true });
  cpSync(directory, join(outDir, "store"), { recursive: true });

  const files = [];
  const walk = (dir) => {
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
      const full = join(dir, entry.name);
      if (entry.isDirectory()) walk(full);
      else {
        const bytes = readFileSync(full);
        files.push({ path: relative(join(outDir, "store"), full).split(sep).join("/"), bytes: bytes.length, sha256: sha256(bytes) });
      }
    }
  };
  walk(join(outDir, "store"));
  files.sort((a, b) => a.path < b.path ? -1 : a.path > b.path ? 1 : 0);

  const expectedBytes = Buffer.from(JSON.stringify(snapshot, null, 2) + "\n", "utf8");
  writeFileSync(join(outDir, "expected-snapshot.json"), expectedBytes);

  const producerScriptPath = resolve(import.meta.dirname, "t6-produce-v080-fixture.mjs");
  const manifest = {
    schema: "ether.t4.historical-fixture.v1",
    version: "0.8.0",
    release: {
      classification: "NPM_PRODUCED_V080",
      npmProduced: true,
      version: "0.8.0",
      archiveSha256: sha256(readFileSync(tarballPath)),
      npmIntegrity: "sha512-kLsCJOZ/fOT4lcXNTHN8Rn6aKp+YBBzSTgLrlexim7zOPTuHyocEqgsEYOX3A+9DCpMPDBcsoWXAVYcnXlRA2Q==",
      npmShasum: "56812faeef880855b187d05ac86346e903ddbbff",
      tarball: "https://registry.npmjs.org/ether-memories/-/ether-memories-0.8.0.tgz",
      releaseReceipt: {
        url: "https://github.com/andyle777/Ether-Memories/releases/download/v0.8.0/RELEASE-RECEIPT.json",
        tag: "v0.8.0",
        tagObjectSha: "ef566e84beb1198a37cd83c0f7aac37d764226f5",
        peeledCommit: "1916df4dfd137c47ae5f31e46012eeef16b9311b",
        npmDistShasumMatch: true,
        npmDistIntegrityMatch: true
      },
      dependencies: pkg.dependencies ?? {},
      resolvedDependencies,
      artifactIdentities,
      install: {
        command: "npm install --ignore-scripts --no-audit --no-fund ether-memories-0.8.0.tgz",
        scriptsDisabled: true,
        installDirVerified: true
      }
    },
    generatedUtc: new Date().toISOString(),
    generatorNode: process.version,
    generatorPlatform: process.platform,
    execution: "RELEASE_PUBLIC_FACTORY_NATIVE_FILESYSTEM",
    immutableMaster: true,
    testPolicy: "Verify master hashes; run only disposable copies. Recreate missing empty .private only in the disposable copy.",
    producer: {
      script: "scripts/t6-produce-v080-fixture.mjs",
      scriptSha256: sha256(readFileSync(producerScriptPath)),
      guarantee,
      canonicalTempBase: true,
      producerReopenVerified
    },
    userId,
    operations,
    rotation: json(rotation),
    tip: json(tip),
    expectedSnapshotSha256: sha256(expectedBytes),
    files
  };
  const manifestBytes = Buffer.from(JSON.stringify(manifest, null, 2) + "\n", "utf8");
  writeFileSync(join(outDir, "manifest.json"), manifestBytes);

  console.log(JSON.stringify({
    sealed: outDir,
    manifestSha256: sha256(manifestBytes),
    expectedSnapshotSha256: manifest.expectedSnapshotSha256,
    files: files.map((f) => f.path),
    operations: operations.length,
    tip: manifest.tip,
    producerReopenVerified
  }, null, 2));
} finally {
  if (runtime) { try { await runtime.close(); } catch { /* best-effort on failure path */ } }
  rmSync(work, { recursive: true, force: true });
}
