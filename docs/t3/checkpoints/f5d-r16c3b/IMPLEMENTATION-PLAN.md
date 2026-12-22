# R16C.3B isolated receipt-format implementation plan

Execute inline with TDD and independent review. Baseline0028af5632cfe48a2f0446ccb8c30b614281b11d; contract SHA25653FF8310B687C3596D02B77503759C83C2D8534EB4544C166E493B6EBF182138 verified before edits. This executes the owner's bounded offline approval, not a producer/authority/dispatch approval.

## File and interface decisions

- PhaseA.ReceiptCanonicalJson.cs: internal immutable ReceiptValue tree and bounded project-specific canonical JSON reader/writer. Exact ordered keys/arrays, strict UTF-8, only quote/backslash escapes, one LF; max1,048,576 bytes, structural depth/node/member limits above all valid closed-schema shapes. No RFC8785 claim. No IO.
- PhaseA.ReceiptFormats.cs: OfflineReceiptFormats.FromUntrustedValue/Serialize/Parse; both exact schemas/shared types/Obs classifications and computed observation-state validation. Immutable OfflineReceipt with defensive canonical bytes and constant false authority/authenticity/dispatch flags. RequireSameSuppliedContext/RequireSuppliedAssociation compare supplied data only; no original-manager capability or coordinator is issued.
- PhaseA.ReceiptFormats.Tests.cs/.Tests.ps1: explicit untrusted complete/partial/failed/adverse records, canonical and malformed inputs, type/association mismatches, size/structure/copy/resource boundaries. Resource mode runs separately in a fresh process with CLR allocation/retained heap observations and controlled128-record retention; this does not approve production memory.
- Checkpoint docs/lineage patch: exact inventory, failures, resource results/PS decisions, finite consolidated integration sequence, independent review and manifest. Raw source/build/resource evidence stays outside public repository.

## Steps

- [x] Write focused tests and preserve missing-component RED; implement bounded canonical tree/reader/writer.
- [x] Implement exact receipt schema, shared type and Obs/state validation, immutable snapshots and supplied-context consistency. Positive observed false/zero, partial/error facts, valid adverse data and late observations remain representable. No authentic status is inferred.
- [x] Run focused/resource tests and retain initial failures/repairs. Measure normal and near-limit fixture/acquisition encodings, parser/copy allocations, retained heap and128-record cost; distinguish observations from production guarantees. Existing coordinator32/128/128 count limits stay unchanged.
- [x] Verify narrow v1/v2 cross-format rejection, current admission/release denial and exact preservation of all583 baseline files/R9/26 pins. Do not repeat completed full implementation/timing campaigns. Typecheck/build and fresh standard CI provide project checks.
- [x] Produce one finite integration sequence with independent FIX005 work and separately authorized F01/F02/relied-upon F03/F04 dependencies. Independent whole-change review; byte-exact source patch replay; reviewed commit/push on existing branch; remote identity/four-job CI readback.

Review focus: oversize input rejected before clone/decode; malicious nesting/member counts and SD blobs cannot bypass bounds; project-specific canonical encoding is not generic JSON/RFC8785; false/zero/failed/partial observations are not replaced by expected values; supplied matching IDs and successful format validation never become producer authentication or dispatch eligibility.

No production claim writes/provisioning/permission changes/native acquisition/factory activation/FIX006 port or bridge/runtime repin/force-push/merge/release. WA/IA/PS pending; production authority NOT_PROVISIONED, context issuer NOT_IMPLEMENTED; production/native/T3 HOLD; FIX005 BLOCKED; FIX006 INCOMPLETE; LIVE UNVERIFIED; release NOT_AUTHORIZED.

Implementation/evidence/review steps are verified locally. Commit/push and standard CI are post-review publication actions; their exact outcomes are recorded externally after execution, not presumed by checked implementation tasks.
