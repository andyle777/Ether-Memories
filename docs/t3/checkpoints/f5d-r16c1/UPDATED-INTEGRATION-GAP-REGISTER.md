# Updated integration gaps after R16C.1

The observation gap is implemented and verified in the bounded offline source/test scope. This does not close production or adopted acceptance gates. See [observation mapping](OBSERVATION-MAPPING-SPECIFICATION.md) and the exact [proposed next scope and adopted requirement texts](PROPOSED-NEXT-INTEGRATION-SCOPE.json). No historical requirements were reconstructed.

## Closed offline work and explicit limits

- Actual operation stage returns, confirmed counts and separate primary/close/derived/snapshot errors are represented without altering old aggregate fields or the fifteen fixed scenarios.
- The adapter maps supported observations into the unchanged v2 data format. A throwing WriteByte with unknown actual count yields no frame. Partial Read prefixes and the counted4097 probe remain preserved.
- Mapping consistency checks include duplicate Read digests, fixture/selector/target and counts. This is not source authentication. Supplied synthetic I/E/T/run/budget/digest are not invocation-bound; same-selector remapping remains untrusted.
- No original-operation, actor/token, native fixture, durable evidence, production authority, independent-watchdog or security-verdict guarantee is added.

## Minimal next decision register

| Remaining component | Boundary | Adopted IDs | Decision still needed |
|---|---|---|---|
| Independent installation authority and trusted context issuer | FIX005_IMPLEMENTATION_GAP | R11-N01, R11-N12, R11-N13, R11-N14 | Separate bounded source scope plus IA source/provisioner/protection and later actual provisioning authorization. F01/F02 evidence producers remain separately scoped. |
| Approved fixed worker and typed production transport entry | FIX005_IMPLEMENTATION_GAP | R11-PA19, R11-PA20, R11-PA21, R11-PA22, R11-PA23, R11-PA24, R11-PA25, R11-PA26, R11-U03, R11-N01, R11-N06, R11-N14, R11-N16 | Separate implementation scope and exact artifact/version/hash/signing/dependency WA approval; the offline DLL is not that worker. |
| Held actor, process, three-endpoint and Job factory composition | FIX005_IMPLEMENTATION_GAP | R11-PA01, R11-PA02, R11-PA03, R11-PA04, R11-PA05, R11-PA06, R11-PA07, R11-PA08, R11-PA09, R11-PA10, R11-PA11, R11-PA12, R11-PA13, R11-PA14, R11-PA15, R11-PA27, R11-PA28, R11-PA29, R11-N02, R11-N03, R11-N04, R11-N05, R11-N07, R11-N08, R11-N09, R11-N10, R11-N11, R11-N15, R11-U05 | Separately approve source/native factory and PS configuration/ownership. Actual actor acquisition, accounts, permissions and native execution additionally require explicit environment/provisioning/NV approvals. |
| Verified production fixture attachment and original-operation corroboration | FIX005_BINDING_WITH_CLAIM_SPECIFIC_FIX006_DEPENDENCIES | R11-PA16, R11-PA17, R11-PA18, R11-PA19, R11-PA20, R11-PA21, R11-PA22, R11-PA23, R11-PA24, R11-PA25, R11-PA26, R11-PA28, R11-U03, R11-U04 | Approve fixture/authority/principal scope and original-operation evidence contract independently. No ACL/account/fixture provisioning in this tranche. |
| Trusted lifecycle result and resource integration | FIX005_IMPLEMENTATION_GAP | R11-N01, R11-N02, R11-N03, R11-N04, R11-N05, R11-N06, R11-N07, R11-N08, R11-N09, R11-N10, R11-N11, R11-N12, R11-N13, R11-N14, R11-N15, R11-N16, R11-PA27, R11-PA30, R11-U02 | Separate integration scope and PS approval. Proposed10000/1000/150ms remains pending PS/native validation; existing approved reporting thresholds are unchanged. |
| Claim-specific authenticated durable original-operation evidence | FIX006_DEPENDENCY_NO_IMPLEMENTATION_AUTHORIZED | R11-F01, R11-F02, R11-F03, R11-F04, R11-U03, R11-U04, R11-U05, R11-U07, R11-PA25, R11-PA26, R11-PA30 | Separate FIX006 source/evidence authorization for each relied-upon claim. R16C.1 stage observations, same-user snapshots and wire ALLOWED do not satisfy G07. |
| Application mutation, attribution and released compatibility boundaries | ADOPTED_APPLICATION_BOUNDARIES_WITH_CLAIM_SPECIFIC_FIX006_DEPENDENCIES | R11-P01, R11-P02, R11-P03, R11-H01, R11-U07 | Separately scope only the application/original-operation evidence integration actually relied upon by an adopted claim. No persistence redesign or FIX006 expansion is authorized by this adapter. |

The JSON maps every cited ID to the unchanged adopted wording and required/conditional gates, with the existing source hashes. Component names are organizational labels, not new requirement identifiers. FIX005 consumption/binding work does not implement or waive the claim-specific FIX006 producers.

## Approval and deployment readiness

G01 remains requirements adoption only. G02/WA requires the concrete deployable worker artifact and its identity/dependencies; G03/IA requires the independent protected installation authority and actual provisioning approval; G04/PS requires concrete ownership/configuration/native binding. G05/NV is separate native authorization, G06 is the actual native evidence, G07 is relied-upon security evidence, G08/FA is final acceptance and G09/RA is release. None is interchangeable with offline source/test success.

Actual approved host, production worker artifact, installation authority/ID and execution/provisioner principals remain NOT_PROVISIONED. Existing proposed deployment paths, ownership procedures and10000/1000/150ms settings are not provisioned/approved native performance guarantees. No production configuration value or account was created.

Next review requires a separately authorized bounded source/design scope. Prefer agreeing the actual authority/context inputs and same-reservation binding before any production request/worker/factory composition. Keep missing dependencies fail-closed; do not construct placeholder issuers, another controller, caller-path execution or a changed wire protocol. Native/provisioning/FIX006 work remains separately gated.

WA=PENDING; IA=PENDING; PS=PENDING; TRUSTED_CONTEXT_ISSUER=NOT_IMPLEMENTED; PRODUCTION_INTEGRATION=HOLD; FIX_005=BLOCKED; FIX_006=INCOMPLETE; NATIVE_EXECUTION=HOLD; LIVE=UNVERIFIED; T3_ACCEPTANCE=HOLD; RELEASE=NOT_AUTHORIZED.
