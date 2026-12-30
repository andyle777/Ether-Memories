// tests/t5/worker-exit-negative.test.ts — T5 §6.2 disposable-child negative
// control for the test-worker-exit verifier (scripts/verify-test-worker-exit.mjs),
// repaired in the T5 corrective iteration (R2): the child now signals explicit
// bounded readiness after startup with a stable cwd; error/exit/close listeners
// are installed BEFORE any signaling; termination targets only this child
// handle with bounded escalation; a timeout is never treated as proof of
// cleanup — real close/exit is verified or the test fails. Assertions remain
// baseline-relative (sibling test workers may legitimately appear on some
// platforms); only the disposable child's pid is asserted. No global process
// cleanup is ever performed.
import { describe, it, expect } from "vitest";
import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";
import { resolve } from "node:path";
import { findLeakedNodeProcesses } from "../../scripts/verify-test-worker-exit.mjs";

const root = resolve(fileURLToPath(new URL("../..", import.meta.url)));
const sleep = (ms: number) => new Promise(r => setTimeout(r, ms));

describe("T5 worker-exit verifier: disposable child negative control", () => {
  it("W-01: a test-owned checkout child is reported, then clean after verified targeted termination", async () => {
    const baseline = new Set<number>(findLeakedNodeProcesses(root));
    // cwd = checkout AND the checkout path as an identifying argv entry, so every
    // platform branch (win32 command line, linux/darwin cwd) can observe it.
    // The child writes an explicit readiness line only after startup, so the
    // parent never scans for a half-initialized process.
    const child = spawn(process.execPath,
      ["-e", "process.stdout.write(\"ready\\n\"); setTimeout(() => {}, 60000)", root],
      { cwd: root, stdio: ["ignore", "pipe", "pipe"] });
    const pid = child.pid;
    if (pid === undefined) throw new Error("failed to spawn the disposable child");

    // Listeners are installed BEFORE any signaling; close resolves exactly once.
    let closed = false;
    let spawnError: Error | null = null;
    let stderr = "";
    child.stderr?.on("data", chunk => { stderr += String(chunk); });
    child.once("error", error => { spawnError = error; });
    const closePromise = new Promise<void>(done => {
      child.once("close", () => { closed = true; done(); });
    });

    // Bounded readiness handshake on the child's own stdout.
    const readyPromise = new Promise<void>((done, fail) => {
      let buffer = "";
      const timer = setTimeout(() => fail(new Error(`disposable child readiness timed out; stderr: ${stderr}`)), 10000);
      child.stdout?.on("data", chunk => {
        buffer += String(chunk);
        if (buffer.includes("ready\n")) { clearTimeout(timer); done(); }
      });
      child.once("close", () => { clearTimeout(timer); fail(new Error(`disposable child exited before readiness; stderr: ${stderr}`)); });
      child.once("error", error => { clearTimeout(timer); fail(error); });
    });

    try {
      await readyPromise;
      if (spawnError) throw spawnError;
      let detected = false;
      for (let i = 0; i < 30 && !detected; i++) {
        await sleep(100);
        detected = findLeakedNodeProcesses(root).includes(pid);
      }
      expect(detected, "verifier must report the disposable checkout-owned child").toBe(true);
      expect(baseline.has(pid)).toBe(false);
    } finally {
      // Terminate and join ONLY the disposable child via its own handle; never
      // global node processes. A timeout is not proof of cleanup: escalate once
      // (bounded) and fail if the child still has not really exited.
      if (!closed) {
        child.kill("SIGTERM");
        const termed = await Promise.race([closePromise.then(() => true), sleep(5000).then(() => false)]);
        if (!termed && !closed) {
          child.kill("SIGKILL");
          const killed = await Promise.race([closePromise.then(() => true), sleep(5000).then(() => false)]);
          if (!killed && !closed) throw new Error(`disposable child pid ${pid} did not exit after SIGTERM/SIGKILL; stderr: ${stderr}`);
        }
      }
    }
    expect(closed, "verifier must observe the real close of the disposable child").toBe(true);
    let clean = false;
    for (let i = 0; i < 30 && !clean; i++) {
      await sleep(100);
      clean = !findLeakedNodeProcesses(root).includes(pid);
    }
    expect(clean, "verifier must pass again after the verified targeted termination").toBe(true);
  }, 120000);
});
