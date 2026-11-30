# Remaining R16C and acceptance integration gaps

R16B verifies isolated untrusted wire validation. It does not connect a production worker, core adapter or controller. A matching digest is a correlation checksum, not authentication. Identical bytes with the same expectation in a fresh decoder remain indistinguishable; persistent consumed-attempt and trusted reservation enforcement remain the existing owner's responsibility.

| Dependency | Current status | Required separate integration / decision |
|---|---|---|
| Trusted context issuer and production request construction | NOT_IMPLEMENTED | Actual independent authority plus canonical/authenticated fixture and actor/acquisition binding producers, same original reservation, approved worker and immutable deadline association. Do not promote test data or invent a placeholder issuer. |
| Machine/installation authority | NOT_PROVISIONED for production | Actual approved host/installation/store/principals/protection and authorization; no provisioning occurred. Same installation/E/T claim identity and existing consumed bytes must remain preserved. |
| Worker/process factory and actor binding | NOT_IMPLEMENTED / HOLD | Approved worker artifact, suspended original child/token inspection, exact inherited endpoints, Job and recovery ownership under the existing controller; separate source/native scope. |
| Core stage observations | NOT_EXPOSED by frozen CoreResult | Before any adapter can emit STARTED/COMPLETED/WRITE_FLUSH_COMPLETED/EXPLICIT_STREAM_CLOSE_COMPLETED, separately review stage-return observations. The ordinary core exposes aggregate outcome/count/error/digest, not all individual return facts. No core source correction was made here. |
| Write/read observation distinction | CORE_ADAPTER_NOT_IMPLEMENTED | Core write branch hashes its fixed payload. A v2 write result must carry zero contentDigest with read flag clear. Readback is a separate actual observation; never reuse the payload hash as observed Read evidence. |
| Production fixture attachment and preconditions | NOT_IMPLEMENTED | Approved held target identity/content/security/inventory and original-operation association, independent of the denied actor. CreateDisposable and same-user snapshots cannot provide this production authority. |
| F01-F04 / D05 and original-operation evidence | FIX006 INCOMPLETE; no expansion | Authenticated durable pre-cleanup facts, original acquisition/correlation and adverse-fact retention across cleanup/restart. A later manager probe cannot prove the original worker operation. |
| Deadline / late evidence integration | EXISTING_CONTROLLER_FROZEN; V2_NOT_CONNECTED | Keep the original monotonic effective deadline and retain late/adverse raw facts independently of acceptance. Pure decoder Expire has no clock and supplies no timing or evidence-durability guarantee. |
| Configuration/native approval | WA / IA / PS PENDING; NV HOLD | Existing proposed10000/1000/150 ms values do not authorize native execution. Later approval and measured validation remain separate. |
| Acceptance/release | HOLD / NOT_AUTHORIZED | Final acceptance and release approvals are separate from protocol design, codec regression success and standard CI. |

Observation-level additions are required for truthful future stage-fact mapping; this is an integration gap, not a demonstrated defect in the core's scoped ordinary-operation contract. Present those bounded additions for focused review in R16C. Do not redesign the core/admission/controller or add FIX006 evidence code in this tranche.

WA=PENDING; IA=PENDING; PS=PENDING; TRUSTED_CONTEXT_ISSUER=NOT_IMPLEMENTED; PRODUCTION_INTEGRATION=HOLD; FIX_005=BLOCKED; FIX_006=INCOMPLETE; NATIVE_EXECUTION=HOLD; LIVE=UNVERIFIED; T3_ACCEPTANCE=HOLD; RELEASE=NOT_AUTHORIZED.
