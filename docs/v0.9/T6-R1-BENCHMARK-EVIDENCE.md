# T6-R1 — Benchmark evidence custody (F04/F05 corrections)

This receipt corrects the T6 performance evidence records (independent review
findings F04 and F05). It contains **sanitized** data only: no private absolute
host paths, no account identifiers. All timings are observations on an
uncontrolled laptop, not SLAs or thresholds.

## Method (unchanged from the T6 candidate record)

`scripts/t6-compare-benchmarks.mjs`, self-spawning `--worker` mode; released
`ether-memories@0.8.0` and the candidate in separate processes; identity
verified by entry path + SHA-256 (both report version 0.8.0 pre-release); same
host / Node v24.19.0 / win32 x64 / Intel i3-8145U 4 logical cores /
`recoverable` guarantee / same synthetic workload; 2 rounds × 2 samples per
side per run (4 samples per side per metric), alternating order; candidate on
default schema v0.3 for like-for-like legacy comparison. Entry SHA-256:
released v0.8.0 `fb5b1dabe4b1c1334a70fa898ebc16849d34c44afa5a8b3d7cd1bcc6a3a85551`,
candidate `07e2bfbc1d2d872548e3f5b889eb6641c1ce561d1cffeb802f419219bb628908`.

The benchmark script evolved across the three runs (the v2 fixture correction
described below); per-run script SHA-256: run1 `ea631b0272fbe86271c52bc6e7f7f5e207ec6f471373e502e1827a4bf3de9337`,
run2 `f4bedff5b6a8d765b3ba95956f56f1a050bf488ffa1b84cf4126379a49796d61`,
run3 `25f0124d75ba5a738077110b533507d0e764e8ddc2691a672004af9fea8e572d`.
Run timestamps (UTC): run1 2026-12-29T07:50:05Z, run2 2026-12-29T08:16:31Z,
run3 2026-12-29T08:33:33Z.

## F04 correction — all three recorded reopen observations

The previously documented reopen ratio range `0.97–1.19` omitted the third
recorded run. Recomputed from the retained raw per-sample arrays, the
candidate/v0.8.0 median ratios across all three runs are:

| Metric | run1 | run2 | run3 | Range (3 runs) |
|---|---|---|---|---|
| open | 2.110 | 0.641 | 0.990 | 0.641–2.110 |
| mutations8 | 3.131 | 1.456 | 1.755 | 1.456–3.131 |
| rotate | 1.887 | 1.328 | 1.447 | 1.328–1.887 |
| **reopen** | **0.971** | **1.189** | **1.850** | **0.971–1.850** |
| queries100 | 0.798 | 1.524 | 1.200 | 0.798–1.524 |

Underlying medians (ms), v0.8.0 → candidate: run1 open 373.866→788.699,
mutations8 4074.313→12755.619, rotate 435.869→822.462, reopen 333.420→323.637,
queries100 35.659→28.466; run2 open 415.237→266.092, mutations8
2914.804→4245.394, rotate 285.653→379.475, reopen 163.751→194.689, queries100
16.092→24.526; run3 open 308.199→305.029, mutations8 3442.818→6040.452,
rotate 393.509→569.239, reopen 212.340→392.726, queries100 20.555→24.656.
Each median is over 4 samples per side. Legacy-side correctness counters
matched between the two sides in every run: queryHits 800/800, exportBytes
4118/4118, noteCount 8/8.

## F05 correction — no determinism claim; raw-sample custody

- The unsupported `"deterministic": true` claim on the run3 v2 workload is
  **withdrawn**. The benchmark script records aggregate totals only
  (`fusionItemsTotal` 160, `fusionEdgesTotal` 10, `diaryItemsTotal` 40,
  `excerptCharsTotal` 335) and carries **no per-sample expected-count or
  equality assertions**, so no determinism claim is made. Run3 v2 medians
  (candidate only, 32 notes / 8 diaries / 8 edges, 10 iterations per metric,
  4 samples): Fusion v2 top-k 25.206 ms, EAB local excerpt 12.857 ms.
- Runs 1–2 v2 sections used a pre-fix fixture in which diary admission
  interacted with graph candidate budgets (edges 0); the fixture was corrected
  for run 3. Legacy sections of all three runs are unaffected. This
  diary/graph budget interaction remains a recorded observation, pinned by the
  existing T4/T5 suites, not root-caused in T6.
- **Raw vs summary**: `T6-VERIFICATION-RESULTS.json` records medians and
  ratios (summary observations). The raw per-sample arrays are retained
  **externally, not committed**, because they embed private absolute host
  paths. Custody pointers (SHA-256 of the external raw files, verification
  host temp directory):

| External raw file | SHA-256 |
|---|---|
| t6-bench.json (run1 raw) | `858ac127f4ecd4507f5adeb234b9901b0630194d3bc1907bde3ae4ee878b17ac` |
| t6-bench2.json (run2 raw) | `9ef07285718a18a0985ee839158cb43889900fe7c735311e112b623fd01e4aef` |
| t6-bench3.json (run3 raw) | `c3d79a6030bf610210e31337d5ffc7a45084bdeb60e51139541feeae0be92220` |
| t6-bench-summary.json (all three runs, raw samples) | `349c431aa007b63e07f3a70b0d3e2c4997784f5b0144053d8b726b84128557ba` |

  Byte-identical duplicate copies (`t6-bench-win.json`, `t6-bench2-win.json`,
  `t6-bench3-win.json`) share the same hashes. The sanitized tables above were
  recomputed from `t6-bench-summary.json` during T6-R1 and match the medians
  already recorded in `T6-VERIFICATION-RESULTS.json`.

## Preserved limitations

Run-to-run variance on this uncontrolled 4-core laptop is large (see ranges
above); the candidate write path carries the additional T1–T5 machinery; no
optimization was performed in T6 and no performance threshold is claimed.
Windows `recoverable` numbers are not comparable to macOS/Linux `strict`
numbers. `process.memoryUsage` samples are point-in-time RSS/heapUsed/
external/arrayBuffers, not peak or kernel charges; no forced GC.
