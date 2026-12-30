# T6 — Historical Compatibility Matrix (v0.9.0 dev candidate)

Status: engineering candidate at base `772f747e70d91171fd7567fa0f9c83e20c977605`
(T5 corrective checkpoint, CI #230 six jobs GREEN). Product version remains
**0.8.0**; this matrix describes the unreleased v0.9.0 development candidate.
Evidence labels: VERIFIED (executed locally on win32/Node 24.19.0), REUSED
(existing sealed-master suite re-executed), OPT-IN (opt-in script evidence,
recorded in `T6-VERIFICATION-RESULTS.json`), CI-PENDING (requires owner-published
run).

## Producer / consumer paths (original T6 matrix §14.1 mapping)

| Path | ID | Decision / evidence | Status |
|---|---|---|---|
| approved v0.6 source-built → v0.9 | CE-C01 | Sealed master `tests/fixtures/t4-v060` (manifest SHA-256 `70cceae6…81ba8bb`, classification SOURCE_BUILT_V060 — never relabeled npm-produced). Existing suite `tests/historical-durable-compatibility.test.ts` re-executed unchanged: reopen, retained-history retries, changed-intent refusal, corruption negatives, legacy Core compatibility. | REUSED |
| exact v0.7 npm-produced → v0.9 | CE-C02 | Sealed master `tests/fixtures/t4-v070` (manifest SHA-256 `3c942dbe…73858be`, archive SHA-256 `aa9d978e…f3a89e4`, npm integrity `sha512-oKKkfs…NmOStNc1Fg==`). Same existing suite, unchanged masters, copy-only disposable runs. | REUSED |
| exact v0.8 npm-produced → v0.9 | CE-C03 | **New master `tests/fixtures/t6-v080`** produced by the actual released `ether-memories@0.8.0` npm artifact in an isolated scripts-disabled install. Artifact verified against the published release receipt: SHA-1 `56812faeef880855b187d05ac86346e903ddbbff`, SHA-512 `sha512-kLsCJOZ/fOT4lcXNTHN8Rn6aKp+YBBzSTgLrlexim7zOPTuHyocEqgsEYOX3A+9DCpMPDBcsoWXAVYcnXlRA2Q==`, tarball SHA-256 `653d3a1fb347baa0b3c742c4f8aa0240fd8025c29cff32f11ba4f6b21907f214`, tag `v0.8.0` → commit `1916df4dfd137c47ae5f31e46012eeef16b9311b`. Consumer suite `tests/t6/historical-v080-consumer.test.ts` (9 tests): whole-state/IDs/tip reopen with zero mutation while inspecting; historical exact retries return original committed effects with no appended bytes; labeled lost-ACK simulation retry returns the exact original result after candidate rotation + reopen; changed intent refused without receipt change; new valid legacy write succeeds; historical notes retain absence of v2 revision lineage. | VERIFIED |
| standalone v0.3 snapshot → v0.9 | CE-C04 | Genuine v0.8-produced v0.3 snapshot migrated into a fresh absent v0.4 destination: source SHA-256 identical before/after, representable fields preserved, only authorized v0.4 upgrade lineage added (`lineageOrigin: v0.3-schema-upgrade`, empty `revisions`), receipt `history: "snapshot-only"`. Existing migration custody suite (absent destination, competing creator, authority custody, strict defaults) re-executed. | VERIFIED + REUSED |
| new v0.9 data → older client | CE-C05 | Actual released v0.8.0 reader in a separate spawned process (isolated install): opens its own v0.3 control (state + tip match, bytes unchanged) and rejects the candidate v0.4 store with typed `UNSUPPORTED_PERSISTENCE_FORMAT` ("Unsupported schema or digest algorithm."), v0.4 bytes unchanged. No built-in old-reader imitation. v0.6/v0.7 new-store compatibility: explicitly unspecified/unsupported — no downgrade implied. | OPT-IN (script `scripts/t6-v080-old-reader-control.mjs`, result PASS) |
| v0.9 create/reopen/write/recover/rotate | CE-C06 | T1–T5 focused suites (revisions, lineage, eventAt, graph temporal intervals/evidence, exact receipts) plus T6-I01…I04 composition in `tests/t6/cognitive-lifecycle.test.ts`. | VERIFIED + REUSED |
| v0.9 migrated lineage history | CE-C07 | Destination store identity/lineage is new; no imported historical transactions or receipts (destination receipts directory empty at baseline); no inferred event dates or previous revisions; new explicit changes form new real history (tip advances, new receipt). Source preserved byte-identical. | VERIFIED |
| malformed/future/corrupt data | CE-C08 | v0.8-fixture checkpoint/WAL/receipt bit-flip negatives: typed rejection (`PERSISTENCE_CORRUPTION`/`RECOVERY_REQUIRED`), authoritative bytes unchanged. Existing corruption suites for v0.6/v0.7 re-executed. Windows native nine recovery/interruption cases remain in CI (unchanged). | VERIFIED + REUSED + CI-PENDING (six-job run) |
| v1 context/portable consumer | CE-C09 | v1 `buildMemoryContext` on the historical v0.8 store: schema `ether.memory_context.v1`, no v2-only `trace`, no revision/lineage/history leakage in the serialized projection; recall works. Portable v1 remains a documented lossy projection — not full fidelity. | VERIFIED |

## Migration durability invariants (preserved)

Original source read-only hash and identity; absent destination required;
competing creator refused; unsupported/rejected input refused; interruption
behavior unchanged (existing harnesses); checked close; lock authority;
incomplete state refusal; complete state recovery; exact representable fields;
final user identity; no fabricated transactions or receipts. Existing approved
migration is standalone v0.3 → NEW destination, never an in-place upgrade.

## Fixture custody

- Masters verified by SHA-256 before and after every test run; only disposable
  copies are opened; empty `.private`/`wal` directories recreated only in
  disposable copies (git cannot retain empty directories).
- Producer scripts are opt-in and reproducible: `scripts/t6-produce-v080-fixture.mjs`,
  `scripts/t6-v080-old-reader-control.mjs`, `scripts/t6-v080-old-reader-child.mjs`.
  Default tests consume sealed bytes offline; no live registry access in tests.
- No npm tarball, node_modules, executables, credentials, private paths or raw
  logs are committed. The sealed fixture is small synthetic data (6 files, 26,400 bytes ≈ 25.8 KiB).
- Observed released-artifact behavior recorded honestly: released v0.8.0 accepts
  `expiresAt`/`eventAt` as ISO strings at runtime (its d.ts declares `Date`);
  the producer uses the runtime-accepted form. This is a released-artifact
  quirk, not a candidate defect; no candidate change was made for it.
