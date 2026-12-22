import * as fs from "node:fs/promises";
import { basename, join } from "node:path";
import { tmpdir } from "node:os";
import { createHash } from "node:crypto";
import { afterEach, describe, expect, it } from "vitest";
import * as api from "../src/index.js";
import { value } from "./helpers/persistence.js";
import { migrateStandaloneSnapshotInternal } from "../src/core/snapshotMigration.js";
import { nodeDirectoryIO, windowsRecoverableDirectoryIO, type DirectoryIO } from "../src/persistence/directoryIO.js";

const roots: string[] = [];
const runtimes: api.DurableEtherMemories[] = [];
afterEach(async () => {
  for (const runtime of runtimes.splice(0)) value(await runtime.close());
  for (const root of roots.splice(0)) await fs.rm(root, { recursive: true, force: true });
});

describe("T4 migration initialization faults and custody", { timeout: 30000 }, () => {
  const base = process.platform === "win32" ? windowsRecoverableDirectoryIO : nodeDirectoryIO;
  const faults = ["checkpoint-write", "candidate-write", "before-head", "after-head", "final-barrier"] as const;
  it.each(faults)("retains truthful destination state and source bytes after %s failure", async phase => {
    const s = await setup(); let activated = false, released = false, fired = false;
    const fail = () => { fired = true; throw Error("Injected initialization acknowledgment failure"); };
    const io: DirectoryIO = { ...base,
      writeExclusive: async (path, bytes) => {
        await base.writeExclusive(path, bytes);
        if ((phase === "checkpoint-write" && basename(path).startsWith("checkpoint-"))
          || (phase === "candidate-write" && basename(path) === "HEAD.candidate")) fail();
      },
      activateFile: async (from, to) => {
        if (phase === "before-head") fail();
        const receipt = await base.activateFile(from, to); activated = true;
        if (phase === "after-head") fail();
        return receipt;
      },
      removeOwnedFile: async path => { await base.removeOwnedFile(path); if (basename(path) === "writer.lock") released = true; },
      syncDirectory: async path => { await base.syncDirectory(path); if (phase === "final-barrier" && activated && released) fail(); }
    };
    const result = await migrateStandaloneSnapshotInternal(s, { io });
    expect(fired).toBe(true);
    expect(result).toMatchObject({ ok: false, error: { code: "RECOVERY_REQUIRED", details: { durability: "unconfirmed" } } });
    expect((await fs.readFile(s.sourcePath)).equals(s.bytes)).toBe(true);
    const before = await directoryHashes(s.directory);
    expect((await migrate(s))?.ok).toBe(false);
    expect(await directoryHashes(s.directory)).toEqual(before);
    const opened = await api.openDurableEtherMemories({ ...s, openMode: "existing" });
    if (phase === "after-head" || phase === "final-barrier") {
      const runtime = own(opened); expect(json(value(runtime.exportData()))).toEqual(richSnapshot());
      expect(value(runtime.tip).digest).toBe("0".repeat(64));
      await expect(fs.lstat(join(s.directory, "receipts"))).rejects.toMatchObject({ code: "ENOENT" });
    } else expect(opened).toMatchObject({ ok: false, error: { code: "RECOVERY_REQUIRED" } });
  });

  it("preserves a competing destination created between inspection and exclusive mkdir", async () => {
    const s = await setup(); let raced = false;
    const io: DirectoryIO = { ...base, mkdirExclusive: async path => {
      if (path === s.directory && !raced) { raced = true; await fs.mkdir(path); await fs.writeFile(join(path, "competitor"), "untouched"); }
      await base.mkdirExclusive(path);
    } };
    expect(await migrateStandaloneSnapshotInternal(s, { io })).toMatchObject({ ok: false, error: { code: "WRITER_BUSY" } });
    expect(await fs.readdir(s.directory)).toEqual(["competitor"]);
    expect(await fs.readFile(join(s.directory, "competitor"), "utf8")).toBe("untouched");
    expect((await fs.readFile(s.sourcePath)).equals(s.bytes)).toBe(true);
  });

  it("does not steal original writer authority while initialization I/O is pending", async () => {
    const s = await setup(); let reached!: () => void, release!: () => void;
    const ready = new Promise<void>(resolve => { reached = resolve; });
    const held = new Promise<void>(resolve => { release = resolve; });
    const io: DirectoryIO = { ...base, writeExclusive: async (path, bytes) => {
      await base.writeExclusive(path, bytes);
      if (basename(path) === "writer.lock") { reached(); await held; }
    } };
    const first = migrateStandaloneSnapshotInternal(s, { io });
    let second: Awaited<ReturnType<typeof migrate>>;
    try {
      await ready; const lock = await fs.readFile(join(s.directory, "writer.lock"));
      second = await migrate(s);
      expect(second).toMatchObject({ ok: false, error: { code: "WRITER_BUSY" } });
      expect(await fs.readFile(join(s.directory, "writer.lock"))).toEqual(lock);
    } finally { release(); }
    expect((await first).ok).toBe(true);
    expect((await fs.readFile(s.sourcePath)).equals(s.bytes)).toBe(true);
  });

  it("captures original source, destination and user before asynchronous I/O", async () => {
    const s = await setup(); const options = { ...s }; let changed = false;
    const io: DirectoryIO = { ...base, kind: async path => {
      if (!changed) { changed = true; options.directory = join(s.root, "substituted"); options.sourcePath = join(s.root, "missing"); options.userId = "foreign"; }
      return base.kind(path);
    } };
    const result = value(await migrateStandaloneSnapshotInternal(options, { io }));
    expect(result.directory).toBe(s.directory);
    expect(result.sourceSha256).toBe(digest(s.bytes));
    await expect(fs.lstat(options.directory)).rejects.toMatchObject({ code: "ENOENT" });
  });

  it.each(["hardlink", "junction"])("rejects %s source custody before creating destination artifacts", async kind => {
    const s = await setup(); let sourcePath = s.sourcePath;
    if (kind === "hardlink") await fs.link(s.sourcePath, join(s.root, "second-name"));
    else { const alias = join(s.root, "alias"); await fs.symlink(s.root, alias, "junction"); sourcePath = join(alias, "standalone.json"); }
    expect((await migrate({ ...s, sourcePath }))?.ok).toBe(false); await untouched(s);
  });

  it("rejects missing sources and invalid capability configuration without initializing", async () => {
    const s = await setup();
    expect((await migrate({ ...s, durabilityGuarantee: "weaker" }))?.ok).toBe(false); await untouched(s);
    await fs.unlink(s.sourcePath);
    expect((await migrate(s))?.ok).toBe(false);
    await expect(fs.lstat(s.directory)).rejects.toMatchObject({ code: "ENOENT" });
  });
});

async function directoryHashes(directory: string): Promise<Record<string, string>> {
  const entries: Record<string, string> = {};
  async function visit(path: string, relative: string) {
    for (const e of await fs.readdir(path, { withFileTypes: true })) {
      const name = relative ? relative + "/" + e.name : e.name;
      if (e.isDirectory()) await visit(join(path, e.name), name);
      else entries[name] = digest(await fs.readFile(join(path, e.name)));
    }
  }
  await visit(directory, ""); return entries;
}
const own = (r: api.Result<api.DurableEtherMemories>) => { const runtime = value(r); runtimes.push(runtime); return runtime; };
const json = (v: unknown) => JSON.parse(JSON.stringify(v));
const digest = (b: Uint8Array) => createHash("sha256").update(b).digest("hex");

// Expectations are independent literal schema data, including all optional fields.
export const richSnapshot = () => ({
  schemaVersion: "ether.memory_store.v0.3",
  identity: { userId: "t4-user", displayName: "", createdAt: "2020-01-01T00:00:00.000Z",
    lastActive: "2020-02-01T00:00:00.000Z", preferences: { nested: { theme: "dark", enabled: false }, tags: [null, 0, "測試"] } },
  memoryNotes: [{ id: "note-a", content: "  Exact Café source text.  ", summary: "summary", category: "project",
    tags: ["a", "a", "測試"], source: "imported", provenance: { kind: "imported", parentNoteId: "parent-note",
      parentDiaryId: "diary-a", parentEdgeId: "edge-a", importBatchId: "batch-a", detail: "original detail", lastEditKind: "import" },
    importance: 0, confidence: 1, pinned: true, status: "archived", expiresAt: "2030-01-01T00:00:00.000Z",
    createdAt: "2020-01-02T00:00:00.000Z", updatedAt: "2020-01-03T00:00:00.000Z",
    metadata: { nested: { nil: null, enabled: false, count: 0 }, list: [1, "two", true] } }],
  diary: [{ id: "diary-a", content: "  Exact diary text.  ", tags: ["journal"], metadata: { arbitrary: [false, null] },
    createdAt: "2020-01-04T00:00:00.000Z", updatedAt: "2020-01-05T00:00:00.000Z" }],
  graph: { nodes: [{ id: "node-a", type: "memory", label: "", data: { memoryId: "note-a", nested: { keep: true } } },
    { id: "node-b", type: "topic", label: "Café", data: { values: [0, null] } }],
  edges: [{ id: "edge-a", source: "node-a", target: "node-b", relationship: "supports", data: { rawRelation: "source-owned", weight: 0 } }] }
});

async function setup(bytes: Uint8Array = Buffer.from(JSON.stringify(richSnapshot(), null, 2))) {
  const root = await fs.mkdtemp(join(tmpdir(), "ether-t4-migration-")); roots.push(root);
  const sourcePath = join(root, "standalone.json"), directory = join(root, "durable");
  await fs.writeFile(sourcePath, bytes);
  return { root, sourcePath, directory, bytes, userId: "t4-user", durabilityGuarantee: "recoverable" as const };
}
// Optional invocation makes the missing public behavior fail an assertion in RED,
// rather than fail test collection before any behavioral expectation executes.
const migrate = (options: unknown) => (api as unknown as {
  migrateStandaloneSnapshot?: (options: unknown) => Promise<api.Result<any>>;
}).migrateStandaloneSnapshot?.(options);
async function untouched(s: Awaited<ReturnType<typeof setup>>) {
  expect((await fs.readFile(s.sourcePath)).equals(s.bytes)).toBe(true);
  await expect(fs.lstat(s.directory)).rejects.toMatchObject({ code: "ENOENT" });
}

describe("T4 standalone snapshot migration", { timeout: 30000 }, () => {
  it("preserves every canonical field and source byte in an honest new durable lineage", async () => {
    const s = await setup();
    const result = await migrate(s);
    expect(result?.ok, JSON.stringify(result)).toBe(true);
    if (!result?.ok) throw Error("Migration failed");
    expect(result.value).toMatchObject({ sourceSha256: digest(s.bytes), sourceBytes: s.bytes.length,
      sourceSchema: "ether.memory_store.v0.3", history: "snapshot-only", directory: s.directory });
    if (process.platform === "win32") {
      expect(result.value).toMatchObject({ acknowledgment: "process-recoverable" });
      expect(result.value).not.toHaveProperty("durability");
    } else expect(result.value).toMatchObject({ durability: "confirmed" });
    const head = JSON.parse(await fs.readFile(join(s.directory, "HEAD"), "utf8"));
    expect(result.value).toMatchObject({ storeId: head.storeId, epochId: head.epochId, checkpointDigest: head.checkpoint.digest });
    expect(head.checkpoint.tip.digest).toBe("0".repeat(64));
    expect(await fs.readdir(join(s.directory, "wal"))).toEqual([]);
    await expect(fs.lstat(join(s.directory, "receipts"))).rejects.toMatchObject({ code: "ENOENT" });
    const opened = own(await api.openDurableEtherMemories({ ...s, openMode: "existing" }));
    expect(json(value(opened.exportData()))).toEqual(richSnapshot());
    const note = value(await opened.addMemory({ content: "A genuinely new mutation" }, "t4-new-mutation"));
    value(await opened.rotate());
    expect(value(await opened.addMemory({ content: "A genuinely new mutation" }, "t4-new-mutation"))).toEqual(note);
    value(await opened.close());
    const reopened = own(await api.openDurableEtherMemories({ ...s, openMode: "existing" }));
    expect(value(await reopened.addMemory({ content: "A genuinely new mutation" }, "t4-new-mutation"))).toEqual(note);
    expect(await fs.readFile(s.sourcePath)).toEqual(s.bytes);
  });

  it("requires an absent destination and never overwrites the source or an existing empty directory", async () => {
    const s = await setup(); await fs.mkdir(s.directory);
    expect((await migrate(s))?.ok).toBe(false);
    expect(await fs.readdir(s.directory)).toEqual([]);
    expect((await migrate({ ...s, directory: s.sourcePath }))?.ok).toBe(false);
    expect(await fs.readFile(s.sourcePath)).toEqual(s.bytes);
  });

  it("rejects an already active destination without modifying its authority or state", async () => {
    const s = await setup(); const runtime = own(await api.openDurableEtherMemories(s));
    value(await runtime.addMemory({ content: "Existing destination" }, "existing")); value(await runtime.close());
    const head = await fs.readFile(join(s.directory, "HEAD"));
    expect((await migrate(s))?.ok).toBe(false);
    expect(await fs.readFile(join(s.directory, "HEAD"))).toEqual(head);
    const reopened = own(await api.openDurableEtherMemories({ ...s, openMode: "existing" }));
    expect(value(reopened.exportData()).memoryNotes.map(n => n.content)).toEqual(["Existing destination"]);
    expect(await fs.readFile(s.sourcePath)).toEqual(s.bytes);
  });

  it("allows exactly one concurrent initializer and gives separate destinations separate identities", async () => {
    const s = await setup(); const results = await Promise.all([migrate(s), migrate(s)]);
    expect(results.filter(r => r?.ok)).toHaveLength(1);
    expect(results.filter(r => r?.ok === false)).toHaveLength(1);
    const second = await migrate({ ...s, directory: join(s.root, "second") }); expect(second?.ok).toBe(true);
    if (second?.ok) {
      const first = results.find(r => r?.ok)! as { ok: true; value: any };
      expect(second.value.storeId).not.toBe(first.value.storeId);
      expect(second.value.epochId).not.toBe(first.value.epochId);
    }
    expect(await fs.readFile(s.sourcePath)).toEqual(s.bytes);
  });

  it("preserves strict defaults and never silently selects the recoverable backend", async () => {
    const s = await setup(); const { durabilityGuarantee: _, ...strict } = s;
    const result = await migrate(strict);
    if (process.platform === "win32") { expect(result).toMatchObject({ ok: false, error: { code: "DURABILITY_UNAVAILABLE" } }); await untouched(s); }
    else { expect(result?.ok).toBe(true); if (result?.ok) expect(result.value).toMatchObject({ durability: "confirmed" }); }
  });

  const malformed: Array<[string, (raw: any) => void]> = [
    ["unsupported schema", r => { r.schemaVersion = "ether.memory_store.v0.4"; }],
    ["wrong user", r => { r.identity.userId = "foreign"; }],
    ["unknown root field", r => { r.history = ["must not be discarded"]; }],
    ["unknown identity field", r => { r.identity.other = "preserve or reject"; }],
    ["unknown note field", r => { r.memoryNotes[0].future = "preserve or reject"; }],
    ["unknown diary field", r => { r.diary[0].future = true; }],
    ["unknown graph field", r => { r.graph.future = true; }],
    ["unknown node field", r => { r.graph.nodes[0].future = true; }],
    ["unknown edge field", r => { r.graph.edges[0].future = true; }],
    ["unknown provenance field", r => { r.memoryNotes[0].provenance.future = true; }],
    ["invalid pinned type", r => { r.memoryNotes[0].pinned = "false"; }],
    ["null expiry", r => { r.memoryNotes[0].expiresAt = null; }],
    ["invalid summary type", r => { r.memoryNotes[0].summary = 17; }],
    ["invalid provenance kind", r => { r.memoryNotes[0].provenance.kind = "future"; }],
    ["invalid label type", r => { r.graph.nodes[0].label = 17; }],
    ["unrepresentable relationship", r => { r.graph.edges[0].relationship = "custom relation"; }],
    ["duplicate note identity", r => { r.memoryNotes.push({ ...r.memoryNotes[0] }); }],
    ["missing graph endpoint", r => { r.graph.edges[0].target = "absent"; }],
    ["invalid timestamp", r => { r.identity.createdAt = "not-a-date"; }]
  ];
  it.each(malformed)("rejects %s without silently losing data or creating destination state", async (_, change) => {
    const raw = richSnapshot(); change(raw); const s = await setup(Buffer.from(JSON.stringify(raw)));
    expect((await migrate(s))?.ok).toBe(false); await untouched(s);
  });

  it.each([["malformed JSON", Buffer.from("{malformed")], ["non-UTF8", Buffer.from([0xff, 0xfe])],
    ["oversized", Buffer.alloc(8 * 1024 * 1024 + 1, 32)],
    ["duplicate escaped field", Buffer.from(JSON.stringify(richSnapshot()).replace('"content":', '"content":"discarded","con\\u0074ent":'))]] as const)(
    "rejects %s source bytes", async (_, bytes) => {
      const s = await setup(bytes); expect((await migrate(s))?.ok).toBe(false); await untouched(s);
    });
});
