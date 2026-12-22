# R16B compatibility regression results

The isolated v2 codec passed 34 groups / 2,304 assertions. All 15 selectors preserve both structurally valid ALLOWED and actual ACCESS_DENIED observations independently of scenario expectations. Golden byte vectors and the context-digest vector are independently pinned. Every two-part request/result split round-trips. Truncation, trailing/duplicate frames, reserved/enum contradictions, association substitutions and terminal retries are rejected. Expire is an explicit caller signal, not a measured independent watchdog.

The unchanged v1 regression body passed all 16 checks. The unchanged in-memory CONTROLLED_WAIT exchange retained its 74-byte request, 71-byte result and PHASEA_READY diagnostic marker. Cross-version calls reject in both directions. No negotiation, downgrade, general execution or callback fallback was added.

The original worker-core regressions passed 30/0. Canonical C# compilation, all 163 PowerShell parses, release configuration guards, production authority denial and native factory denial passed. No worker launched. The standalone codec library has no exported types or entry point and is absent from the explicit canonical-loader list.

Typecheck/build passed. The full project suite in the new R16B worktree passed 61 files and 1,260 tests with one skipped, exit0 (526.34 seconds). Existing standard CI remains the unchanged project CI; codec/core/guard execution above is separate local Windows PowerShell evidence.

Seven isolated source mutations were all caught: swapped reason ordinals, removed run association, truncated overflow counts, accepted unknown flags, nonsticky feed failures, unchecked empty-digest/count contradictions and zero-padded truncation acceptance. Raw RED/GREEN/control logs remain private; summaries are in PROTOCOL-IMPLEMENTATION-VERIFICATION.json.

No operation/native timing campaign was repeated. Frozen legacy watchdog RED, LateAck INSUFFICIENT_EVIDENCE, raw timing evidence, consumed records and historical runtime pins were not changed. Protocol consistency does not establish authority, freshness across sessions, actual operation attribution or security acceptance.

Source patch replay: the three new source/test/runner files are byte-exact. Existing .gitattributes is content-equivalent after its declared CRLF-to-LF metadata normalization; its published blob and working-byte hashes are recorded separately. The initial inherited-autocrlf replay failure remains preserved.
