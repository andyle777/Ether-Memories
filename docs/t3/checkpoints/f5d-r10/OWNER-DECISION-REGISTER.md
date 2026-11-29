# Outstanding owner decisions and provisioning

No production artifact identity, configuration value or approval is created by
this register. `NOT_PROVISIONED` identifies the unavailable production input.
Matrix IDs refer to the unchanged R9 native acceptance matrix. R10 OD-1 is recorded
separately in OWNER-DECISION.md; it grants no provisioning or native approval.

| ID / R9 decision | Requirement | Exists now? | Identity verified? | Missing approval | Acceptance dependency | Documentation conflict / limitation |
|---|---|---|---|---|---|---|
| P01 / OD-2 | Fixed worker image, version, SHA-256, signing and deployment/dependency manifest | Offline fixture and historical outputs exist; approved native artifact NOT_PROVISIONED | Offline hashes verified; approved native identity NOT_PROVISIONED | Owner approval of the exact deployable worker and provenance | N01-N07, N15 | Fixture EXE and 26 historical pins cannot authorize a production worker. Release contract lines 27-31 makes descriptor validation structural only. |
| P02 / OD-5 | Supported native Windows host, runtime, architecture and load inventory | Measured offline host metadata exists; approved native environment NOT_PROVISIONED | Offline metadata recorded; approved native host identity NOT_PROVISIONED | Explicit environment and supported-runtime approval | N01-N15 | R8 measured Windows/PowerShell versions are observations, not production certification or deployment approval. |
| P03 / OD-3 | Independent installation authority in administrator-provisioned protected machine configuration, bound to installation/store | Synthetic provisioner/evidence exists; production authority NOT_PROVISIONED | Production installation/authority identity NOT_PROVISIONED | Authority owner, provisioning/protection procedure and independent validation approval | N01, N12-N14 | Authority.md:15-19 limits offline fixture trust. Neither installation.id nor request descriptors can replace production authority. |
| P04 / OD-4 | Owned release configuration, explicit process mode and validated budgets/request source | Exact schema and validators exist; production values/request source NOT_PROVISIONED | Approved production configuration identity NOT_PROVISIONED | Configuration owner and actual budget/request-source approval within the frozen contract | N01, N03-N04, N11, N14-N15 | Contract lines 58-59 says 1000/10000 are campaign values, not universal defaults. No production budgets are assigned here. |
| P05 / OD-4 | Production process/Job factory, fixed handle ownership, process identity and native authority binding | Offline process operations exist; deployable production binding NOT_PROVISIONED | Production factory/build/config identity NOT_PROVISIONED | Separately scoped implementation/integration authorization and review of the native binding, then owner approval | N01-N10, N15 | Current source deliberately returns AUTHORITY_NOT_PROVISIONED. Supplying approvals/config alone cannot activate a missing factory. Proposed inner-job observations are not adopted acceptance. |
| P06 / OD-4 | Production manager/session owner, retained-resource journal and retry/restart policy | Existing session/reconciliation API exists; deployed owner/configuration NOT_PROVISIONED | Deployed owner identity NOT_PROVISIONED | Named configuration/session authority and retention/reconciliation ownership approval | N08-N12, N14-N15 | CONFIRMED reconciliation permits a fresh authorized attempt; it never clears a consumed attempt. Worker claims cannot establish manager cleanup. |
| P07 / OD-5 | Authorized execution account and effective minimal permissions | Approved production account/permissions NOT_PROVISIONED | Approved principal and effective permissions NOT_PROVISIONED | Explicit account/permission/environment scope approval | N01-N14 | Same-user fixture outcomes are not cross-identity enforcement or permission evidence. This stage authorizes no account or ACL changes. |
| P08 / OD-5 | Authorization to execute the native matrix on the approved environment | Matrix exists; execution authorization NOT_PROVISIONED | Exact frozen matrix hash verified; authorization identity NOT_PROVISIONED | Explicit native test scope, host, artifact, operators and evidence-capture authorization | N01-N16 | Native execution remains HOLD. Existing native guard and disabled stages are not approvals. |
| P09 / OD-6 | Native timing/load acceptance and final gate mapping | Offline targets approved; matrix exists; adopted native criteria NOT_PROVISIONED | R8 offline targets verified; adopted native acceptance record NOT_PROVISIONED | Owner acceptance of native timing/load scope and mandatory native pass conditions | N02-N04, N07-N11, N15-N16 | Offline median/p95/max thresholds stay unchanged; injected timing is not native termination measurement. No additional tolerance is selected here. |
| P10 / OD-6 | Historical T3 matrix provenance or explicit final adoption; provisional inner-job/evidence scope | Historical matrix NOT_PROVISIONED; proposal documents exist | Historical authority/adoption NOT_PROVISIONED | Recover/reconcile historical contract; explicitly adopt or resolve pending acceptance scope | N08-N10, N16; broader T3 gates | PROPOSED-ACCEPTANCE-ADDENDUM.md:3-5,16 and PROPOSED-INNER-JOB-ACCEPTANCE.md:3-4,24-26,38 explicitly deny adoption/recovery. Global T3 closure cannot be inferred from this compatibility decision. |

No explicit conflict was found between the fixed-process release selection and
the frozen release contract. The contradictions that would result from treating
offline artifacts, campaign budgets or unadopted proposals as production
configuration are identified above. No concrete production configuration was
proposed or populated, so no unverified configuration is described as compliant.

Documentation chronology: R9 OD-1 PENDING is historical and superseded only by
the scoped R10 owner decision. R7's missing reporting-tolerance statement predates
the R8 offline approval. The proposed IndependentControl boundary's synthetic-only
and in-memory statements describe its earlier component checkpoint; they cannot
replace the integrated R8 release and durable-admission contract. The old
ReleaseMode test's R01 diagnostic still reports no authoritative production
release caller: the R8 API exists, while a deployed production owner/factory is
still missing. None of these older statements authorizes native execution.
