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

## 5. Worker-exit verification (Darwin added)

`scripts/verify-test-worker-exit.mjs` now observes macOS via `ps` (explicit
columns) and `lsof` cwd, argument-array `execFile` only, excluding the checker
and its ancestors, skipping exited-process races, and reporting tool/permission
absence honestly as unavailable (never a false empty list). Windows and Linux
branches are unchanged. `tests/t5/worker-exit-negative.test.ts` is the
disposable-child negative control: it launches one test-owned Node child with
the checkout as cwd/identifying path, asserts the verifier reports it,
terminates only that child, and asserts a clean pass again.

## 6. CI matrix

`.github/workflows/ci.yml` now runs six jobs: Ubuntu + Windows + macOS × Node
22/24 (`fail-fast: false`). Windows-only native proof/recovery steps keep their
`runner.os == 'Windows'` guards. macOS qualification is pending actual CI
execution — no local "Mac passed" claim is made from a Windows machine.
