# T6-R1 F03 — Public examples repair receipt

Finding: `docs/v0.9/T6-EXAMPLES.md` called durable-only methods (`reviseMemory`,
`addGraphEdge`, mutationId-bearing `addDiaryEntry`) on the synchronous in-memory
`EtherMemoriesCore`, used incorrect `await`/Result handling, and had no
executable verification.

Corrective action (no production runtime change):

- Rewrote all three examples against the genuine asynchronous durable facade
  (`DurableEtherMemories`) with a typed `unwrap<T>(r: Result<T>)` helper, correct
  `await`, genuine evidence references, explicit v0.4 opt-in
  (`STORE_SCHEMA_VERSION_V04`), correct platform durability configuration
  (Windows `recoverable` / POSIX `strict`, canonical `fs.realpathSync(os.tmpdir())`
  base), and checked store closure.
- Added `scripts/t6-examples-smoke.mjs`: extracts every ```ts fence, typechecks
  it with the repo TypeScript compiler in **full strict mode** against the
  package's **public declarations** (`dist/index.d.ts`, bare specifier resolved
  via `paths` — no private internal imports), emits with `noEmitOnError`, then
  executes the emitted JavaScript against the public entry (`dist/index.js`)
  requiring exit 0.

Behavioral defects found and fixed while repairing (each reproduced before the
fix, not assumed):

1. A fresh note has `revisions: []`; passing an explicit
   `expectedRevisionId: undefined` is rejected `INVALID_INPUT`. The example now
   performs a first unguarded revision, then a guarded second revision using the
   real head `revisionId`, plus an exact-retry receipt-identity check.
2. Reopening a migrated v0.4 destination without `schemaVersion` fails closed
   (`INVALID_INPUT` — "The existing store uses a different schema; in-place
   schema conversion is forbidden"). The example now repeats the explicit v0.4
   opt-in on reopen, and the API-map prose documents this requirement.

## Executed evidence (2026-12-29, Windows 10/11 win32, Node v24.19.0)

Repo build (`node scripts/t6-examples-smoke.mjs .`) — exit 0, PASS, 3/3 fences
typecheck (strict) + execute. Verbatim output (SHA-256 of raw file
`b48c788b1564713de688e41bb347f67734c569f56da05cc7be755534242f7575`):

```json
{
  "result": "PASS",
  "fencesChecked": 3,
  "docsSha256": "f32d469fb4bfa1190aafe136d9c186a09a5ada9226c46812b623f299c41fc69c",
  "packagePublicEntrySha256": "07e2bfbc1d2d872548e3f5b889eb6641c1ce561d1cffeb802f419219bb628908",
  "packagePublicDeclarationsSha256": "850ee5e804379adfac6ce5770c02349b856fd8c3a6b317fdbd533fdbb420d9ec",
  "fences": [
    { "fence": 0, "typecheckExit": 0, "executeExit": 0, "ok": true },
    { "fence": 1, "typecheckExit": 0, "executeExit": 0, "ok": true },
    { "fence": 2, "typecheckExit": 0, "executeExit": 0, "ok": true }
  ]
}
```

Installed package (`npm pack --json` → 152 files, tarball integrity
`sha512-Sb7AZcyOsI/mV5G1eE6bGxOQ9INZhk5XZkNBCTqHpS8Soa/4qozcrEr1d8MVAXLFLHqPpy2hlh7Iy+CUrHG7HA==`
→ `npm install --ignore-scripts` into a disposable directory →
`node scripts/t6-examples-smoke.mjs <install>/node_modules/ether-memories`) —
exit 0, PASS, 3/3 fences. The installed `dist/index.js` SHA-256
(`07e2bfbc1d2d872548e3f5b889eb6641c1ce561d1cffeb802f419219bb628908`) and
`dist/index.d.ts` SHA-256
(`850ee5e804379adfac6ce5770c02349b856fd8c3a6b317fdbd533fdbb420d9ec`) are
byte-identical to the repo build, binding the installed-package evidence to the
verified candidate build. Raw output SHA-256
`0acbcf8e47b9dc0ca39ed9327ba00bdc2c9595ea6931bd50d5e341e1caecf471` (retained
externally; contains no private paths).

## Remaining limitations (honest scope)

- `planLocalMemoryStore(input: unknown)` and EAB `prepare`/`execute` take
  `unknown` inputs validated at runtime by design, so those specific calls are
  not declaration-checked; every typed facade call (open, addMemory,
  reviseMemory, addDiaryEntry, addGraphEdge, buildMemoryContextV2, getMemory,
  exportData, close, migrateStandaloneSnapshot) IS checked against the public
  declarations in full strict mode.
- The smoke was executed locally on Windows Node 24 (recoverable guarantee
  path). The POSIX strict path of the fences branches on `process.platform`
  and was not natively executed here; the smoke is a local verification script
  and is not wired into the six-job CI workflow in this bounded iteration.
- The examples smoke adds no vitest test cases; the 1,535-pass baseline is
  unchanged by F03.
