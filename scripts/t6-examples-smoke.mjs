// scripts/t6-examples-smoke.mjs — T6-R1 F03 typechecked + executable public
// examples smoke test.
//
// Extracts every ```ts fence from docs/v0.9/T6-EXAMPLES.md, then for each:
//   1. TYPECHECK + EMIT: compiles the fence with the repo's TypeScript
//      compiler in FULL strict mode (strict: true, noEmitOnError), resolving
//      the bare "ether-memories" specifier to the package's PUBLIC
//      declarations (dist/index.d.ts) — never private internal imports;
//   2. EXECUTE: rewrites only the bare specifier in the EMITTED javascript to
//      the package's public entry (dist/index.js) and runs it with node,
//      requiring exit 0.
// The fences are complete strict-TypeScript programs (top-level await), so
// this genuinely typechecks every API call against the public declarations
// and executes the same code.
//
// Usage: node scripts/t6-examples-smoke.mjs <package-root-dir> [docs-path]
//   <package-root-dir>  directory containing dist/index.js + dist/index.d.ts
//                       (the repo root after `npm run build`, or an installed
//                       package directory such as node_modules/ether-memories)
import { createHash } from "node:crypto";
import { mkdtempSync, readFileSync, realpathSync, rmSync, writeFileSync, existsSync, readdirSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { pathToFileURL } from "node:url";
import { spawnSync } from "node:child_process";

const sha256 = (bytes) => createHash("sha256").update(bytes).digest("hex");
const fail = (message) => { console.error(`t6-examples-smoke: ${message}`); process.exit(1); };

const repoRoot = resolve(import.meta.dirname, "..");
const pkgRoot = process.argv[2] ? resolve(process.argv[2]) : null;
if (!pkgRoot) fail("usage: node scripts/t6-examples-smoke.mjs <package-root-dir> [docs-path]");
const docsPath = process.argv[3] ? resolve(process.argv[3]) : join(repoRoot, "docs", "v0.9", "T6-EXAMPLES.md");
const distEntry = join(pkgRoot, "dist", "index.js");
const distTypes = join(pkgRoot, "dist", "index.d.ts");
if (!existsSync(distEntry)) fail(`package public entry missing: ${distEntry} (run npm run build first, or pass an installed package dir)`);
if (!existsSync(distTypes)) fail(`package public declarations missing: ${distTypes} (run npm run build first, or pass an installed package dir)`);
const tscPath = join(repoRoot, "node_modules", "typescript", "lib", "tsc.js");
if (!existsSync(tscPath)) fail("repo TypeScript compiler not found (npm ci first)");

const docsBytes = readFileSync(docsPath);
const docs = docsBytes.toString("utf8");
const fences = [...docs.matchAll(/```ts\r?\n([\s\S]*?)```/g)].map((m) => m[1]);
if (fences.length === 0) fail("no ```ts fences found in the examples document");

const work = mkdtempSync(join(realpathSync(tmpdir()), "ether-t6-examples-smoke-"));

const findEmitted = (dir, name) => {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) {
      const found = findEmitted(full, name);
      if (found) return found;
    } else if (entry.name === name) {
      return full;
    }
  }
  return null;
};

const results = [];
let allOk = true;
try {
  for (let i = 0; i < fences.length; i++) {
    const fence = fences[i];
    const tsFile = join(work, `Example${i}.ts`);
    const tsconfigPath = join(work, `tsconfig.${i}.json`);
    const outDir = join(work, `out${i}`);
    writeFileSync(tsFile, fence);

    // 1. Typecheck (full strict) and emit against the package's PUBLIC
    //    declarations. noEmitOnError: emit happens only when typecheck passes.
    const tsconfig = {
      compilerOptions: {
        strict: true, noEmitOnError: true, target: "es2022", module: "esnext",
        moduleResolution: "bundler", skipLibCheck: true, types: ["node"],
        typeRoots: [join(repoRoot, "node_modules", "@types")],
        outDir,
        baseUrl: work,
        paths: { "ether-memories": [distTypes] }
      },
      include: [`Example${i}.ts`]
    };
    writeFileSync(tsconfigPath, JSON.stringify(tsconfig, null, 2));
    const typecheck = spawnSync(process.execPath, [tscPath, "-p", tsconfigPath], { encoding: "utf8", timeout: 180000 });
    const typecheckOk = typecheck.status === 0;

    // 2. Execute the EMITTED javascript against the package's public entry
    //    (only the bare specifier is rewritten; the example code is untouched).
    let executeOk = false;
    let executeStdoutTail = "";
    let executeStderrHead = "";
    let executeExit = null;
    if (typecheckOk) {
      const emitted = findEmitted(outDir, `Example${i}.js`);
      if (!emitted) {
        fail(`fence ${i}: typecheck passed but no emitted javascript found`);
      }
      const entryUrl = pathToFileURL(distEntry).href;
      const emittedSource = readFileSync(emitted, "utf8");
      const runnable = emittedSource.split(`from "ether-memories"`).join(`from "${entryUrl}"`);
      if (runnable === emittedSource) fail(`fence ${i}: emitted javascript does not import the public package root`);
      const mjsFile = join(work, `Example${i}.mjs`);
      writeFileSync(mjsFile, runnable);
      const execute = spawnSync(process.execPath, [mjsFile], { encoding: "utf8", timeout: 180000, cwd: work });
      executeOk = execute.status === 0;
      executeExit = execute.status;
      executeStdoutTail = (execute.stdout || "").trim().split("\n").slice(-2).join(" | ").slice(0, 300);
      executeStderrHead = (execute.stderr || "").slice(0, 400);
    }

    const entry = {
      fence: i,
      typecheckExit: typecheck.status,
      executeExit,
      executeStdoutTail,
      ok: typecheckOk && executeOk
    };
    if (!typecheckOk) entry.typecheckOutputHead = ((typecheck.stdout || "") + (typecheck.stderr || "")).slice(0, 600);
    if (typecheckOk && !executeOk) entry.executeStderrHead = executeStderrHead;
    results.push(entry);
    if (!entry.ok) allOk = false;
  }
} finally {
  rmSync(work, { recursive: true, force: true });
}

const output = {
  result: allOk ? "PASS" : "FAIL",
  fencesChecked: fences.length,
  docsSha256: sha256(docsBytes),
  packagePublicEntrySha256: sha256(readFileSync(distEntry)),
  packagePublicDeclarationsSha256: sha256(readFileSync(distTypes)),
  verification: "each published ```ts fence typechecked with strict: true against the package public declarations (dist/index.d.ts), emitted, and the emitted javascript executed against the public entry (dist/index.js); no private internal imports",
  fences: results
};
console.log(JSON.stringify(output, null, 2));
if (!allOk) process.exit(1);
