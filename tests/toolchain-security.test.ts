import { afterEach, describe, expect, it } from "vitest";
import * as fs from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { spawnSync } from "node:child_process";

const roots: string[] = [];
afterEach(async () => {
  for (const root of roots.splice(0)) await fs.rm(root, { recursive: true, force: true });
});
const script = fileURLToPath(new URL("../scripts/verify-toolchain-security.mjs", import.meta.url));
async function gate(version: string, nested?: string) {
  const root = await fs.mkdtemp(join(tmpdir(), "ether-t6-toolchain-")); roots.push(root);
  // Injected lock metadata controls: no package is installed or served.
  const packages: Record<string, { version: string }> = {
    "node_modules/vite": { version }, "node_modules/vitest": { version: "4.1.12" },
    "node_modules/@vitest/mocker": { version: "4.1.12" }
  };
  if (nested) packages["node_modules/test-parent/node_modules/vite"] = { version: nested };
  const path = join(root, "package-lock.json");
  await fs.writeFile(path, JSON.stringify({ lockfileVersion: 3, packages }));
  const result = spawnSync(process.execPath, [script, path], { encoding: "utf8", timeout: 10000 });
  expect(result.error).toBeUndefined(); expect(result.signal).toBeNull();
  return result;
}

describe("T6 known-advisory Vite patch floor", () => {
  it("rejects the direct 7.3.7 version affected by GHSA-p4f5-76q4-ffq7", async () => {
    const result = await gate("7.3.7");
    expect(result.status).not.toBe(0);
    expect(result.stderr).toContain("node_modules/vite: version 7.3.7 is below fixed baseline 7.3.8");
  });
  it("rejects an affected nested copy even when the direct dependency is patched", async () => {
    const result = await gate("7.3.8", "7.3.7");
    expect(result.status).not.toBe(0);
    expect(result.stderr).toContain("node_modules/test-parent/node_modules/vite: version 7.3.7 is below fixed baseline 7.3.8");
  });
  it("accepts the stable 7.3.8 patch with the existing other toolchain floors", async () => {
    const result = await gate("7.3.8");
    expect(result.status).toBe(0);
    expect(JSON.parse(result.stdout).knownAdvisoryBaseline).toBe("passed");
  });
  it("does not treat a prerelease as the reviewed stable patch", async () => {
    const result = await gate("7.3.8-rc.1");
    expect(result.status).not.toBe(0);
    expect(result.stderr).toContain("invalid or prerelease version");
  });
});
