// scripts/canonicalize-test-tmpdir.mjs — T5 corrective iteration (R1) fixture
// portability repair. Establishes a canonical, caller-controlled test namespace
// BEFORE any durable fixture is created, without touching production path
// admission (FsDurableStore.pathChain and nodeDirectoryIO.kind stay
// fail-closed) and without canonicalizing any caller-supplied store path.
//
// Procedure (trusted bases only): take the runner-owned temporary base
// (RUNNER_TEMP, else the OS temporary directory), resolve THAT base with
// realpath, create ONE fresh child via mkdtemp, verify the child lies within
// the canonical base by separator-bounded containment, then pass the child's
// canonical path as TMPDIR to subsequent Node test/package processes
// (GITHUB_ENV on CI; a printed export instruction locally).
//
// Any failure exits non-zero with an explicit reason: running the suite on an
// unverified alias basis must fail visibly, never silently. No system temp
// links or global host environment are altered; the created child is left for
// the runner/OS normal cleanup (no broad recursive deletes).
import { appendFileSync, mkdtempSync, realpathSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, relative, sep, isAbsolute } from "node:path";

function fail(message) {
  console.error(`canonicalize-test-tmpdir: ${message}`);
  process.exit(1);
}

const base = process.env.RUNNER_TEMP || tmpdir();
let canonicalBase;
try {
  canonicalBase = realpathSync(base);
} catch (error) {
  fail(`trusted temporary base is not resolvable: ${base} (${error && error.code ? error.code : error})`);
}

let child;
try {
  child = mkdtempSync(join(canonicalBase, "ether-t5-tmp-"));
} catch (error) {
  fail(`cannot create the fresh canonical child under ${canonicalBase}: ${error && error.message ? error.message : error}`);
}

// Separator-bounded containment: the child must be an actual descendant of the
// canonical base (rejects sibling-prefix lookalikes and foreign paths).
const rel = relative(canonicalBase, child);
const contained = rel !== "" && rel !== ".." && !rel.startsWith(`..${sep}`) && !isAbsolute(rel);
if (!contained) fail(`fresh child ${child} is not contained in canonical base ${canonicalBase}`);
if (child.includes("\n") || child.includes("\r")) fail("canonical child path contains a newline");

const output = { canonicalBase, tmpdir: child, platform: process.platform, node: process.version };
if (process.env.GITHUB_ENV) {
  appendFileSync(process.env.GITHUB_ENV, `TMPDIR=${child}\n`, "utf8");
  console.log(JSON.stringify({ ...output, mode: "github-env" }));
} else {
  console.log(JSON.stringify({ ...output, mode: "local-instruction", instruction: `export TMPDIR="${child}"` }));
}
