# M8 scope rationalisation — 2026-12-20

M8 PARTIAL; production DENIED; activation HOLD. Classification is not a waiver.

## Controlling scope

`SECURITY.md` and package.json describe civilian-grade local memory primitives. Callers supply OS permissions, authentication/service boundaries when needed, and disclosure controls. R13 adopted the exact 69-row R12 prospective contract; its 16 owner selections and later approved M8 profile/evidence contracts remain binding. Later source approvals and hash-mode selection do not approve production deployment. Historical candidate/pending labels are not the current source status.

P0 means essential memory integrity/confidentiality/data-loss prevention. P1 means essential correctness/reliability/supported compatibility. P2 means additional high-assurance deployment hardening. P3 means redundant, superseded or disproportionate *additional work*, not permission to discard historical evidence. The same mechanism may be P2 for the local-library product and essential correctness once its protected-worker feature is enabled.

All 69 adopted rows are mapped exactly once below: {'P1': 31, 'P3': 2, 'P2': 28, 'P0': 8}. Machine-readable records in M8-VERIFICATION-RESULTS.json contain exact adopted wording, supporting contract, affected source, consequence, verified scope and amendment requirement for every row. No new adopted IDs or milestones were added.

## Proposed deferrals and security implications

| Proposed disposition | Security implications and affected deployments | Existing contract amendment? |
|---|---|---|
| Defer protected Windows worker/deployment as a disabled optional feature | No claim of privileged/protected file execution or isolation from a different local actor. Suitable only for the documented local library boundary, with application/OS access control. Any multi-principal service or protected-worker deployment still needs its required controls. Preserve source/tests and all adverse evidence. | **Yes**: R13 native/PA/F/U obligations and profile §§1–4/WA/IA applicability must be explicitly scoped; cannot mark existing tests accepted. |
| Defer production execution-authorization keys and independent child verification deployment | No authenticated cross-process dispatch claim. Keep all production dispatch denied; do not replace it with caller tokens/booleans or another trust protocol. Impacts enabled protected-worker deployment, not ordinary in-process memory use. | **Yes** for the adopted production handoff/profile acceptance scope; the CP source approval is retained. |
| Defer production signed security evidence, independent cold verifier/current inventory and protected FAIL custody | No independently authenticated/tamper-or-rollback-resistant security-attestation/recovery claim against a writer with equivalent rights. Preserve ordinary WAL/receipt durability, validation, adverse observations and fail-closed unknowns. Impacts adversarial multi-principal/compliance evidence deployments. | **Yes**: F03/F04/C01/U04/U07 and companion §§3–6; never defer core crash recovery/data integrity. |
| Defer profile-specific storage/key-provider/native-overhead and strict latency certification | No certified aggregate physical-memory, durable evidence-retention capacity or latency percentile guarantee for that profile. Keep hard logical caps, original deadlines, no late success and uncertain ownership. Impacts high-concurrency protected-worker deployments. | **Yes** for adopted reporting targets/PS claims removed from retained scope; P0/P1 bounds remain. |
| Do not require a VM, VirtualBox, rented host or permanent privileged runtime account for the library | No new isolation claim; existing native Windows contract already permits local fixtures. Disposable provisioning is not installed production architecture. | **No**: VM detour was preferred/cancelled, not normative; any future actual provisioning still requires existing authorization. |
| Do not add mandatory Authenticode on top of approved hash/protected-deployment mode | Artifact identity and protected deployment remain required if feature retained; signer identity remains null. No signature equivalence is claimed. | **No**: profile §2 already permits this mode and owner selected it; final WA remains pending. |
| Do not demand global last-handle uniqueness, hard preemption of in-flight synchronous native calls, erased-WAL complete-history proof, or reopen old LateAck root-cause searches | Preserve actual limitations and adverse results; do not advertise those stronger guarantees. These are not replaced by synthetic success. | **No** for already excluded claims: U05/U06/H01 and handoff deadline limitation. Any change to an actual adopted promise still requires explicit amendment. |
| Retire stale duplicate descriptions of missing Main/acquisition ownership | Current source supersedes blanket absence descriptions; original historical documents remain unchanged and linked. | **No** for factual status correction; no acceptance requirement is waived. |

## Row-by-row disposition

The normative citation for every row is the same ID in `../f5d-r12/T3-PROSPECTIVE-ACCEPTANCE-v1.0.csv`, adopted by `../f5d-r13/T3-PROSPECTIVE-ACCEPTANCE-v1.0-ADOPTION.md`. Exact source paths and full consequences are in the JSON; group abbreviations below are descriptive labels, not additional requirements.

| Existing row | Class | Affected source / practical consequence | Recommended disposition |
|---|---|---|---|
| R11-A01 | P1 | Adoption/plan: wrong scope or evidence loss | Keep; verify within retained scope |
| R11-A02 | P1 | Adoption/plan: wrong scope or evidence loss | Keep; verify within retained scope |
| R11-A03 | P3 | Adoption/plan: wrong scope or evidence loss | Retain; no new historical campaign |
| R11-A04 | P1 | Adoption/plan: wrong scope or evidence loss | Keep; verify within retained scope |
| R11-A05 | P1 | Adoption/plan: wrong scope or evidence loss | Keep; verify within retained scope |
| R11-A06 | P1 | Adoption/plan: wrong scope or evidence loss | Keep; verify within retained scope |
| R11-A07 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope; preserve essential part, scope optional part explicitly |
| R11-PA01 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA02 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA03 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA04 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA05 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA06 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA07 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA08 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA09 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA10 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA11 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA12 | P1 | Native owner/fixture: wrong object, result or cleanup | Keep; verify within retained scope |
| R11-PA13 | P1 | Native owner/fixture: wrong object, result or cleanup | Keep; verify within retained scope |
| R11-PA14 | P1 | Native owner/fixture: wrong object, result or cleanup | Keep; verify within retained scope |
| R11-PA15 | P1 | Native owner/fixture: wrong object, result or cleanup | Keep; verify within retained scope |
| R11-PA16 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA17 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA18 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA19 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA20 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA21 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA22 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA23 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA24 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA25 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA26 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-PA27 | P1 | Native owner/fixture: wrong object, result or cleanup | Keep; verify within retained scope |
| R11-PA28 | P1 | Native owner/fixture: wrong object, result or cleanup | Keep; verify within retained scope |
| R11-PA29 | P1 | Native owner/fixture: wrong object, result or cleanup | Keep; verify within retained scope |
| R11-PA30 | P1 | Native owner/fixture: wrong object, result or cleanup | Keep; verify within retained scope |
| R11-N01 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N02 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N03 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N04 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N05 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N06 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N07 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N08 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N09 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N10 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N11 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N12 | P0 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N13 | P0 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N14 | P0 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N15 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-N16 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-F01 | P2 | M5/M7/M8 evidence: false or lost security conclusion | Propose profile-only deferral; amendment required |
| R11-F02 | P2 | M5/M7/M8 evidence: false or lost security conclusion | Propose profile-only deferral; amendment required |
| R11-F03 | P2 | M5/M7/M8 evidence: false or lost security conclusion | Propose profile-only deferral; amendment required |
| R11-F04 | P2 | M5/M7/M8 evidence: false or lost security conclusion | Propose profile-only deferral; amendment required |
| R11-P01 | P0 | Core memory/receipt/recovery: data loss, wrong mutation or disclosure | Keep; verify within retained scope |
| R11-P02 | P0 | Core memory/receipt/recovery: data loss, wrong mutation or disclosure | Keep; verify within retained scope |
| R11-P03 | P0 | Core memory/receipt/recovery: data loss, wrong mutation or disclosure | Keep; verify within retained scope; preserve essential part, scope optional part explicitly |
| R11-H01 | P0 | Core memory/receipt/recovery: data loss, wrong mutation or disclosure | Keep; verify within retained scope; preserve essential part, scope optional part explicitly |
| R11-U01 | P1 | Adoption/plan: wrong scope or evidence loss | Keep; verify within retained scope |
| R11-U02 | P1 | Adoption/plan: wrong scope or evidence loss | Keep; verify within retained scope |
| R11-U03 | P2 | Native owner/fixture: wrong object, result or cleanup | Propose profile-only deferral; amendment required |
| R11-U04 | P2 | M5/M7/M8 evidence: false or lost security conclusion | Propose profile-only deferral; amendment required |
| R11-U05 | P1 | Manager/M1/M6/transport: late, replayed or wrong-context operation | Keep; verify within retained scope |
| R11-U06 | P3 | Adoption/plan: wrong scope or evidence loss | Retain; no new historical campaign |
| R11-U07 | P0 | Core memory/receipt/recovery: data loss, wrong mutation or disclosure | Keep; verify within retained scope; preserve essential part, scope optional part explicitly |
| R11-C01 | P1 | M5/M7/M8 evidence: false or lost security conclusion | Keep; verify within retained scope; preserve essential part, scope optional part explicitly |

## Finite decision, not another campaign

Retain the current adoption and finish its specifically enumerated existing production joins and native evidence, **or** explicitly amend it to a local-library release with the protected profile disabled and its P2 claims deferred. Until that existing scope/acceptance decision is made, current adoption remains unchanged and M8 cannot be declared complete. P0/P1 results are passing within the measured scope; missing production source is not an external dependency. No M9, automatic next tranche, production activation, release, or new approval gate is created.
