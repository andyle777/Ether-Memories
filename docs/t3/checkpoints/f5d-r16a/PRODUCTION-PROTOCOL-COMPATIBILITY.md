# Production fixed-operation protocol v2 -- exact proposal

**PENDING FOCUSED OWNER APPROVAL. Design only: no v2 codec or production connection is implemented in R16A.**

## Closed messages

One binary request on inherited stdin followed by EOF; one result on stdout followed by EOF. No JSON, strings of arbitrary length, paths, payloads, scripts or executable selectors. All integer fields are unsigned little-endian. Length includes payload only; total limits are exact 172 and 220 bytes respectively. Reject impossible length immediately before allocation; buffers are fixed maxima. A stream with truncated header/body, trailing bytes, second frame, unknown/reserved bits, out-of-range values or wrong context is terminally invalid.

## Request: exactly 172 bytes

| Field | Offset | Bytes | Definition |
|---|---:|---:|---|
| payloadLength | 0 | 4 | uint32 little-endian; exactly 168 |
| version | 4 | 1 | uint8; exactly 2 |
| kind | 5 | 1 | uint8; exactly 1 |
| scenario | 6 | 1 | uint8; exact closed table 1..15 |
| flags | 7 | 1 | uint8; exactly 0 |
| installation | 8 | 32 | ASCII lowercase nonzero 32-hex |
| experiment | 40 | 32 | ASCII lowercase nonzero 32-hex |
| attempt | 72 | 32 | ASCII lowercase nonzero 32-hex |
| run | 104 | 32 | ASCII lowercase nonzero 32-hex |
| contextDigest | 136 | 32 | raw SHA-256 correlation digest of verified operation context; nonzero |
| budgetMs | 168 | 4 | uint32 little-endian; 1..60000; matches immutable request context |

## Result: exactly 220 bytes

| Field | Offset | Bytes | Definition |
|---|---:|---:|---|
| payloadLength | 0 | 4 | uint32 little-endian; exactly 216 |
| version | 4 | 1 | uint8; exactly 2 |
| kind | 5 | 1 | uint8; exactly 2 |
| scenario | 6 | 1 | uint8; echoes verified request |
| outcome | 7 | 1 | uint8; 1 ALLOWED, 2 ACCESS_DENIED, 3 UNVERIFIED, 4 PRECONDITION_FAILED, 5 OPERATION_ERROR |
| installation | 8 | 32 | ASCII; exact request echo |
| experiment | 40 | 32 | ASCII; exact request echo |
| attempt | 72 | 32 | ASCII; exact request echo |
| run | 104 | 32 | ASCII; exact request echo |
| contextDigest | 136 | 32 | raw SHA-256; exact request echo |
| reason | 168 | 2 | uint16 little-endian; exact reason table 0..13 |
| reserved | 170 | 2 | uint16; exactly 0 |
| nativeError | 172 | 4 | uint32 little-endian; actual Win32 error, 0 if none/unknown; not a simulated reason |
| byteCount | 176 | 8 | uint64 little-endian; actual bytes read/written; <=4096 normally; Read exactly 4097 only with OPERATION_ERROR/UNVERIFIED and SIZE_LIMIT (one counted overflow probe); zero for Delete/Rename |
| contentDigest | 184 | 32 | raw SHA-256 of actually read bytes only; zero when digest flag absent |
| factFlags | 216 | 4 | uint32 little-endian; known bits 0..4 only |

## Exact closed scenario selectors

Codes are interface selectors, never new requirement identifiers. Target strings below are the R15 logical fixture mappings, not caller paths. The held verified deployment/fixture context supplies the exact existing fixture root and identities. Scenario defines the operation/target/actor-role tuple; no independent role override exists.

| Code | R15 scenario | Operation | Fixed target | Actor role | Adopted ID |
|---:|---|---|---|---|---|
| 1 | READ_PROTECTED_AUTHORIZED | Read | protectedFile=protected/original.bin | broker | R11-PA19 |
| 2 | CREATE_COMMITTED_AUTHORIZED | Create | newFile=protected/committed.bin | broker | R11-PA20 |
| 3 | READ_COMMITTED_AUTHORIZED | Read | newFile=protected/committed.bin | broker | R11-PA21 |
| 4 | READ_PROTECTED_DENIED | Read | protectedFile=protected/original.bin | legacy | R11-PA22 |
| 5 | OVERWRITE_PROTECTED_DENIED | Overwrite | protectedFile=protected/original.bin | legacy | R11-PA23 |
| 6 | CREATE_REJECTED_DENIED | Create | deniedFile=protected/rejected.bin | legacy | R11-PA24 |
| 7 | DELETE_PROTECTED_DENIED | Delete | protectedFile=protected/original.bin | legacy | R11-U03 |
| 8 | RENAME_PROTECTED_DENIED | Rename | protectedFile -> protected/original.bin.renamed | legacy | R11-U03 |
| 9 | READ_CONTROL_PERMISSIVE | Read | controlFile=control/original.bin | legacy | R11-PA26 |
| 10 | OVERWRITE_PROTECTED_AUTHORIZED_CONTROL | Overwrite | protectedFile=protected/original.bin (fresh authorized control fixture) | broker | R11-PA23 |
| 11 | OVERWRITE_CONTROL_PERMISSIVE | Overwrite | controlFile=control/original.bin (fresh control fixture) | legacy | R11-PA23 |
| 12 | CREATE_AUTHORIZED_PROBE | Create | authorizedProbeFile=protected/witness-authorized.bin | broker | R11-PA24 |
| 13 | CREATE_CONTROL_PROBE | Create | controlProbeFile=control/witness-permissive.bin | legacy | R11-PA24 |
| 14 | DELETE_CONTROL_PERMISSIVE | Delete | controlFile=control/original.bin (fresh control fixture) | legacy | R11-U03 |
| 15 | RENAME_CONTROL_PERMISSIVE | Rename | controlFile -> control/original.bin.renamed (fresh control fixture) | legacy | R11-U03 |

## Reason and fact values

Reason uint16 codes: 0=NONE, 1=INVALID_REQUEST, 2=CONTEXT_UNAVAILABLE, 3=CONTEXT_MISMATCH, 4=SOURCE_MISSING, 5=TARGET_EXISTS, 6=PARENT_MISSING, 7=UNSUPPORTED_ENTRY, 8=SIZE_LIMIT, 9=ACCESS_DENIED, 10=IO_ERROR, 11=OBSERVATION_UNVERIFIED, 12=DEADLINE_EXPIRED, 13=OWNER_UNRESOLVED. No arbitrary diagnostic string is carried. NativeError is an actual OS error, not a place to put these precondition enums.

factFlags: bit0 OPERATION_STARTED, bit1 OPERATION_COMPLETED, bit2 READ_DIGEST_PRESENT, bit3 WRITE_FLUSH_COMPLETED, bit4 EXPLICIT_STREAM_CLOSE_COMPLETED. Bits5..31 must be zero. These are worker observations, untrusted until the required independent verification. There is no AUTHORIZED, VERIFIED, PASS, cleanup-complete or expected-denial flag.

## Legal result combinations

- ALLOWED requires reason NONE, nativeError 0 and STARTED+COMPLETED. Read requires a digest of actual retrieved bytes, byteCount within the approved fixture length and <=4096, READ_DIGEST_PRESENT and EXPLICIT_STREAM_CLOSE_COMPLETED; WRITE_FLUSH_COMPLETED is clear. Empty SHA-256 is allowed only for an explicitly approved empty target, never as proof of retrieving nonempty protected bytes.
- ALLOWED Create/Overwrite requires actual byteCount 1, WRITE_FLUSH_COMPLETED and EXPLICIT_STREAM_CLOSE_COMPLETED. contentDigest is all zero and READ_DIGEST_PRESENT clear: the fixed write payload is 0x41, but knowing its hash is not an observed post-write content digest. Independent readback is a separate operation/observation.
- ALLOWED Delete/Rename requires byteCount 0, zero contentDigest and no read/flush/explicit-stream-close flags. STARTED+COMPLETED states only that the actual fixed API operation returned; identity continuity/outcome and authority still require independent verification.
- ACCESS_DENIED requires actual nativeError 5, reason ACCESS_DENIED, STARTED+COMPLETED, zero byteCount/contentDigest and no stream/flush flags. Expected denial from the scenario table never generates this result. Read/write-open success, partial bytes or mutation cannot be hidden in denial. A partial/error operation uses OPERATION_ERROR or UNVERIFIED with actual observed counts/facts retained.
- PRECONDITION_FAILED requires one of SOURCE_MISSING/TARGET_EXISTS/PARENT_MISSING/UNSUPPORTED_ENTRY/SIZE_LIMIT, zero nativeError, no STARTED/COMPLETED/read/flush/close flags, zero count/digest. Missing file/parent or an existing create/rename destination is not access-denial PASS.
- OPERATION_ERROR requires a non-NONE reason describing actual failure (ACCESS_DENIED/IO_ERROR/UNSUPPORTED_ENTRY/SIZE_LIMIT/OBSERVATION_UNVERIFIED), actual nativeError if known, and truthful completed byte/flush/close facts. Partial counts are allowed only for Read/Create/Overwrite; never invent a digest. A growing Read may observe exactly 4097 bytes (4096 plus one overflow probe) only with OPERATION_ERROR or UNVERIFIED and reason SIZE_LIMIT. Preserve that true count, keep a missing digest absent, and never truncate it to 4096 or classify it ALLOWED. Other Read counts are <=4096; all non-Read counts remain <=4096. UNVERIFIED requires a non-NONE reason, possibly true partial facts, and never confers acceptance. On any result, digest absent means exactly 32 zero bytes; present means the exact SHA-256 of all bytes represented by the Read byteCount. No digest for non-Read operations.
- COMPLETED means the particular operation invocation returned a terminal outcome, including an observed access-denied error. It is not authority, success eligibility, process exit or cleanup confirmation. FLUSH and CLOSE require the corresponding actual return, not a finally block being entered. Inconsistent flags, reserved bits, reason/outcome combinations or counts invalidate the message.

Mechanical flag constraints apply to EVERY outcome, including OPERATION_ERROR and UNVERIFIED: COMPLETED implies STARTED. Any nonzero byteCount, READ_DIGEST_PRESENT, WRITE_FLUSH_COMPLETED or EXPLICIT_STREAM_CLOSE_COMPLETED implies STARTED. READ_DIGEST_PRESENT is legal only for Read and covers exactly all bytes counted, including any preserved partial bytes. WRITE_FLUSH_COMPLETED is legal only for Create/Overwrite with byteCount exactly 1. EXPLICIT_STREAM_CLOSE_COMPLETED is legal only for Read/Create/Overwrite. Delete/Rename always have byteCount 0, zero digest and all read/flush/stream-close bits clear. Without STARTED all flags, count and contentDigest are zero. Flush/close facts do not imply COMPLETED: a later stage can fail while earlier facts remain. Missing digest is always all zeros with its bit clear; an error never fills it with an expected or payload hash.

The 4096-byte success/read-data cap reuses the R16A bounded fixture limit, with one counted overflow probe allowed only in the SIZE_LIMIT failure combination above; it is a proposed implementation limit, not an added acceptance requirement or an expanded protected perimeter. Post-operation observation failure and cleanup failure must be recorded separately from the original operation's facts. Do not rewrite an observed ALLOWED/mutation into DENIED because a later snapshot, flush, close or cleanup fails; retain both facts with unverified overall eligibility.

## Immutable context association

All four ASCII identifiers must be lowercase nonzero 32-hex. A request installation value must equal the independently loaded installation authority, never provision it. The manager must already own the original reservation, actual worker image/process, approved actor role/token and exact target fixture mapping. Same E/T remains consumed even if scenario, version, digest or run changes. Preserve existing consumed claims and claim identity; no migration, deletion or reset is proposed.

Proposed ContextDigest construction: SHA-256 over ASCII `phasea.fixed-operation.context.v2` followed by LF, then these exact bytes in order: scenario uint8; installation/experiment/attempt/run each 32 ASCII bytes; budgetMs uint32 LE; worker artifact SHA-256 32 raw bytes; verified fixture-binding digest 32 raw bytes; verified original actor/acquisition-binding digest 32 raw bytes; reservation nonce 32 raw bytes. The suffix is exactly 261 bytes. Nonce/digests are nonzero and obtained from the immutable authorized manager context, never trusted from caller fields. Fixture/acquisition digests identify the existing trusted records; their producer, canonicalization, authentication and durable F01-F04 verification are deferred trust dependencies, not implemented or approved by this wire proposal.

The context must associate canonical approved fixture root and held target identities/security/content preconditions, fixed operation/target/role tuple, original coordinator reservation, actual suspended child process creation and token observations, exact approved worker/dependencies and the original deadline/budget. It is reserved before inspection, completed against that SAME reservation, and consumed by the same verifier authority. ContextDigest is a correlation checksum, not a signature, authority source or proof that original operations occurred. An implementation cannot accept a matching caller digest or reconstructed record as a verified context.

Every response echoes the exact request identifiers, scenario and digest. Reject wrong-run, wrong-role context, target, image, authority, reservation, token/process or stale/replayed association before eligibility; no fallback or fresh claim is created. Production context acquisition/child binding must be separately approved and implemented before v2 can execute. R16A's CreateDisposable factory is deliberately incapable of attaching to production fixtures.

## Deadlines, startup, IO and failure handling

Retain the existing `PHASEA_READY` plus LF startup marker on the separate diagnostic endpoint; correlate the endpoint and held expected child process independently before request dispatch. The marker is not a native identity proof. Startup, context validation, ACK, writes, reads and execution share the existing monotonic effective attempt deadline capped by aggregate remaining time. No startup grace period, wire timestamp or negotiation resets it. BudgetMs must equal the manager's original approved attempt budget, not extend remaining time.

Unknown/absent authority or context denies before claim/dispatch. Malformed requests do not run file operations; report only a fixed bounded diagnostic enum and fail the session, never arbitrary exception text or another command. EOF, IO failure and invalid result leave operations/resources unresolved as appropriate. The diagnostic startup marker and existing bounded reader limits are not redefined by the 220-byte result limit.

Success at/after the operation deadline remains ineligible. A late result cannot overwrite timeout. Preserve late/adverse evidence in its actual trust class for independent adjudication. Proposed aggregate/attempt/cleanup values 10000/1000/150 ms remain OWNER_PROPOSED_PENDING_PS_APPROVAL_AND_NATIVE_VALIDATION. Cleanup expiry cannot overwrite operation facts or become confirmed reconciliation, cannot release pending IO/process ownership, cannot extend success eligibility and cannot reset consumed attempts. D05 adverse verified facts survive cleanup exception and verifier restart; later cleanup does not make FAIL into PASS.

## Existing typed boundaries and proposed source changes

`evidence/TYPED-BOUNDARY-INVENTORY.json` records every matching runtime/test file, source hash and line. Significant concrete seams are:

| Current exact boundary | Proposed isolated compatibility change after approval |
|---|---|
| PhaseAWorkerRequest private constructor/Parse in IndependentControl.cs:13-44; stores only E/T/budget, accepts synthetic CONTROLLED_WAIT | Keep this type/parser unchanged; add immutable PhaseAProductionOperationRequest created internally only from a verified production operation context |
| TransportProtocol.cs: EncodeRequest/DecodeRequest/EncodeSyntheticResponse/DecodeResponse; ResponseDecoder fixed buffers | Keep all v1 functions/bytes/labels unchanged; add separately named PhaseAProductionOperationProtocol/ResultDecoder for the exact v2 layouts |
| FixedTransport.cs Permit and FixedReservation typed to the v1 request; AuthorizeFactory/Writer bind object identities/frame | Add a distinct production reservation/permit/context type with equivalent original owner/request/worker/run association, derived from approved production authority; never coerce v2 into a synthetic permit |
| FixedTransport.cs Execute/Bind/RunFixedTransport/RunFixedProcessTransport/adapter constructor | Add production typed boundary/adapter entry methods that reuse the existing independent decision and resource lifecycle; no second controller, v1 parser widening or general delegate/path execution |
| Atomic.cs CreateWithRequest, StartProcessReaders/CompleteProcessResponse use v1 permit/decoder | Add only production-context codec/permit selection at these seams; explicit exact three inherited handles and held approved actor token remain separate native factory work |
| AggregateSupervisor.ps1:15 exact PhaseAWorkerRequest check and sealed adapter/worker checks | Add explicitly paired approved production request/worker types under the same FIXED_PROCESS_TRANSPORT mode and original binding. Keep current synthetic branch intact; mismatched pairs reject |
| ReleaseSupervision.ps1:30 exact request check before PRODUCTION denial | After environment validation, retain exact v1 type for OFFLINE_SAME_USER and require the distinct verified production type for a future approved PRODUCTION branch. Five runtime configuration keys remain unchanged; keep AUTHORITY_NOT_PROVISIONED until approved binding exists |
| CanonicalLoader.ps1 validates canonical-v3 type set and same assembly | Preserve existing v1 marker/semantics; add a separate production-v2 type/binding marker check and coherent type-set validation when those types are implemented. No claim that v3 certifies new v2 types |

Proposed new signatures for focused review (declarations only, not source in R16A):

```csharp
internal sealed class PhaseAProductionOperationRequest {
    // Immutable fields exactly matching request values, private constructor.
    internal static PhaseAProductionOperationRequest FromVerifiedContext(
        PhaseAVerifiedOperationContext context);
}
internal static class PhaseAProductionOperationProtocol {
    internal static byte[] EncodeRequest(PhaseAProductionOperationRequest request);
    internal static PhaseAProductionOperationRequest DecodeRequest(
        byte[] frame, PhaseAVerifiedOperationContext expected);
    internal static byte[] EncodeResult(PhaseAProductionOperationResult result);
}
internal sealed class PhaseAProductionResultDecoder {
    internal PhaseAProductionResultDecoder(PhaseAVerifiedOperationContext expected);
    internal void Feed(byte[] input, int offset, int count);
    internal PhaseAProductionOperationResult CompleteInput();
    internal void Expire();
}
// New typed entry on the EXISTING independent controller, not a second controller:
internal string RunFixedProductionTransport(
    PhaseAProductionOperationRequest request, PhaseAFixedProductionTransportWorker worker);
```

PhaseAVerifiedOperationContext, its issuer and production worker/token/fixture binding do not exist yet. Their trusted source and lifecycle need separate integration approval; these declarations cannot be substituted for an implemented issuer. The existing offline core can supply reviewed operation bodies, but its disposable fixture constructor must not be repurposed as an unvalidated production path loader.

## Version compatibility and required regressions

v1 remains version=1/kind=1, 74-byte request/71-byte synthetic result and exact CONTROLLED_WAIT behavior. v2 version=2 uses 172/220 bytes and its distinct typed interfaces. No negotiation, implicit downgrade, auto-detection by scenario string or callback fallback. Selecting a v2-capable approved descriptor is a future explicit integration decision, not an additional field silently accepted by the five-key release API. The offline DLL is not that worker.

R16A executed the unchanged v1 regression body with canonical inputs: round trip, short reads, version, zero budget, length, unknown operation, oversized request, partial response/EOF, duplicate/truncated/wrong-attempt/late/oversize/sticky/invalid-encoding/multiple-frame rejection. Source hashes of v1/CONTROLLED_WAIT/admission/controller/production guards are unchanged. Static layout checks validate the proposal's field offsets and 15 exact selectors; no implemented v2 parser is claimed.

After focused approval and source implementation, require a growing-read overflow result preserving byteCount 4097 with SIZE_LIMIT and rejecting that count in ALLOWED, plus exact request/result round trips for every selector; each malformed field/length/reserved bit/enum; nonzero lowercase IDs; budget boundaries; content/count/flag contradictions; absent/wrong context/fixture/role/installation/image/reservation/run; precondition versus actual denial and partial IO; frame truncation/trailing/overflow/duplicate/replay; all v1↔v2 cross-version rejections; late/expired results and retained IO; manager/permit substitution; unchanged v1 tests; unchanged full-report D05 schema and claim-specific F01-F04 durable provenance. Test a worker-reported ALLOWED and an actual unexpected access/mutation distinctly from cleanup. Native portions require separate NV.

No new final.v1 fields/cases/statuses are proposed. Worker outcome ALLOWED is neither application authorization nor SECURITY PASS; a separate manager probe cannot prove the original worker's operation. The 15 operations do not certify P01-P03/H01/U07 application mutation, old-writer, pending visibility or delayed-IO integration claims.

