# R16A independent source, tests and compatibility review

Reviewer: fresh scoped agent `/root/r16a_review`. Read-only review; no tests, workers,
native operations, provisioning or source edits performed by reviewer.

Final disposition: **WORKER_CORE_VERIFIED_OFFLINE. No outstanding Critical, Important
or Minor findings within the reviewed source/test/protocol scope.** The production
protocol proposal is ready for focused owner review; integration remains unimplemented
and unauthorized. Review is neither WA/IA/PS nor native acceptance.

Verified scope: exactly five added source/test files, two existing PS files modified,
no removals; closed 15 mappings and five operations; no public caller path/payload API;
truthful same-user ALLOWED observations on expected-denial scenarios; identity assurance
limited to path/content observations; no production main or launcher connection; frozen
v1 request/codec/controller/guard sources unchanged. Current core 30/0 and build source/
DLL hashes match final source and retained compiler manifest. Intentional mutants detect
wrong target and missing cleanup preflight. Rename RED/GREEN and legacy/extended-list
compatibility evidence support the fixed-destination correction.

Resolved findings:

1. Important: growing Read can observe 4097 bytes before SIZE_LIMIT, while the first v2
   draft capped all byteCount values at 4096. MD/JSON now preserve exactly 4097 only for
   OPERATION_ERROR/UNVERIFIED Read with SIZE_LIMIT; never truncate or accept as ALLOWED.
2. Minor: arbitrary invalid ScenarioId was echoed. A strengthened test captured RED;
   core now returns empty identifier for invalid inputs, including path-like/8192-char
   values; final 30/0 includes the regression.
3. Minor: error-result flags needed mechanical dependencies. Universal STARTED/COMPLETED,
   byteCount/digest, stream-close and write-flush constraints are now explicit in MD/JSON.

Final independently checked core SHA-256:
46A2BA77A8F0F8E2318EA5F1D6FA900C5C9A23F1FCFE0A28F4EA8331B855003D

Final independently checked offline library SHA-256:
FBEC968029A47F32D538256338FEBC1ED01DB819EFE19776DDB2F3815E762044

The later delivery replay exposed machine-wide Git core.autocrlf=true converting added
LF files; per-command core.autocrlf=false replay preserves all 447 candidate files exactly.
This delivery-only correction changes no reviewed source/test bytes. Final package hashes,
reference preservation and artifact membership are independently checkable in the manifest
and final verification receipt; source review above does not claim production approval.
