// tests/t5/worker-exit-negative.test.ts — T5 §6.2 disposable-child negative
// control for the test-worker-exit verifier (scripts/verify-test-worker-exit.mjs):
// launch ONE known test-owned Node child with the checkout as cwd and an
// identifying path in its command line; the verifier must report it; terminate
// and join ONLY that child; the verifier must pass again. Assertions are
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
  it("W-01: a test-owned checkout child is reported, then clean after targeted termination", async () => {
    const baseline = new Set<number>(findLeakedNodeProcesses(root));
    // cwd = checkout AND the checkout path as an identifying argv entry, so every
    // platform branch (win32 command line, linux/darwin cwd) can observe it.
    const child = spawn(process.execPath, ["-e", "setTimeout(() => {}, 60000)", root], {
      cwd: root, stdio: "ignore"
    });
    const pid = child.pid;
    if (pid === undefined) throw new Error("failed to spawn the disposable child");
    try {
      let detected = false;
      for (let i = 0; i < 30 && !detected; i++) {
        await sleep(100);
        detected = findLeakedNodeProcesses(root).includes(pid);
      }
      expect(detected, "verifier must report the disposable checkout-owned child").toBe(true);
      expect(baseline.has(pid)).toBe(false);
    } finally {
      // Terminate and join ONLY the disposable child; never global node processes.
      child.kill("SIGTERM");
      await new Promise<void>(done => {
        const timer = setTimeout(done, 5000);
        child.once("close", () => { clearTimeout(timer); done(); });
      });
    }
    let clean = false;
    for (let i = 0; i < 30 && !clean; i++) {
      await sleep(100);
      clean = !findLeakedNodeProcesses(root).includes(pid);
    }
    expect(clean, "verifier must pass again after the targeted termination").toBe(true);
  }, 120000);
});
