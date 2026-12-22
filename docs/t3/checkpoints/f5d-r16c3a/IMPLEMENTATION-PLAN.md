# R16C.3A bounded claim-format implementation plan

Execute inline with planning/TDD and a fresh independent source/publication review. Owner authorization is the accepted R16C.3A request, not a new architecture approval. Existing isolated branch/worktree is reused at 328b279231f1edf0f36646d53a1d48574b5591f1.

Approved input hashes: claim-body proposal07203DC7BC25C6E1AA460C06AE77A5D0A8B6CD1A945A6E326083A6D94B238001; receipt-interface decisions1E8FAE4FB446451214C7EC65B9481FF9D72B9DA91F4BAA396807A69215248AE4. Both verified before editing. Neither approved document is modified.

## Interfaces and files

- Add PhaseA.ClaimBodyFormat.cs: internal immutable OfflineClaimBody; OfflineClaimBodyCodec.Serialize/Parse for exact nine-field UTF-8/no-BOM/single-LF body, <=1024 bytes; pure conservative OfflineClaimCompatibility.Classify over supplied object-state/bytes. No paths, filesystem writes, independent claim authority, lease, issuer or dispatch.
- Add PhaseA.ClaimBodyFormat.Tests.cs and .Tests.ps1: positive all15 canonical scenarios, disposable JSON-free claim-body fixture bytes, malformed/legacy/unknown/ambiguous inputs, immutable byte copies and constant non-authority flags. New components stay outside canonical loading; reuse unchanged v2 selector identity validation only.
- Add one RECEIPT-CONTRACT-OWNER-REVIEW.md containing exact proposed fixture/acquisition schemas, canonicalization/producer/verifier/lifecycle contracts and explicit coordinator first-key mapping. No receipt serializer or trusted producer implementation. Preserve separate FIX006 reference and RED.
- Add updated dependency register, verification/failure/compatibility report, actual lineage patch, independent review, changed-file inventory, SHA-256 manifest and R16C3A-REPORT.txt. Raw logs/fixtures remain outside public repository.

## Tasks

- [x] Write tests and preserve missing-component RED. Implement parser/serializer with canonical ASCII-compatible UTF-8 fields, nonzero lowercase32hex IDs, exact existing15 scenario names, canonical SID, constant PRODUCTION and CLAIMED_UNRESOLVED. No schema widening/padding/alternate namespaces. Demonstrated new defects get a retained RED test before correction.
- [x] Implement conservative supplied-state classification: existing file is consumed regardless of body; valid legacy stays synthetic/untrusted, unknown/partial/corrupt remains unknown; unavailable/ambiguous or reported absence never grants eligibility. Null byte count stays unknown; oversized diagnostic input is not copied as a full bounded record. No field or result asserts actual authorization, completion, durability or replay proof.
- [x] Run applicable unchanged authority/context, admission/fault/replay/manager, core, adapter/fault, v1/v2, canonical and release/production-denial regressions in disposable fixtures. Compile isolated library with zero public exports; parse PowerShell. Preserve all old source, R9 and26 pins. No full timing campaign or FIX006 run/repair. Standard CI supplies project matrix verification after reviewed push.
- [x] Consolidate exact receipt/local-record proposals and coordinator decision against real source, with adopted dependency wording. Check source compatibility and identify every future interface change; do not silently reinterpret parameters or imply current producer/reader compatibility.
- [ ] Independent review, resolve findings, verify exact patch replay/manifests/private scan and all567 old baseline blobs unchanged. Commit/push on existing branch normally; verify remote identity and all four standard CI jobs. No merge/force/tags/release.

Review focus: numeric/whitespace enum aliases, duplicate/trailing fields and malformed UTF-8; unknown/oversized/unreadable record classification must never become a valid production record or absence; caller mutation cannot alter immutable data; receipt proposal must represent missing/partial/adverse observations and original producer association without fabricated positives; coordinator run/experiment mapping must preserve old caller semantics and separate installation/session/durable consumption scopes.

WA/IA/PS PENDING; production authority NOT_PROVISIONED; production context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; RELEASE NOT_AUTHORIZED.
