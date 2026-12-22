# FIX_005 remaining gates

R8 process supervision remains SOURCE_VERIFIED_OFFLINE and R9 remains
OFFLINE_FREEZE_READY. This map neither reopens completed source work nor marks
native acceptance complete. R9 admission remains SOURCE_GREEN_OFFLINE -- FROZEN.

| Gate / approval category | Requirement and evidence needed | Current state | Closure condition |
|---|---|---|---|
| G01 / RQ requirements | Exact prospective version, unchanged R11 provenance, all parent/child ballot choices and explicit adoption record | PENDING_OWNER_ADOPTION; historical closure NOT_ESTABLISHED | Owner approves consistent exact artifact hashes after resolving all 16 entries; a changed choice requires regenerated artifacts |
| G02 / WA worker | Approved fixed worker image/version/hash/signing, dependencies and deployment provenance | NOT_PROVISIONED; offline fixture and historical runtime pins are verified observations only | Separate approval of exact deployable artifact and identity; no synthetic fixture stands in for it |
| G03 / IA authority | Independently provisioned protected machine installation authority bound to validated installation/store | NOT_PROVISIONED | Separately authorized provisioning/readback, authority and store binding, substitution/restart/claim-preservation evidence |
| G04 / PS configuration and ownership | Designated caller/request source/session owner; actual process/Job/native factory binding; approved aggregate/attempt/cleanup parameters and retained-resource policy | NOT_PROVISIONED; current production interface returns AUTHORITY_NOT_PROVISIONED | Approved configuration/owners and separately reviewed binding work where needed; structural descriptors cannot supply authority |
| G05 / NV validation scope | Approved Windows host/runtime/architecture/account/permissions, artifact/scope, native timing/load criteria and explicit execution authorization | HOLD / NOT_PROVISIONED | Approval for that exact environment and test scope; RQ/WA/IA/PS approval does not authorize execution |
| G06 / N01-N16 native observations | Startup ACK; absolute success deadline; independent timeout; request/response; process exit; group accounting; pending IO; reconciliation; retry; consumed claims; installation and manager binding; terminal timeout; no fallback | UNVERIFIED; unchanged R9 readiness matrix and offline evidence preserved | Execute only when separately authorized and satisfy each adopted pass condition; do not infer cleanup or native timing from injected/same-user results |
| G07 / security/evidence dependencies | Adopted D03b/D04/D05 and D07 scope; required FIX_006 origin/coordinator/violation-retention outcomes | INCOMPLETE; scope and native evidence pending | Every security claim has sufficient independent evidence and authentic retained facts; incomplete cleanup blocks overall GREEN and cannot erase a security FAIL |
| G08 / FA final acceptance | Complete reconciliation of adopted mandatory outcomes, compatible result interpretation and explicit final acceptance authority | NOT_GRANTED; FIX_005 BLOCKED, T3_ACCEPTANCE HOLD | Independent evidence review then explicit owner acceptance; a ready draft or an eligible result is not acceptance |
| G09 / RA release | Exact accepted source/artifact identity and all applicable release gates with explicit release authority | NOT_AUTHORIZED | Separate release decision; no commit/push/merge/repin/release follows from any earlier approval |

## Preserved offline evidence

The exact R9 archive contains all 442 source files,130 reproduced dist outputs,
26 historical runtime artifacts, the separate offline worker fixture and frozen
admission, timing, historical failure and independent-review evidence. Existing
positive first-dispatch, persistent consumed-claim, installation A/B/A,
manager/permit, replay/race and claim-failure results remain preserved. No consumed
claim migration, deletion or reset is proposed.

The approved 100-trial normal sample and separate 30-trial controlled sample remain
unchanged. Targets remain median<=25 ms, p95<=50 ms, maximum<=100 ms and zero late
successes for the approved offline scope. Native criteria are NOT_PROVISIONED;
do not assign the campaign's1000/10000 ms budgets as production defaults.

The original 500 ms synchronous-watchdog regression stays RED. Runtime compatibility
label SYNCHRONOUS_INJECTED_NON_WATCHDOG remains unchanged; support classification
is COMPATIBILITY_ONLY_NON_WATCHDOG in R8 release scope. Fixed-process release
guards must not fall back. Historical mandatory status remains INSUFFICIENT_EVIDENCE.

LATE_ACK_ROOT_CAUSE remains INSUFFICIENT_EVIDENCE. The2673 ms failure and subsequent
passing observations retain their separate provenance. No additional offline
blocker was demonstrated in R8/R10, and no universal historical finding follows.

## Next boundary

Current authorized work is owner review/adjudication and evidence preservation.
Production binding work, provisioning and native validation need their own
separate scope and authorization. The present guard is intentionally closed;
completing paperwork alone does not implement or activate a production factory.
No blanket denial is offered as successful native/positive-dispatch acceptance.
