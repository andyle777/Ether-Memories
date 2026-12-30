// scripts/t6-v080-old-reader-child.mjs — spawned child for the T6 CE-C05
// old-reader control. Imports ONLY the isolated released ether-memories@0.8.0
// package (never the candidate) and reports actual typed outcomes as JSON.
// Usage: node t6-v080-old-reader-child.mjs <install-dir> <v030-store-dir> <v040-store-dir> <expected-snapshot-path> <manifest-path>
import { readFileSync } from "node:fs";
import { join, resolve } from "node:path";
import { pathToFileURL } from "node:url";

const [installDir, v030Dir, v040Dir, expectedPath, manifestPath] = process.argv.slice(2).map((p) => resolve(p));
const released = await import(pathToFileURL(join(installDir, "node_modules", "ether-memories", "dist", "index.js")).href);
const guarantee = process.platform === "win32" ? "recoverable" : "strict";
const canon = (value) => Array.isArray(value) ? value.map(canon)
  : value && typeof value === "object" ? Object.fromEntries(Object.keys(value).sort().map((k) => [k, canon(value[k])])) : value;
const sameData = (a, b) => JSON.stringify(canon(a)) === JSON.stringify(canon(b));
const json = (v) => JSON.parse(JSON.stringify(v));

const out = { readerVersion: released.LIBRARY_VERSION, readerSchema: released.STORE_SCHEMA_VERSION };

// 1. Compatible v0.3 control (produced by this same released package).
const manifest = JSON.parse(readFileSync(manifestPath, "utf8"));
const expected = JSON.parse(readFileSync(expectedPath, "utf8"));
const control = await released.openDurableEtherMemories({
  userId: manifest.userId, directory: v030Dir, openMode: "existing", durabilityGuarantee: guarantee
});
out.v030Open = control.ok ? { ok: true } : { ok: false, code: control.error.code, message: control.error.message };
out.v030Close = null;
if (control.ok) {
  const state = json(control.value.exportData().ok ? control.value.exportData().value : null);
  const tip = control.value.tip.ok ? json(control.value.tip.value) : null;
  out.v030StateMatch = sameData(state, expected);
  out.v030TipMatch = sameData(tip, manifest.tip);
  const closed = await control.value.close();
  out.v030Close = closed.ok ? "ok" : closed.error.code;
} else {
  out.v030StateMatch = false;
  out.v030TipMatch = false;
}

// 2. Candidate v0.4 store: the released reader must reject it with a typed error.
const candidate = await released.openDurableEtherMemories({
  userId: manifest.userId, directory: v040Dir, durabilityGuarantee: guarantee
});
out.v040Open = candidate.ok
  ? { ok: true, note: "UNEXPECTED: released reader opened a v0.4 store" }
  : { ok: false, code: candidate.error.code, message: candidate.error.message };
if (candidate.ok) { const c = await candidate.value.close(); out.v040Close = c.ok ? "ok" : c.error.code; }

console.log(JSON.stringify(out));
