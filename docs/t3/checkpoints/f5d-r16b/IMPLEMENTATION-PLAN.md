# R16B bounded offline codec implementation plan

> For agentic workers: execute task by task using the TDD and execution skills; obtain one fresh independent review of the completed change before the authorized commit/push.

Goal: implement the exact approved v2 byte/data validation contract without production construction, authority or execution.

Architecture: immutable untrusted wire data and pure validation/hash helpers in `EtherMemories.PhaseA.R16B`, compiled separately from the unchanged canonical loader. Incremental fixed-capacity request/result decoders accept an explicit EOF signal; no stream/process/file operation or dispatch is added. Production typed requests and the trusted context issuer remain absent.

Tech stack: existing Windows PowerShell 5.1 Add-Type / compatible C# and .NET Framework. No dependencies or runtime pins change.

Spec: `../f5d-r16a/PRODUCTION-PROTOCOL-v2-PROPOSAL.json` SHA-256 `79965CAA93777A8A0D4487B28F40F380DE75B90EF35B3B5DCB487B940EB4B2E6`, and published `PRODUCTION-PROTOCOL-COMPATIBILITY.md` SHA-256 `2BF3316A7E128D5D606529105ADF16BBDA643A0D00A041F6F04EC3275026C414`. Owner R16B approval applies to offline components only. Existing review commit: `779138d4fb2a61103a78bd0592c2e71301410388`.

## Global constraints

- Request/result exactly 172/220 bytes; payload 168/216, unsigned little-endian; one frame and EOF.
- Preserve 15 selectors, five outcomes, 14 reasons, five flags, domain-separated context digest and 4097 Read overflow failure-only rule.
- v1 stays 74/71 bytes and CONTROLLED_WAIT; no downgrade/fallback. Core, loader, admission, controller, protected references and pins remain unchanged.
- Production context issuer, production typed request construction, dispatch, native actor/Job/factory/fixture integration and FIX006 evidence remain unavailable.
- Data validation is not authentication, an authority grant, observation verification or security acceptance.

## Review focus

- Mutable caller arrays must not change immutable request/results after validation: constructor/getter defensive-copy assertions.
- A fully filled buffer is not EOF: no result before CompleteInput; every truncation, split, extra byte and terminal retry is tested.
- Error results must not erase counts or invent flush/close/digest facts: explicit partial/error/overflow/contradiction cases.
- Matching wire identifiers or digests must not create production capability: separate types, unchanged loader/release guards, no issuer/factory/dispatch API.
- Empty Read digests and expectation length differ from observed authorization: explicit empty-target expectation, known empty SHA and nonempty/zero cases.

## Task 1: data, request and correlation components

Files: add `scripts/t3-phase-a/PhaseA.OperationProtocolV2.cs`, `.Tests.cs`, `.Tests.ps1`.

Interfaces: immutable internal `WireRequest`, `WireResult` and `ResponseExpectation`; closed `Scenario`, `Outcome`, `Reason`, `Facts`; static `OperationProtocolV2.EncodeRequest(WireRequest)`, `DecodeRequest(byte[], WireRequest)` and `ComputeContextDigest(...)`. Result expectation is untrusted association data plus a Read bound/explicit empty-target allowance, not a fixture/authority provider.

- [ ] Write the runner and request/association/digest/golden-vector/immutability regressions first; record expected missing-feature RED.
- [ ] Implement fixed field validation and pure domain-separated SHA-256, defensive copies and exact request encode/decode.
- [ ] Verify all selectors, identifier/budget/digest bounds, field offsets and wrong request associations. No production FromVerifiedContext method or issuer is implemented.

## Task 2: results, framing and compatibility

Interfaces: `OperationProtocolV2.EncodeResult(WireResult, ResponseExpectation)`, `DecodeResult(byte[], ResponseExpectation)`; `RequestDecoder` and `ResultDecoder` with `Feed(byte[], int, int)`, `CompleteInput()` and `Expire()`; fixed internal accumulation, no arbitrary delegates or execution.

- [ ] Write legal/illegal outcome and fact cases, actual count/overflow preservation, golden result vector, malformed/replay/framing/expiry/cross-version tests before implementation.
- [ ] Implement exact documented result matrix; reject contradictions without replacing observed inputs. Validate structure only; no worker-core observation adapter.
- [ ] Implement bounded sticky-terminal incremental framing. Explicit CompleteInput is the caller's EOF signal, never inferred from a full buffer.
- [ ] Run the new suite; record every failure/repair. Use isolated negative source mutations to prove critical regressions reject defects; do not alter source/pins to manufacture GREEN.
- [ ] Run unchanged v1, core, canonical compilation/PowerShell parsing and production-closed guard checks. Run applicable project verification; no timing/native campaign.

## Task 3: evidence, review and synchronization

- [ ] Record exact changed paths, bounded source/tests patch, compatibility results, remaining R16C/FIX006 gaps, SHA-256 manifests and R16B-IMPLEMENTATION-REPORT.txt. Raw logs/build outputs remain outside the public worktree.
- [ ] Obtain independent whole-change review against the approved contract; fix demonstrated defects with RED/GREEN evidence.
- [ ] Inspect publication/diff/whitespace and frozen identities; commit and ordinary-push only the existing R16B branch. Verify remote identity and standard CI.

Ruling: the approved offline scope is narrower than the proposal's future production type signatures. Implement untrusted DTOs, not a placeholder PhaseAVerifiedOperationContext/FromVerifiedContext factory. A later integration review must supply the actual authority and observation bindings. The owner has already approved design and execution; no repeated design or method approval is needed.
