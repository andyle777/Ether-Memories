// tests/t5/platform-store.test.ts — T5 platform integration planner:
// planLocalMemoryStore validation, no-side-effect controls and XP-T5-01
// (public planner -> explicit durable open/write/reopen/rotate over a
// disposable spaced/Unicode path). Cross-platform: assertions branch on the
// actual runtime platform; no claim is made for platforms not executed here.
import { describe, it, expect } from "vitest";
import { existsSync, mkdtempSync, mkdirSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  planLocalMemoryStore, openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04
} from "../../src/index.js";
import type { Result } from "../../src/index.js";

const V04 = STORE_SCHEMA_VERSION_V04;
const USER = "t5-platform";
const IS_WIN = process.platform === "win32";

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}

const tmp = () => mkdtempSync(join(tmpdir(), "em-t5-plan-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });

describe("T5 platform planner: validation and honest platform status", () => {
  it("P-01: a valid ordinary request returns a detached lexical plan for the actual platform", () => {
    const base = join(tmp(), "base dir");
    const plan = value(planLocalMemoryStore({ baseDirectory: base, storeName: "store_1-x", durabilityGuarantee: IS_WIN ? "recoverable" : "strict" }));
    expect(plan.platform).toBe(process.platform);
    expect(plan.baseDirectory).toBe(base);
    expect(plan.storeName).toBe("store_1-x");
    expect(plan.directory).toBe(join(base, "store_1-x"));
    expect(plan.supported).toBe(true);
    expect(plan.recommendedGuarantee).toBe(IS_WIN ? "recoverable" : "strict");
    expect(plan.unavailableReason).toBeUndefined();
    // Detached: mutating the plan must not affect later calls.
    const again = value(planLocalMemoryStore({ baseDirectory: base, storeName: "store_1-x", durabilityGuarantee: IS_WIN ? "recoverable" : "strict" }));
    expect(again).toEqual(plan);
  });

  it("P-02: the planner performs no filesystem writes or probes", () => {
    const root = tmp();
    const base = join(root, "nonexistent base ü");
    const plan = value(planLocalMemoryStore({ baseDirectory: base, storeName: "store", durabilityGuarantee: IS_WIN ? "recoverable" : "strict" }));
    expect(plan.directory).toBe(join(base, "store"));
    expect(existsSync(base)).toBe(false);
    expect(existsSync(plan.directory)).toBe(false);
    expect(existsSync(root)).toBe(true); // only the test's own mkdtemp exists
    cleanup(root);
  });

  it("P-03: strict on Windows reports unavailable with no silent downgrade; POSIX keeps the strict candidate", () => {
    const base = join(tmp(), "base");
    const strict = value(planLocalMemoryStore({ baseDirectory: base, storeName: "store", durabilityGuarantee: "strict" }));
    if (IS_WIN) {
      expect(strict.supported).toBe(false);
      expect(strict.unavailableReason).toBe("strict_unavailable_on_windows");
      expect(strict.recommendedGuarantee).toBeUndefined();
      // The default (absent guarantee = factory default strict) is equally honest.
      const absent = value(planLocalMemoryStore({ baseDirectory: base, storeName: "store" }));
      expect(absent.supported).toBe(false);
      expect(absent.unavailableReason).toBe("strict_unavailable_on_windows");
    } else {
      expect(strict.supported).toBe(true);
      expect(strict.recommendedGuarantee).toBe("strict");
      // A recoverable request on POSIX uses the stronger strict backend per existing rules.
      const rec = value(planLocalMemoryStore({ baseDirectory: base, storeName: "store", durabilityGuarantee: "recoverable" }));
      expect(rec.supported).toBe(true);
      expect(rec.recommendedGuarantee).toBe("strict");
    }
    cleanup(join(base, ".."));
  });

  it("P-04: malformed and hostile inputs are typed INVALID_INPUT and create nothing", () => {
    const root = tmp();
    const base = join(root, "base");
    const bad: unknown[] = [
      null, 42, "path", [],
      { baseDirectory: base },                                   // missing storeName
      { baseDirectory: base, storeName: "s", extra: 1 },         // unexpected key
      { baseDirectory: "relative/path", storeName: "s" },        // relative
      { baseDirectory: root + "/a" + String.fromCharCode(92) + "c", storeName: "s" }, // mixed separators (concatenation: join() would normalize)
      { baseDirectory: base, storeName: "" },                    // empty
      { baseDirectory: base, storeName: "s".repeat(65) },         // oversized
      { baseDirectory: base, storeName: "has.dot" },              // dot segment
      { baseDirectory: base, storeName: ".." },                   // traversal
      { baseDirectory: base, storeName: "../x" },                 // traversal
      { baseDirectory: base, storeName: "a/b" },                  // separator
      { baseDirectory: base, storeName: "a\\b" },                 // separator
      { baseDirectory: base, storeName: "na:me" },                // ADS colon
      { baseDirectory: base, storeName: "CON" },                  // reserved device
      { baseDirectory: base, storeName: "aux" },                  // reserved device
      { baseDirectory: base, storeName: "com1" },                 // reserved device
      { baseDirectory: base, storeName: "trail." },               // trailing dot
      { baseDirectory: base, storeName: "trail " },               // trailing space
      { baseDirectory: "bad" + String.fromCharCode(0) + "nul", storeName: "s" },     // NUL
      { baseDirectory: "bad" + String.fromCharCode(0xD800) + "lone", storeName: "s" }, // lone surrogate
      { baseDirectory: base, storeName: "s", durabilityGuarantee: "ultra" },
      { baseDirectory: 42, storeName: "s" },
      { baseDirectory: base, storeName: 42 }
    ];
    // Accessor (getter) input must be rejected without invoking the getter.
    let getterCalled = false;
    const accessor = {
      get baseDirectory() { getterCalled = true; return base; },
      storeName: "s"
    };
    bad.push(accessor);
    // Proxy input must be rejected before any reflection.
    bad.push(new Proxy({ baseDirectory: base, storeName: "s" }, {}));
    // Class instance (inherited prototype) must be rejected.
    class PlannerInput { baseDirectory = base; storeName = "s"; }
    bad.push(new PlannerInput());

    // Index-based messages only: JSON.stringify would invoke the accessor getter.
    for (const [index, input] of bad.entries()) {
      const result = planLocalMemoryStore(input as never);
      expect(result.ok, `bad input #${index}`).toBe(false);
      if (!result.ok) expect(result.error.code).toBe("INVALID_INPUT");
    }
    expect(getterCalled).toBe(false);
    expect(existsSync(base)).toBe(false);
    cleanup(root);
  });

  it("P-05: Windows namespace/UNC/device paths are refused on win32; POSIX absolutes plan lexically", () => {
    const root = tmp();
    if (IS_WIN) {
      for (const base of ["\\\\server\\share", "\\\\?\\C:\\ns", "//server/share"]) {
        const result = value(planLocalMemoryStore({ baseDirectory: base, storeName: "s", durabilityGuarantee: "recoverable" }));
        expect(result.supported).toBe(false);
        expect(result.unavailableReason).toBe("unsupported_windows_path");
      }
    } else {
      const plan = value(planLocalMemoryStore({ baseDirectory: join(root, "posix base"), storeName: "s", durabilityGuarantee: "strict" }));
      expect(plan.supported).toBe(true);
      expect(plan.directory).toBe(join(root, "posix base", "s"));
    }
    cleanup(root);
  });
});

describe("T5 XP-T5-01: public planner -> explicit durable open/write/reopen/rotate", () => {
  it("X-01: spaced/Unicode base path plans, opens, writes, reopens and rotates through the existing factory", async () => {
    const root = tmp();
    const base = join(root, "base dir üñí 🔒");
    mkdirSync(base, { recursive: true }); // the caller's existing base directory
    const guarantee = IS_WIN ? "recoverable" : "strict";
    const plan = value(planLocalMemoryStore({ baseDirectory: base, storeName: "store_1", durabilityGuarantee: guarantee }));
    expect(plan.supported).toBe(true);
    expect(existsSync(plan.directory)).toBe(false); // planner created nothing

    const opened = await openDurableEtherMemories({
      userId: USER, directory: plan.directory, schemaVersion: V04,
      durabilityGuarantee: plan.recommendedGuarantee
    });
    const store = value(opened);
    expect(store.state).toBe("ready");
    const note = value(await store.addMemory({ content: "platform planner durable note" }, createMutationId()));
    value(await store.close());
    expect(existsSync(plan.directory)).toBe(true); // only the explicit open created it

    // Reopen the exact planned directory and read the committed note back.
    const reopened = value(await openDurableEtherMemories({
      userId: USER, directory: plan.directory, schemaVersion: V04,
      durabilityGuarantee: plan.recommendedGuarantee, openMode: "existing"
    }));
    expect(reopened.state).toBe("ready");
    const found = reopened.queryMemories("platform planner");
    expect(value(found).map(n => n.id)).toEqual([note.id]);
    const rotated = await reopened.rotate();
    expect(rotated.ok).toBe(true);
    value(await reopened.close());
    cleanup(root);
  }, 60000);
});
