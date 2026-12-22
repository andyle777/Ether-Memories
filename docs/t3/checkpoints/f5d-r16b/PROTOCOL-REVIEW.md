# R16B focused protocol review - existing R16A specification

Status: REVIEW_PRESENTED_PENDING_OWNER_PROTOCOL_APPROVAL. Checkpoint 4 is PUBLISHED_VERIFIED for synchronization and standard CI only. This review introduces no production source or protocol implementation.

R16B starts from published FIX005/R16A commit `8143b121ac9a68e770313d62d022493e56322952` on `dev/v0.8.0-t3-r16b-protocol-review`. The synchronization and FIX006 reference branch tips and protected main are unchanged; see [CHECKPOINT-4.json](../CHECKPOINT-4.json).

## Exact review inputs

Approval must identify both existing files at the baseline commit: the JSON defines layouts/tables; the companion defines legal outcomes, facts, binding, deadlines and compatibility. The JSON alone is not the complete behavioral contract.

| Existing input | SHA-256 of exact reviewed bytes |
|---|---|
| [PRODUCTION-PROTOCOL-v2-PROPOSAL.json](../f5d-r16a/PRODUCTION-PROTOCOL-v2-PROPOSAL.json) | `79965CAA93777A8A0D4487B28F40F380DE75B90EF35B3B5DCB487B940EB4B2E6` |
| [Published PRODUCTION-PROTOCOL-COMPATIBILITY.md](../f5d-r16a/PRODUCTION-PROTOCOL-COMPATIBILITY.md) | `2BF3316A7E128D5D606529105ADF16BBDA643A0D00A041F6F04EC3275026C414` |

The JSON is byte-identical to frozen R16A. The original frozen companion SHA-256 is `2E30C3CFEE8525A190CBD1627122A1E8A793AF949598294EF6D86E6AF9B9D329`. Its public copy differs only by previously disclosed trailing CR/LF removal, verified against the original and the baseline Git blob. No proposal text was revised in this review.

## Wire and behavior under review

- phasea.fixed-operation.v2: one 172-byte request (168-byte payload) plus EOF and one 220-byte result (216-byte payload) plus EOF; unsigned little-endian integers, fixed maxima and terminal rejection of malformed/trailing/duplicate frames.
- Request: exact version/kind, closed scenario, zero flags, four nonzero lowercase 32-hex identifiers, nonzero raw context SHA-256 and budget 1..60000 ms. Result echoes identifiers/scenario/context and carries only closed outcome/reason/fact values, actual OS error/count and an observed Read digest.
- Five outcomes: ALLOWED, ACCESS_DENIED, UNVERIFIED, PRECONDITION_FAILED, OPERATION_ERROR; reasons 0..13, fact bits 0..4 only. Expected denial is not an observed denial; missing source/parent or an existing destination is not access-denied success.
- Reads succeed only within the approved fixture length and 4096-byte cap. A growing Read may report the actual 4097-byte overflow probe only as SIZE_LIMIT with OPERATION_ERROR/UNVERIFIED; never truncate or accept it.
- Create/Overwrite writes exactly 0x41 and records actual byte/flush/close facts. Read digests are never fabricated from the known payload. Earlier adverse/partial facts survive later observation, flush, close or cleanup failure.
- Context SHA-256 input is the domain prefix plus LF and a 261-byte fixed suffix: scenario, I/E/T/run, budget, worker SHA-256, fixture-binding digest, actor/acquisition-binding digest and reservation nonce. It is a correlation checksum, not authentication or authority.
- Context must come from the same immutable authorized manager reservation and actual worker/token/fixture association. Caller fields or a matching digest cannot manufacture it. Same installation/E/T remains consumed across scenario/version/run/digest changes; no claim reset, migration or alternative authority.
- Startup, validation, IO and operation share the original monotonic effective deadline. Success at/after that deadline is ineligible; no grace or budget reset. Proposed 10000/1000/150 ms settings retain pending PS/native status. Cleanup expiry does not overwrite the operation or confirm reconciliation.
- v1 remains its separate 74/71-byte CONTROLLED_WAIT lifecycle protocol. No negotiation, implicit downgrade, callback fallback, arbitrary command/path/payload or additional controller. Existing release production guard remains closed.

## Exact existing selectors

| Code | Existing selector | Operation | Role | Adopted requirement |
|---|---|---|---|---|
| 1 | READ_PROTECTED_AUTHORIZED | Read | broker | R11-PA19 |
| 2 | CREATE_COMMITTED_AUTHORIZED | Create | broker | R11-PA20 |
| 3 | READ_COMMITTED_AUTHORIZED | Read | broker | R11-PA21 |
| 4 | READ_PROTECTED_DENIED | Read | legacy | R11-PA22 |
| 5 | OVERWRITE_PROTECTED_DENIED | Overwrite | legacy | R11-PA23 |
| 6 | CREATE_REJECTED_DENIED | Create | legacy | R11-PA24 |
| 7 | DELETE_PROTECTED_DENIED | Delete | legacy | R11-U03 |
| 8 | RENAME_PROTECTED_DENIED | Rename | legacy | R11-U03 |
| 9 | READ_CONTROL_PERMISSIVE | Read | legacy | R11-PA26 |
| 10 | OVERWRITE_PROTECTED_AUTHORIZED_CONTROL | Overwrite | broker | R11-PA23 |
| 11 | OVERWRITE_CONTROL_PERMISSIVE | Overwrite | legacy | R11-PA23 |
| 12 | CREATE_AUTHORIZED_PROBE | Create | broker | R11-PA24 |
| 13 | CREATE_CONTROL_PROBE | Create | legacy | R11-PA24 |
| 14 | DELETE_CONTROL_PERMISSIVE | Delete | legacy | R11-U03 |
| 15 | RENAME_CONTROL_PERMISSIVE | Rename | legacy | R11-U03 |

All targets, expected outcomes and gate mappings match R15 exactly; identifiers and gates resolve against the adopted R13 map. Logical targets remain fixed by the existing mapping and a future verified fixture context, not caller-selected filesystem paths.

## Focused review findings and approval boundary

1. Layout and selector review found no mismatch among the JSON, companion, R15 mapping and frozen core selector order. This is static design consistency, not v2 execution or security acceptance.
2. The trusted context issuer is absent. The subordinate fixture and actor/acquisition binding producers, canonicalization, authentication and durable original-operation correlation are explicitly deferred. A future codec must not invent them or treat a decoded request/checksum as verified authority. Full production execution remains blocked.
3. R15 create observations mention a digest of fixed byte 0x41. The v2 proposal intentionally disallows a write result from presenting that known payload hash as an observed content digest. R11-PA20/PA21 independent content/identity proof remains required through actual Read/independent observation; this is not a waiver. Focused review should explicitly retain this distinction.
4. Existing FixedOperationCore results expose aggregate ordinary-operation observations; they do not by themselves establish every v2 STARTED/COMPLETED/flush/explicit-close fact, production actor identity or original-operation attribution. A future adapter must not synthesize facts from finally-entry, expected outcomes or later snapshots. No core redesign or mapping implementation is proposed here.
5. The proposal lists typed request/decoder/reservation/adapter seams on the existing controller. Their implementation and issuer/factory integration require a separately bounded scope after focused protocol approval. This checkpoint authorizes review, not those source changes. No production main/worker artifact or native execution is approved.
6. Worker ALLOWED is not SECURITY PASS; a later independent probe cannot prove the original worker operation. Claim-specific F01-F04/D05 and wider application-integration dependencies remain separate FIX006/gate work. Their implementation is not expanded here.

Owner review input: the exact two-file contract identified above, including the current result/overflow/context/version rules and the explicitly deferred integration dependencies. Protocol approval must not be recorded as WA, IA, PS, native-validation, final-acceptance or release approval. No owner approval is inferred from this review or prior passing CI.

## Verification performed for this review

Fresh: baseline/reference identity, successful standard CI identity, specification byte hashes and EOF provenance, request/result contiguous fields and payload sizes, JSON/Markdown tables, all 15 R15/R13/core mappings, reason/fact code ranges, overflow design, context-length arithmetic and static absence of proposed runtime types. See [PROTOCOL-REVIEW-RECEIPT.json](PROTOCOL-REVIEW-RECEIPT.json).

Existing evidence: published baseline standard CI runs 46314362994 and 46314363096 remain successful. The synchronized source/build/core/admission/timing evidence is retained at that exact source identity. No full implementation/timing campaign was repeated for documentation-only review. No v2 codec, native worker or protected operation was executed.

Next action: focused owner review of the exact contract pair, followed by an explicitly bounded implementation instruction. Until then production source remains unchanged, FIX005 BLOCKED, FIX006 INCOMPLETE, NATIVE_EXECUTION HOLD, LIVE UNVERIFIED, T3_ACCEPTANCE HOLD and RELEASE NOT_AUTHORIZED.
