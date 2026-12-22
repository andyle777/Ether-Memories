import { afterEach, describe, expect, it } from "vitest";
import * as fs from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import * as api from "../src/index.js";

const roots: string[] = [];
const runtimes: Array<Pick<api.DurableEtherMemories, "close">> = [];
const value = <T>(r: api.Result<T>): T => {
  if (!r.ok) throw Error(JSON.stringify(r.error));
  return r.value;
};
const plain = (v: unknown) => JSON.parse(JSON.stringify(v));
const own = (r: api.Result<api.DurableEtherMemories>) => {
  const runtime = value(r); runtimes.push(runtime); return runtime;
};
const closeAttempted = new WeakSet<Pick<api.DurableEtherMemories, "close">>();
async function closeOwned(runtime: api.DurableEtherMemories) {
  if (closeAttempted.has(runtime)) throw Error("Prior close unconfirmed; no blind retry");
  closeAttempted.add(runtime);
  value(await runtime.close());
  const index = runtimes.indexOf(runtime);
  if (index >= 0) runtimes.splice(index, 1);
}
async function cleanupFixtures() {
  // Detach both registries first: a later test must never delete an uncertain fixture.
  const batch = runtimes.splice(0), paths = roots.splice(0), failures: unknown[] = [];
  const retained: typeof batch = [];
  for (const runtime of batch) {
    try {
      if (closeAttempted.has(runtime)) throw Error("Prior close unconfirmed; no blind retry");
      closeAttempted.add(runtime); value(await runtime.close());
    } catch (error) { failures.push(error); retained.push(runtime); }
  }
  if (failures.length) throw new AggregateError(failures, "Fixture ownership retained after unconfirmed close", {
    cause: { retainedRoots: paths, retainedRuntimes: retained }
  });
  for (const root of paths) await fs.rm(root, { recursive: true, force: true });
}
afterEach(cleanupFixtures);

async function migrated(version: "060" | "070" = "070") {
  const master = new URL(`./fixtures/t4-v${version}/expected-snapshot.json`, import.meta.url);
  const bytes = await fs.readFile(master);
  const expected = JSON.parse(bytes.toString("utf8"));
  const root = await fs.mkdtemp(join(tmpdir(), "ether-t5-integration-")); roots.push(root);
  const sourcePath = join(root, "snapshot.json"), directory = join(root, "store");
  await fs.writeFile(sourcePath, bytes);
  const options = { sourcePath, directory, userId: expected.identity.userId, durabilityGuarantee: "recoverable" as const };
  value(await api.migrateStandaloneSnapshot(options));
  const runtime = own(await api.openDurableEtherMemories({ ...options, openMode: "existing" }));
  return { runtime, expected, bytes, sourcePath, options };
}

describe("T5 retained-scope public integration", { timeout: 30000 }, () => {
  it("retains a fixture after injected uncertain closure without later cleanup deleting or retrying it", async () => {
    const root = await fs.mkdtemp(join(tmpdir(), "ether-t5-cleanup-control-")); roots.push(root);
    const marker = join(root, "retained.txt"); await fs.writeFile(marker, "retained");
    let closeCalls = 0;
    // Injected bookkeeping failure only: this double owns no native resource.
    runtimes.push({ close: async () => { closeCalls++; return api.err("STORAGE_ERROR", "INJECTED_UNCERTAIN_CLOSE"); } });
    await expect(cleanupFixtures()).rejects.toThrow();
    await cleanupFixtures();
    expect(closeCalls).toBe(1);
    expect(await fs.readFile(marker, "utf8")).toBe("retained");
    // The test alone knows the injected owner had no native resource.
    await fs.rm(root, { recursive: true, force: true });
  });
  // Break caught: migration loses canonical fields or denied routing inspects a host.
  for (const version of ["060", "070"] as const) it(`composes v${version} migration with T1/T2 disclosure denial and deterministic local results`, async () => {
    const s = await migrated(version);
    expect(plain(value(s.runtime.exportData()))).toEqual(s.expected);
    const content = value(s.runtime.exportData()).memoryNotes[0]!.content;
    let hostAccess = 0;
    const host = new Proxy({}, { getOwnPropertyDescriptor() { hostAccess++; throw Error("PRIVATE_PROVIDER_DETAILS"); } });
    expect(value(await api.summarizeWithHost({ text: content, maxChars: 10, allowHostDisclosure: false }, host)))
      .toEqual({ source: "local", text: "Historical" });
    for (let i = 0; i < 2; i++) {
      expect(value(await api.summarizeAdaptive({ operation: "semantic_summary", text: content, maxChars: 10,
        allowDegradedFallback: true }, { host })))
        .toMatchObject({ route: "local-deterministic", text: "Historical", reason: "disclosure_denied", hostMayStillBeProcessing: false });
    }
    expect(hostAccess).toBe(0);
    expect(await fs.readFile(s.sourcePath)).toEqual(s.bytes);
    expect(plain(value(s.runtime.exportData()))).toEqual(s.expected);
  });

  // Break caught: hybrid route sends unrelated notes/metadata or exposes mutable data.
  it("discloses only the selected historical note through a detached frozen payload", async () => {
    const s = await migrated();
    const snapshot = value(s.runtime.exportData());
    const selected = snapshot.memoryNotes[0]!;
    const other = snapshot.memoryNotes[1]!;
    const citation = { ref: `note:${selected.id}`, id: selected.id, kind: "note" as const };
    let calls = 0;
    const result = value(await api.summarizeAdaptive({ operation: "semantic_summary", references: [citation],
      maxChars: 12, allowHostDisclosure: true }, {
      evidence: (kind, id) => kind === "note" && id === selected.id
        ? { status: "found", content: selected.content } : { status: "missing" },
      host: { summarizeEvidence: async payload => {
        calls++;
        expect(payload).toEqual({ evidence: [{ id: selected.id, kind: "note", excerpt: selected.content }], maxChars: 12 });
        expect(Object.isFrozen(payload) && Object.isFrozen(payload.evidence) && Object.isFrozen(payload.evidence[0])).toBe(true);
        expect(Reflect.set(payload.evidence[0]!, "excerpt", "substituted")).toBe(false);
        expect(JSON.stringify(payload)).not.toContain(other.id);
        expect(JSON.stringify(payload)).not.toContain("Original provenance");
        return "summary";
      } }
    }));
    expect(result).toMatchObject({ route: "hybrid", text: "summary", evidence: { providedToHost: [citation] } });
    expect(calls).toBe(1);
    expect(plain(value(s.runtime.exportData()))).toEqual(s.expected);
    expect(await fs.readFile(s.sourcePath)).toEqual(s.bytes);
  });

  // Break caught: pending provider blocks durable work, leaks a denied call, or retries execute twice.
  it("isolates concurrent disclosure while durable same-ID submissions, rotation and reopen preserve one original effect", async () => {
    const s = await migrated();
    const historical = value(s.runtime.exportData());
    const content = historical.memoryNotes[0]!.content;
    const deniedContent = historical.memoryNotes[1]!.content;
    expect(deniedContent).not.toBe(content);
    const allowedPayloads: unknown[] = [];
    let deniedCalls = 0;
    let release!: (text: string) => void;
    let entered!: () => void;
    const started = new Promise<void>(resolve => { entered = resolve; });
    const hostResult = new Promise<string>(resolve => { release = resolve; });
    const pending = api.summarizeAdaptive({ operation: "semantic_summary", text: content,
      maxChars: 10, allowHostDisclosure: true, timeoutMs: 30000 }, {
      host: { summarize: payload => { allowedPayloads.push(payload); entered(); return hostResult; } }
    });
    await started;
    try {
      const denied = value(await api.summarizeAdaptive({ operation: "semantic_summary", text: deniedContent, maxChars: 10 }, {
        host: { summarize: async () => { deniedCalls++; return "LEAKED"; } }
      }));
      expect(denied).toMatchObject({ route: "unavailable", reason: "disclosure_denied" });
      expect(deniedCalls).toBe(0);
      expect(allowedPayloads).toEqual([{ text: content, maxChars: 10 }]);
      const input = { content: "T5 exactly-once integrated mutation" };
      const [a, b] = await Promise.all([s.runtime.addMemory(input, "t5-same-id"), s.runtime.addMemory(input, "t5-same-id")]);
      const original = value(a); expect(value(b)).toEqual(original);
      expect(value(s.runtime.exportData()).memoryNotes.filter(n => n.id === original.id)).toHaveLength(1);
      value(await s.runtime.updateMemory(original.id, { content: "Later state differs from the original receipt" }, "t5-later-state"));
      const rotation = value(await s.runtime.rotate());
      expect(rotation.receiptCount).toBe(2);
      await closeOwned(s.runtime);
      const reopened = own(await api.openDurableEtherMemories({ ...s.options, openMode: "existing" }));
      const retryTip = value(reopened.tip);
      expect(value(await reopened.addMemory(input, "t5-same-id"))).toEqual(original);
      expect(value(reopened.tip)).toEqual(retryTip);
      const state = value(reopened.exportData());
      expect(state.memoryNotes.find(n => n.id === original.id)?.content).toBe("Later state differs from the original receipt");
      expect(plain(state.memoryNotes.filter(n => n.id !== original.id))).toEqual(s.expected.memoryNotes);
      expect(plain(state.diary)).toEqual(s.expected.diary);
      const beforeConflict = await fs.readFile(join(s.options.directory, "HEAD"));
      expect(await reopened.addMemory({ content: "different intent" }, "t5-same-id")).toMatchObject({ ok: false, error: { code: "PERSISTENCE_CORRUPTION" } });
      expect(value(reopened.tip)).toEqual(retryTip);
      expect(await fs.readFile(join(s.options.directory, "HEAD"))).toEqual(beforeConflict);
      expect(value(await api.summarizeAdaptive({ operation: "semantic_summary", text: state.memoryNotes[0]!.content,
        maxChars: 10, allowDegradedFallback: true }))).toMatchObject({ text: "Historical", reason: "disclosure_denied" });
      expect(await fs.readFile(s.sourcePath)).toEqual(s.bytes);
    } finally {
      release("finished");
      expect(value(await pending)).toMatchObject({ route: "native-assisted", text: "finished", hostMayStillBeProcessing: false });
    }
  });
});
