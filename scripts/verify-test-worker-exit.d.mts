/** Declarations for the T5 negative-control and identity-regression imports of
 *  the worker-exit verifier (scripts/verify-test-worker-exit.mjs). */

export interface PosixPsEntry { readonly pid: number; readonly ppid: number; readonly comm: string }
export interface LinuxProcEntry {
  readonly pid: number;
  readonly comm: string | null;
  readonly exe: string | null;
  readonly cwd: string | null;
  readonly cmdline: readonly string[] | null;
}

export declare const NODE_EXECUTABLE_BASENAMES: ReadonlySet<string>;
export declare function nodeExecutableBasename(exePath: unknown): string | null;
export declare function isPathWithinRoot(candidate: unknown, canonicalRoot: unknown, platform: string): boolean;
export declare function parsePosixPsSnapshot(psRaw: unknown): PosixPsEntry[];
export declare function ancestorPidSet(entries: readonly PosixPsEntry[], selfPid: number, selfPpid: number): Set<number>;
export declare function darwinNodeCandidates(entries: readonly PosixPsEntry[], ancestors: ReadonlySet<number>): PosixPsEntry[];
export declare function selectLinuxLeaks(entries: readonly LinuxProcEntry[], canonicalRoot: string): number[];
export declare function findLeakedNodeProcesses(root: string): number[];
