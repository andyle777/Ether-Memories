// tests/t6/historical-v080-consumer.test.ts — T6 P1 consumer acceptance for the
// exact v0.8.0 npm-produced historical fixture (tests/fixtures/t6-v080).
//
// CE-C03: independent whole-state/IDs/tip before/after open with no mutation
// while inspecting; historical exact retries (incl. the labeled lost-ACK
// simulation) return original committed effects after candidate rotation and
// reopen; changed intent appends nothing; a new valid legacy write succeeds;
// historical notes retain absence of v2 revision lineage.
// CE-C04/C07: the genuine v0.8-produced v0.3 snapshot migrates into a fresh
// absent v0.4 destination with source bytes preserved and snapshot-only
// history (no imported transactions/receipts); new changes form new history.
// CE-C08: checkpoint/WAL/receipt corruption rejected with authority unchanged.
// CE-C09: v1 MemoryContext consumer still works on the historical store with
// no v2-only fields leaked.
// CE-C05 (actual released v0.8 reader control) is produced by the opt-in
// scripts/t6-v080-old-reader-control.mjs because default tests must stay
// offline; its recorded evidence lives in docs/v0.9/T6-VERIFICATION-RESULTS.json.
// CE-C01/C02 remain the sealed-master tests in
// tests/historical-durable-compatibility.test.ts (unchanged).
//
// Masters are verified by hash and only disposable copies are opened. All
// temporary roots use the trusted canonical base (realpath of the OS temp
// base), per the T5 corrective canonical-namespace contract.
import * as fs from "node:fs/promises";
import { realpathSync } from "node:fs";
import { join } from "node:path";
import { tmpdir } from "node:os";
import { createHash } from "node:crypto";
import { afterEach, describe, expect, it } from "vitest";
import {
  openDurableEtherMemories, migrateStandaloneSnapshot, createMutationId,
  STORE_SCHEMA_VERSION_V04, MEMORY_CONTEXT_SCHEMA_VERSION,
  type DurableEtherMemories
} from "../../src/index.js";
import { value } from "../helpers/persistence.js";

const FIXTURE = join(import.meta.dirname, "..", "fixtures", "t6-v080");
const MANIFEST_SHA256 = "2d6f366e0860732a3b98c96831a9f3be2ed4852a6300e5878df993a4c9a2f3e3";
const ARCHIVE_SHA256 = "653d3a1fb347baa0b3c742c4f8aa0240fd8025c29cff32f11ba4f6b21907f214";
const NPM_INTEGRITY = "sha512-kLsCJOZ/fOT4lcXNTHN8Rn6aKp+YBBzSTgLrlexim7zOPTuHyocEqgsEYOX3A+9DCpMPDBcsoWXAVYcnXlRA2Q==";
const GUARANTEE: "strict" | "recoverable" = process.platform === "win32" ? "recoverable" : "strict";

const sha = (b: Uint8Array) => createHash("sha256").update(b).digest("hex");
const json = (v: unknown) => JSON.parse(JSON.stringify(v));
const canonicalBase = () => realpathSync(tmpdir());

const roots: string[] = [], runtimes: DurableEtherMemories[] = [];
const own = (r: Parameters<typeof value<DurableEtherMemories>>[0]) => { const runtime = value(r); runtimes.push(runtime); return runtime; };
afterEach(async () => {
  for (const runtime of runtimes.splice(0)) value(await runtime.close());
  for (const root of roots.splice(0)) await fs.rm(root, { recursive: true, force: true });
});

async function master() {
  const bytes = await fs.readFile(join(FIXTURE, "manifest.json"));
  expect(sha(bytes)).toBe(MANIFEST_SHA256);
  const manifest = JSON.parse(bytes.toString("utf8"));
  // Provenance pins: genuine npm-produced v0.8.0 artifact identity.
  expect(manifest.release.classification).toBe("NPM_PRODUCED_V080");
  expect(manifest.release.npmProduced).toBe(true);
  expect(manifest.release.version).toBe("0.8.0");
  expect(manifest.release.archiveSha256).toBe(ARCHIVE_SHA256);
  expect(manifest.release.npmIntegrity).toBe(NPM_INTEGRITY);
  expect(manifest.release.releaseReceipt.peeledCommit).toBe("1916df4dfd137c47ae5f31e46012eeef16b9311b");
  expect(manifest.producer.producerReopenVerified).toBe(true);
  for (const item of manifest.files) {
    const b = await fs.readFile(join(FIXTURE, "store", item.path));
    expect({ bytes: b.length, sha256: sha(b) }).toEqual({ bytes: item.bytes, sha256: item.sha256 });
  }
  const expectedBytes = await fs.readFile(join(FIXTURE, "expected-snapshot.json"));
  expect(sha(expectedBytes)).toBe(manifest.expectedSnapshotSha256);
  return { manifest, expected: JSON.parse(expectedBytes.toString("utf8")), expectedBytes };
}

async function disposable() {
  const m = await master();
  const root = await fs.mkdtemp(join(canonicalBase(), "ether-t6-v080-consumer-"));
  roots.push(root);
  const directory = join(root, "store");
  await fs.cp(join(FIXTURE, "store"), directory, { recursive: true, force: false, errorOnExist: true });
  // Git cannot retain empty directories. Only the disposable copy is completed.
  await fs.mkdir(join(directory, ".private"), { recursive: true });
  await fs.mkdir(join(directory, "wal"), { recursive: true });
  return { ...m, directory, config: { directory, userId: m.manifest.userId,
    durabilityGuarantee: GUARANTEE, openMode: "existing" as const } };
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

describe("T6 CE-C03: exact v0.8 npm-produced fixture consumer acceptance", () => {
  it("C03a: reopens original bytes, whole canonical state, IDs and tip with zero mutation while inspecting", async () => {
    const s = await disposable();
    const before = await authoritativeHashes(s.directory);
    const head = JSON.parse(await fs.readFile(join(s.directory, "HEAD"), "utf8"));
    const runtime = own(await openDurableEtherMemories(s.config));
    expect(json(value(runtime.exportData()))).toEqual(s.expected);
    expect(json(value(runtime.tip))).toEqual(s.manifest.tip);
    value(await runtime.close());
    expect(JSON.parse(await fs.readFile(join(s.directory, "HEAD"), "utf8")).storeId).toBe(head.storeId);
    expect(await authoritativeHashes(s.directory)).toEqual(before);
  }, 30000);

  it("C03b: historical exact retries return original committed effects without appending; changed intent is refused", async () => {
    const s = await disposable();
    const runtime = own(await openDurableEtherMemories(s.config));
    const before = await authoritativeHashes(s.directory);
    for (const op of s.manifest.operations) expect(json(value(await invoke(runtime, op)))).toEqual(op.result);
    // Retries are receipt-first: no new bytes, no tip movement, same state.
    expect(await authoritativeHashes(s.directory)).toEqual(before);
    expect(json(value(runtime.exportData()))).toEqual(s.expected);
    expect(json(value(runtime.tip))).toEqual(s.manifest.tip);
    const noteOp = s.manifest.operations.find((op: any) => op.mutationId === "t6-v080-note-a");
    const changed = await runtime.addMemory({ content: "Substituted historical intent" }, noteOp.mutationId);
    expect(changed.ok).toBe(false);
    expect(await authoritativeHashes(s.directory)).toEqual(before);
    expect(json(value(runtime.exportData()))).toEqual(s.expected);
  }, 30000);

  it("C03c: labeled lost-ACK simulation retry returns the exact original result after candidate rotation and reopen", async () => {
    const s = await disposable();
    const lostAck = s.manifest.operations.find((op: any) => op.lostAckSimulation === true);
    expect(lostAck).toBeDefined();
    expect(lostAck.mutationId).toBe("t6-v080-note-c");
    const runtime = own(await openDurableEtherMemories(s.config));
    // Candidate rotation retires the active WAL (the post-rotation note-c frame).
    const rotated = value(await runtime.rotate());
    expect(rotated.receiptCount).toBe(s.manifest.operations.length);
    const tipAfterRotation = json(value(runtime.tip));
    value(await runtime.close());
    // Reopen and retry the discarded-ACK operation: same mutation ID + same
    // intent must return the original committed effects, not a duplicate.
    const reopened = own(await openDurableEtherMemories(s.config));
    expect(json(value(await invoke(reopened, lostAck)))).toEqual(lostAck.result);
    expect(json(value(reopened.tip))).toEqual(tipAfterRotation); // retry moved nothing
    const after = json(value(reopened.exportData()));
    expect(after).toEqual(s.expected); // no duplicated note, no fabricated history
    expect(after.memoryNotes).toHaveLength(s.expected.memoryNotes.length);
  }, 30000);

  it("C03d: a new valid legacy write succeeds and historical notes retain absence of v2 revision lineage", async () => {
    const s = await disposable();
    const runtime = own(await openDurableEtherMemories(s.config));
    const created = value(await runtime.addMemory({ content: "T6 candidate legacy write on v0.3 store" }, createMutationId()));
    expect(created.id).toBeTruthy();
    const after = json(value(runtime.exportData()));
    expect(after.memoryNotes).toHaveLength(s.expected.memoryNotes.length + 1);
    // Historical notes keep their exact v0.3 shape: no fabricated v2 lineage.
    for (const historical of s.expected.memoryNotes) {
      const current = after.memoryNotes.find((n: any) => n.id === historical.id);
      expect(current).toBeDefined();
      expect(json(current)).toEqual(historical);
      expect("revisions" in (current as Record<string, unknown>)).toBe(false);
    }
    value(await runtime.close());
    const reopened = own(await openDurableEtherMemories(s.config));
    const persisted = json(value(reopened.exportData()));
    expect(persisted.memoryNotes.some((n: any) => n.id === created.id)).toBe(true);
    for (const historical of s.expected.memoryNotes) {
      const current = persisted.memoryNotes.find((n: any) => n.id === historical.id);
      expect(json(current)).toEqual(historical);
      expect("revisions" in (current as Record<string, unknown>)).toBe(false);
    }
  }, 30000);

  it.each(["checkpoint", "wal", "receipts"])("C08: rejects v0.8 %s corruption without rewriting historical authority", async (kind) => {
    const s = await disposable();
    const item = s.manifest.files.find((f: any) => f.path.startsWith(kind === "checkpoint" ? "checkpoints/" : kind + "/"));
    expect(item).toBeDefined();
    const path = join(s.directory, item.path);
    const bytes = await fs.readFile(path);
    bytes[Math.floor(bytes.length / 2)] ^= 1;
    await fs.writeFile(path, bytes);
    const before = await authoritativeHashes(s.directory);
    const opened = await openDurableEtherMemories(s.config);
    if (opened.ok) {
      const runtime = own(opened);
      // A receipt authority can be checked on first use; it must reject before
      // releasing a historical result or committing any new effect.
      expect(kind).toBe("receipts");
      expect((await invoke(runtime, s.manifest.operations[0])).ok).toBe(false);
      value(await runtime.close());
    } else expect(["PERSISTENCE_CORRUPTION", "RECOVERY_REQUIRED"]).toContain(opened.error.code);
    expect(await authoritativeHashes(s.directory)).toEqual(before);
  }, 30000);
});

describe("T6 CE-C04/C07: genuine v0.8-produced v0.3 snapshot migrates into a fresh v0.4 destination", () => {
  it("C04/C07: source bytes preserved, snapshot-only history, new changes form new real history", async () => {
    const s = await master();
    const root = await fs.mkdtemp(join(canonicalBase(), "ether-t6-v080-migrate-"));
    roots.push(root);
    // The genuine released-produced v0.3 snapshot serves as the migration source.
    const sourcePath = join(root, "source-v030.json");
    await fs.writeFile(sourcePath, s.expectedBytes);
    const sourceShaBefore = sha(await fs.readFile(sourcePath));
    const destination = join(root, "destination");
    const receipt = value(await migrateStandaloneSnapshot({
      userId: s.manifest.userId, sourcePath, directory: destination,
      durabilityGuarantee: GUARANTEE, schemaVersion: STORE_SCHEMA_VERSION_V04
    }));
    expect(receipt.history).toBe("snapshot-only");
    expect(receipt.targetSchemaVersion).toBe(STORE_SCHEMA_VERSION_V04);
    expect(receipt.sourceSha256).toBe(sourceShaBefore);
    // Source is read-only: identical bytes after migration.
    expect(sha(await fs.readFile(sourcePath))).toBe(sourceShaBefore);
    // Destination opens as a NEW store identity with no imported transactions.
    const runtime = own(await openDurableEtherMemories({
      userId: s.manifest.userId, directory: destination,
      durabilityGuarantee: GUARANTEE, openMode: "existing", schemaVersion: STORE_SCHEMA_VERSION_V04
    }));
    const migrated = json(value(runtime.exportData()));
    // Representable v0.3 state is preserved; the only additions are the
    // authorized v0.4 upgrade lineage markers (honest schema-upgrade origin,
    // EMPTY revisions — no inferred previous revisions or event dates).
    expect(migrated.schemaVersion).toBe(STORE_SCHEMA_VERSION_V04);
    expect(migrated.identity).toEqual(s.expected.identity);
    expect(migrated.diary).toEqual(s.expected.diary);
    expect(migrated.graph).toEqual(s.expected.graph);
    expect(migrated.memoryNotes).toHaveLength(s.expected.memoryNotes.length);
    for (const historical of s.expected.memoryNotes) {
      const current = migrated.memoryNotes.find((n: any) => n.id === historical.id);
      expect(current).toBeDefined();
      const { lineageOrigin, revisions, ...rest } = current as any;
      expect(rest).toEqual(historical);
      expect(lineageOrigin).toEqual({ kind: "v0.3-schema-upgrade" });
      expect(revisions).toEqual([]);
    }
    const initialTip = json(value(runtime.tip));
    // Snapshot-only baseline: no imported historical transactions or receipts.
    const receiptsDir = join(destination, "receipts");
    const receiptFiles = await fs.readdir(receiptsDir).catch(() => [] as string[]);
    expect(receiptFiles).toEqual([]);
    // A new explicit change forms new real history on the destination.
    const created = value(await runtime.addMemory({ content: "T6 post-migration new history" }, createMutationId()));
    const newTip = json(value(runtime.tip));
    expect(newTip.txId).not.toBe(initialTip.txId);
    expect(json(value(runtime.exportData())).memoryNotes.some((n: any) => n.id === created.id)).toBe(true);
    // Source snapshot still byte-identical after the destination wrote.
    expect(sha(await fs.readFile(sourcePath))).toBe(sourceShaBefore);
  }, 30000);
});

describe("T6 CE-C09: v1 MemoryContext consumer on the historical v0.8 store", () => {
  it("C09: v1 context works with no v2-only fields and no temporal/history leakage", async () => {
    const s = await disposable();
    const runtime = own(await openDurableEtherMemories(s.config));
    const context = json(value(runtime.buildMemoryContext({ purpose: "debug" })));
    expect(context.schemaVersion).toBe(MEMORY_CONTEXT_SCHEMA_VERSION);
    // v1 shape only: citations/truncation are legitimate v1 fields; the v2-only
    // trace projection and any revision/lineage/history data must not appear.
    expect("trace" in context).toBe(false);
    const serialized = JSON.stringify(context);
    expect(serialized).not.toContain("revisions");
    expect(serialized).not.toContain("lineageOrigin");
    expect(serialized).not.toContain("lostAck");
    // Recall still functions on the historical store.
    const found = value(runtime.queryMemories("T6 historical"));
    expect(found.length).toBeGreaterThan(0);
  }, 30000);
});
