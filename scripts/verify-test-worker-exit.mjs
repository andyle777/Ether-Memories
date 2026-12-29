import { execFileSync } from "node:child_process";
import { readdirSync, readFileSync, readlinkSync } from "node:fs";
import { fileURLToPath, pathToFileURL } from "node:url";
import { resolve } from "node:path";

// Run after tests in an isolated checkout. Observe only; never kill or hide leaks.
// Exported for the T5 disposable-child negative control; the CLI behavior below
// is unchanged when this file is run directly as a script.

export function findLeakedNodeProcesses(root) {
  const normalizedRoot = root.replaceAll("\\", "/").toLowerCase();
  const leaked = [];
  if (process.platform === "win32") {
    const raw = execFileSync("powershell.exe", ["-NoProfile", "-NonInteractive", "-Command",
      'Get-CimInstance Win32_Process -Filter "Name = \'node.exe\'" | Select-Object ProcessId,CommandLine | ConvertTo-Json -Compress'
    ], { encoding: "utf8" }).trim();
    const records = raw ? JSON.parse(raw) : [];
    for (const entry of Array.isArray(records) ? records : [records]) {
      if (entry.ProcessId !== process.pid && entry.CommandLine?.replaceAll("\\", "/").toLowerCase().includes(normalizedRoot)) leaked.push(entry.ProcessId);
    }
  } else if (process.platform === "linux") {
    const ancestors = new Set([process.pid]);
    let parent = process.ppid;
    while (parent > 0 && !ancestors.has(parent)) {
      ancestors.add(parent);
      const stat = readFileSync(`/proc/${parent}/stat`, "utf8");
      parent = Number(stat.slice(stat.lastIndexOf(")") + 2).split(" ")[1]);
    }
    for (const value of readdirSync("/proc")) {
      const pid = Number(value);
      if (!Number.isInteger(pid) || pid <= 0 || ancestors.has(pid)) continue;
      try {
        if (!/^node(?:\b|js)/.test(readFileSync(`/proc/${pid}/comm`, "utf8"))) continue;
        if (resolve(readlinkSync(`/proc/${pid}/cwd`)) === root) leaked.push(pid);
      } catch (error) {
        if (!["ENOENT", "ESRCH", "EACCES"].includes(error.code)) throw error;
      }
    }
  } else if (process.platform === "darwin") {
    // T5: real observe-only Darwin branch. ps with explicit columns and lsof
    // cwd, argument-array execFile only (no shell, no untrusted interpolation).
    // Tool absence or permission failure is reported honestly as unavailable,
    // never as a false empty list. Exited-process races are skipped.
    const ancestors = new Set([process.pid]);
    let parent = process.ppid;
    while (parent > 0 && !ancestors.has(parent)) {
      ancestors.add(parent);
      let line;
      try {
        line = execFileSync("ps", ["-o", "ppid=", "-p", String(parent)], { encoding: "utf8" }).trim();
      } catch { break; } // exited-process race while walking ancestors
      const next = Number(line);
      if (!Number.isInteger(next) || next <= 0) break;
      parent = next;
    }
    let psRaw;
    try {
      psRaw = execFileSync("ps", ["-axo", "pid=,comm=,args="], { encoding: "utf8" });
    } catch (error) {
      throw new Error(`Worker-exit verification unavailable on darwin: ps failed: ${error.message}`);
    }
    for (const line of psRaw.split("\n")) {
      const match = line.trim().match(/^(\d+)\s+(\S+)\s+(.*)$/);
      if (!match) continue;
      const pid = Number(match[1]);
      const comm = match[2];
      const args = match[3];
      if (!Number.isInteger(pid) || pid <= 0 || pid === process.pid || ancestors.has(pid)) continue;
      if (comm !== "node") continue;
      // Checkout-owned: identifying checkout path in the command line, or the
      // process cwd inside the checkout (verified through lsof).
      let owned = args.replaceAll("\\", "/").toLowerCase().includes(normalizedRoot);
      if (!owned) {
        let lsofRaw;
        try {
          lsofRaw = execFileSync("lsof", ["-a", "-p", String(pid), "-d", "cwd", "-Fn"], { encoding: "utf8" });
        } catch (error) {
          if (error.code === "ENOENT") {
            throw new Error("Worker-exit verification unavailable on darwin: lsof is not installed.");
          }
          // Exit 1 with empty stderr: the process exited between ps and lsof
          // (race) — skip. Any stderr output means we could not honestly
          // inspect (e.g. permissions) — report unavailable, never a false pass.
          if (error.status === 1 && !String(error.stderr ?? "").trim()) continue;
          throw new Error(`Worker-exit verification unavailable on darwin: lsof failed for pid ${pid}: ${error.message}`);
        }
        const cwdLine = lsofRaw.split("\n").find(l => l.startsWith("n/"));
        if (cwdLine && resolve(cwdLine.slice(1)) === root) owned = true;
      }
      if (owned) leaked.push(pid);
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
