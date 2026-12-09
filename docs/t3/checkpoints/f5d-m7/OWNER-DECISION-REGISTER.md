# Focused owner decisions

Disposition is CONTRACT_READY_FOR_OWNER_REVIEW. No approval is inferred from this document, a prior implementation or CI.

| Decision | Concrete proposal / missing artifact | Current state | Dependency |
|---|---|---|---|
| New M7 offline durable contract | Approve exact [contract](DURABLE-EVIDENCE-CONTRACT-OWNER-REVIEW.md) digest in SHA256SUMS: project canonical payload, signed binary framing, RSA-3072/SHA-256, separate pinned public test fixture/inventory, strict association, two-record bound and no overwrite | PENDING_FOCUSED_OWNER_APPROVAL | Blocks all new M7 format/authentication/publication/recovery implementation under attachment section 3 |
| Offline implementation boundary | Approve [bounded plan](BOUNDED-IMPLEMENTATION-PLAN.md) against this exact contract; only disposable authority/material, no production class/issuer/dispatch | PENDING_FOCUSED_OWNER_APPROVAL | F03/F04/D05 offline implementation and required restart/fault campaign |
| WA: exact deployable worker artifact | Approved image/hash/dependencies/identity and exact worker/endpoint/context join | NOT_PROVISIONED; WA=PENDING | G02 and authentic original-operation attribution; test DLL not approval |
| IA: actual host/install/root/principals | R15 SINGLE_HOST_LOCAL_WINDOWS; proposed `%ProgramData%\EtherMemories\T3\FIX_005\Authority\installation-authority.json` and `...\Admission`; expected ID, host identity, execution/configuration/provisioner/recovery principals and actual existing-store inventory | NOT_PROVISIONED; IA=PENDING | G03; existing consumed claims cannot be migrated/reset |
| IA/PS: genuine signing/verification authority | Approved producer identity, private-key provider/protection, public key scope, independently protected recovery inventory/freshness and evidence root; no actual path/key/principal selected | NOT_PROVISIONED; IA/PS=PENDING | Authentic durable source after restart and rejection of deletion/rollback, distinct from schema validity |
| PS: resource/storage/recovery policy | Retention, archiving, exhaustion/no-eviction ownership, key rotation/revocation, protected catalog, concurrent outstanding IO and CLR/native memory policy | PENDING_PS | G04/G07; no installation-wide bound or hardware persistence guarantee |
| PS: timing and native validation of costs | Original proposed 10000/1000/150 ms profile; added signing/flush/readback/restart costs need measurement after offline approval, then representative native validation when separately authorized | OWNER_PROPOSED_PENDING_PS_APPROVAL_AND_NATIVE_VALIDATION | No operation deadline/reporting threshold increase; cleanup budget expiry cannot fabricate reconciliation |
| Production join/producer implementation | Exact authentic context, approved factory/worker/fixture/endpoints, original process/token and original native Read/evidence linkage | NOT_IMPLEMENTED / UNVERIFIED | FIX005 production integration; claim-specific F01/F02 dependencies remain separate |
| Native validation | Exact approved deployment and campaign scope | HOLD; separate authorization missing | G05/G06 |
| Final acceptance | All adopted requirement/evidence closure, independent review | HOLD; separate authorization missing | G08 |
| Release | Final owner release authorization | NOT_AUTHORIZED | G09; source/CI/native/acceptance approvals are not interchangeable |

The immediate question is approval of the exact offline companion contract/plan. Production host-specific values, keys, ACLs, evidence path and principals must remain NOT_PROVISIONED; they are not prerequisites to authorizing disposable format/restart tests and are not authorized by that approval. No new production permission or key is created here.
