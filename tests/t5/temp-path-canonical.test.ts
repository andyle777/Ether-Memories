// tests/t5/temp-path-canonical.test.ts — T5 corrective iteration (R1) native
// regressions for the Darwin storage-path admission failure (CI #228 cluster A).
//
// Contract under test (production admission stays fail-closed; the repair is
// fixture-side): a durable-store parent chain that contains a symlink/junction
// alias is REJECTED through the original public and low-level paths with no
// writes, while an explicit verified canonical trusted base (realpath of the
// OS temporary base, then one fresh owned child) supports the real
// open/write/close/reopen/exact-retry/rotate flow. The planner remains a pure
// lexical planner and performs no filesystem canonicalization.
//
// Portable: the synthetic alias uses a Windows junction (no elevation) or a
// POSIX directory symlink; both are reported by lstat as symbolic links.
// Assertions branch on the actual runtime platform; no claim is made for
// platforms not executed here (native Darwin proof remains CI).
import { describe, it, expect } from "vitest";
import { existsSync, mkdirSync, mkdtempSync, readdirSync, realpathSync, rmSync, symlinkSync, unlinkSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, sep } from "node:path";
import {
  planLocalMemoryStore, openDurableEtherMemories, createMutationId, STORE_SCHEMA_VERSION_V04
} from "../../src/index.js";
import { FsDurableStore } from "../../src/persistence/FsDurableStore.js";
import type { Result } from "../../src/index.js";

const V04 = STORE_SCHEMA_VERSION_V04;
const USER = "t5-canonical-path";
const IS_WIN = process.platform === "win32";
const GUARANTEE = IS_WIN ? "recoverable" : "strict";

function value<T>(r: Result<T>): T {
  if (!r.ok) throw new Error(`unexpected error: ${r.error.code} ${r.error.message}`);
  return r.value;
}

/** Explicit verified canonical trusted base: realpath of the OS temp BASE. */
const canonicalBase = () => realpathSync(tmpdir());
const freshCanonicalRoot = () => mkdtempSync(join(canonicalBase(), "em-t5-canon-"));
const cleanup = (dir: string) => rmSync(dir, { recursive: true, force: true });

describe("T5 R1: raw alias chain rejection with no writes (production stays fail-closed)", () => {
  it("C-01: a parent chain containing a symlink/junction alias is rejected through public and low-level paths, creating nothing", async () => {
    const root = freshCanonicalRoot();
    const real = join(root, "real base");
    mkdirSync(real);
    const alias = join(root, "alias link");
    symlinkSync(real, alias, IS_WIN ? "junction" : "dir");
    const storeDir = join(alias, "store");
    try {
      // Low-level first failing predicate: ancestor kind is not "directory".
      const inspected = await new FsDurableStore({ directory: storeDir }).inspect();
      expect(inspected.ok).toBe(false);
      if (!inspected.ok) {
        expect(inspected.error.code).toBe("RECOVERY_REQUIRED");
        expect(inspected.error.details).toMatchObject({ activation: "not-attempted", durability: "unconfirmed" });
      }
      // Public factory path: same typed rejection, activation never attempted.
      const opened = await openDurableEtherMemories({
        userId: USER, directory: storeDir, schemaVersion: V04, durabilityGuarantee: GUARANTEE
      });
      expect(opened.ok).toBe(false);
      if (!opened.ok) {
        expect(opened.error.code).toBe("RECOVERY_REQUIRED");
        expect(opened.error.details).toMatchObject({ activation: "not-attempted", durability: "unconfirmed" });
      }
      // No writes on reject: nothing under the alias, nothing under the target.
      expect(existsSync(storeDir)).toBe(false);
      expect(existsSync(join(real, "store"))).toBe(false);
      expect(readdirSync(real)).toEqual([]);
    } finally {
      unlinkSync(alias); // remove only the test-owned alias before recursive cleanup
      cleanup(root);
    }
  }, 60000);

  it("C-03: symlinked store leaf, non-directory parent and missing parent are rejected with no writes", async () => {
    const root = freshCanonicalRoot();
    try {
      // Symlinked leaf: the store directory itself is an alias to an owned dir.
      const target = join(root, "target");
      mkdirSync(target);
      const leaf = join(root, "leaf link");
      symlinkSync(target, leaf, IS_WIN ? "junction" : "dir");
      const viaLeaf = await openDurableEtherMemories({
        userId: USER, directory: leaf, schemaVersion: V04, durabilityGuarantee: GUARANTEE
      });
      expect(viaLeaf.ok).toBe(false);
      if (!viaLeaf.ok) expect(viaLeaf.error.code).toBe("RECOVERY_REQUIRED");
      expect(readdirSync(target)).toEqual([]);
      unlinkSync(leaf);

      // Non-directory parent: a regular file where a directory is required.
      const fileParent = join(root, "a-file");
      writeFileSync(fileParent, "not a directory");
      const viaFile = await openDurableEtherMemories({
        userId: USER, directory: join(fileParent, "store"), schemaVersion: V04, durabilityGuarantee: GUARANTEE
      });
      expect(viaFile.ok).toBe(false);
      if (!viaFile.ok) expect(viaFile.error.code).toBe("RECOVERY_REQUIRED");
      expect(readdirSync(root).sort()).toEqual(["a-file", "target"]);

      // Missing parent: the parent must already exist (documented contract).
      const viaMissing = await openDurableEtherMemories({
        userId: USER, directory: join(root, "missing", "store"), schemaVersion: V04, durabilityGuarantee: GUARANTEE
      });
      expect(viaMissing.ok).toBe(false);
      if (!viaMissing.ok) expect(viaMissing.error.code).toBe("RECOVERY_REQUIRED");
      expect(existsSync(join(root, "missing"))).toBe(false);
    } finally {
      cleanup(root);
    }
  }, 60000);
});

describe("T5 R1: explicit verified canonical trusted base supports the real durable flow", () => {
  it("C-02: canonical parent plans, opens, writes, exact-retries, reopens and rotates (strict on POSIX, recoverable on win32)", async () => {
    const root = freshCanonicalRoot();
    try {
      // The fresh child is lexically within the canonical base and realpath-stable.
      expect(root.startsWith(canonicalBase() + sep)).toBe(true);
      expect(realpathSync(root)).toBe(root);

      const plan = value(planLocalMemoryStore({ baseDirectory: root, storeName: "store", durabilityGuarantee: GUARANTEE }));
      expect(plan.supported).toBe(true);
      expect(existsSync(plan.directory)).toBe(false); // planner created nothing

      const store = value(await openDurableEtherMemories({
        userId: USER, directory: plan.directory, schemaVersion: V04, durabilityGuarantee: plan.recommendedGuarantee
      }));
      expect(store.state).toBe("ready");
      const mutationId = createMutationId();
      const note = value(await store.addMemory({ content: "canonical basis durable note" }, mutationId));
      // Exact retry with the same mutation ID and intent returns the original effects.
      const retry = value(await store.addMemory({ content: "canonical basis durable note" }, mutationId));
      expect(retry.id).toBe(note.id);
      value(await store.close());

      const reopened = value(await openDurableEtherMemories({
        userId: USER, directory: plan.directory, schemaVersion: V04,
        durabilityGuarantee: plan.recommendedGuarantee, openMode: "existing"
      }));
      expect(reopened.state).toBe("ready");
      const found = value(reopened.queryMemories("canonical basis")).map(n => n.id);
      expect(found).toEqual([note.id]); // exactly one note: the retry did not duplicate
      const rotated = await reopened.rotate();
      expect(rotated.ok).toBe(true);
      value(await reopened.close());
    } finally {
      cleanup(root);
    }
  }, 60000);

  it("C-04: the planner stays pure lexical under an alias base (no filesystem canonicalization, no writes)", () => {
    const root = freshCanonicalRoot();
    const real = join(root, "real");
    mkdirSync(real);
    const alias = join(root, "alias");
    symlinkSync(real, alias, IS_WIN ? "junction" : "dir");
    try {
      const plan = value(planLocalMemoryStore({ baseDirectory: alias, storeName: "store", durabilityGuarantee: GUARANTEE }));
      // Lexical projection only: the plan echoes the caller's alias path and
      // creates nothing; authority is decided later by the fail-closed open.
      expect(plan.directory).toBe(join(alias, "store"));
      expect(existsSync(plan.directory)).toBe(false);
      expect(readdirSync(real)).toEqual([]);
    } finally {
      unlinkSync(alias);
      cleanup(root);
    }
  });
});
