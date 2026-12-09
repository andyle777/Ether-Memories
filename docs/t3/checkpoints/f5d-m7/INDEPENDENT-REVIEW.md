# Independent M7 contract/source review

Date: 2026-12-09 Australia/Sydney. Reviewer: separate agent `m7_contract_review`, supplied the exact owner request, baseline and draft files without the implementation author's conversation history. Read-only review, followed by targeted closure review. Reviewed baseline HEAD remained `61d32b18ff1aa07c85de2656095bb121a428cb34`; only new M7 documentation was reported as untracked.

**Final disposition: CONTRACT_READY_FOR_OWNER_REVIEW -- documentation checkpoint only. No remaining material blocker found in the focused source/contract review.** This is independent source/document inspection, not owner approval, executed implementation verification or production acceptance.

Initial findings and repairs are preserved here:

1. M5 Status/Aborted were omitted and the draft referred to a nonexistent serialized partial-status field. Added the seven exact baseline status strings and actual Aborted value, with nullable source semantics. The author also caught and corrected an initially mistyped status name to exact `ABORTED_ORIGINAL_OBSERVATIONS_RETAINED` before closure.
2. Sequence 1 had no place for exact later lifecycle/resource facts. Added separate subsequent M5 status, M6 lifecycle/resource snapshot and Stage2 snapshot; original pre-cleanup evidence and assessment remain immutable.
3. Existing Stage2 completed/partial canonical blobs omit launchError and lifecycle. Added a closed Stage2 snapshot (25 fields), lifecycle (11) and child (11) for actual failure/wait/exit/cleanup facts. Existing blobs are no longer described as full raw evidence.
4. Targeted review found Stage2-only evidence lacks the original M6 32-byte request nonce. Explicitly retain unavailable nonce/digests as null in both signed association and independent expectation; do not convert the different legacy Guid-N nonce into an original M6 nonce.
5. The author added actual start/end observation ticks and acknowledged that M6's separate resource read is not an atomic combined snapshot.

Reviewer checked: framing arithmetic (21-byte header, four-byte length, 384-byte signature, maximum payload 1,048,167); existing canonical primitive/shape bounds; unknown-write no-frame behavior; exact status/source shapes; independent public authority/expected inventory; pending-required marker and replay/rollback/adverse-floor handling; cleanup barrier and distinct facts; honest unmeasured resource claims; unchanged final.v1 and authorization boundaries.

The surviving trusted test manager is the explicit offline authority across independent verifier-process restarts. No manager/host restart protection, same-authority adversary protection, original native provenance or production authority is inferred.

Limitations: no serializer/signature/IO/restart implementation, no test execution, no native campaign or production acceptance. The reviewer did not independently reproduce historical M1-M6 tests. Public inventory/hashes and remote/standard CI readback are checked separately by the publishing agent. Initial and closure review records are retained privately; exact final contract and plan identities appear in SHA256SUMS.txt.
