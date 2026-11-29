# Consolidated remaining owner decisions

This is the single R11 register consolidating R10 P01-P10 and R9 OD-2 through
OD-6. R10 OD-1 is preserved as `COMPATIBILITY_ONLY_NON_WATCHDOG` for R8 release
scope. No entry below grants production provisioning, native activation, final
acceptance or release. Approvals in one category cannot satisfy another.

| Category | Current availability and verified identity | Missing decision / approval | Dependencies | Current state |
|---|---|---|---|---|
| **RQ — Requirements approval** | 69-row provisional reconciliation and 135 retained source records exist with hashes; original authoritative T3 matrix/adoption NOT_RECOVERED | Resolve D01-D07 below, then explicitly adopt a versioned prospective replacement or supply/authenticate the original matrix | R11-PA01-PA30, N01-N16, F01-F04, H01, P01-P03, U01-U07, C01 | NOT_ADOPTED for provisional scope; current owner instructions remain scoped and binding |
| **WA — Worker artifact approval** | Verified offline fixture, 130 reproduced dist outputs and 26 historical runtime pins are preserved; approved deployable native worker identity/version/hash/signing/dependency manifest NOT_PROVISIONED | Approve the exact production worker and deployment provenance; test fixtures/pins cannot substitute | R9 N01-N07/N15; R10 P01, OD-2 | NOT_PROVISIONED |
| **IA — Installation authority provisioning** | Offline authority mechanism/evidence exists; approved protected administrator-provisioned machine authority, bound installation/store identity and protection procedure NOT_PROVISIONED | Approve authority source, owner, identity and separate provisioning/validation scope; no provisioning occurs here | N01/N12-N14; R10 P03, OD-3 | NOT_PROVISIONED |
| **PS — Process-supervision configuration** | Fixed-process API/schema and validators exist; approved production budgets/request source, factory/native binding, Job/process/configuration/session owner and retry/reconciliation configuration NOT_PROVISIONED | Approve concrete configuration/ownership and separately scope any required existing-interface production binding; keep operation success eligibility absolute | N01-N11/N14-N15; R10 P04-P06, OD-4 | NOT_PROVISIONED; current production route denies authority before startup |
| **NV — Native validation authorization** | Frozen 16-row native matrix exists; approved host/runtime/architecture/account/permissions, native timing criteria and actual execution authorization NOT_PROVISIONED | Authorize a specific environment, artifact and bounded test/evidence scope only after its prerequisites; approval of values alone does not activate missing native binding | N01-N16 and adopted Phase A controls; R10 P02/P07-P09, OD-5/OD-6 | HOLD / NOT_PROVISIONED |
| **FA — Final acceptance authorization** | Scoped offline acceptance exists; complete adopted mandatory matrix, independent native evidence and complete FIX_005/FIX_006 acceptance do not exist | Independently reconcile all adopted mandatory results/dependencies, then record an explicit final acceptance decision | All applicable adopted rows, unresolved historical scope, native evidence and FIX_006 dependencies | NOT_GRANTED; FIX_005 BLOCKED, T3_ACCEPTANCE HOLD |
| **RA — Release authorization** | R9/R10 are evidence/readiness packages; no production release authorization exists | Separate explicit release authorization after applicable final acceptance and release gates; does not follow from RQ/WA/IA/PS/NV/FA alone | Release gates plus exact accepted source/artifact identity; no commit/push/merge/repin authorized here | NOT_AUTHORIZED |

## Requirements decisions for review

| ID | Exact unresolved question | Owner-reviewable disposition |
|---|---|---|
| D01 | Can the original matrix and adoption record be supplied/authenticated? | If unavailable, review this prospective replacement, resolve all open choices and explicitly adopt its exact version/hash. Do not label that adoption historical recovery. |
| D02 | Was legacy 500 ms compliance mandatory in original T3? | Preserve RED and current R8 compatibility-only scope. Supply any contrary clause and retain its blocker; otherwise explicitly decide prospective scope without inventing original exemption. |
| D03a | Were unauthorized delete and rename mandatory? | Recover the original inclusion/exclusion or explicitly decide their prospective inclusion and evidence. The pending addendum is not approval. |
| D03b | Must evidence prove the actor's original operation, or is a separate manager probe sufficient for a particular control? | Decide exact operation/outcome and trust scope, including read-open versus protected-byte retrieval, write access versus mutation and create target identity. |
| D04 | Is the bounded job-closure observation sequence sufficient? | Explicitly adopt the bounded contract or state a stronger required outcome and its evidence/feasibility. No unsupported global ownership or causation claim. |
| D05 | How do security FAIL, cleanup failure and aggregate RED/UNVERIFIED relate? | Resolve R11-C01 and preserve authenticated security violations independently of cleanup; lack of cleanup must still prevent overall GREEN. This is proposed semantic reconciliation, not an adopted amendment. |
| D06 | Does a recovered historical contract require LateAck root-cause closure? | Keep INSUFFICIENT_EVIDENCE and the failed/passing records. Preserve the R8/R10 conclusion only within its existing offline scope; assess any recovered explicit historical gate. |
| D07 | Which broader persistence/security and FIX_006 outcomes are mandatory for final T3? | Resolve original/adopted scope for public receipt hardening and legacy disclosure, Option A/B, read authorization, old-writer exclusion, pending visibility and delayed-I/O fencing. Do not select HEAD v2 or add infrastructure through this review. |

## FIX_005 and FIX_006 dependency boundary

FIX_005 still needs approved native worker/authority/configuration/ownership,
independent native lifecycle/deadline/group/IO/reconciliation evidence and final
mandatory gate mapping. Existing offline results remain preserved. Current
production source intentionally returns AUTHORITY_NOT_PROVISIONED; paperwork
alone cannot supply a missing production factory/native authority binding.

FIX_006 remains INCOMPLETE and unchanged. Historical specifications require
authentic manager/launcher/token context, reservation before inspection, atomic
publication and verifier consumption through the same coordinator, and violation
preservation. Their current native/trust/adoption evidence is incomplete. R11
does not certify those requirements satisfied, merge FIX_006 work into FIX_005,
or require redesign. If the adopted final contract needs FIX_006 evidence for
a native security claim, that evidence is a prerequisite to that claim. A
FIX_005 offline process PASS cannot establish it.

Unavailable identities, actual production configuration and execution approvals
remain NOT_PROVISIONED. No individual approver, artifact hash, production budget,
account, permission set or approval token has been invented.
