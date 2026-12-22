# FIX_006 dependency map

FIX_006 remains INCOMPLETE and unchanged. This map uses the retained R11
specifications and inspected existing result schema; it authorizes no repair,
porting, new coordinator, LIVE activation or native test.

| Existing R11 requirement | Required outcome if adopted for a final claim | Dependent claims | Current evidence and limit | Required decision / verification |
|---|---|---|---|---|
| R11-F01 | Real manager/launcher context registered once; reserve before child-token inspection; keep pending/completed within the existing approved capacity; publish against the same reservation; verifier consumes the same authority | Authentic token/actor binding and original-operation security results; adopted production integration | Historical CONT4-R7B-B2 specification and current source records exist; standalone coordinator/source PASS is not production integration or LIVE proof | D07.F006 / D07.PI; later exact-context, capacity/concurrency, abort/cleanup and same-owner publication/verifier tests after separate authorization |
| R11-F02 | Reject synthetic/reconstructed/wrong-origin/unreserved LIVE records; bind actual acquisition, process identity/creation and relevant token-instance facts | Phase A identity/token/actor controls and every claimed original native operation | Source guards/provenance records are retained; no R12 claim of complete native enforcement or resistance to arbitrary equivalent manager authority | D03b / D07.F006; original context, stale/replay/substitution, token identity and verifier-origin checks in the adopted trust model |
| R11-F03 | Authenticate and durably retain exact pre-cleanup observations before cleanup; reject stale/replayed/altered evidence and independently verify restart recovery | Recheckable security findings and any accepted post-failure adjudication | Historical requirement/review records exist; hashes identify bytes but alone do not authenticate producer authority or prove durability | D05 / D07.F006; approved trust/persistence boundary, authentic pre-cleanup evidence, injected failures/restart and authorized native corroboration |
| R11-F04 / R11-C01 | Security FAIL survives cleanup failure/exception and verifier restart; cleanup remains separate; later cleanup cannot erase failure | Adverse security-control preservation, truthful final acceptance and safe cleanup ownership | Existing final.v1 aggregate status may be UNVERIFIED while adverse per-control facts remain; end-to-end authenticated durable retention still needs proof | D05; schema-compatible truth table, genuine violation/cleanup-exception/restart controls, changed-provenance rejection and later-cleanup monotonicity |
| R11-U04 / R11-PA22-PA24 | Evidence is sufficient for the exact original actor-operation claim, distinct from a separate manager probe | Read/write/create and, if included, delete/rename claims | Historical map explicitly distinguishes original actor requests and separate witness operations; no stronger claim is inferred from a successful probe | D03b, D03a.DELETE/RENAME; separately approved operation-specific observations and negative controls |
| R11-U05 / R11-PA13 | Adopted bounded job-closure proof is correlated and retains limitations/negative outcomes | jobClosure and process/Job cleanup claims | Proposed inner-job clarification remains unadopted; a close receipt or sampled handle count is supporting evidence only | D04; independent wait/exit/resource evidence and missing/failed/duplicate-handle/survivor controls |
| R11-U03 / R11-U07 | Explicit protected-operation, visibility, delayed-I/O, old-writer and production perimeter | The corresponding broader T3 acceptance claims | Historical terms/proposals exist; no complete original authority was recovered and no specific architecture is selected | Individual D03a and D07 children; scope adoption first, then separately authorized engineering only if a demonstrated need exists |

## Relationship to FIX_005

Keep FIX_005's exact verified admission/controller/transport/reconciliation source
frozen. Its process lifecycle evidence can be assessed in an explicitly scoped
future native campaign if separately authorized. It does not by itself establish
trusted original-operation or LIVE evidence, atomic coordinator integration or
authenticated durable violation retention.

The recommended prospective contract requires the particular F01-F04 outcomes
on which an adopted security claim relies. It does not make unrelated FIX_006
research backlog a prerequisite to preserving R9 offline readiness, and does not
declare full FIX_006 complete. Choosing to defer a dependency means deferring the
affected security claim; it cannot convert that claim to PASS.

## Result compatibility

The inspected FIX_006 PhaseA.Verdict.ps1 is byte-identical to the frozen R9 file
(SHA-256 0E4CBACDAB5607C0BFF6030703E749545F4C3191A981EE7E59EECBC589BC5025).
The final.v1 report has exactly 15 fields and the provisional policy exactly 30
cases. Do not add the three conceptual D05 axes as new production fields, put
ELIGIBLE/BLOCKED into status, or append delete/rename/R11 IDs to cases silently.
Supporting annexes and the owner gate map carry the broader prospective scope.
Any demonstrated representation gap must receive a separate minimal compatibility
review; no schema change is authorized or assumed necessary here.

All existing evidence, including durable violation artifacts wherever retained,
stays unchanged and referenced by its original identity. The review annotation is
not a replacement receipt and creates no authentication or durability. Missing
native/trust evidence remains UNVERIFIED. NV, FA and RA approvals stay separate.
