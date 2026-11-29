# Remaining approval dependencies

**G01 / RQ is closed:** T3-PROSPECTIVE-ACCEPTANCE-v1.0 is ADOPTED with all 16 explicit A selections. There is no pending D01-D07 ballot to repeat. Historical closure remains NOT_ESTABLISHED, not an automatically reopened requirements-adoption gate. Any future authenticated conflicting historical requirement must be reconciled explicitly.

| Gate | Approval / dependency | Current state | Required next input or decision |
|---|---|---|---|
| G02 | WA -- Exact fixed worker artifact/version/hash/signing/dependency/deployment identity | NOT_GRANTED; APPROVED_WORKER_NOT_PROVISIONED | Owner supplies and approves the concrete deployable artifact; preserved offline fixtures/pins are not production approval. |
| G03 | IA -- Protected independently provisioned machine installation authority bound to validated store/installation | NOT_GRANTED; PRODUCTION_AUTHORITY_NOT_PROVISIONED | Owner approves source/identity/provisioner/protection and separately authorizes actual provisioning/readback; no values are invented here. |
| G04 | PS -- Designated caller/request/session owner, approved limits and process/Job/native authority binding | NOT_GRANTED; CONFIGURATION_AND_NATIVE_BINDING_NOT_PROVISIONED | Owner approves concrete configuration/ownership and separately scopes only the already demonstrated required binding dependency; existing guard stays closed. |
| G05 | NV -- Exact host/runtime/architecture/account/permissions, native criteria and bounded test/evidence scope | NOT_GRANTED; NATIVE_EXECUTION_HOLD | Owner explicitly authorizes that environment and scope once prerequisites are ready; claim-specific G07 source readiness must be identified. |
| G06 | NATIVE_LIFECYCLE_EVIDENCE -- Adopted N01-N16 native startup/deadline/transport/process/group/IO/reconciliation/retry/replay evidence | UNVERIFIED; NOT_EXECUTED_UNDER_NATIVE_AUTHORIZATION | Collect and independently assess the authorized observations; offline/same-user results remain limited to their existing scope. |
| G07 | REQUIRED_SECURITY_EVIDENCE_DEPENDENCIES -- Original-operation, bounded job, D05 retention and required F01-F04 provenance/coordinator/durable-evidence outcomes | INCOMPLETE; CLAIM_SPECIFIC_DEPENDENCIES_UNSATISFIED | Satisfy only the adopted dependencies used by each final security claim. FIX_006 implementation remains preparation-only unless separately authorized; native portions additionally require G05/G06. |
| G08 | FA -- All applicable adopted mandatory outcomes reconciled with independent evidence and explicit final acceptance | NOT_GRANTED; T3_ACCEPTANCE_HOLD | Owner records final acceptance only after the required evidence gates close; requirements adoption or evidence eligibility does not grant acceptance. |
| G09 | RA -- Separate release authorization for exact accepted source/artifact and applicable release gates | NOT_GRANTED; RELEASE_NOT_AUTHORIZED | Owner issues a separate explicit release decision; no commit/push/merge/repin/release is authorized by R13. |

## Minimal dependency-ordered roadmap

1. **G02/G03, then G04 closure:** obtain the concrete approved worker/deployment and independent installation authority, then complete approved supervision configuration/ownership/native binding prerequisites. Preparatory review may run in parallel. Actual provisioning or binding work needs the separate IA/PS scope; neither is authorized by R13. Do not invent production identities, hashes, budgets or owners.
2. **G05:** obtain explicit authorization for the exact native environment, artifact, accounts/permissions, criteria and evidence scope after its prerequisites are ready. Identify any G07 source dependency required for that scope. A process-only campaign may have narrower prerequisites than a final security claim; this distinction cannot certify the broader claim.
3. **G06 and applicable G07:** collect the authorized native lifecycle observations and satisfy each relied-upon original-operation/provenance/coordinator/violation-retention dependency under its own authorization. Some G07 source work may need to precede its native test; some evidence follows G05/G06. FIX_006 implementation remains prohibited until separately authorized. Do not create a generic repair round or import unrelated research.
4. **G08:** reconcile every applicable adopted outcome and obtain explicit final acceptance only after G06 and required G07 evidence is complete. R9 offline readiness, RQ adoption and an eligible report do not grant FA.
5. **G09:** obtain separate release authorization for the accepted exact source/artifact and applicable release gates. No publication/Git action is authorized now.

## What is already preserved

R9/R10/R11/R12 remain immutable reference artifacts. The original R12 draft and unselected ballot are not rewritten. All 442 source files,130 reproduced outputs,26 historical runtime artifacts, raw timing, admission/failure/review records and R11 provenance remain preserved. No implementation or timing campaign is rerun.

The existing production interface still denies AUTHORITY_NOT_PROVISIONED. That denial is intentional and is not positive native dispatch acceptance. Approved requirements alone cannot provide the missing production factory/authority binding.

## Approval separation

RQ requirements adoption is the only grant recorded here. WA, IA, PS, NV, FA and RA remain NOT_GRANTED; missing operational artifacts/configuration/identities remain NOT_PROVISIONED. G06/G07 are evidence/dependency gates, not interchangeable approval tokens. No source changes, provisioning, native execution, FIX_006 implementation, commit, push, merge, repin or release are authorized.
