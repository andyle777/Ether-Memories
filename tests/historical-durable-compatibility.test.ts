import * as fs from "node:fs/promises";
import { join } from "node:path";
import { tmpdir } from "node:os";
import { createHash } from "node:crypto";
import { afterAll, afterEach, describe, expect, it } from "vitest";
import { EtherMemoriesCore, openDurableEtherMemories, type DurableEtherMemories } from "../src/index.js";
import { value } from "./helpers/persistence.js";

const releases = [
  { folder: "t4-v060", classification: "SOURCE_BUILT_V060", manifestSha256: "70cceae627ee75420c325818f8ba2ffa1fbfcdc150446379e5e5ac77601ba8bb" },
  { folder: "t4-v070", classification: "NPM_PRODUCED_V070", manifestSha256: "3c942dbee8216b61947e799b7917e1bd929115dea9135b3979837c4fe73858be" }
] as const;
const roots: string[] = [], runtimes: DurableEtherMemories[] = [];
const sha = (b: Uint8Array) => createHash("sha256").update(b).digest("hex");
const json = (v: unknown) => JSON.parse(JSON.stringify(v));
const own = (r: Parameters<typeof value<DurableEtherMemories>>[0]) => { const runtime = value(r); runtimes.push(runtime); return runtime; };
afterEach(async () => {
  for (const runtime of runtimes.splice(0)) value(await runtime.close());
  for (const root of roots.splice(0)) await fs.rm(root, { recursive: true, force: true });
});

async function master(release: typeof releases[number]) {
  const directory = join(import.meta.dirname, "fixtures", release.folder);
  const bytes = await fs.readFile(join(directory, "manifest.json"));
  expect(sha(bytes)).toBe(release.manifestSha256);
  const manifest = JSON.parse(bytes.toString("utf8"));
  expect(manifest.release.classification).toBe(release.classification);
  for (const item of manifest.files) {
    const b = await fs.readFile(join(directory, "store", item.path));
    expect({ bytes: b.length, sha256: sha(b) }).toEqual({ bytes: item.bytes, sha256: item.sha256 });
  }
  const expectedBytes = await fs.readFile(join(directory, "expected-snapshot.json"));
  expect(sha(expectedBytes)).toBe(manifest.expectedSnapshotSha256);
  return { directory, manifest, expected: JSON.parse(expectedBytes.toString("utf8")) };
}
async function disposable(release: typeof releases[number]) {
  const original = await master(release);
  const root = await fs.mkdtemp(join(tmpdir(), "ether-t4-history-")); roots.push(root);
  const directory = join(root, "store");
  await fs.cp(join(original.directory, "store"), directory, { recursive: true, force: false, errorOnExist: true });
  // Git cannot retain empty directories. Only the disposable copy is completed.
  await fs.mkdir(join(directory, ".private"), { recursive: true });
  await fs.mkdir(join(directory, "wal"), { recursive: true });
  return { ...original, directory, config: { directory, userId: original.manifest.userId,
    durabilityGuarantee: "recoverable" as const, openMode: "existing" as const } };
}
async function authoritativeHashes(directory: string) {
  const files: Record<string, string> = {};
  async function walk(relative: string) {
    let entries; try { entries = await fs.readdir(join(directory, relative), { withFileTypes: true }); }
    catch (error) { if ((error as NodeJS.ErrnoException).code === "ENOENT") return; throw error; }
    for (const e of entries) {
      const p = relative + "/" + e.name;
      if (e.isDirectory()) await walk(p); else files[p] = sha(await fs.readFile(join(directory, p)));
    }
  }
  files.HEAD = sha(await fs.readFile(join(directory, "HEAD")));
  for (const dir of ["checkpoints", "wal", "receipts", "objects"]) await walk(dir);
  return files;
}
const invoke = (runtime: DurableEtherMemories, op: any) => (runtime as any)[op.method](...op.args, op.mutationId);
afterAll(async () => { for (const release of releases) await master(release); });

describe.each(releases)("T4 historical durable compatibility $classification", release => {
  it("reopens original bytes, canonical state, provenance and store identity without format conversion", async () => {
    const s = await disposable(release);
    const before = await authoritativeHashes(s.directory);
    const head = JSON.parse(await fs.readFile(join(s.directory, "HEAD"), "utf8"));
    const runtime = own(await openDurableEtherMemories(s.config));
    expect(json(value(runtime.exportData()))).toEqual(s.expected);
    expect(value(runtime.tip)).toEqual(s.manifest.tip);
    value(await runtime.close());
    expect(JSON.parse(await fs.readFile(join(s.directory, "HEAD"), "utf8")).storeId).toBe(head.storeId);
    expect(await authoritativeHashes(s.directory)).toEqual(before);
  }, 30000);
});

describe.each(releases)("T4 retained-history operations $classification", release => {
  it("reconstructs retired and active mutation results, rejects changed intent and retains them through another rotation", async () => {
    const s = await disposable(release), runtime = own(await openDurableEtherMemories(s.config));
    const before = await authoritativeHashes(s.directory), tip = runtime.tip;
    for (const op of s.manifest.operations) expect(json(value(await invoke(runtime, op)))).toEqual(op.result);
    expect(runtime.exportData()).toMatchObject({ ok: true });
    expect(json(value(runtime.exportData()))).toEqual(s.expected); expect(runtime.tip).toEqual(tip);
    expect(await authoritativeHashes(s.directory)).toEqual(before);
    const note = s.manifest.operations.find((op: any) => op.method === "addMemory");
    expect((await runtime.addMemory({ content: "Substituted historical intent" }, note.mutationId)).ok).toBe(false);
    expect(await authoritativeHashes(s.directory)).toEqual(before);
    const storeId = JSON.parse(await fs.readFile(join(s.directory, "HEAD"), "utf8")).storeId;
    expect(value(await runtime.rotate()).receiptCount).toBe(5);
    value(await runtime.close());
    const reopened = own(await openDurableEtherMemories(s.config));
    expect(json(value(reopened.exportData()))).toEqual(s.expected);
    for (const op of s.manifest.operations) expect(json(value(await invoke(reopened, op)))).toEqual(op.result);
    expect(JSON.parse(await fs.readFile(join(s.directory, "HEAD"), "utf8")).storeId).toBe(storeId);
  }, 30000);

  it("keeps the legacy Core snapshot and retrieval behavior compatible", async () => {
    const s = await disposable(release), runtime = own(await openDurableEtherMemories(s.config));
    const core = new EtherMemoriesCore({ userId: s.manifest.userId }); value(core.importData(s.expected));
    expect(json(core.exportData())).toEqual(s.expected);
    expect(json(value(runtime.queryMemories("Historical")))).toEqual(json(value(core.queryMemories("Historical"))));
  }, 30000);

  it.each(["checkpoint", "wal", "receipts"])("rejects %s corruption without rewriting historical authority", async kind => {
    const s = await disposable(release);
    const item = s.manifest.files.find((f: any) => f.path.startsWith(kind === "checkpoint" ? "checkpoints/" : kind + "/"));
    expect(item).toBeDefined(); const path = join(s.directory, item.path), bytes = await fs.readFile(path);
    bytes[Math.floor(bytes.length / 2)] ^= 1; await fs.writeFile(path, bytes);
    const before = await authoritativeHashes(s.directory);
    const opened = await openDurableEtherMemories(s.config);
    if (opened.ok) {
      const runtime = own(opened);
      // A receipt authority can be checked on first use. It must reject before
      // releasing a historical result or committing any new effect.
      expect(kind).toBe("receipts");
      expect((await invoke(runtime, s.manifest.operations[0])).ok).toBe(false);
      value(await runtime.close());
    } else expect(["PERSISTENCE_CORRUPTION", "RECOVERY_REQUIRED"]).toContain(opened.error.code);
    expect(await authoritativeHashes(s.directory)).toEqual(before);
  }, 30000);
});
