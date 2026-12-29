# T5 — Evidence-Assisted Bridge v2 and Platform Integration (v0.9.0 dev)

Owner-approved T5 addendum (2026-12-29). This document describes the additive,
opt-in surfaces only. Nothing here changes durable authority, store schema,
WAL/receipts, v1 adapters, or the T4 fusion defaults. Product version remains
0.8.0 until T7.

## 1. Runtime root surface (37 runtime exports)

- `planLocalMemoryStore(input)` — the ONE new root runtime function (36 → 37).
- `EvidenceBridgeV2` — type-only root export. The bridge factory
  (`createEvidenceBridgeV2` module function, `fingerprintSnapshot`) is internal
  and reachable only through the bound runtime method.
- New method on `EtherMemoriesCore` and the durable facade:
  `createEvidenceBridgeV2(): Result<EvidenceBridgeV2>` (facade 31 → 32 members).

## 2. Platform planner

```ts
const plan = planLocalMemoryStore({
  baseDirectory: "/absolute/base dir",   // caller-supplied absolute path
  storeName: "store_1",                  // 1–64 ASCII letters/digits/_/-
  durabilityGuarantee: "recoverable"     // optional; default "strict"
});
// plan.ok -> { platform, supported, directory, requestedGuarantee,
//              recommendedGuarantee?, recommendation, unavailableReason? }
```

- Pure string planning: no filesystem writes/probes, no env/secret lookups, no
  home scan, no default path creation. `directory` is a lexical `node:path`
  join — intent, never canonical/resolved identity or authority.
- Windows: `strict` reports `strict_unavailable_on_windows` (no silent
  downgrade); `recoverable` reuses the existing `assertWindowsRecoverablePath`
  validation (namespace/UNC/device/ADS/reserved-name/trailing-dot refusal).
- Linux/macOS: the strict-capable backend is the labeled candidate; a
  `recoverable` request uses the stronger strict backend per existing rules.
  macOS is advertised as a candidate only until an actual open succeeds.
- Other platforms: `supported: false` with `unsupported_platform`.
- The caller explicitly passes `plan.value.directory` (and chosen guarantee) to
  `openDurableEtherMemories`; the factory owns real directory identity.

## 3. Evidence bridge (EAB v2)

```ts
const bridge = core.createEvidenceBridgeV2();        // or durable facade
const plan = bridge.prepare({
  operation: "semantic_summary",                     // see matrix below
  allowOperation: true,                              // own data; required true
  query: { asOf: "2026-06-01T00:00:00Z", text: "alpha" }, // existing T4 input
  selectedCitations: ["note:abc"],                   // cites EMITTED by that query
  excerpts: [{ cite: "note:abc", start: 0, end: 40 }],    // optional portions
  capability: { profile: "structured", respondWith: "structured",
                callback: payload => ({ summary: "...", aliases: ["e1"] }) }
});
// plan.ok -> opaque frozen plan with a local preview (aliases e1..e16 -> cites)
const result = await bridge.execute(plan.value, {
  allowOperation: true, allowHostDisclosure: true, allowDegradedFallback: false
});
```

### Operations and the capability matrix

| Operation | local_excerpt | semantic_summary | query_reformulation | suggest_evidence_link | suggest_note_correction |
|---|---|---|---|---|---|
| Never invokes host | yes | no | no | no | no |
| Local fallback | deterministic excerpt | labeled local excerpt (NOT a model summary) | normalized approved query (≤1024) | none (unavailable) | none (unavailable) |
| text profile | n/a (never dispatched) | string ≤ maxOutputChars | string ≤ 1024 | rejected at prepare | rejected at prepare |
| structured profile | n/a | `{summary, aliases[]}` | `{candidate}` | `{links[{from,to,relation,rationale?}]}` | `{note, content}` |
| tool_proposal | n/a | envelope `ether_evidence_proposal` | same | same | same |
| local_inference | n/a | caller-declared text/structured | same | structured only | structured only |
| manual | preview only | capability_absent | capability_absent | capability_absent | capability_absent |

- Relations allowlist (suggestions only): `supports`, `contradicts`,
  `relates_to`, `derived_from`, `references`.
- Note corrections bind the captured head `expectedRevisionId` and local cite;
  historical aliases and head-less notes are refused. The bridge never applies
  its own proposals — acceptance is a separate explicit caller step through the
  existing `reviseMemory` mutation API (see CE-E10 tests).

### Consent, binding and staleness

- `execute` authorization booleans are own data; missing = false (denied).
  Operation denial is terminal: no capability read, no callback, no fallback.
  Disclosure denial never touches the capability; fallback only when explicitly
  allowed.
- Plans bind by object identity (WeakMap): forged, copied, consumed, discarded
  or cross-bridge plans fail closed. Preview and payload are frozen.
- Host payload carries only ephemeral aliases, kind/history, approved snippet
  text, operation and bounds — never raw IDs, digests, tips, paths, userId,
  trace or full context.
- Staleness: Core binds a canonical snapshot fingerprint; the durable facade
  binds the published generation object plus committed tip. Rechecked before
  dispatch and after async return; stale results are discarded honestly.
  Recorded precise policy: rotation republishes the identical generation+tip
  (T7 contract) and does not invalidate plans; any committed mutation does.
- The actual-current-state gate (real clock) re-validates active/expiry
  eligibility at prepare, dispatch and return — a caller-supplied past `asOf`
  can never extend real expiry or disclose deleted/archived/rejected state.

### Resources

Per runtime-bound bridge: ≤ 8 prepared plans, ≤ 4 unresolved dispatches;
timeout default 3000 ms (100–30000). A timed-out wait keeps the host slot until
the original promise settles; late results are discarded and cleanup decrements
once. `bridge.status()` is read-only. No child process or network resource is
launched by the bridge; a trusted host owns its own cancellation.

## 4. Profiles are contracts, not brands

`manual`, `text`, `structured`, `tool_proposal`, `local_inference` describe
payload/response contracts. No provider SDK, credential discovery, endpoint
fetching, MCP auto-connect, shell command or model invocation exists in the
library. A trusted application wraps its own API (remote or local model) in one
explicit callback; the same consent gates apply equally. Named vendors in the
dossier are documentation examples only — no live vendor connection is claimed
or certified by this library.

## 5. Worker-exit verification (Darwin added; R2 identity repair)

`scripts/verify-test-worker-exit.mjs` observes macOS via one bounded `ps`
snapshot (`pid=,ppid=,comm=`) plus `lsof` cwd, argument-array `execFile` only.
Process identity comes from the executable (Linux `/proc/PID/exe`, Darwin ps
executable column — a full path on macOS), never from the display name
(`comm`) or argv alone; the documented `" (deleted)"` suffix is accepted only
when the remaining basename is a genuine Node executable (`node`/`nodejs`).
Ownership is proven by canonical containment: `realpath` of the existing
checkout root, then a separator-bounded `path.relative` check (exact root or
actual descendant) with platform case semantics — never a substring, so
sibling-prefix lookalikes are rejected. Known relevant candidates whose
identity or cwd cannot be observed fail verification explicitly instead of
passing silently; exited-process races are confirmed by a subsequent bounded
PID observation. The scanner remains observe-only (no signals, no kills). The
Windows CIM branch is unchanged. `tests/t5/worker-exit-negative.test.ts` is
the disposable-child negative control: explicit bounded stdout readiness,
listeners installed before signaling, termination of only that child handle
with bounded escalation, and real close/exit verified (a timeout is never
proof of cleanup). `tests/t5/worker-exit-identity.test.ts` holds the pure
fixture-injection regressions (full paths, spaces, comm variation, foreign
executables, sibling prefixes, canonical-vs-lexical roots, honesty failures).

## 6. CI matrix

`.github/workflows/ci.yml` now runs six jobs: Ubuntu + Windows + macOS × Node
22/24 (`fail-fast: false`). Windows-only native proof/recovery steps keep their
`runner.os == 'Windows'` guards. Every job first runs the observe-only
`scripts/diagnose-temp-path.mjs` (raw vs canonical temporary-path basis,
ancestor lstat kinds — diagnostic only, never a gate). macOS jobs then run
`scripts/canonicalize-test-tmpdir.mjs`, which resolves the runner-owned
temporary base with `realpath`, creates one fresh `mkdtemp` child, verifies
separator-bounded containment, and exports it as `TMPDIR` via `GITHUB_ENV` for
all subsequent test/package processes. macOS qualification is established by
CI run #230 (all six Windows/Ubuntu/macOS × Node 22/24 jobs GREEN at the
accepted T5 corrective checkpoint `772f747`): both macOS jobs demonstrated
native strict write/reopen under the canonical explicit trusted test parent
with the existing filesystem barrier contract. No F_FULLFSYNC or physical
power-loss promise is made; Windows strict still fails closed by design and
Windows explicit recoverable remains the tested process-failure contract.

## 7. Canonical temporary-namespace contract (R1)

Durable-store admission (`FsDurableStore.pathChain` + `nodeDirectoryIO.kind`)
requires every ancestor of the store parent to lstat as a real directory and
stays fail-closed: a chain containing a symlink/junction alias is rejected
with `RECOVERY_REQUIRED` (activation not-attempted) and no writes. Some OSes
expose temporary directories through alias paths (macOS `/var` →
`/private/var`), so test fixtures created from a raw `os.tmpdir()` can fail
that admission even though the intended real directory is trustworthy.

Contract for callers and test harnesses: **select an explicit verified
canonical trusted base before planning or opening** — take a trusted existing
base (runner-owned temp, or the OS temp directory), resolve THAT base with
`realpath`, create one fresh owned child (`mkdtemp`), verify containment, and
use the child's canonical path. Never call `realpath` on a hostile or
caller-supplied store leaf and treat the result as authorized; the planner
(`planLocalMemoryStore`) performs no filesystem canonicalization and remains a
pure lexical planner — authority is decided only by the fail-closed open.
`scripts/canonicalize-test-tmpdir.mjs` implements this basis for CI (and
prints an `export TMPDIR=...` instruction for local macOS runs);
`scripts/verify-packed-consumer.mjs` allocates its trusted work directory the
same way. `tests/t5/temp-path-canonical.test.ts` demonstrates both directions
natively on every runner: alias-chain/leaf/parent rejection with zero writes,
and the full open/write/exact-retry/reopen/rotate flow on a canonical parent.
This is fixture portability, not support for arbitrary symlinked stores.
