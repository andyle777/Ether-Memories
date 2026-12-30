# T6-R1 — Independent review findings F01–F08 resolution matrix

Base checkpoint: `ad3e799cec783239d0408d17062ba618631aa7d8` (T6 published;
CI run #231, all six jobs GREEN per independent log inspection).
Scope: verification and documentation repair only. **Zero production `src/`
changes**, no new dependencies, no limit increases, no assertion weakening, no
CI job changes. Product version remains 0.8.0. Protected execution remains
DEFERRED / DISABLED / UNQUALIFIED; production authority DENIED; activation HOLD.

All evidence below was executed on the verification host (win32, Node v24.19.0)
on 2026-12-29/30. Local Windows evidence is engineering evidence, not
Darwin/Linux proof; six-job CI qualification on the published T6-R1 SHA is
PENDING (see completion packet).

| # | Original finding | Changed files | Corrective action | Executed evidence (exit code) | Remaining limitation | Independent review |
|---|---|---|---|---|---|---|
| F01 | Old-reader verification oracle could PASS on literal success flags | `scripts/t6-v080-old-reader-control.mjs` (rewritten), `scripts/t6-v080-old-reader-child.mjs` | New `evaluatePass()` derives PASS only from actual comparisons against trusted constants (reader 0.8.0, schema `ether.memory_store.v0.3`, archive SHA-256 `653d3a1f…`, SHA-1 `56812fae…`, SHA-512 `sha512-kLsCJOZ…`, rejection code `UNSUPPORTED_PERSISTENCE_FORMAT`) plus sealed-manifest dist identities and an operator-pinned candidate dist SHA-256; 7 predicates incl. unchanged bytes on both stores | Main control PASS (exit 0); self-test PASS (exit 0) — 13 deliberate oracle mutations all refused incl. a real tampered-install copy; substitution negative FAIL (exit 1, expected) — tampered `dist/index.js` detected precisely. Receipt: `docs/v0.9/T6-R1-OLD-READER-RECEIPT.md`. Re-verified in final battery: main exit 0, self-test exit 0 | Oracle constants are operator-pinned trusted inputs; the control runs on demand (offline), not in default CI | PENDING |
| F02 | Producer trusted an independently supplied directory; literal `npmDistShasumMatch: true` / `npmDistIntegrityMatch: true` | `scripts/t6-produce-v080-fixture.mjs` (rewritten) | Fail-closed flow: complete archive authenticated (SHA-256/1/512 vs trusted constants from the published release receipt / registry metadata) BEFORE any import; in-process tar reader; install↔archive byte binding both directions (138 files); dist identities vs the EXISTING sealed manifest; all flags are actual computed comparisons; default output is a disposable mkdtemp dir, master write requires explicit `--allow-master-out` | `--verify-only` PASS (exit 0); `--self-test` PASS (exit 0) — tampered tarball refused (hash mismatch), tampered install refused (`dist/index.js` bytes differ from archive), clean controls pass; disposable produce run exit 0 (6 ops, producerReopenVerified true); master fixture hashes unchanged before/after. Receipt: `docs/v0.9/T6-R1-PROVENANCE-RECEIPT.json` linking historical producer (`5511e553…`), repaired verifier (`5eaf9397…`), original fixture (`2d6f366e…`) and released artifact. Re-verified in final battery: verify-only exit 0, self-test exit 0 | Accepted master fixture NOT regenerated (by design); the sealed manifest's `producerScriptSha256` remains the original producer's provenance hash | PENDING |
| F03 | Public examples called durable methods on `EtherMemoriesCore`; no executable verification | `docs/v0.9/T6-EXAMPLES.md` (rewritten), `scripts/t6-examples-smoke.mjs` (new), `docs/v0.9/T6-R1-EXAMPLES-RECEIPT.md` (new) | Examples rewritten against the genuine async durable facade with typed `unwrap<T>(r: Result<T>)`, correct `await`/Result handling, genuine evidence refs, explicit v0.4 opt-in, correct platform durability config, checked close. New smoke script typechecks every ```ts fence with `strict: true` against the package PUBLIC declarations, emits with `noEmitOnError`, executes the emitted JS against the public entry | Repo smoke PASS (exit 0, 3/3 fences); installed-package smoke PASS (exit 0, 3/3) after `npm pack` (152 files) + `npm install --ignore-scripts` — installed `dist/index.js`/`dist/index.d.ts` SHA-256 byte-identical to repo build (`07e2bfbc…`/`850ee5e8…`). Two behavioral bugs reproduced and fixed during repair: explicit `expectedRevisionId: undefined` on a fresh note → `INVALID_INPUT`; reopening a v0.4 destination without `schemaVersion` → fail-closed `INVALID_INPUT` | EAB `prepare`/`execute` and the planner take `unknown` inputs (runtime-validated by design) so those calls are not declaration-checked; smoke executed locally on Windows only, not wired into CI | PENDING |
| F04 | Documented reopen ratio range `0.97–1.19` omitted the third recorded observation (1.850) | `docs/v0.9/T6-RELEASE-CANDIDATE.md`, `docs/v0.9/T6-VERIFICATION-RESULTS.json` (varianceNotice), `docs/v0.9/T6-R1-BENCHMARK-EVIDENCE.md` (new) | Range corrected to **0.971–1.850** (three recorded runs: 0.971 / 1.189 / 1.850); all five metric ranges restated precisely from the retained raw per-sample arrays (open 0.641–2.110, mutations8 1.456–3.131, rotate 1.328–1.887, queries100 0.798–1.524) | Recomputation from raw files executed; sanitized tables in `T6-R1-BENCHMARK-EVIDENCE.md` match the medians already recorded in `T6-VERIFICATION-RESULTS.json`; JSON re-validated (parse exit 0) | Timing observations only; uncontrolled 4-core laptop; no SLA claimed; no re-benchmarking performed | PENDING |
| F05 | Unsupported benchmark `deterministic: true` claim; raw-vs-summary sample ambiguity | `docs/v0.9/T6-VERIFICATION-RESULTS.json`, `docs/v0.9/T6-RELEASE-CANDIDATE.md`, `docs/v0.9/T6-R1-BENCHMARK-EVIDENCE.md` (new) | `deterministic: true` replaced with an explicit not-claimed statement (script records aggregate totals only, no per-sample equality assertions); "deterministic expected counts" → "recorded expected counts"; raw per-sample arrays documented as retained EXTERNALLY (private host paths) with SHA-256 custody pointers; medians-vs-raw distinction stated | Custody hashes computed and recorded (run1 `858ac127…`, run2 `9ef07285…`, run3 `c3d79a60…`, summary `349c431a…`); JSON re-validated (parse exit 0) | Raw files remain on the verification host only; they are not committed (by design, private paths) | PENDING |
| F06 | T6-I03 retry proof did not capture the original accepted result or post-maintenance baselines | `tests/t6/cognitive-lifecycle.test.ts` | I03 now captures the accepted result/revision identity, asserts immediate exact-retry normalized equality, and after rotate/GC/close/reopen captures state/tip/file-tree/revision-count baselines AFTER maintenance, then asserts retry normalized equality, original revisionId, unchanged revision count, unchanged tip, unchanged tree hashes, unchanged export state; changed-intent and stale guards preserved | `npx vitest run --dir tests tests/t6/cognitive-lifecycle.test.ts tests/t6/historical-v080-consumer.test.ts` exit 0 — 13/13 passed (4/4 cognitive-lifecycle incl. strengthened I03); full-suite chunk containing this file also exit 0 | Physical file hashes are intentionally NOT compared across rotation/GC (maintenance legitimately changes files); comparison is post-maintenance baseline vs post-retry | PENDING |
| F07 | Fixture logical size reported as 41,305 bytes / "41 KB" | `docs/v0.9/T6-VERIFICATION-RESULTS.json`, `docs/v0.9/T6-CLOSURE-DOSSIER.md`, `docs/v0.9/T6-COMPATIBILITY-MATRIX.md` | Independently recomputed from working-tree byte counts: 4331+10097+609+2878+6822+1663 = **26,400 bytes (≈25.78 KiB)**; all three documents corrected; JSON gains a `sizeNote` recording the correction | `sha256sum`/`ls -l` recomputation executed; all six fixture file hashes re-verified byte-identical to sealed values (exit 0) | None | PENDING |
| F08 | Cumulative public API history misattributed (both additions called "T5"); v0.3-vs-v0.4 distinction unclear | `docs/v0.9/T6-VERIFICATION-RESULTS.json` (apiAdditiveMap note), `docs/v0.9/T6-CLOSURE-DOSSIER.md`, `docs/v0.9/T6-RELEASE-CANDIDATE.md` (changelog) | Corrected history: `STORE_SCHEMA_VERSION_V04` introduced in **T1**, `planLocalMemoryStore` in **T5**, **T6 adds zero runtime exports**; released v0.8.0 baseline 35 → candidate 37 root exports; legacy v0.3 behavior unchanged by default, v0.4 capabilities additive explicit opt-in only (also stated in the examples API map) | `verify:packed` re-executed exit 0 confirming 37 named exports / 75 blocked / 32 facade members unchanged; JSON re-validated (parse exit 0) | None | PENDING |

## Fixture preservation (re-verified in the final battery, exit 0)

`tests/fixtures/t6-v080/` six files byte-identical to sealed values:
expected-snapshot.json `08386cbe…`, manifest.json `2d6f366e…`, store/HEAD
`a23973d0…`, checkpoint `e43a35f5…`, receipts `d7077630…`, wal `d69cb027…`.
Sealed masters `tests/fixtures/t4-v060/manifest.json` `70cceae6…` and
`tests/fixtures/t4-v070/manifest.json` `3c942dbe…` unchanged. No fixture was
regenerated or overwritten by the repaired producer.

## Final battery summary (2026-12-29/30, win32, Node v24.19.0)

- Focused: T6 vitest pair 13/13 exit 0; old-reader main+self-test exit 0;
  producer verify-only+self-test exit 0; examples smoke repo+installed exit 0.
- Full tracked suite, 13 nonoverlapping chunks, all 84 files: **1535 passed,
  0 failed, 1 existing skip** = CI #231 baseline + 0 net new vitest tests.
  One unreproduced transient failure recorded honestly (see
  `T6-VERIFICATION-RESULTS.json` → `t6r1CorrectiveIteration.fullSuite`).
- typecheck / build / verify:workers (leaks `[]`) / verify:toolchain: exit 0.
- `npm pack --json`: 152 files, byte-identical integrity to the T6 record;
  `verify:packed` exit 0 (37 exports, 75 blocked, T2–T6, declarations);
  tarball deleted after proof.
- `npm audit --omit=dev --json` and `npm audit --json`: exit 0, 0
  vulnerabilities, fresh registry.
- Windows native proof negative controls: exit 0. Crash-probe 9/9 evidence
  remains CI #231 (source unchanged since); re-qualified by the pending CI run.
- Secret/private-path scan of all 14 changed/new files: clean.
- `git -c core.whitespace=cr-at-eol diff --check`: exit 0. Plain
  `git diff --check`: exit 2, flagging only the intentionally CRLF
  `-text`-pinned producer script (tracked and modified in this iteration).

## Staging manifest (explicit; no `git add .`)

Modified: `docs/v0.9/T6-CLOSURE-DOSSIER.md`,
`docs/v0.9/T6-COMPATIBILITY-MATRIX.md`, `docs/v0.9/T6-EXAMPLES.md`,
`docs/v0.9/T6-RELEASE-CANDIDATE.md`, `docs/v0.9/T6-VERIFICATION-RESULTS.json`,
`scripts/t6-produce-v080-fixture.mjs`, `scripts/t6-v080-old-reader-child.mjs`,
`scripts/t6-v080-old-reader-control.mjs`, `tests/t6/cognitive-lifecycle.test.ts`.

New: `docs/v0.9/T6-R1-BENCHMARK-EVIDENCE.md`,
`docs/v0.9/T6-R1-EXAMPLES-RECEIPT.md`, `docs/v0.9/T6-R1-OLD-READER-RECEIPT.md`,
`docs/v0.9/T6-R1-PROVENANCE-RECEIPT.json`,
`docs/v0.9/T6-R1-RESOLUTION-MATRIX.md` (this file),
`docs/v0.9/T6-R1-CANDIDATE-MANIFEST.txt`, `scripts/t6-examples-smoke.mjs`.

Excluded (preserved untouched, never staged): `github-sync-20261130/`,
`v2 checkpoint•`, all historical backups, generated packages, local evidence.

## Boundaries preserved

Product version 0.8.0 (package.json, lockfile, LIBRARY_VERSION untouched);
main unchanged; no merge/tag/release/npm publication; no T7 work; no
protected-execution changes; T0 bounds, WAL/receipt framing, recovery
semantics, EAB consent model, 37 root exports / 32 facade members / 75 blocked
paths all unchanged; six CI jobs and Windows native controls untouched.

Checkpoint SHA: recorded in the completion packet (a committed document cannot
know its own commit SHA). CI qualification on that SHA: PENDING.
