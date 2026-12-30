// scripts/t6-produce-v080-fixture.mjs — T6-R1 F02 repaired opt-in producer /
// verifier for the exact v0.8.0 npm-produced historical durable fixture
// (tests/fixtures/t6-v080).
//
// F02 repair — fail-closed artifact provenance:
//   1. The COMPLETE downloaded archive is authenticated (SHA-256, SHA-1 and
//      SHA-512 compared against trusted constants sourced from the published
//      RELEASE-RECEIPT.json / npm registry metadata — never from the artifact
//      under test) BEFORE any module is imported or executed.
//   2. The installed package is bound to the authenticated archive: every
//      file under node_modules/ether-memories must byte-match the corresponding
//      archive entry (parsed in-process), in both directions. An independently
//      supplied directory is never trusted on its own.
//   3. The installed dist identities are re-hashed and compared against the
//      trusted identities recorded in the EXISTING SEALED manifest.
//   4. All previous literal success flags (npmDistShasumMatch,
//      npmDistIntegrityMatch, installDirVerified) are replaced by ACTUAL
//      computed comparison results; any mismatch fails closed before use.
//   5. --self-test runs deliberate substitution failures (tampered tarball,
//      tampered install) on disposable copies plus clean controls.
//   6. The accepted master fixture is NEVER overwritten: the default output
//      is a fresh disposable directory, and writing into tests/fixtures/t6-v080
//      requires the explicit --allow-master-out flag.
//   7. --receipt-out <path> writes a supplemental provenance receipt linking
//      the historical producer, this repaired verifier, the original sealed
//      fixture and the actual released artifact.
//
// Usage:
//   node scripts/t6-produce-v080-fixture.mjs <isolated-install-dir> [out-dir] [tarball-path] [--verify-only] [--self-test] [--receipt-out <path>] [--allow-master-out]
//
// Original operator preparation (out-of-band, read-only):
//   npm pack ether-memories@0.8.0 --json --registry=https://registry.npmjs.org
//   npm install --ignore-scripts --no-audit --no-fund <tarball>   (owned dir)
import { createHash } from "node:crypto";
import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, relative, resolve, sep } from "node:path";
import { pathToFileURL } from "node:url";
import { gunzipSync } from "node:zlib";

const sha256 = (bytes) => createHash("sha256").update(bytes).digest("hex");
const sha1 = (bytes) => createHash("sha1").update(bytes).digest("hex");
const sha512base64 = (bytes) => "sha512-" + createHash("sha512").update(bytes).digest("base64");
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

// --- Trusted reference values (NOT derived from the artifact under test). ---
// Sources: published RELEASE-RECEIPT.json (release v0.8.0) and npm registry
// metadata for ether-memories@0.8.0, as recorded in the T6-R1 review dossier.
const TRUSTED = Object.freeze({
  version: "0.8.0",
  storeSchema: "ether.memory_store.v0.3",
  archiveSha256: "653d3a1fb347baa0b3c742c4f8aa0240fd8025c29cff32f11ba4f6b21907f214",
  npmShasumSha1: "56812faeef880855b187d05ac86346e903ddbbff",
  npmIntegritySha512: "sha512-kLsCJOZ/fOT4lcXNTHN8Rn6aKp+YBBzSTgLrlexim7zOPTuHyocEqgsEYOX3A+9DCpMPDBcsoWXAVYcnXlRA2Q=="
});

const repoRoot = resolve(import.meta.dirname, "..");
const masterFixtureDir = join(repoRoot, "tests", "fixtures", "t6-v080");
const sealedManifestPath = join(masterFixtureDir, "manifest.json");
// Trusted reference input: the EXISTING SEALED manifest (custody-held record).
const sealedManifest = JSON.parse(readFileSync(sealedManifestPath, "utf8"));
const trustedDistIdentities = Object.fromEntries(
  (sealedManifest.release?.artifactIdentities ?? []).map((e) => [e.path, e.sha256])
);
if (!trustedDistIdentities["dist/index.js"]) fail("sealed manifest lacks trusted released dist identities");

// --- Minimal in-process tar reader (ustar + pax path overrides). ---
const readTarEntries = (tarballBytes) => {
  const data = gunzipSync(tarballBytes);
  const entries = new Map();
  let offset = 0;
  let paxPath = null;
  const readString = (buf, start, len) => {
    const end = buf.indexOf(0, start);
    const stop = end === -1 || end > start + len ? start + len : end;
    return buf.toString("utf8", start, stop);
  };
  const readOctal = (buf, start, len) => parseInt(readString(buf, start, len).trim() || "0", 8);
  while (offset + 512 <= data.length) {
    const header = data.subarray(offset, offset + 512);
    if (header.every((b) => b === 0)) break;
    const size = readOctal(header, 124, 12);
    const typeflag = String.fromCharCode(header[156]);
    let name = readString(header, 0, 100);
    const prefix = readString(header, 345, 155);
    if (prefix) name = `${prefix}/${name}`;
    const bodyStart = offset + 512;
    const body = data.subarray(bodyStart, bodyStart + size);
    offset = bodyStart + Math.ceil(size / 512) * 512;
    if (typeflag === "x" || typeflag === "g") {
      // pax extended header: look for a path= record for the NEXT entry.
      if (typeflag === "x") {
        const text = body.toString("utf8");
        const m = text.match(/\d+ path=([^\n]+)\n/);
        paxPath = m ? m[1] : null;
      }
      continue;
    }
    if (typeflag === "0" || typeflag === "\0" || typeflag === "") {
      const finalName = paxPath ?? name;
      paxPath = null;
      entries.set(finalName, Buffer.from(body));
    } else {
      paxPath = null;
    }
  }
  return entries;
};

// --- Argument parsing. ---
const rawArgs = process.argv.slice(2);
const flags = new Set(rawArgs.filter((a) => a.startsWith("--")));
const positional = rawArgs.filter((a, i) => !a.startsWith("--") && rawArgs[i - 1] !== "--receipt-out");
const receiptOutIdx = rawArgs.indexOf("--receipt-out");
const receiptOut = receiptOutIdx !== -1 ? resolve(rawArgs[receiptOutIdx + 1]) : null;
const verifyOnly = flags.has("--verify-only");
const selfTest = flags.has("--self-test");
const allowMasterOut = flags.has("--allow-master-out");

const installDir = positional[0] ? resolve(positional[0]) : null;
if (!installDir) fail("usage: node scripts/t6-produce-v080-fixture.mjs <isolated-install-dir> [out-dir] [tarball-path] [--verify-only] [--self-test] [--receipt-out <path>] [--allow-master-out]");
const outDirArg = positional[1] ? resolve(positional[1]) : null;
const tarballArg = positional[2] ? resolve(positional[2]) : null;

if (!verifyOnly && !selfTest && outDirArg && resolve(outDirArg) === resolve(masterFixtureDir) && !allowMasterOut) {
  fail("refusing to write into the accepted master fixture tests/fixtures/t6-v080 without --allow-master-out; pass a disposable out-dir");
}

const tarballCandidates = [
  tarballArg,
  join(installDir, "..", "ether-memories-0.8.0.tgz"),
  join(installDir, "ether-memories-0.8.0.tgz")
].filter(Boolean);
const tarballPath = tarballCandidates.find((candidate) => existsSync(candidate));
if (!tarballPath) fail("exact ether-memories-0.8.0.tgz not found; pass its path as an argument so the archive can be authenticated");

// --- Step 1: authenticate the COMPLETE archive before any import. ---
const archiveBytes = readFileSync(tarballPath);
const archiveActual = {
  sha256: sha256(archiveBytes),
  sha1: sha1(archiveBytes),
  sha512: sha512base64(archiveBytes)
};
const archiveComparisons = {
  sha256: { actual: archiveActual.sha256, expected: TRUSTED.archiveSha256, match: archiveActual.sha256 === TRUSTED.archiveSha256 },
  sha1: { actual: archiveActual.sha1, expected: TRUSTED.npmShasumSha1, match: archiveActual.sha1 === TRUSTED.npmShasumSha1 },
  sha512: { actual: archiveActual.sha512, expected: TRUSTED.npmIntegritySha512, match: archiveActual.sha512 === TRUSTED.npmIntegritySha512 }
};
const archiveAuthenticated = archiveComparisons.sha256.match && archiveComparisons.sha1.match && archiveComparisons.sha512.match;

// --- Step 2: bind the installed package to the authenticated archive. ---
const pkgDir = join(installDir, "node_modules", "ether-memories");
const bindInstallToArchive = (installRoot, entries) => {
  const mismatches = [];
  let compared = 0;
  const walk = (dir) => {
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
      const full = join(dir, entry.name);
      if (entry.isDirectory()) { walk(full); continue; }
      const rel = relative(installRoot, full).split(sep).join("/");
      const archiveKey = `package/${rel}`;
      const archiveEntry = entries.get(archiveKey);
      compared++;
      if (!archiveEntry) { mismatches.push(`${rel}: missing from archive`); continue; }
      if (!readFileSync(full).equals(archiveEntry)) mismatches.push(`${rel}: bytes differ from archive`);
    }
  };
  if (!existsSync(installRoot)) return { bound: false, compared: 0, mismatches: ["install package directory missing"] };
  walk(installRoot);
  for (const key of entries.keys()) {
    if (!key.startsWith("package/")) continue;
    const rel = key.slice("package/".length);
    if (!existsSync(join(installRoot, rel))) mismatches.push(`${rel}: present in archive, missing from install`);
  }
  return { bound: mismatches.length === 0 && compared > 0, compared, mismatches };
};

let archiveEntries = null;
let installBinding = { bound: false, compared: 0, mismatches: ["not run"] };
if (archiveAuthenticated) {
  try {
    archiveEntries = readTarEntries(archiveBytes);
    installBinding = bindInstallToArchive(pkgDir, archiveEntries);
  } catch (error) {
    installBinding = { bound: false, compared: 0, mismatches: [`archive parse failed: ${error.message}`] };
  }
}

// --- Step 3: installed dist identities vs the trusted sealed manifest. ---
const distIdentityComparisons = {};
let distIdentitiesBound = true;
for (const [path, expectedSha] of Object.entries(trustedDistIdentities)) {
  let actual = null;
  try { actual = sha256(readFileSync(join(pkgDir, path))); } catch { actual = null; }
  const match = actual === expectedSha;
  distIdentityComparisons[path] = { actualSha256: actual, expectedSha256: expectedSha, match };
  if (!match) distIdentitiesBound = false;
}

// --- Fail-closed gate: nothing is imported unless every check passed. ---
const provenance = {
  archiveAuthenticated,
  archiveComparisons,
  installBinding: { bound: installBinding.bound, compared: installBinding.compared, mismatches: installBinding.mismatches },
  distIdentitiesBound,
  distIdentityComparisons
};
if (!archiveAuthenticated || !installBinding.bound || !distIdentitiesBound) {
  console.log(JSON.stringify({ result: "FAIL", stage: "fail-closed provenance gate", provenance }, null, 2));
  process.exit(1);
}

// --- Step 4: identity checks on the authenticated install, then import. ---
let pkg;
try { pkg = JSON.parse(readFileSync(join(pkgDir, "package.json"), "utf8")); }
catch { fail(`no isolated ether-memories install at ${pkgDir}`); }
if (pkg.name !== "ether-memories" || pkg.version !== TRUSTED.version) fail(`unexpected installed identity ${pkg.name}@${pkg.version}`);

const entryPath = join(pkgDir, "dist", "index.js");
const released = await import(pathToFileURL(entryPath).href);
if (released.LIBRARY_VERSION !== TRUSTED.version) fail(`LIBRARY_VERSION ${released.LIBRARY_VERSION} != ${TRUSTED.version}`);
if (released.STORE_SCHEMA_VERSION !== TRUSTED.storeSchema) fail(`unexpected store schema ${released.STORE_SCHEMA_VERSION}`);
for (const name of ["openDurableEtherMemories", "createMutationId"]) {
  if (typeof released[name] !== "function") fail(`released public API missing ${name}`);
}

// Actual resolved dependencies of the isolated install (no registry access).
let resolvedDependencies = {};
try {
  const lock = JSON.parse(readFileSync(join(installDir, "package-lock.json"), "utf8"));
  for (const [path, info] of Object.entries(lock.packages ?? {})) {
    if (path.startsWith("node_modules/") && info.version) resolvedDependencies[path.slice("node_modules/".length)] = info.version;
  }
} catch { resolvedDependencies = { note: "package-lock.json not present in install dir" }; }

// Actual recomputed artifact identities of the authenticated install.
const artifactIdentities = Object.keys(trustedDistIdentities).map((path) => {
  const bytes = readFileSync(join(pkgDir, path));
  return { path, bytes: bytes.length, sha256: sha256(bytes), matchesTrustedSealedIdentity: sha256(bytes) === trustedDistIdentities[path] };
});

// ACTUAL computed comparison results (F02: no literal success flags).
const actualFlags = {
  archiveSha256Match: archiveComparisons.sha256.match,
  npmDistShasumMatch: archiveComparisons.sha1.match,
  npmDistIntegrityMatch: archiveComparisons.sha512.match,
  installDirVerified: installBinding.bound,
  distIdentitiesMatchSealedManifest: distIdentitiesBound
};

const verificationResult = {
  result: "PASS",
  mode: verifyOnly ? "verify-only" : selfTest ? "self-test" : "produce",
  verifiedUtc: new Date().toISOString(),
  node: process.version,
  platform: process.platform,
  trustedReferenceSources: [
    "published RELEASE-RECEIPT.json (release v0.8.0)",
    "npm registry metadata for ether-memories@0.8.0",
    "existing sealed manifest tests/fixtures/t6-v080/manifest.json (release.artifactIdentities)"
  ],
  archive: { authenticated: archiveAuthenticated, comparisons: archiveComparisons },
  installBinding: { bound: installBinding.bound, filesCompared: installBinding.compared, mismatches: installBinding.mismatches },
  distIdentities: { boundToSealedManifest: distIdentitiesBound, comparisons: distIdentityComparisons },
  actualFlags,
  releasedIdentity: { name: pkg.name, version: pkg.version, LIBRARY_VERSION: released.LIBRARY_VERSION, STORE_SCHEMA_VERSION: released.STORE_SCHEMA_VERSION }
};

// --- Supplemental provenance receipt (F02): links historical producer,
// repaired verifier, original sealed fixture and actual released artifact. ---
const writeReceipt = (extra) => {
  if (!receiptOut) return;
  const repairedScriptPath = resolve(import.meta.dirname, "t6-produce-v080-fixture.mjs");
  const receipt = {
    schema: "ether.t6-r1.provenance-receipt.v1",
    generatedUtc: new Date().toISOString(),
    purpose: "F02 supplemental provenance receipt: links the historical producer, the repaired verifier, the original sealed fixture and the actual released artifact. The accepted master fixture was NOT regenerated or modified.",
    historicalProducer: {
      script: "scripts/t6-produce-v080-fixture.mjs (original T6 revision)",
      scriptSha256AsSealedInMasterManifest: sealedManifest.producer?.scriptSha256 ?? null,
      note: "Original producer hash preserved from the sealed master manifest; the repaired verifier below is a different byte sequence by design."
    },
    repairedVerifier: {
      script: "scripts/t6-produce-v080-fixture.mjs (T6-R1 F02 repair)",
      scriptSha256: sha256(readFileSync(repairedScriptPath))
    },
    originalSealedFixture: {
      path: "tests/fixtures/t6-v080",
      manifestSha256: sha256(readFileSync(sealedManifestPath)),
      expectedSnapshotSha256: sealedManifest.expectedSnapshotSha256,
      files: (sealedManifest.files ?? []).map((f) => ({ path: f.path, bytes: f.bytes, sha256: f.sha256 })),
      masterUntouchedByThisRun: true
    },
    actualReleasedArtifact: {
      tarballSha256: archiveActual.sha256,
      tarballSha1: archiveActual.sha1,
      tarballSha512: archiveActual.sha512,
      trustedExpected: { sha256: TRUSTED.archiveSha256, sha1: TRUSTED.npmShasumSha1, sha512: TRUSTED.npmIntegritySha512 },
      allMatch: archiveAuthenticated,
      releaseReceiptUrl: "https://github.com/andyle777/Ether-Memories/releases/download/v0.8.0/RELEASE-RECEIPT.json",
      tagObjectSha: "ef566e84beb1198a37cd83c0f7aac37d764226f5",
      peeledCommit: "1916df4dfd137c47ae5f31e46012eeef16b9311b"
    },
    verification: { ...verificationResult, ...extra }
  };
  mkdirSync(resolve(receiptOut, ".."), { recursive: true });
  writeFileSync(receiptOut, JSON.stringify(receipt, null, 2) + "\n");
};

// --- Self-test: deliberate substitution failures on disposable copies. ---
if (selfTest) {
  const work = mkdtempSync(join(realpathSync(tmpdir()), "ether-t6-v080-selftest-"));
  const results = {};
  let ok = true;
  try {
    // (a) Tampered tarball copy must fail archive authentication.
    const badTarball = join(work, "tampered.tgz");
    const tampered = Buffer.from(archiveBytes);
    tampered[Math.floor(tampered.length / 2)] ^= 0xff;
    writeFileSync(badTarball, tampered);
    const badActual = { sha256: sha256(tampered), sha1: sha1(tampered), sha512: sha512base64(tampered) };
    const badAuth = badActual.sha256 === TRUSTED.archiveSha256 && badActual.sha1 === TRUSTED.npmShasumSha1 && badActual.sha512 === TRUSTED.npmIntegritySha512;
    results["tampered tarball copy"] = badAuth ? "authenticated (UNEXPECTED)" : "refused (hash mismatch detected)";
    if (badAuth) ok = false;
    // (b) Tampered install copy must fail the install<->archive binding.
    const badInstall = join(work, "install-tampered");
    cpSync(installDir, badInstall, { recursive: true });
    const target = join(badInstall, "node_modules", "ether-memories", "dist", "index.js");
    const bytes = readFileSync(target);
    bytes[Math.floor(bytes.length / 2)] ^= 0xff;
    writeFileSync(target, bytes);
    const badBinding = bindInstallToArchive(join(badInstall, "node_modules", "ether-memories"), archiveEntries);
    results["tampered install copy"] = badBinding.bound ? "bound (UNEXPECTED)" : `refused (${badBinding.mismatches[0] ?? "mismatch"})`;
    if (badBinding.bound) ok = false;
    // (c) Clean disposable copies must pass (control conditions).
    const cleanInstall = join(work, "install-clean");
    cpSync(installDir, cleanInstall, { recursive: true });
    const cleanBinding = bindInstallToArchive(join(cleanInstall, "node_modules", "ether-memories"), archiveEntries);
    results["clean install copy (control)"] = cleanBinding.bound ? "bound (expected)" : "NOT bound (UNEXPECTED)";
    if (!cleanBinding.bound) ok = false;
    const cleanTarball = join(work, "clean.tgz");
    cpSync(tarballPath, cleanTarball);
    const cleanBytes = readFileSync(cleanTarball);
    const cleanAuth = sha256(cleanBytes) === TRUSTED.archiveSha256 && sha1(cleanBytes) === TRUSTED.npmShasumSha1 && sha512base64(cleanBytes) === TRUSTED.npmIntegritySha512;
    results["clean tarball copy (control)"] = cleanAuth ? "authenticated (expected)" : "NOT authenticated (UNEXPECTED)";
    if (!cleanAuth) ok = false;
  } finally {
    rmSync(work, { recursive: true, force: true });
  }
  const output = { selfTest: ok ? "PASS" : "FAIL", results, provenanceGate: { archiveAuthenticated, installBound: installBinding.bound, distIdentitiesBound } };
  console.log(JSON.stringify(output, null, 2));
  writeReceipt({ selfTest: output });
  process.exit(ok ? 0 : 1);
}

if (verifyOnly) {
  console.log(JSON.stringify(verificationResult, null, 2));
  writeReceipt({ verificationMode: "verify-only" });
  process.exit(0);
}

// --- Produce mode (disposable destination by default; master protected). ---
const outDir = outDirArg ?? mkdtempSync(join(realpathSync(tmpdir()), "ether-t6-v080-produced-"));

// Trusted canonical temporary base (never a raw OS alias path).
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
    const diffs = [];
    for (const key of new Set([...Object.keys(snapshot), ...Object.keys(reopenedSnapshot)])) {
      if (JSON.stringify(snapshot[key]) !== JSON.stringify(reopenedSnapshot[key])) diffs.push(`snapshot.${key}`);
    }
    if (JSON.stringify(tip) !== JSON.stringify(reopenedTip)) diffs.push(`tip: ${JSON.stringify(tip)} -> ${JSON.stringify(reopenedTip)}`);
    console.error("reopen diff fields:", diffs.join(" | "));
  }
  value(await reopened.close(), "reopen close");
  if (!producerReopenVerified) fail("producer reopen did not reproduce recorded snapshot/tip; refusing to seal");

  // --- Seal the fixture into the (disposable) output directory. ---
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
      archiveSha256: archiveActual.sha256,
      archiveSha256Expected: TRUSTED.archiveSha256,
      archiveSha256Match: actualFlags.archiveSha256Match,
      npmIntegrityExpected: TRUSTED.npmIntegritySha512,
      npmIntegrityActual: archiveActual.sha512,
      npmShasumExpected: TRUSTED.npmShasumSha1,
      npmShasumActual: archiveActual.sha1,
      tarball: "https://registry.npmjs.org/ether-memories/-/ether-memories-0.8.0.tgz",
      releaseReceipt: {
        url: "https://github.com/andyle777/Ether-Memories/releases/download/v0.8.0/RELEASE-RECEIPT.json",
        tag: "v0.8.0",
        tagObjectSha: "ef566e84beb1198a37cd83c0f7aac37d764226f5",
        peeledCommit: "1916df4dfd137c47ae5f31e46012eeef16b9311b",
        // F02: ACTUAL computed comparison results, never literal flags.
        npmDistShasumMatch: actualFlags.npmDistShasumMatch,
        npmDistIntegrityMatch: actualFlags.npmDistIntegrityMatch
      },
      dependencies: pkg.dependencies ?? {},
      resolvedDependencies,
      artifactIdentities,
      install: {
        command: "npm install --ignore-scripts --no-audit --no-fund ether-memories-0.8.0.tgz",
        scriptsDisabled: true,
        // F02: ACTUAL computed install<->archive binding result.
        installDirVerified: actualFlags.installDirVerified,
        installBindingFilesCompared: installBinding.compared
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
      producerReopenVerified,
      provenanceGate: actualFlags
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
    producerReopenVerified,
    provenanceGate: actualFlags
  }, null, 2));
  writeReceipt({ verificationMode: "produce", producedOutDir: "disposable (operator-supplied or mkdtemp)", producedManifestSha256: sha256(manifestBytes) });
} finally {
  if (runtime) { try { await runtime.close(); } catch { /* best-effort on failure path */ } }
  rmSync(work, { recursive: true, force: true });
}
