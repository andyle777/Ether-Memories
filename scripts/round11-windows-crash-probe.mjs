import assert from "node:assert/strict";
import * as fs from "node:fs/promises";
import { spawn, spawnSync } from "node:child_process";
import { fileURLToPath } from "node:url";
import { dirname, join } from "node:path";
import { tmpdir } from "node:os";
import { createHash } from "node:crypto";
import { openDurableEtherMemoriesInternal, openDurableEtherMemories } from "../dist/core/DurableEtherMemories.js";
import { migrateStandaloneSnapshot, migrateStandaloneSnapshotInternal } from "../dist/core/snapshotMigration.js";
import { EtherMemoriesCore } from "../dist/core/EtherMemories.js";
import { windowsRecoverableDirectoryIO } from "../dist/persistence/directoryIO.js";
import { nodeWalIO } from "../dist/persistence/walIO.js";
import { ProductionWalStore } from "../dist/persistence/productionOperations.js";

const value = r => { assert.equal(r.ok, true, JSON.stringify(r)); return r.value; };
const userId = "round11-crash";

const options = directory => ({ userId, directory, durabilityGuarantee: "recoverable", openMode: "existing" });

const signalAndBlock = phase => {
  setInterval(() => {}, 1000); // Keep the child alive until the parent terminates it.
  process.stdout.write(`ROUND11_REACHED:${phase}\n`);
  return new Promise(() => {});
};

const makeCrashFiles = phase => {
  let armed = false;
  const files = {
    ...nodeWalIO,
    open: async (path, create) => {
      const h = await nodeWalIO.open(path, create);
      const isWal = /[\\/]wal[\\/]wal-[a-f0-9]{64}\.bin$/.test(path);
      let wrote = false;
      return {
        ...h,
        write: async (bytes, position) => {
          if (armed && isWal && phase === "partial-wal-write") {
            await h.write(bytes.subarray(0, Math.max(1, Math.floor(bytes.length / 2))), position);
            await signalAndBlock(phase);
          }
          const n = await h.write(bytes, position);
          wrote = true;
          if (armed && isWal && phase === "after-wal-write" && n === bytes.length) await signalAndBlock(phase);
          return n;
        },
        sync: async () => {
          await h.sync();
          // Lookup also syncs the old WAL before append; stop only after this write.
          if (armed && isWal && wrote && phase === "after-wal-sync") await signalAndBlock(phase);
        }
      };
    }
  };
  return { files, arm: () => { armed = true; } };
};

async function childMode() {
  const directory = process.env.ROUND11_DIRECTORY;
  const phase = process.env.ROUND11_PHASE;
  assert.ok(directory && phase);
  if (phase.startsWith("migration-")) return migrationChildMode(directory, phase);
  const crash = makeCrashFiles(phase);
  const io = { ...windowsRecoverableDirectoryIO,
    activateFile: async (candidate, destination) => {
      if (phase === "before-head-rename" && destination.endsWith("HEAD")) await signalAndBlock(phase);
      const result = await windowsRecoverableDirectoryIO.activateFile(candidate, destination);
      if (phase === "after-head-rename" && destination.endsWith("HEAD")) await signalAndBlock(phase);
      return result;
    }
  };
  const runtime = value(await openDurableEtherMemoriesInternal(
    options(directory), { io, files: crash.files }));
  crash.arm();
  const result = await runtime.addMemory({ content: `crash-${phase}` }, `round11-${phase}`);
  if (phase.endsWith("head-rename")) value(await runtime.rotate());
  if (phase === "after-ack") { value(result); await signalAndBlock(phase); }
  process.stdout.write(`ROUND11_COMPLETED:${JSON.stringify(result)}\n`);
  process.exit(result.ok ? 0 : 2);
}

const waitForMarkerAndKill = (directory, phase) => new Promise((resolve, reject) => {
  const child = spawn(process.execPath, [fileURLToPath(import.meta.url), "--child"], {
    env: { ...process.env, ROUND11_DIRECTORY: directory, ROUND11_PHASE: phase },
    stdio: ["ignore", "pipe", "pipe"]
  });
  let stdout = "";
  let stderr = "";
  let killed = false;
  const timer = setTimeout(() => {
    child.kill("SIGKILL");
    reject(new Error(`Timed out waiting for ${phase}; stdout=${stdout}; stderr=${stderr}`));
  }, 30000);
  child.stdout.on("data", chunk => {
    stdout += chunk.toString();
    if (!killed && stdout.includes(`ROUND11_REACHED:${phase}`)) {
      killed = true;
      child.kill("SIGKILL");
    }
  });
  child.stderr.on("data", chunk => { stderr += chunk.toString(); });
  child.on("error", reject);
  child.on("exit", (exitCode, signal) => {
    clearTimeout(timer);
    if (!killed) return reject(new Error(`Child exited before marker for ${phase}; code=${exitCode}; signal=${signal}; stdout=${stdout}; stderr=${stderr}`));
    resolve({ exitCode, signal, stdout, stderr });
  });
});

async function removeStaleAuthority(directory) {
  const lock = join(directory, "writer.lock");
  const text = await fs.readFile(lock, "utf8");
  assert.match(text, /storeId/);
  await fs.unlink(lock);
}

async function migrationChildMode(directory, phase) {
  const io = { ...windowsRecoverableDirectoryIO,
    activateFile: async (candidate, destination) => {
      if (phase === "migration-before-head") await signalAndBlock(phase);
      const result = await windowsRecoverableDirectoryIO.activateFile(candidate, destination);
      if (phase === "migration-after-head") await signalAndBlock(phase);
      return result;
    },
    removeOwnedFile: async path => {
      await windowsRecoverableDirectoryIO.removeOwnedFile(path);
      if (phase === "migration-after-lock-release" && path.endsWith("writer.lock")) await signalAndBlock(phase);
    }
  };
  const result = await migrateStandaloneSnapshotInternal({ userId: "t4-native", directory,
    sourcePath: join(dirname(directory), "standalone.json"), durabilityGuarantee: "recoverable" }, { io });
  process.stdout.write(`ROUND11_COMPLETED:${JSON.stringify(result)}\n`);
  process.exit(result.ok ? 0 : 2);
}

async function verifyMigrationCrash(parent, phase) {
  const root = join(parent, phase); await fs.mkdir(root);
  const directory = join(root, "store"), sourcePath = join(root, "standalone.json");
  const core = new EtherMemoriesCore({ userId: "t4-native", displayName: "Native migration" });
  value(core.addMemory({ content: "Original standalone source", provenance: { kind: "imported", detail: "No durable transaction history" }, metadata: { unchanged: true } }));
  const expected = JSON.parse(JSON.stringify(core.exportData()));
  const source = Buffer.from(JSON.stringify(expected, null, 2)); await fs.writeFile(sourcePath, source);
  const killed = await waitForMarkerAndKill(directory, phase);
  assert.ok(killed.signal || killed.exitCode !== 0, "original initialization child must terminate at its marker");
  const config = { userId: "t4-native", directory, sourcePath, durabilityGuarantee: "recoverable" };
  if (phase !== "migration-after-lock-release") {
    const busy = await openDurableEtherMemories({ ...config, openMode: "existing" });
    assert.equal(busy.ok, false); assert.equal(busy.error.code, "WRITER_BUSY");
    // Existing test-only stale-lock procedure, only after this original child
    // is observed terminated. No automatic stale-lock repair is introduced.
    await removeStaleAuthority(directory);
  }
  const opened = await openDurableEtherMemories({ ...config, openMode: "existing" });
  if (phase === "migration-before-head") {
    assert.equal(opened.ok, false); assert.equal(opened.error.code, "RECOVERY_REQUIRED");
    assert.equal((await migrateStandaloneSnapshot(config)).ok, false);
  } else {
    const runtime = value(opened);
    try {
      assert.deepEqual(JSON.parse(JSON.stringify(value(runtime.exportData()))), expected);
      assert.equal(value(runtime.tip).digest, "0".repeat(64));
      const head = await fs.readFile(join(directory, "HEAD"));
      assert.equal((await migrateStandaloneSnapshot(config)).ok, false);
      assert.deepEqual(await fs.readFile(join(directory, "HEAD")), head);
      const added = value(await runtime.addMemory({ content: "First genuine durable mutation" }, "t4-native-first"));
      value(await runtime.rotate());
      assert.deepEqual(value(await runtime.addMemory({ content: "First genuine durable mutation" }, "t4-native-first")), added);
    } finally { value(await runtime.close()); }
  }
  assert.deepEqual(await fs.readFile(sourcePath), source);
  return { phase, crashExit: { code: killed.exitCode, signal: killed.signal },
    originalChildTerminationObserved: true, staleWriterLockRefused: phase !== "migration-after-lock-release",
    sourceSha256: createHash("sha256").update(source).digest("hex"), sourceUnchanged: true,
    recoveredCompleteSnapshot: phase !== "migration-before-head", incompleteDestinationRefused: phase === "migration-before-head",
    reinitializationRefused: true, importedReceiptsManufactured: false,
    evidence: "NATIVE_WINDOWS_PROCESS_TERMINATION; process-recoverable only, no power-loss claim" };
}

const openExisting = directory => openDurableEtherMemories(options(directory));

async function verifyCrashScenario(directory, phase) {
  const before = value(await openExisting(directory));
  const beforeCount = value(before.exportData()).memoryNotes.length;
  value(await before.close());

  const killed = await waitForMarkerAndKill(directory, phase);
  assert.ok(killed.signal || killed.exitCode !== 0, `child must be terminated at ${phase}`);

  if (phase !== "after-ack") {
    const blocked = await openExisting(directory);
    assert.equal(blocked.ok, false, JSON.stringify(blocked));
    assert.equal(blocked.error.code, "WRITER_BUSY", JSON.stringify(blocked));
    // Test harness only, after the known child has exited. Production never breaks locks.
    await removeStaleAuthority(directory);
  }

  const recovered = value(await openExisting(directory));
  const afterRecovery = value(recovered.exportData());
  const recoveryTip = value(recovered.tip);
  const matching = afterRecovery.memoryNotes.filter(n => n.content === `crash-${phase}`);
  assert.ok(matching.length <= 1, "recovery must never duplicate the logical mutation");
  assert.equal(matching.length, phase === "partial-wal-write" ? 0 : 1, `${phase}: complete writes survive process termination; partial tails are repaired`);

  const retry = value(await recovered.addMemory({ content: `crash-${phase}` }, `round11-${phase}`));
  assert.equal(retry.content, `crash-${phase}`);
  if (matching.length) assert.deepEqual(retry, matching[0], "retry must return the recovered committed effect identity");
  const afterRetry = value(recovered.exportData());
  assert.equal(afterRetry.memoryNotes.filter(n => n.content === `crash-${phase}`).length, 1);
  assert.equal(afterRetry.memoryNotes.length, beforeCount + 1);
  const retryTip = value(recovered.tip);
  if (phase === "partial-wal-write") assert.equal(BigInt(retryTip.txId), BigInt(recoveryTip.txId) + 1n);
  else assert.deepEqual(retryTip, recoveryTip, "a committed stable retry must not append another transaction");
  value(await recovered.close());

  const reopened = value(await openExisting(directory));
  const reopenedTip = value(reopened.tip);
  const secondRetry = value(await reopened.addMemory({ content: `crash-${phase}` }, `round11-${phase}`));
  assert.deepEqual(secondRetry, retry, "a second reopen must retain the exact stable effect");
  assert.deepEqual(value(reopened.tip), reopenedTip, "second retry must not append another transaction");
  const converged = value(reopened.exportData());
  assert.equal(converged.memoryNotes.filter(n => n.content === `crash-${phase}`).length, 1);
  assert.equal(converged.memoryNotes.length, beforeCount + 1);
  const receipt = value(await new ProductionWalStore(directory, windowsRecoverableDirectoryIO)
    .commitMutationDetailed(reopenedTip, converged, `round11-${phase}`, { kind: "note.put", input: { content: `crash-${phase}` } })).receipt;
  assert.equal(receipt.status, "already-committed");
  assert.equal(receipt.mutation.mutationId, `round11-${phase}`);
  assert.equal(receipt.acknowledgment, "process-recoverable");
  assert.equal(Object.hasOwn(receipt, "durability"), false);
  value(await reopened.close());

  return {
    phase,
    crashExit: { code: killed.exitCode, signal: killed.signal },
    staleLockRefused: phase !== "after-ack",
    presentImmediatelyAfterRecovery: matching.length === 1,
    mutationId: `round11-${phase}`,
    effectId: retry.id,
    receiptStatus: receipt.status,
    acknowledgment: receipt.acknowledgment,
    stableRetryConvergedExactlyOnce: true,
    secondReopenConverged: true
  };
}

async function parentMode() {
  assert.equal(process.platform, "win32", "Round 11 crash probe is native-Windows only");
  const parent = await fs.mkdtemp(join(tmpdir(), "ether-round11-crash-"));
  const directory = join(parent, "store");
  const repo = fileURLToPath(new URL("../", import.meta.url));
  const identity = spawnSync("git", ["rev-parse", "HEAD"], { cwd: repo, encoding: "utf8" });
  const status = spawnSync("git", ["status", "--porcelain"], { cwd: repo, encoding: "utf8" });
  assert.equal(identity.status, 0); assert.match(identity.stdout.trim(), /^[a-f0-9]{40}$/);
  const report = { candidate: identity.stdout.trim(), workingTreeClean: status.status === 0 && status.stdout.trim() === "",
    platform: process.platform, node: process.version, uv: process.versions.uv, scenarios: [] };
  try {
    const runtime = value(await openDurableEtherMemories({ userId, directory, durabilityGuarantee: "recoverable" }));
    value(await runtime.addMemory({ content: "baseline" }, "round11-baseline"));
    value(await runtime.close());

    const normal = value(await openExisting(directory));
    value(await normal.addMemory({ content: "normal-control" }, "round11-normal"));
    value(await normal.close());
    const normalReopen = value(await openExisting(directory));
    assert.ok(value(normalReopen.exportData()).memoryNotes.some(n => n.content === "normal-control"));
    value(await normalReopen.close());
    report.normalControl = true;

    for (const phase of ["partial-wal-write", "after-wal-write", "after-wal-sync", "after-ack", "before-head-rename", "after-head-rename"]) {
      report.scenarios.push(await verifyCrashScenario(directory, phase));
    }
    report.migrationScenarios = [];
    for (const phase of ["migration-before-head", "migration-after-head", "migration-after-lock-release"]) {
      report.migrationScenarios.push(await verifyMigrationCrash(parent, phase));
    }
    report.ok = true;
    console.log(JSON.stringify(report, null, 2));
    console.log("ROUND11 WINDOWS CRASH PROBE: PASS");
  } finally {
    await fs.writeFile(`round11-report-crash-${process.version.replaceAll('.', '_')}.json`, JSON.stringify(report, null, 2));
    await fs.rm(parent, { recursive: true, force: true }).catch(() => {});
  }
}

if (process.argv.includes("--child")) await childMode();
else await parentMode();
