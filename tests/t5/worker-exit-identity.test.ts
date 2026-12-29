// tests/t5/worker-exit-identity.test.ts — T5 corrective iteration (R2) pure
// fixture-injection regressions for the worker-exit verifier identity and
// containment helpers (scripts/verify-test-worker-exit.mjs). Each case replays
// a predicate class that the CI #228 W-01 failures motivated: full executable
// paths in the ps comm column, paths with spaces, display-name (comm)
// variation, foreign executables, sibling-prefix lookalikes, canonical-vs-
// lexical roots, and unobservable-identity honesty. Pure string/structure
// logic: these run on every platform; native OS proof remains the W-01
// negative control plus CI.
import { describe, it, expect } from "vitest";
import {
  NODE_EXECUTABLE_BASENAMES, nodeExecutableBasename, isPathWithinRoot,
  parsePosixPsSnapshot, ancestorPidSet, darwinNodeCandidates, selectLinuxLeaks
} from "../../scripts/verify-test-worker-exit.mjs";

const ROOT = "/home/runner/work/Ether-Memories/Ether-Memories";

describe("R2 node executable identity (executable path, never display name)", () => {
  it("accepts full executable paths, bare names and the documented deleted suffix", () => {
    expect(nodeExecutableBasename("/opt/homebrew/bin/node")).toBe("node");
    expect(nodeExecutableBasename("/usr/local/bin/node")).toBe("node");
    expect(nodeExecutableBasename("/usr/bin/nodejs")).toBe("nodejs");
    expect(nodeExecutableBasename("node")).toBe("node");
    expect(nodeExecutableBasename("/usr/bin/node (deleted)")).toBe("node");
    expect(NODE_EXECUTABLE_BASENAMES.has("node")).toBe(true);
  });

  it("preserves paths containing spaces and rejects foreign or lookalike executables", () => {
    expect(nodeExecutableBasename("/Users/runner/my app/node")).toBe("node");
    expect(nodeExecutableBasename("/usr/bin/python3")).toBeNull();
    expect(nodeExecutableBasename("/usr/bin/notnode")).toBeNull();
    expect(nodeExecutableBasename("/usr/bin/nodelet")).toBeNull();
    expect(nodeExecutableBasename("node.exe")).toBeNull(); // POSIX identity only
    expect(nodeExecutableBasename("")).toBeNull();
    expect(nodeExecutableBasename(null)).toBeNull();
    expect(nodeExecutableBasename(42)).toBeNull();
    expect(nodeExecutableBasename(" (deleted)")).toBeNull(); // suffix alone proves nothing
  });
});

describe("R2 canonical containment (separator-bounded, platform case semantics)", () => {
  it("accepts the exact root and actual descendants; rejects sibling prefixes and foreign paths", () => {
    expect(isPathWithinRoot(ROOT, ROOT, "linux")).toBe(true);
    expect(isPathWithinRoot(`${ROOT}/sub dir/worker`, ROOT, "linux")).toBe(true);
    expect(isPathWithinRoot(`${ROOT}-evil/worker`, ROOT, "linux")).toBe(false);
    expect(isPathWithinRoot("/home/runner/work", ROOT, "linux")).toBe(false);
    expect(isPathWithinRoot("/other/checkout", ROOT, "linux")).toBe(false);
    expect(isPathWithinRoot("relative/path", ROOT, "linux")).toBe(false);
    expect(isPathWithinRoot(ROOT, "relative/root", "linux")).toBe(false);
  });

  it("respects platform case semantics: linux sensitive, darwin/win32 insensitive", () => {
    expect(isPathWithinRoot("/Home/Runner/Work/Checkout", "/home/runner/work/checkout", "linux")).toBe(false);
    expect(isPathWithinRoot("/Users/Runner/Work/Checkout", "/users/runner/work/checkout", "darwin")).toBe(true);
    expect(isPathWithinRoot("C:\\Checkout\\sub", "c:\\checkout", "win32")).toBe(true);
    expect(isPathWithinRoot("C:\\checkout-evil", "C:\\checkout", "win32")).toBe(false);
    expect(isPathWithinRoot("D:\\checkout", "C:\\checkout", "win32")).toBe(false); // different drive
  });

  it("does not treat a lexical alias root as the canonical root (live layer realpaths first)", () => {
    // A symlinked lexical root must not match the canonical cwd; the scanner
    // realpaths the existing checkout root before comparing.
    expect(isPathWithinRoot("/private/var/checkout", "/var/checkout", "darwin")).toBe(false);
    expect(isPathWithinRoot("/private/var/checkout", "/private/var/checkout", "darwin")).toBe(true);
  });
});

describe("R2 Darwin ps snapshot parsing and candidate selection", () => {
  it("parses pid/ppid columns and preserves full-path comm values containing spaces", () => {
    const entries = parsePosixPsSnapshot(
      "  4242   100  /opt/homebrew/bin/node\n" +
      "  4243   100  /Users/runner/my app/node\n" +
      "garbage line without columns\n" +
      "  4244     1  node\n");
    expect(entries).toEqual([
      { pid: 4242, ppid: 100, comm: "/opt/homebrew/bin/node" },
      { pid: 4243, ppid: 100, comm: "/Users/runner/my app/node" },
      { pid: 4244, ppid: 1, comm: "node" }
    ]);
  });

  it("selects Node candidates by executable identity, excluding self and ancestors only", () => {
    const entries = parsePosixPsSnapshot(
      "  100     1  /sbin/launchd\n" +
      "  200   100  /usr/libexec/rosetta\n" +
      "  300   200  /opt/homebrew/bin/node\n" +   // ancestor chain member
      "  400   300  /opt/homebrew/bin/node\n" +   // self
      "  500   300  /opt/homebrew/bin/node\n" +   // sibling worker (not ancestor)
      "  600   300  /Users/runner/my app/node\n" + // spaces in path
      "  700   300  /usr/bin/python3\n" +
      "  800   300  notnode\n");
    const ancestors = ancestorPidSet(entries, 400, 300);
    expect([...ancestors].sort((a, b) => a - b)).toEqual([1, 100, 200, 300, 400]);
    const candidates = darwinNodeCandidates(entries, ancestors).map(e => e.pid).sort((a, b) => a - b);
    // Sibling 500 and spaced-path 600 remain candidates (baseline-relative
    // native control accounts for legitimate siblings); foreign 700/800 excluded.
    expect(candidates).toEqual([500, 600]);
  });

  it("stops the ancestor walk honestly on cycles and unobservable ancestors", () => {
    const cyclic = [{ pid: 1, ppid: 2, comm: "a" }, { pid: 2, ppid: 1, comm: "b" }];
    expect([...ancestorPidSet(cyclic, 1, 2)].sort()).toEqual([1, 2]);
    const missing = [{ pid: 5, ppid: 999, comm: "node" }];
    expect([...ancestorPidSet(missing, 5, 999)]).toEqual([5, 999]);
  });
});

describe("R2 Linux leak selection (executable identity + canonical ownership + honesty)", () => {
  const entry = (over: Record<string, unknown>) => ({
    pid: 4242, comm: "node", exe: "/usr/bin/node", cwd: ROOT, cmdline: ["node", "worker.js"], ...over
  });

  it("detects genuine Node processes by exe identity regardless of comm variation", () => {
    expect(selectLinuxLeaks([entry({ comm: "MainThread" })], ROOT)).toEqual([4242]);
    expect(selectLinuxLeaks([entry({ comm: "node" })], ROOT)).toEqual([4242]);
    expect(selectLinuxLeaks([entry({ exe: "/usr/bin/node (deleted)" })], ROOT)).toEqual([4242]);
    expect(selectLinuxLeaks([entry({ cwd: `${ROOT}/sub` })], ROOT)).toEqual([4242]);
  });

  it("rejects foreign executables even when comm or argv claims node", () => {
    expect(selectLinuxLeaks([entry({ exe: "/usr/bin/python3", comm: "node" })], ROOT)).toEqual([]);
    expect(selectLinuxLeaks([entry({ exe: "/usr/bin/notnode" })], ROOT)).toEqual([]);
  });

  it("rejects sibling-prefix cwd lookalikes and accepts exact cmdline path arguments only", () => {
    expect(selectLinuxLeaks([entry({ cwd: `${ROOT}-evil` })], ROOT)).toEqual([]);
    // cwd unobservable but an exact absolute checkout argument is present.
    expect(selectLinuxLeaks([entry({ cwd: null, cmdline: ["node", `${ROOT}/scripts/x.mjs`] })], ROOT)).toEqual([4242]);
    // Substring inside a longer argument is not an exact path argument.
    expect(selectLinuxLeaks([entry({ cwd: "/tmp", cmdline: ["node", `--file=${ROOT}/x.mjs`] })], ROOT)).toEqual([]);
    expect(selectLinuxLeaks([entry({ cwd: "/tmp", cmdline: ["node", `${ROOT}-evil/x.mjs`] })], ROOT)).toEqual([]);
  });

  it("fails explicitly for known relevant candidates with unobservable identity or ownership", () => {
    // comm suggests node but exe is unobservable: must not pass silently.
    expect(() => selectLinuxLeaks([entry({ exe: null, comm: "node" })], ROOT)).toThrow(/unavailable on linux/);
    // Established node identity with no observable ownership signal at all.
    expect(() => selectLinuxLeaks([entry({ cwd: null, cmdline: null })], ROOT)).toThrow(/unavailable on linux/);
    // cwd outside root but cmdline unobservable: cannot honestly clear.
    expect(() => selectLinuxLeaks([entry({ cwd: "/tmp", cmdline: null })], ROOT)).toThrow(/unavailable on linux/);
    // cwd unobservable, cmdline observable with no checkout argument: cannot clear.
    expect(() => selectLinuxLeaks([entry({ cwd: null, cmdline: ["node", "/tmp/x.js"] })], ROOT)).toThrow(/unavailable on linux/);
  });

  it("skips unrelated inaccessible processes without calling them owned or leak-free", () => {
    expect(selectLinuxLeaks([entry({ exe: null, comm: "bash", cwd: null, cmdline: null })], ROOT)).toEqual([]);
    expect(selectLinuxLeaks([entry({ exe: null, comm: null, cwd: null, cmdline: null })], ROOT)).toEqual([]);
  });

  it("compares against the canonical root (realpath applied by the live layer)", () => {
    const canonical = "/private/home/runner/work/Ether-Memories/Ether-Memories";
    expect(selectLinuxLeaks([entry({ cwd: canonical })], canonical)).toEqual([4242]);
    // The lexical alias is not the canonical root and must not match.
    expect(selectLinuxLeaks([entry({ cwd: canonical })], ROOT)).toEqual([]);
  });
});
