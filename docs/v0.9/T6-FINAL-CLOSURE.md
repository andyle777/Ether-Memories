# T6 FINAL CLOSURE — Cognitive Evolution candidate formally closed and frozen

Date: 2026-12-30 (Australia/Sydney) · Owner: Andy Le · Engineering lead: Kushina ·
Executor: Mistral Vibe (VS Code) · Independent reviewer: LeiaGPT

## 1. Owner acceptance

Andy Le accepts T6 under the established local-first product scope, retaining the
documented limitations of the standalone artifact-verification harness.

**Accepted engineering candidate checkpoint:**
`58b951ffa81b8a34520365141c1e82f84f643980`
(`fix(v0.9.0): close T6 independent review findings`, branch
`dev/v0.9.0-cognitive-evolution`, parent `ad3e799cec783239d0408d17062ba618631aa7d8`).

This closure document is published in a **separate documentation-only commit**;
that closure commit SHA is distinct from the accepted engineering candidate SHA
and is recorded in the T6 freeze completion packet (a committed document cannot
know its own commit SHA).

## 2. Independent verification vs local verification (distinct evidence classes)

- **LeiaGPT — independent remote inspection.** LeiaGPT independently inspected
  the actual job logs of CI run **#232**
  (https://github.com/andyle777/Ether-Memories/actions/runs/52736964400,
  head SHA `58b951ffa81b8a34520365141c1e82f84f643980`) and confirmed all six
  jobs passed. Per job: **84 test files, 1,535 passed, zero failed, one existing
  skip, zero leaked Node workers, 152 packed files, 37 public runtime exports,
  75 blocked internal modules**; packed-consumer and declaration verification
  passed; both Windows native recovery verification steps passed. No production
  runtime defect was established by the independent review.
- **Mistral Vibe — locally executed verification (SELF_REVIEW class).** Local
  engineering evidence on the verification host (win32, Node v24.19.0):
  full tracked suite in 13 nonoverlapping chunks — 84 files, 1535 passed,
  0 failed, 1 existing skip; typecheck/build/worker-exit (leaks `[]`)/toolchain
  exit 0; reproducible build (`dist/index.js` SHA-256
  `07e2bfbc1d2d872548e3f5b889eb6641c1ce561d1cffeb802f419219bb628908`);
  `npm pack` 152 files byte-identical integrity to the T6 record with
  `verify:packed` exit 0; both dependency audits exit 0 with zero
  vulnerabilities (fresh registry); Windows native proof negative controls
  exit 0; examples smoke exit 0 against both the repo build and an installed
  package. One unreproduced transient local test failure is preserved in
  `T6-VERIFICATION-RESULTS.json` (`t6r1CorrectiveIteration.fullSuite`).
  Local Windows evidence is engineering evidence, not Darwin/Linux proof; the
  six-job remote matrix is the platform qualification.

### CI run #232 job identities (all `success`)

| Job | Job ID | Conclusion |
|---|---|---|
| test (ubuntu-latest, 22) | 163220374687 | success |
| test (ubuntu-latest, 24) | 163220375561 | success |
| test (windows-latest, 22) | 163220375206 | success |
| test (windows-latest, 24) | 163220375551 | success |
| test (macos-latest, 22) | 163220375208 | success |
| test (macos-latest, 24) | 163220375484 | success |

Run URL: https://github.com/andyle777/Ether-Memories/actions/runs/52736964400
Job URL pattern: `…/runs/52736964400/job/<job-id>`.

## 3. Final finding dispositions (owner-recorded)

- **F02–F08: resolved** under the retained scope (evidence in
  `docs/v0.9/T6-R1-RESOLUTION-MATRIX.md` and the T6-R1 receipts).
- **F01: accepted with its documented limitation.** The standalone old-reader
  control verifies selected artifact identities and the candidate entry point,
  **not complete executable-tree authentication**. Separate whole-package
  provenance verification exists (`scripts/t6-produce-v080-fixture.mjs`
  authenticates the complete downloaded archive and binds the installed package
  to it byte-for-byte before any import). **Complete adversarial artifact
  authentication was not independently demonstrated and is not claimed.**

## 4. Package surface at the frozen candidate

- Product version **0.8.0** (package.json, lockfile root, `LIBRARY_VERSION`) —
  unchanged; the version bump is a T7 action only.
- 152 packed files; 37 named root runtime exports (released v0.8.0 baseline 35;
  `STORE_SCHEMA_VERSION_V04` from T1, `planLocalMemoryStore` from T5; T6/T6-R1
  add zero); 75 blocked internal paths; 32 durable facade members.
- Production `src/`, `package.json` and `package-lock.json` are byte-unchanged
  across the entire T6 + T6-R1 range (`772f747…..58b951f` diff is empty for
  those paths).
- Main branch remains at `1916df4dfd137c47ae5f31e46012eeef16b9311b`
  (the released v0.8.0 commit) — untouched.

## 5. Historical compatibility (accepted evidence)

CE-C01–C09 verified: sealed source-built v0.6 and npm-produced v0.7 masters
re-executed unchanged; the exact npm-produced **v0.8.0** fixture
(`tests/fixtures/t6-v080/`, archive SHA-256
`653d3a1fb347baa0b3c742c4f8aa0240fd8025c29cff32f11ba4f6b21907f214`, SHA-1
`56812faeef880855b187d05ac86346e903ddbbff`, matching the published release
receipt) reopens with exact IDs/state/receipts/retries; the actual released
v0.8.0 reader opens its v0.3 control and fail-closed rejects v0.4 with typed
`UNSUPPORTED_PERSISTENCE_FORMAT` (bytes unchanged); standalone v0.3 snapshot
migration into a new absent v0.4 destination preserves the source; corruption
negatives retain authority. All fixture masters re-verified byte-identical at
freeze time (8/8 hashes match sealed values).

## 6. Pre-freeze verification (executed 2026-12-30, read-only)

- Local HEAD == remote `dev/v0.9.0-cognitive-evolution` ==
  `58b951ffa81b8a34520365141c1e82f84f643980`.
- Tracked working tree clean (only the preserved excluded untracked items
  `github-sync-20261130/` and `v2 checkpoint•` remain, untouched).
- `docs/v0.9/T6-R1-CANDIDATE-MANIFEST.txt`: own SHA-256
  `1029a4a709754d44f0d37a7d1ab9ebb179a7c2f1d2b566fe3918d25cbda28394` matches
  the completion-packet record; all 15 listed entries re-verified
  byte-identical (15 OK, 0 BAD).
- Historical fixture hashes: 8/8 byte-identical to sealed values.
- Production source and dependencies unchanged (empty diff for
  `src/`, `package.json`, `package-lock.json` across `772f747…..58b951f`).
- Main branch identity unchanged; product version 0.8.0 in all three places.

## 7. Explicit residual limitations (preserved, not reopened)

1. **F01 limitation** (section 3): the standalone old-reader control is not
   complete executable-tree authentication; no claim of independently
   demonstrated complete adversarial artifact authentication is made.
2. Performance numbers are observations on an uncontrolled 4-core laptop with
   high run-to-run variance (ratios across three recorded runs: open
   0.641–2.110, mutations8 1.456–3.131, rotate 1.328–1.887, reopen
   0.971–1.850, queries100 0.798–1.524); no SLA or threshold is claimed; no
   benchmark determinism is claimed; raw per-sample arrays are retained
   externally with SHA-256 custody pointers (`T6-R1-BENCHMARK-EVIDENCE.md`).
3. Historical timing incidents preserved: three local 5000 ms contention
   timeouts in the T6 battery (passed on isolated recheck) and one
   unreproduced transient chunk failure in the T6-R1 battery (identical
   re-run passed; cause undetermined) — none were assertion failures.
4. CI history preserved: run #228 (T5 candidate) failed on macOS/Ubuntu-24
   before the T5 repairs; run #231 attempts 1–2 were infrastructure failures
   (only attempt 3 executed all six jobs); these records are immutable.
5. The v0.8 fixture lost-ACK scenario is an honest simulation (producer
   recorded the real result; the simulated caller discarded it), not a claimed
   native interruption; native interruption evidence is the Windows crash-probe
   harness (9/9 scenarios).
6. Windows strict durability fails closed by design (`DURABILITY_UNAVAILABLE`);
   explicit `recoverable` is the tested Windows contract. macOS/Linux strict
   runs use the canonical trusted temp-namespace contract; no F_FULLFSYNC or
   power-loss promise is made.
7. The diary-admission/graph-candidate-budget interaction observed while
   building the benchmark fixture remains a recorded observation, pinned by
   the T4/T5 suites, not root-caused in T6.
8. EAB host proposals are never applied automatically; no sandbox, encryption,
   authentication or prompt-injection-prevention claim is made across
   arbitrary third-party hosts; retention/GC is not secure erase.
9. Protected execution remains **DEFERRED / DISABLED / UNQUALIFIED**; production
   authority **DENIED**; activation **HOLD**.

## 8. Freeze declaration

T6 is formally **closed and frozen** at engineering candidate
`58b951ffa81b8a34520365141c1e82f84f643980` with CI run #232 all six jobs GREEN
under independent inspection. No runtime edits are permitted after freeze
without full revalidation. T7 (version bump, main integration, tag, release,
npm publication) is prepared in `docs/v0.9/T7-HANDOFF.md` and **has not been
executed**; it awaits separate owner authorization.
