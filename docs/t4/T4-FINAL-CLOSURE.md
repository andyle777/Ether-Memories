# Trench 4 accepted and closed

**T4A: GREEN. T4B: GREEN. Trench 4: OWNER ACCEPTED AND CLOSED.**

The [final owner decision](OWNER-FINAL-T4-ACCEPTANCE.txt) accepts checkpoint
[e5d4fd77b949ce37009f409f9180d79bdaf78182](https://github.com/andyle777/Ether-Memories/commit/e5d4fd77b949ce37009f409f9180d79bdaf78182).
This is final acceptance of the delivered compatibility and snapshot-migration
scope, with the existing recorded limitations. It authorizes synchronization of
these closure records on the existing development branch, not a product release.

## Accepted evidence and exact identity

The accepted checkpoint has parent `ae0bc72bfd929d2cc87d8b3ab7579d0bf0617f6c`
and tree `23fe17d76df577756339781989a880837a75f4ff`. Its 31 changed files include
the implementation, regression tests, historical fixture provenance and the
original [closure dossier](T4-CLOSURE-DOSSIER.md),
[verification results](T4-VERIFICATION-RESULTS.json) and
[checkpoint manifest](T4-CHECKPOINT-MANIFEST.json).

[GitHub Actions CI run 50945986050](https://github.com/andyle777/Ether-Memories/actions/runs/50945986050)
completed successfully for that exact checkpoint:

| Runner | Node | Job | Observed result |
|---|---|---|---|
| Windows | 22.24.0 | [157273426066](https://github.com/andyle777/Ether-Memories/actions/runs/50945986050/job/157273426066) | PASS |
| Windows | 24.24.0 | [157273425501](https://github.com/andyle777/Ether-Memories/actions/runs/50945986050/job/157273425501) | PASS |
| Ubuntu | 22.24.0 | [157273426170](https://github.com/andyle777/Ether-Memories/actions/runs/50945986050/job/157273426170) | PASS |
| Ubuntu | 24.24.0 | [157273426226](https://github.com/andyle777/Ether-Memories/actions/runs/50945986050/job/157273426226) | PASS |

Each job reported 1,311 passing tests, zero failures and one existing skipped
diagnostic across 63 test files. Typecheck, build, test-worker cleanup,
toolchain verification and installed packed-consumer checks passed in all four.
The two Windows jobs each passed the native-proof negative controls, six
existing process-recovery cases and three migration interruption cases.
Both native reports identify the accepted SHA and a clean checkout.
The focused T4 acceptance comprises 12 historical compatibility and 39 migration
tests; these are included in the full suite, not an additional passing total.

The [structured acceptance](T4-FINAL-ACCEPTANCE.json) records committed blob and
SHA-256 identities, all four frozen binary identities and the retained Windows
artifact metadata. Existing Git text normalization is distinguished from raw
Windows worktree hashes. Fixture bytes remain pinned by `.gitattributes`.

## Acceptance meaning and retained limitations

T4A verifies historical durable reopen, original-producer state and provenance,
store identity, historical retries/receipts, rotation and corruption rejection
without rewriting old durable formats. T4B adds the explicit standalone snapshot
migration API through the existing canonical validation and initializer.
It preserves source bytes, refuses existing destinations, preserves every
representable supported field and creates an honest new durable lineage.
It does not synthesize historical transactions or receipts.

The original dossier and verification JSON retain their prepublication and
pending-acceptance wording as historical evidence. This later owner decision
and receipt control current status; earlier records have not been rewritten.

The following limitations remain part of acceptance:

- v0.6.0 fixtures are owner-approved `SOURCE_BUILT_V060` from the exact released
  source commit, not an unavailable historical npm artifact. Its Windows
  producer used modeled directory barriers; this is format-compatibility
  evidence, not native strict-durability qualification.
- Windows process-termination evidence supports explicit process-recoverable
  behavior. It does not establish power-loss durability, universal filesystem
  support or hard preemption of synchronous native calls. Strict default and
  fail-closed platform behavior remain unchanged.
- The pre-existing K12B poisoned-constructor diagnostic remains skipped. No new
  skip or reduced assertion was introduced.
- Historical development failures, original fixture generation rejections and
  the corrected private-archive test-discovery failure remain preserved.
- The protected Windows production-execution profile remains **DEFERRED,
  DISABLED and UNQUALIFIED**. Its adverse evidence is not recast as a pass.

## Foundation preservation and next work

Accepted Trenches 1–3, M1–M7 closures, original M8/AL/CP source and evidence,
durable formats, fixture masters and all four frozen executables remain intact.
This closure changes documentation only. Its
[verification](T4-FINAL-CLOSURE-VERIFICATION.json) checks conservation and reuses
the exact-source accepted CI evidence; no unchanged native security campaign
is repeated and no T5 implementation begins.

The next documents are the
[T5 acceptance-specification recovery](../t5/T5-ACCEPTANCE-SPECIFICATION.md) and
[T5 implementation plan](../superpowers/plans/2026-12-22-v080-t5-recovered-scope.md).
Their provenance/status must be read before treating any recovered text as an
implementation mandate. Older v0.7 T5 labels do not replace the v0.8 roadmap.

Continue on `dev/v0.8.0-t3-m8-production-candidate`. Main, package version,
tags and releases remain unchanged. No merge into main before Trench 7
completion and final v0.8 acceptance. No npm publication or release is authorized.

**Production authority DENIED. Activation HOLD.**
