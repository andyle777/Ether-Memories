# Production claim body: outstanding compatibility decision

**PROPOSAL_ONLY_PENDING_SEPARATE_OWNER_APPROVAL. No production claim writer or reader is implemented in this tranche.** The approved parser/model has no claim IO at all. Existing consumed claims, root identities, filenames, content and eligibility are unchanged. The accepted authority/context contract remains the binding design; this document supplies its unresolved audit-body proposal for review.

## Exact proposed new body

For a genuinely new attempt only, propose one bounded UTF-8 record, no BOM, exactly one final LF, exactly nine pipe-separated fields:

`phasea-production-claim-v1|I|E|T|run|managerSid|PRODUCTION|scenarioName|CLAIMED_UNRESOLVED\n`

Here the displayed `\n` denotes byte0A, not two literal characters. I/E/T/run are nonzero lowercase 32-hex; I comes only from the future verified authority lease. E/T come from the original immutable authorized request. run is manager-issued for this original reservation and never part of eligibility. managerSid is the canonical approved operating-system manager identity, independently observed under the approved IA/PS profile, not a caller field. Actual managerSid is NOT_PROVISIONED. scenarioName is exactly the existing v2 Scenario enum name for one of the unchanged15 selectors; no paths/scripts/payloads or extensible operation name. All fields are mandatory; pipe, CR, embedded LF, NUL, extra fields and noncanonical representations reject. Maximum proposed body1024 bytes. No actual production body or ID is generated here.

The final field remains CLAIMED_UNRESOLVED permanently in this consumption record: creation consumes eligibility, it does not assert operation start, acquisition, completion or reconciliation. The final v2 context digest and actual acquisition receipt are deliberately absent: claim creation precedes child acquisition under the accepted staged contract. Do not invent those later observations at claim time. Original manager/reservation/permit association remains in the future trusted ownership system, with separate required authenticated evidence dependencies; this body alone authenticates nothing.

The filename/key is **unchanged**: SHA-256 over UTF8(`phasea-admission-v1|I|E|T`), lowercase hex, `claim-<digest>.v1` in the held verified root. No new production namespace that could bypass an existing consumed file. CreateNew, durable flush and exact held-object byte readback are future required behaviors, not implemented here. Partial/ambiguous creation never grants eligibility; no update/delete/reset or migration API.

## Existing-reader treatment

| Existing record/reader | Required compatibility treatment |
|---|---|
| Existing phasea-synthetic-claim-v1 bodies | Preserve exact bytes and evidence class. Never relabel as production, rewrite, migrate or infer a successful/authorized operation |
| Any existing same-key file, including proposed production body | Current PhaseASyntheticAdmissionStore.ClaimCore attempts CreateNew; an existing name yields ATTEMPT_CONSUMED before body interpretation. Keep that conservative behavior. Existing record bytes do not have to parse as the proposed body to deny reuse |
| Empty/truncated/unknown/malformed/inaccessible same-key object | Deny consumed/unverified as appropriate to actual IO; never overwrite/repair to regain eligibility. An IO ambiguity is not proven absence |
| Future production reader | Must separate eligibility denial by existing object from optional diagnostic parsing. Accept only explicitly recognized audit versions for diagnostics, never grant permission from any body/version/hash. Unknown stores/authority and store transitions remain denied pending approved recovery |
| Current release/guarded factory | PRODUCTION remains AUTHORITY_NOT_PROVISIONED / ADMISSION_AUTHORITY_UNAVAILABLE. There is no approved deployable production reader/writer to assert upgraded compatibility with |
| PhaseA.DurableAdmission.ps1 / StateOnlyAdmission.ps1 | Existing separate state-only prototypes use admission.journal/intent/session formats, not the fixed-transport claim bodies. Do not replace, merge or migrate those persistence models or infer anti-rollback/native recovery from them |

An old synthetic runtime pointed at a production store is not an approved deployment mode. Its current production guard remains closed. The observable CreateNew same-name denial is supporting compatibility evidence; it is not a promise that older tools understand a new audit body. The existing authority substitution, corrupt/partial/flush/readback, original-manager, cross-process and race regressions are rerun without changing their bodies/assertions. A future approved production writer will need additional exact-body/legacy-reader/restart/failure verification before any production claim write.

Owner decision needed: approve/revise the proposed version/nine fields/1024-byte bound and conservative existing-reader rules, then separately authorize the production claim writer/reader scope. Until then, production writes remain prohibited and all records remain preserved. This proposal creates no new journal, persistence service, production identity or provisioning procedure.
