// scripts/t6-v080-old-reader-control.mjs — T6 CE-C05 opt-in old-reader control.
// Runs the ACTUAL released ether-memories@0.8.0 reader in a separate spawned
// process (isolated install prepared out-of-band, scripts disabled) against:
//   1. a disposable copy of the sealed v0.8-produced v0.3 store (must open,
//      state and tip must match the sealed expectations), and
//   2. a fresh candidate-produced v0.4 store (must be rejected with a typed
//      error and leave every byte unchanged).
// Default CI tests stay offline; this script is executed on demand and its
// evidence is recorded in docs/v0.9/T6-VERIFICATION-RESULTS.json.
//
// Usage: node scripts/t6-v080-old-reader-control.mjs <isolated-v080-install-dir> [candidate-dist-dir]
import { createHash } from "node:crypto";
import { cpSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { pathToFileURL } from "node:url";
import { spawnSync } from "node:child_process";

const sha256 = (bytes) => createHash("sha256").update(bytes).digest("hex");
const fail = (message) => { console.error(`t6-old-reader-control: ${message}`); process.exit(1); };

const installDir = process.argv[2] ? resolve(process.argv[2]) : null;
if (!installDir) fail("usage: node scripts/t6-v080-old-reader-control.mjs <isolated-v080-install-dir> [candidate-dist-dir]");
const candidateDist = process.argv[3] ? resolve(process.argv[3]) : resolve(import.meta.dirname, "..", "dist");
const repoRoot = resolve(import.meta.dirname, "..");
const fixtureDir = join(repoRoot, "tests", "fixtures", "t6-v080");
const guarantee = process.platform === "win32" ? "recoverable" : "strict";

// Candidate creates a fresh v0.4 store (explicit schema) for the rejection control.
const candidate = await import(pathToFileURL(join(candidateDist, "index.js")).href);
if (candidate.LIBRARY_VERSION !== "0.8.0") fail(`candidate dist LIBRARY_VERSION ${candidate.LIBRARY_VERSION}`);
const value = (r, what) => { if (!r || r.ok !== true) fail(`${what}: ${r && r.error ? r.error.code : "no result"}`); return r.value; };

const work = mkdtempSync(join(realpathSync(tmpdir()), "ether-t6-old-reader-"));
try {
  // Disposable copy of the sealed v0.3 store (old reader's compatible control).
  const v030Dir = join(work, "v030-control");
  cpSync(join(fixtureDir, "store"), v030Dir, { recursive: true });
  mkdirSync(join(v030Dir, ".private"), { recursive: true });
  mkdirSync(join(v030Dir, "wal"), { recursive: true });

  // Fresh candidate v0.4 store.
  const v040Dir = join(work, "v040-candidate");
  const manifest = JSON.parse(readFileSync(join(fixtureDir, "manifest.json"), "utf8"));
  const created = value(await candidate.openDurableEtherMemories({
    userId: manifest.userId, directory: v040Dir, schemaVersion: candidate.STORE_SCHEMA_VERSION_V04,
    durabilityGuarantee: guarantee, openMode: "create"
  }), "candidate v0.4 create");
  value(await created.addMemory({ content: "candidate v0.4 store for old-reader rejection control" }, candidate.createMutationId()), "candidate v0.4 write");
  value(await created.close(), "candidate v0.4 close");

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
  const v040Before = treeHashes(v040Dir);
  const v030Before = treeHashes(v030Dir);

  // Spawn the released reader in a separate process.
  const child = spawnSync(process.execPath, [
    join(repoRoot, "scripts", "t6-v080-old-reader-child.mjs"),
    installDir, v030Dir, v040Dir,
    join(fixtureDir, "expected-snapshot.json"), join(fixtureDir, "manifest.json")
  ], { encoding: "utf8" });
  if (child.status !== 0) fail(`old-reader child exited ${child.status}: ${child.stderr}`);
  const observed = JSON.parse(child.stdout.trim().split("\n").pop());

  const v040After = treeHashes(v040Dir);
  const v030After = treeHashes(v030Dir);
  const evidence = {
    control: "CE-C05 actual released v0.8.0 reader, separate spawned process, isolated install",
    readerVersion: observed.readerVersion,
    readerSchema: observed.readerSchema,
    installDir,
    candidateDist,
    guarantee,
    v030Control: {
      open: observed.v030Open,
      stateMatch: observed.v030StateMatch,
      tipMatch: observed.v030TipMatch,
      close: observed.v030Close,
      bytesUnchanged: JSON.stringify(v030Before) === JSON.stringify(v030After)
    },
    v040Rejection: {
      open: observed.v040Open,
      bytesUnchanged: JSON.stringify(v040Before) === JSON.stringify(v040After)
    }
  };

  const problems = [];
  if (observed.readerVersion !== "0.8.0") problems.push("reader version mismatch");
  if (!observed.v030Open?.ok) problems.push("released reader failed to open its own v0.3 control");
  if (observed.v030StateMatch !== true) problems.push("v0.3 control state mismatch");
  if (observed.v030TipMatch !== true) problems.push("v0.3 control tip mismatch");
  if (observed.v040Open?.ok !== false) problems.push("released reader did NOT reject the candidate v0.4 store");
  if (typeof observed.v040Open?.code !== "string" || !observed.v040Open.code) problems.push("v0.4 rejection was not a typed error");
  if (evidence.v040Rejection.bytesUnchanged !== true) problems.push("v0.4 store bytes changed during rejected open");

  evidence.result = problems.length === 0 ? "PASS" : "FAIL";
  evidence.problems = problems;
  console.log(JSON.stringify(evidence, null, 2));
  if (problems.length) process.exit(1);
} finally {
  rmSync(work, { recursive: true, force: true });
}
