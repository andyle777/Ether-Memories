# Implemented observation mapping

The exact approved field orders/layouts remain in ../f5d-m7/DURABLE-EVIDENCE-CONTRACT-OWNER-REVIEW.md. Project-specific canonical bytes are not RFC 8785. Existing final.v1, receipts and v1/v2 layouts are unchanged.

| Original source | Durable destination | Integrity limit |
|---|---|---|
| Original M1 binding/request/authority/profile and consumed claim readback | association | Original digest retained at consumption; current bytes must match; no identity or checksum becomes authority |
| Original M5 reservation/view | acquisitionCanonical, fixtureReceipt, acquisitionReceipt, sourceStatus/sourceAborted | Original references and frozen same-gate view; no copied locator |
| Original M2/Core observation | originalOperation, stages, before/after, mappedFrame | Actual partial return flags/counts/errors; later snapshots separate; unknown write count has no frame, no zero count and no invented Read digest |
| Original M4 captures | factory/preflight/revalidation/subsequent verification snapshots | Separate observations, nullable partial facts preserved |
| Explicit untrusted Stage2 attachment on original M6 context | stage2Canonical, stage2PartialCanonical, stage2FinalInspection, stage2Snapshot | Exact existing formatter bytes; final inspection separate; launch/timeout/exit/adverse facts frozen; supplied LIVE label remains untrusted |
| Separate later supplied Stage2 attachment | cleanup.stage2Snapshot | Later close failure never rewrites earlier token/operation facts; each phase capture-once |
| Original M6 clock/lifecycle and M3 resources | lifecycle, cleanup | Existing monotonic cutoff/budgets; modeled Job/process accounting never NativeVerified; actual cleanup entry required |
| Owned M7 IO | immutable IO view | Captured, attempted, Write returned, Flush returned, close returned, readback verified and inventory verified separate; producer cannot claim future restart |
| Independent process public-only historical reader | M7HistoricalView, OriginalPayload | Signature/inventory verification grants no admission/context/dispatch; explicit old pin is historical inspection only |
| Existing D05 assessment | assessment/offline adverse floor | Offline adverse FAIL survives exception/interruption/later cleanup; production verdict UNVERIFIED without authentic original provenance |

No production Stage2 publisher, private-key importer, context issuer or native verifier bridge is implemented. The attachment accepts data for this isolated offline composition only and does not assert that its strings and snapshots came from an authentic producer.
