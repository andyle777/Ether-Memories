# T6 Closure Dossier — Ether Memories v0.9.0 Cognitive Evolution

Status: LOCAL ENGINEERING CANDIDATE COMPLETE — owner review pending. CI and independent review pending.
Date: 29 December 2026 (Australia/Sydney) · Executor: Mistral Vibe (VS Code) · Owner: Andy Le

## 1. Starting point (verified read-only)

- Branch `dev/v0.9.0-cognitive-evolution`, HEAD `772f747e70d91171fd7567fa0f9c83e20c977605` (accepted T5 checkpoint, CI #230 six jobs GREEN: 82 files, 1522 passed, 0 failed, 1 existing skip).
- HEAD unchanged at completion; tracked tree had zero production `src/` modifications throughout T6. Git mutations performed by the executor: NONE.
- Product version remains 0.8.0. Protected execution remains DEFERRED / DISABLED / UNQUALIFIED; production authority DENIED; activation HOLD.

## 2. What T6 delivered

| Phase | Outcome |
|---|---|
| P1 historical compatibility | Exact `ether-memories@0.8.0` npm artifact fetched read-only; SHA-1/SHA-512 match the published release receipt; tag object peeled to commit `1916df4…`. New sealed fixture `tests/fixtures/t6-v080/` (6 files, 26,400 bytes ≈ 25.8 KiB) produced with the released public API only; consumer suite 9/9 PASS; actual released-v0.8.0 old-reader control PASS (opens v0.3 control, rejects v0.4 with typed `UNSUPPORTED_PERSISTENCE_FORMAT`, bytes unchanged). Sealed t4-v060/t4-v070 masters re-verified byte-identical. |
| P2 integrated lifecycle | `tests/t6/cognitive-lifecycle.test.ts` 4/4 PASS (T6-I01..I04); T6-I05 combined smoke added to the packed-consumer verifier. |
| P3 comparative performance | `scripts/t6-compare-benchmarks.mjs`, 3 paired runs, released vs candidate in separate processes identified by path+SHA-256. Observations only — high variance on the uncontrolled host; no thresholds, no optimization. Deterministic v2 workload counts in the post-fix primary run. |
| P4 security / API / docs | `npm audit --omit=dev` and `npm audit` both EXIT=0 with 0 vulnerabilities (fresh registry). Secret/private-path scan of candidate files clean. API additive map: 35 → 37 root exports (additions: `STORE_SCHEMA_VERSION_V04` introduced in T1 and `planLocalMemoryStore` introduced in T5; T6 adds zero runtime exports; legacy v0.3 behavior unchanged by default, v0.4 additive opt-in only), 32 facade members, 75 blocked paths. Docs: compatibility matrix, release-candidate guide with draft changelog + T7 handoff, examples, T5-INTEGRATION macOS status updated to CI #230, README development-preview block (clearly not released). |
| P5 verification | Full tracked suite chunked: 84 files, 1535 passed + 1 existing skip, 0 failed (3 contention timeouts at the 5000 ms default passed on isolated recheck; no assertion failures; zero src changes). build / verify:workers (leaks `[]`) / verify:toolchain all EXIT=0. Windows native proofs PASS: negative controls EXIT=0; crash probe 9/9 scenarios with native SIGKILL observed. `npm pack --json`: 152 files, version 0.8.0; `verify:packed` EXIT=0 (37 exports, 75 blocked, T2–T6 passed, declarations passed); tarball deleted after proof. Both `git diff --check` variants EXIT=0. |

## 3. Gate ledger (T6-G01..G08)

| Gate | Status | Basis |
|---|---|---|
| G01 scope | GREEN (local) | T0 D1–D8 preserved; no new subsystem; zero production src changes; additive tests/scripts/docs/fixture only. |
| G02 compatibility | GREEN (local) | CE-C01..C09 all PASS with real artifacts (see T6-VERIFICATION-RESULTS.json). |
| G03 integration/durability | GREEN (local) | T6-I01..I05 PASS; retained WAL/receipt/recovery/GC/lock/rotation suites GREEN; 9 Windows native proof cases PASS. |
| G04 security | GREEN (local) | Audits 0 vulnerabilities; consent/privacy/trust-boundary review unchanged (no src changes); secret scan clean. |
| G05 performance | GREEN (local, observational) | Comparative workload executed 3× with raw samples and ratios recorded; variance disclosed; no fabricated gains. |
| G06 packaging/API/docs | GREEN (local) | 152 packed files, 37 exports, 32 facade, 75 blocked, declarations passed, version 0.8.0 intact; candidate docs written. |
| G07 correctness matrix | CI_PENDING | Local 1535+1/0 failed; six-job CI must run on the owner-published commit. Predicted CI count: 1522 baseline + 13 net new = 1535 passed + 1 existing skip (prediction, not evidence). |
| G08 review/freeze | PENDING_REVIEW | SELF_REVIEW only; independent reviewer and owner freeze pending. |

## 4. Honest limitations

1. macOS/Linux: CI_PENDING — no native execution on this Windows host.
2. Independent review: INDEPENDENT_REVIEW_PENDING — this dossier is SELF_REVIEW.
3. Performance: uncontrolled laptop, high variance; observations only.
4. Lost-ACK fixture scenario is a labeled simulation, not native interruption evidence.
5. Diary-admission/graph-budget interaction observed in benchmark fixture construction; pinned by existing suites, not root-caused here.
6. First local chunked run swept untracked backup copies (runner missing `--dir tests`); discarded and re-run clean — recorded in T6-VERIFICATION-RESULTS.json.

## 5. T7 handoff (owner actions only)

1. Review the candidate diff, staging manifest and evidence packet (completion packet in the executor's final response; machine-readable evidence in `docs/v0.9/T6-VERIFICATION-RESULTS.json`; content-addressed inventory in `docs/v0.9/T6-CANDIDATE-MANIFEST.txt`).
2. Stage exactly the listed paths (no broad `git add .`), commit, push; run/confirm the six-job CI matrix on the exact commit.
3. Obtain independent review (Kushina/LeiaGPT) of the actual diff and CI logs.
4. Only after six-job GREEN + independent review: owner accepts the T6 freeze. T7 separately handles version bump (0.9.0), lockfile, final docs promotion, main integration, tag, npm publication and release receipt.

No runtime edits after freeze without revalidation. This dossier does not authorize T7.
