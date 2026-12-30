// scripts/t6-v080-old-reader-control.mjs — T6-R1 F01 repaired CE-C05 opt-in
// old-reader control. Runs the ACTUAL released ether-memories@0.8.0 reader in a
// separate spawned process (isolated install, scripts disabled) against:
//   1. a disposable copy of the sealed v0.8-produced v0.3 store (must open,
//      state and tip must match the sealed expectations, close must succeed,
//      and every authoritative byte must remain unchanged), and
//   2. a fresh candidate-produced v0.4 store (must be rejected with the EXACT
//      typed code UNSUPPORTED_PERSISTENCE_FORMAT and leave every byte unchanged).
//
// F01 repair: the PASS predicate is derived from ACTUAL comparisons against
// trusted reference values — never from literal success flags. Trusted values
// come from the published release receipt / registry metadata / the existing
// sealed manifest, never from the artifact under test. The released install is
// cryptographically bound (every recorded dist identity re-hashed and compared)
// and the candidate build is bound to an operator-pinned SHA-256 before any
// reader execution. --self-test proves the oracle cannot produce PASS for wrong
// reader schema/version, failed close, changed bytes, substituted artifacts,
// unverified candidate builds or incorrect error codes, including a REAL
// tampered-install binding check on a disposable copy.
//
// Usage:
//   node scripts/t6-v080-old-reader-control.mjs <isolated-v080-install-dir> <expected-candidate-dist-sha256> [candidate-dist-dir] [tarball-path]
//   node scripts/t6-v080-old-reader-control.mjs --self-test <isolated-v080-install-dir> <expected-candidate-dist-sha256> [candidate-dist-dir]
//
// Default CI tests stay offline; this script is executed on demand and its
// sanitized evidence is recorded under docs/v0.9/.
import { createHash } from "node:crypto";
import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { pathToFileURL } from "node:url";
import { spawnSync } from "node:child_process";

const sha256 = (bytes) => createHash("sha256").update(bytes).digest("hex");
const sha1 = (bytes) => createHash("sha1").update(bytes).digest("hex");
const sha512base64 = (bytes) => "sha512-" + createHash("sha512").update(bytes).digest("base64");
const fail = (message) => { console.error(`t6-old-reader-control: ${message}`); process.exit(1); };

// --- Trusted reference values (NOT derived from the artifact under test). ---
// Sources: published RELEASE-RECEIPT.json (release v0.8.0), npm registry
// metadata for ether-memories@0.8.0, and the existing sealed manifest
// tests/fixtures/t6-v080/manifest.json (release.artifactIdentities).
const TRUSTED = Object.freeze({
  readerVersion: "0.8.0",
  readerSchema: "ether.memory_store.v0.3",
  archiveSha256: "653d3a1fb347baa0b3c742c4f8aa0240fd8025c29cff32f11ba4f6b21907f214",
  npmShasumSha1: "56812faeef880855b187d05ac86346e903ddbbff",
  npmIntegritySha512: "sha512-kLsCJOZ/fOT4lcXNTHN8Rn6aKp+YBBzSTgLrlexim7zOPTuHyocEqgsEYOX3A+9DCpMPDBcsoWXAVYcnXlRA2Q==",
  rejectionCode: "UNSUPPORTED_PERSISTENCE_FORMAT"
});

const repoRoot = resolve(import.meta.dirname, "..");
const fixtureDir = join(repoRoot, "tests", "fixtures", "t6-v080");
const sealedManifest = JSON.parse(readFileSync(join(fixtureDir, "manifest.json"), "utf8"));
// Trusted expected released dist identities, from the SEALED manifest (an
// input trusted by custody, not from the install being verified).
const trustedDistIdentities = Object.fromEntries(
  (sealedManifest.release?.artifactIdentities ?? []).map((e) => [e.path, e.sha256])
);
if (!trustedDistIdentities["dist/index.js"]) fail("sealed manifest lacks trusted released dist identities");

const treeHashes = (dir) => {
  const out = {};
  const walk = (d, prefix) => {
    for (const e of readdirSync(d, { withFileTypes: true })) {
      const full = join(d, e.name);
      if (e.isDirectory()) walk(full, `${prefix}${e.name}/`);
      else out[`${prefix}${e.name}`] = sha256(readFileSync(full));
    }
  };
  walk(dir, "");
  return out;
};

// Cryptographic binding: every trusted released dist identity must re-hash to
// the same value inside the supplied install. Returns { bound, comparisons }.
const bindReleasedInstall = (installDir) => {
  const pkgDir = join(installDir, "node_modules", "ether-memories");
  const comparisons = {};
  let bound = true;
  let pkgVersion = null;
  try { pkgVersion = JSON.parse(readFileSync(join(pkgDir, "package.json"), "utf8")).version; } catch { bound = false; }
  comparisons.packageJsonVersion = { actual: pkgVersion, expected: TRUSTED.readerVersion, match: pkgVersion === TRUSTED.readerVersion };
  if (pkgVersion !== TRUSTED.readerVersion) bound = false;
  for (const [path, expectedSha] of Object.entries(trustedDistIdentities)) {
    let actual = null;
    try { actual = sha256(readFileSync(join(pkgDir, path))); } catch { actual = null; }
    const match = actual === expectedSha;
    comparisons[path] = { actualSha256: actual, expectedSha256: expectedSha, match };
    if (!match) bound = false;
  }
  return { bound, comparisons };
};

// Optional archive binding: if the exact tarball is discoverable, its
// SHA-256/SHA-1/SHA-512 must match the trusted registry/receipt values.
const bindArchive = (tarballPath) => {
  if (!tarballPath || !existsSync(tarballPath)) return { present: false, bound: false, comparisons: {} };
  const bytes = readFileSync(tarballPath);
  const comparisons = {
    sha256: { actual: sha256(bytes), expected: TRUSTED.archiveSha256, match: sha256(bytes) === TRUSTED.archiveSha256 },
    sha1: { actual: sha1(bytes), expected: TRUSTED.npmShasumSha1, match: sha1(bytes) === TRUSTED.npmShasumSha1 },
    sha512: { actual: sha512base64(bytes), expected: TRUSTED.npmIntegritySha512, match: sha512base64(bytes) === TRUSTED.npmIntegritySha512 }
  };
  const bound = comparisons.sha256.match && comparisons.sha1.match && comparisons.sha512.match;
  return { present: true, bound, comparisons };
};

// --- F01: the PASS oracle, derived from actual comparisons only. ---
// obs fields are all produced by real comparisons (hash equality, canonical
// data equality, typed error codes) — never by literal success flags.
const evaluatePass = (obs) => {
  const problems = [];
  if (obs.readerVersion !== TRUSTED.readerVersion) problems.push(`reader version ${obs.readerVersion} != trusted ${TRUSTED.readerVersion}`);
  if (obs.readerSchema !== TRUSTED.readerSchema) problems.push(`reader schema ${obs.readerSchema} != trusted ${TRUSTED.readerSchema}`);
  if (obs.releasedInstallBound !== true) problems.push("released install failed cryptographic binding to the authentic released package");
  if (obs.candidateBuildBound !== true) problems.push("candidate build failed cryptographic binding to the pinned build SHA-256");
  if (obs.archiveBound === false) problems.push("released archive failed cryptographic binding to trusted registry/receipt hashes");
  if (!obs.v030Open || obs.v030Open.ok !== true) problems.push("released reader failed to open its own v0.3 control");
  if (obs.v030Close !== "ok") problems.push(`v0.3 control close did not succeed (observed ${obs.v030Close})`);
  if (obs.v030StateMatch !== true) problems.push("v0.3 control state does not match the sealed expectation");
  if (obs.v030TipMatch !== true) problems.push("v0.3 control tip does not match the sealed expectation");
  if (obs.v030BytesUnchanged !== true) problems.push("v0.3 authoritative bytes changed during the control open/close");
  if (!obs.v040Open || obs.v040Open.ok !== false) problems.push("released reader did NOT reject the candidate v0.4 store");
  else if (obs.v040Open.code !== TRUSTED.rejectionCode) problems.push(`v0.4 rejection code ${obs.v040Open.code} != exact ${TRUSTED.rejectionCode}`);
  if (obs.v040BytesUnchanged !== true) problems.push("v0.4 authoritative bytes changed during the rejected open");
  return { pass: problems.length === 0, problems };
};

const args = process.argv.slice(2);
const selfTest = args[0] === "--self-test";
const positional = selfTest ? args.slice(1) : args;
const installDir = positional[0] ? resolve(positional[0]) : null;
const expectedCandidateSha = positional[1] ?? process.env.T6_EXPECT_CANDIDATE_SHA256 ?? null;
if (!installDir || !expectedCandidateSha) {
  fail("usage: node scripts/t6-v080-old-reader-control.mjs [--self-test] <isolated-v080-install-dir> <expected-candidate-dist-sha256> [candidate-dist-dir] [tarball-path]");
}
if (!/^[0-9a-f]{64}$/.test(expectedCandidateSha)) fail("expected candidate dist SHA-256 must be 64 lowercase hex chars");
const candidateDist = positional[2] ? resolve(positional[2]) : resolve(repoRoot, "dist");
const tarballArg = positional[3] ? resolve(positional[3]) : null;
const guarantee = process.platform === "win32" ? "recoverable" : "strict";

// --- Self-test: the oracle must refuse every discriminating mutation, plus a
// REAL tampered-install binding check on a disposable copy. ---
if (selfTest) {
  const base = {
    readerVersion: TRUSTED.readerVersion,
    readerSchema: TRUSTED.readerSchema,
    releasedInstallBound: true,
    candidateBuildBound: true,
    archiveBound: true,
    v030Open: { ok: true },
    v030Close: "ok",
    v030StateMatch: true,
    v030TipMatch: true,
    v030BytesUnchanged: true,
    v040Open: { ok: false, code: TRUSTED.rejectionCode },
    v040BytesUnchanged: true
  };
  const mutations = {
    "wrong reader schema": { readerSchema: "ether.memory_store.v0.4" },
    "wrong reader version": { readerVersion: "0.7.0" },
    "substituted released artifact": { releasedInstallBound: false },
    "unverified candidate build": { candidateBuildBound: false },
    "unbound archive": { archiveBound: false },
    "v0.3 open failure": { v030Open: { ok: false, code: "RECOVERY_REQUIRED" } },
    "failed close": { v030Close: "LOCK_HELD" },
    "v0.3 state mismatch": { v030StateMatch: false },
    "v0.3 tip mismatch": { v030TipMatch: false },
    "v0.3 changed bytes": { v030BytesUnchanged: false },
    "v0.4 opened (no rejection)": { v040Open: { ok: true } },
    "incorrect error code": { v040Open: { ok: false, code: "INVALID_INPUT" } },
    "v0.4 changed bytes": { v040BytesUnchanged: false }
  };
  const results = {};
  const baseEval = evaluatePass(base);
  results["genuine passing observation"] = baseEval.pass ? "PASS (expected)" : `FAIL (UNEXPECTED: ${baseEval.problems.join("; ")})`;
  let ok = baseEval.pass;
  for (const [name, mut] of Object.entries(mutations)) {
    const evaluation = evaluatePass({ ...base, ...mut });
    results[name] = evaluation.pass ? "PASS (UNEXPECTED — oracle fooled!)" : `refused (${evaluation.problems[0]})`;
    if (evaluation.pass) ok = false;
  }
  // Real substituted-artifact negative: tamper a disposable copy of the install.
  const work = mkdtempSync(join(realpathSync(tmpdir()), "ether-t6-oldreader-selftest-"));
  try {
    const tampered = join(work, "install");
    cpSync(installDir, tampered, { recursive: true });
    const target = join(tampered, "node_modules", "ether-memories", "dist", "index.js");
    const bytes = readFileSync(target);
    bytes[bytes.length - 1] = bytes[bytes.length - 1] ^ 0xff;
    writeFileSync(target, bytes);
    const binding = bindReleasedInstall(tampered);
    results["REAL tampered install copy"] = binding.bound ? "bound (UNEXPECTED — substitution undetected!)" : "refused (binding mismatch detected)";
    if (binding.bound) ok = false;
    // Untampered disposable copy must still bind (control condition).
    const clean = join(work, "install-clean");
    cpSync(installDir, clean, { recursive: true });
    const cleanBinding = bindReleasedInstall(clean);
    results["untampered disposable copy (control)"] = cleanBinding.bound ? "bound (expected)" : "NOT bound (UNEXPECTED)";
    if (!cleanBinding.bound) ok = false;
  } finally {
    rmSync(work, { recursive: true, force: true });
  }
  console.log(JSON.stringify({ selfTest: ok ? "PASS" : "FAIL", results }, null, 2));
  process.exit(ok ? 0 : 1);
}

// --- Main control run. ---
// 1. Cryptographic bindings BEFORE any reader execution.
const releasedBinding = bindReleasedInstall(installDir);
if (!releasedBinding.bound) {
  console.log(JSON.stringify({ result: "FAIL", stage: "released-install binding", comparisons: releasedBinding.comparisons }, null, 2));
  process.exit(1);
}
const candidateEntry = join(candidateDist, "index.js");
if (!existsSync(candidateEntry)) fail(`candidate dist entry missing at ${candidateEntry}`);
const candidateDistSha256 = sha256(readFileSync(candidateEntry));
const candidateBuildBound = candidateDistSha256 === expectedCandidateSha;
if (!candidateBuildBound) {
  console.log(JSON.stringify({ result: "FAIL", stage: "candidate build binding", actualSha256: candidateDistSha256, expectedSha256: expectedCandidateSha }, null, 2));
  process.exit(1);
}
const tarballPath = tarballArg ?? [join(installDir, "..", "ether-memories-0.8.0.tgz"), join(installDir, "ether-memories-0.8.0.tgz")].find((p) => existsSync(p)) ?? null;
const archiveBinding = bindArchive(tarballPath);
if (archiveBinding.present && !archiveBinding.bound) {
  console.log(JSON.stringify({ result: "FAIL", stage: "archive binding", comparisons: archiveBinding.comparisons }, null, 2));
  process.exit(1);
}

// 2. Candidate creates a fresh v0.4 store (explicit schema) for the rejection control.
const candidate = await import(pathToFileURL(candidateEntry).href);
if (candidate.LIBRARY_VERSION !== "0.8.0") fail(`candidate dist LIBRARY_VERSION ${candidate.LIBRARY_VERSION}`);
const value = (r, what) => { if (!r || r.ok !== true) fail(`${what}: ${r && r.error ? r.error.code : "no result"}`); return r.value; };

const work = mkdtempSync(join(realpathSync(tmpdir()), "ether-t6-old-reader-"));
try {
  const v030Dir = join(work, "v030-control");
  cpSync(join(fixtureDir, "store"), v030Dir, { recursive: true });
  mkdirSync(join(v030Dir, ".private"), { recursive: true });
  mkdirSync(join(v030Dir, "wal"), { recursive: true });

  const v040Dir = join(work, "v040-candidate");
  const manifest = JSON.parse(readFileSync(join(fixtureDir, "manifest.json"), "utf8"));
  const created = value(await candidate.openDurableEtherMemories({
    userId: manifest.userId, directory: v040Dir, schemaVersion: candidate.STORE_SCHEMA_VERSION_V04,
    durabilityGuarantee: guarantee, openMode: "create"
  }), "candidate v0.4 create");
  value(await created.addMemory({ content: "candidate v0.4 store for old-reader rejection control" }, candidate.createMutationId()), "candidate v0.4 write");
  value(await created.close(), "candidate v0.4 close");

  const v040Before = treeHashes(v040Dir);
  const v030Before = treeHashes(v030Dir);

  // 3. Spawn the released reader in a separate process.
  const child = spawnSync(process.execPath, [
    join(repoRoot, "scripts", "t6-v080-old-reader-child.mjs"),
    installDir, v030Dir, v040Dir,
    join(fixtureDir, "expected-snapshot.json"), join(fixtureDir, "manifest.json")
  ], { encoding: "utf8" });
  if (child.status !== 0) fail(`old-reader child exited ${child.status}: ${child.stderr}`);
  const observed = JSON.parse(child.stdout.trim().split("\n").pop());

  const v040After = treeHashes(v040Dir);
  const v030After = treeHashes(v030Dir);

  // 4. Derive PASS from actual comparisons (F01 oracle).
  const observation = {
    readerVersion: observed.readerVersion,
    readerSchema: observed.readerSchema,
    releasedInstallBound: releasedBinding.bound,
    candidateBuildBound,
    archiveBound: archiveBinding.present ? archiveBinding.bound : true,
    v030Open: observed.v030Open,
    v030Close: observed.v030Close ?? null,
    v030StateMatch: observed.v030StateMatch === true,
    v030TipMatch: observed.v030TipMatch === true,
    v030BytesUnchanged: JSON.stringify(v030Before) === JSON.stringify(v030After),
    v040Open: observed.v040Open,
    v040BytesUnchanged: JSON.stringify(v040Before) === JSON.stringify(v040After)
  };
  const evaluation = evaluatePass(observation);

  // Sanitized evidence: no absolute local paths, only hashes and labels.
  const evidence = {
    control: "CE-C05 actual released v0.8.0 reader, separate spawned process, isolated scripts-disabled install",
    guarantee,
    bindings: {
      releasedInstall: { bound: releasedBinding.bound, comparisons: releasedBinding.comparisons },
      candidateBuild: { bound: candidateBuildBound, sha256: candidateDistSha256, pinnedExpectedSha256: expectedCandidateSha },
      archive: archiveBinding.present
        ? { present: true, bound: archiveBinding.bound, comparisons: archiveBinding.comparisons }
        : { present: false, note: "tarball not discoverable; install binding still enforced" }
    },
    observation: {
      readerVersion: observation.readerVersion,
      readerSchema: observation.readerSchema,
      v030Open: observation.v030Open,
      v030Close: observation.v030Close,
      v030StateMatch: observation.v030StateMatch,
      v030TipMatch: observation.v030TipMatch,
      v030BytesUnchanged: observation.v030BytesUnchanged,
      v040Open: observation.v040Open,
      v040BytesUnchanged: observation.v040BytesUnchanged
    },
    result: evaluation.pass ? "PASS" : "FAIL",
    problems: evaluation.problems
  };
  console.log(JSON.stringify(evidence, null, 2));
  if (!evaluation.pass) process.exit(1);
} finally {
  rmSync(work, { recursive: true, force: true });
}
