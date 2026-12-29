import { execFileSync } from "node:child_process";
import { closeSync, openSync, readSync, readdirSync, readFileSync, readlinkSync, realpathSync } from "node:fs";
import { fileURLToPath, pathToFileURL } from "node:url";
import { posix, resolve, win32 } from "node:path";

// Run after tests in an isolated checkout. Observe only; never kill or hide leaks.
// Exported for the T5 disposable-child negative control and the pure
// fixture-injection identity regressions; the CLI behavior below is unchanged
// when this file is run directly as a script.
//
// T5 corrective iteration (R2): process identity is established from the
// executable (Linux /proc/PID/exe, Darwin ps comm full path), never from the
// display name (comm) or argv alone. Ownership is proven by canonical
// containment (realpath of the existing checkout root; path.relative boundary,
// never substring). Known relevant candidates whose identity or cwd cannot be
// observed fail verification explicitly instead of passing silently.

/** Legitimate Node executable basenames on POSIX. Display names are not identity. */
export const NODE_EXECUTABLE_BASENAMES = new Set(["node", "nodejs"]);

/**
 * Establish Node executable identity from an executable path (POSIX flavor).
 * Accepts full paths (spaces preserved) and the documented " (deleted)" suffix
 * only when the remaining basename is a genuine Node executable. Returns the
 * accepted basename, or null when the path is not a Node executable.
 */
export function nodeExecutableBasename(exePath) {
  if (typeof exePath !== "string" || exePath.trim() === "") return null;
  let path = exePath.trim();
  if (path.endsWith(" (deleted)")) path = path.slice(0, -" (deleted)".length);
  const base = posix.basename(path);
  return NODE_EXECUTABLE_BASENAMES.has(base) ? base : null;
}

/**
 * Canonical containment: candidate is exactly canonicalRoot or an actual
 * descendant bounded by a path separator. Rejects sibling-prefix lookalikes,
 * relative paths, foreign roots and (on win32) different drives. Case folding
 * respects platform semantics: linux case-sensitive; darwin/win32 insensitive.
 * Both arguments must be absolute; callers canonicalize the existing root with
 * realpath before comparing (never realpath of an arbitrary candidate leaf as
 * an authorization decision).
 */
export function isPathWithinRoot(candidate, canonicalRoot, platform) {
  if (typeof candidate !== "string" || typeof canonicalRoot !== "string") return false;
  const flavor = platform === "win32" ? win32 : posix;
  if (!flavor.isAbsolute(candidate) || !flavor.isAbsolute(canonicalRoot)) return false;
  const fold = platform === "linux" ? (s) => s : (s) => s.toLowerCase();
  const relative = flavor.relative(fold(canonicalRoot), fold(candidate));
  if (relative === "") return true;
  if (relative === ".." || relative.startsWith(`..${flavor.sep}`)) return false;
  if (flavor.isAbsolute(relative)) return false; // different drive/root
  return true;
}

/**
 * Parse a `ps -axo pid=,ppid=,comm=` snapshot (POSIX). PID and PPID are the
 * leading integer columns; the remainder is the executable column, which may be
 * a full path containing spaces. Malformed lines are skipped.
 */
export function parsePosixPsSnapshot(psRaw) {
  const entries = [];
  for (const line of String(psRaw).split("\n")) {
    const match = line.match(/^\s*(\d+)\s+(\d+)\s+(.*)$/);
    if (!match) continue;
    const pid = Number(match[1]);
    const ppid = Number(match[2]);
    if (!Number.isInteger(pid) || pid <= 0 || !Number.isInteger(ppid) || ppid < 0) continue;
    entries.push({ pid, ppid, comm: match[3].trim() });
  }
  return entries;
}

/**
 * In-memory ancestor set (self + ppid chain) from one ps snapshot. Bounded by
 * the snapshot; a cycle or an unobservable ancestor stops the walk honestly.
 */
export function ancestorPidSet(entries, selfPid, selfPpid) {
  const byPid = new Map(entries.map(entry => [entry.pid, entry]));
  const ancestors = new Set([selfPid]);
  let parent = selfPpid;
  while (parent > 0 && !ancestors.has(parent)) {
    ancestors.add(parent);
    const entry = byPid.get(parent);
    if (!entry) break;
    parent = entry.ppid;
  }
  return ancestors;
}

/**
 * Darwin candidate selection: Node executable identity from the ps executable
 * column (full path or bare name), excluding self and ancestors. Sibling
 * processes are NOT excluded here; the native negative control is
 * baseline-relative to account for legitimate sibling test workers.
 */
export function darwinNodeCandidates(entries, ancestors) {
  const candidates = [];
  for (const entry of entries) {
    if (ancestors.has(entry.pid)) continue;
    if (nodeExecutableBasename(entry.comm) === null) continue;
    candidates.push(entry);
  }
  return candidates;
}

/**
 * Linux leak selection over observed /proc entries.
 * entries: [{ pid, comm, exe, cwd, cmdline }] where exe/cwd are strings or
 * null (unobservable), cmdline is an array of NUL-separated arguments, null
 * (unobservable) — entries for processes that vanished mid-scan are excluded
 * by the caller. Identity comes from exe only; comm is diagnostic. A
 * node-suggesting comm with unobservable exe, or an established Node identity
 * without a complete observable ownership picture, fails explicitly rather
 * than passing silently.
 */
export function selectLinuxLeaks(entries, canonicalRoot) {
  const leaked = [];
  for (const entry of entries) {
    const identity = nodeExecutableBasename(entry.exe);
    if (identity === null) {
      const commSuggestsNode = typeof entry.comm === "string"
        && NODE_EXECUTABLE_BASENAMES.has(posix.basename(entry.comm.trim()));
      if (entry.exe == null && commSuggestsNode) {
        throw new Error(`Worker-exit verification unavailable on linux: executable identity is unobservable for node-suggesting pid ${entry.pid}.`);
      }
      continue; // foreign executable, or unrelated inaccessible process
    }
    const cwdKnown = typeof entry.cwd === "string";
    const argsKnown = Array.isArray(entry.cmdline);
    if (!cwdKnown && !argsKnown) {
      throw new Error(`Worker-exit verification unavailable on linux: no ownership signal is observable for node pid ${entry.pid}.`);
    }
    const cwdOwned = cwdKnown && isPathWithinRoot(entry.cwd, canonicalRoot, "linux");
    const argOwned = argsKnown && entry.cmdline.some(arg =>
      typeof arg === "string" && posix.isAbsolute(arg) && isPathWithinRoot(posix.normalize(arg), canonicalRoot, "linux"));
    if (cwdOwned || argOwned) { leaked.push(entry.pid); continue; }
    if (!cwdKnown || !argsKnown) {
      throw new Error(`Worker-exit verification unavailable on linux: ownership is not fully observable for node pid ${entry.pid}.`);
    }
  }
  return leaked;
}

const PROC_CMDLINE_LIMIT = 64 * 1024;
const PROC_GONE = Symbol("proc-gone");

/** Bounded /proc/PID/cmdline read: array of arguments, null when unobservable
 *  (permission or possible truncation), PROC_GONE when the process vanished. */
function readProcCmdline(pid) {
  let fd;
  try { fd = openSync(`/proc/${pid}/cmdline`, "r"); }
  catch (error) {
    if (error.code === "ENOENT" || error.code === "ESRCH") return PROC_GONE;
    if (error.code === "EACCES") return null;
    throw error;
  }
  try {
    const buffer = Buffer.alloc(PROC_CMDLINE_LIMIT);
    const bytes = readSync(fd, buffer, 0, buffer.length, 0);
    if (bytes === buffer.length) return null; // possibly truncated: treat as unobservable
    return buffer.toString("utf8", 0, bytes).split("\0").filter(part => part !== "");
  } finally { closeSync(fd); }
}

/** Bounded re-observation of one Darwin PID: true when still present. */
function darwinPidObserved(pid) {
  try {
    const out = execFileSync("ps", ["-o", "pid=", "-p", String(pid)], { encoding: "utf8" });
    return out.trim() !== "";
  } catch (error) {
    if (error.status === 1) return false; // no such process: confirmed exited
    throw new Error(`Worker-exit verification unavailable on darwin: ps re-observation failed for pid ${pid}: ${error.message}`);
  }
}

export function findLeakedNodeProcesses(root) {
  const normalizedRoot = root.replaceAll("\\", "/").toLowerCase();
  const leaked = [];
  if (process.platform === "win32") {
    // Unchanged from the accepted T5 behavior (passed CI #228 on both Windows jobs).
    const raw = execFileSync("powershell.exe", ["-NoProfile", "-NonInteractive", "-Command",
      'Get-CimInstance Win32_Process -Filter "Name = \'node.exe\'" | Select-Object ProcessId,CommandLine | ConvertTo-Json -Compress'
    ], { encoding: "utf8" }).trim();
    const records = raw ? JSON.parse(raw) : [];
    for (const entry of Array.isArray(records) ? records : [records]) {
      if (entry.ProcessId !== process.pid && entry.CommandLine?.replaceAll("\\", "/").toLowerCase().includes(normalizedRoot)) leaked.push(entry.ProcessId);
    }
  } else if (process.platform === "linux") {
    // Canonical root: realpath of the EXISTING checkout (never of a candidate).
    const canonicalRoot = realpathSync(root);
    const ancestors = new Set([process.pid]);
    let parent = process.ppid;
    while (parent > 0 && !ancestors.has(parent)) {
      ancestors.add(parent);
      let stat;
      try { stat = readFileSync(`/proc/${parent}/stat`, "utf8"); }
      catch (error) {
        if (error.code === "ENOENT" || error.code === "ESRCH") break; // exited race while walking
        throw error;
      }
      parent = Number(stat.slice(stat.lastIndexOf(")") + 2).split(" ")[1]);
    }
    const entries = [];
    for (const value of readdirSync("/proc")) {
      const pid = Number(value);
      if (!Number.isInteger(pid) || pid <= 0 || ancestors.has(pid)) continue;
      let comm = null, exe = null, cwd = null;
      let gone = false;
      const observe = (read) => {
        try { return read(); }
        catch (error) {
          if (error.code === "ENOENT" || error.code === "ESRCH") { gone = true; return null; }
          if (error.code === "EACCES") return null; // unobservable; honesty rules apply downstream
          throw error;
        }
      };
      comm = observe(() => readFileSync(`/proc/${pid}/comm`, "utf8").trim());
      if (gone) continue;
      exe = observe(() => readlinkSync(`/proc/${pid}/exe`));
      if (gone) continue;
      cwd = observe(() => readlinkSync(`/proc/${pid}/cwd`));
      if (gone) continue;
      const cmdline = readProcCmdline(pid);
      if (cmdline === PROC_GONE) continue;
      entries.push({ pid, comm, exe, cwd, cmdline });
    }
    return selectLinuxLeaks(entries, canonicalRoot);
  } else if (process.platform === "darwin") {
    // One bounded ps snapshot with explicit columns; executable identity from
    // the comm column (full path on macOS), ownership from lsof cwd compared by
    // canonical containment. Argument arrays only; no shell interpolation.
    const canonicalRoot = realpathSync(root);
    let psRaw;
    try {
      psRaw = execFileSync("ps", ["-axo", "pid=,ppid=,comm="], { encoding: "utf8", maxBuffer: 16 * 1024 * 1024 });
    } catch (error) {
      throw new Error(`Worker-exit verification unavailable on darwin: ps failed: ${error.message}`);
    }
    const entries = parsePosixPsSnapshot(psRaw);
    const ancestors = ancestorPidSet(entries, process.pid, process.ppid);
    for (const candidate of darwinNodeCandidates(entries, ancestors)) {
      const pid = candidate.pid;
      let lsofRaw;
      try {
        lsofRaw = execFileSync("lsof", ["-a", "-p", String(pid), "-d", "cwd", "-Fn"], { encoding: "utf8" });
      } catch (error) {
        if (error.code === "ENOENT") {
          throw new Error("Worker-exit verification unavailable on darwin: lsof is not installed.");
        }
        // Exit 1 with empty stderr can be an exited-process race: verify with a
        // subsequent bounded PID observation before skipping. A live candidate
        // without lsof data fails honestly instead of passing silently.
        if (error.status === 1 && !String(error.stderr ?? "").trim()) {
          if (darwinPidObserved(pid)) {
            throw new Error(`Worker-exit verification unavailable on darwin: lsof returned no cwd for live node pid ${pid}.`);
          }
          continue;
        }
        throw new Error(`Worker-exit verification unavailable on darwin: lsof failed for pid ${pid}: ${error.message}`);
      }
      const cwdLine = lsofRaw.split("\n").find(line => line.startsWith("n/"));
      if (!cwdLine) {
        if (darwinPidObserved(pid)) {
          throw new Error(`Worker-exit verification unavailable on darwin: no cwd data for live node pid ${pid}.`);
        }
        continue; // confirmed exited between ps and lsof
      }
      const cwd = cwdLine.slice(1);
      if (!posix.isAbsolute(cwd)) {
        throw new Error(`Worker-exit verification unavailable on darwin: non-absolute cwd observed for node pid ${pid}.`);
      }
      if (isPathWithinRoot(cwd, canonicalRoot, "darwin")) leaked.push(pid);
    }
  } else throw Error(`Worker-exit verification is not implemented for ${process.platform}.`);
  return leaked;
}

// CLI entry: identical behavior to the pre-T5 script when run directly.
const invokedDirectly = process.argv[1] !== undefined
  && import.meta.url === pathToFileURL(resolve(process.argv[1])).href;
if (invokedDirectly) {
  const root = resolve(fileURLToPath(new URL("..", import.meta.url)));
  const leaked = findLeakedNodeProcesses(root);
  if (leaked.length) throw Error(`Node processes remain in the test checkout: ${leaked.join(", ")}`);
  console.log(JSON.stringify({ testWorkerExit: "passed", checkout: root, leakedNodeProcesses: leaked }));
}
