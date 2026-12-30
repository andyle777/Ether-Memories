// scripts/diagnose-temp-path.mjs — bounded, observe-only temporary-path
// diagnostic for the T5 corrective iteration (R1). Records the raw vs canonical
// temporary-path basis on every CI runner so the first failing storage-admission
// predicate can be identified from actual logs instead of projection.
//
// Prints ONLY: Node/platform/arch, os.tmpdir(), RUNNER_TEMP (when set),
// process.cwd(), one fresh self-owned mkdtemp fixture with its realpath, and
// the lstat kind/symlink status of each ancestor of the raw temporary path.
// No environment dump, no customer stores, no unrelated paths. Always exits 0:
// this step is diagnostic and must never weaken a failure gate.
import { lstatSync, mkdtempSync, realpathSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, parse } from "node:path";

const rawTmp = tmpdir();
const report = {
  node: process.version,
  platform: process.platform,
  arch: process.arch,
  tmpdirRaw: rawTmp,
  runnerTemp: process.env.RUNNER_TEMP ?? null,
  cwd: process.cwd()
};

// One fresh self-owned fixture under the RAW temporary path, with its realpath.
let fixture = null;
try {
  fixture = mkdtempSync(join(rawTmp, "ether-t5-diagnose-"));
  report.fixtureLexical = fixture;
  report.fixtureRealpath = realpathSync(fixture);
} catch (error) {
  report.fixtureError = String(error && error.message ? error.message : error);
} finally {
  if (fixture) { try { rmSync(fixture, { recursive: true, force: true }); } catch { /* own fixture only */ } }
}

// Ancestor chain of the raw temporary path: lstat kind + symlink status.
const chain = [];
const root = parse(rawTmp).root;
let current = rawTmp;
while (true) {
  let entry;
  try {
    const stat = lstatSync(current);
    entry = { path: current, kind: stat.isSymbolicLink() ? "symlink" : stat.isDirectory() ? "directory" : stat.isFile() ? "file" : "other" };
  } catch (error) {
    entry = { path: current, kind: "unobservable", error: String(error && error.code ? error.code : error) };
  }
  chain.push(entry);
  if (current === root) break;
  const next = dirname(current);
  if (next === current) break;
  current = next;
}
report.rawTmpdirAncestors = chain;

console.log(JSON.stringify(report, null, 2));
