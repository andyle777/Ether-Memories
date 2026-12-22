# M5 F01/F02 source integration implementation plan

> For agentic workers: use superpowers:executing-plans with test-driven development.

**Goal:** Original coordinator/reservation publication and reader composition with M1-M4, verified offline.
**Architecture:** Minimal semantic port of reviewed FIX006 state coordinator, native acquisition/ref checks and manager injection. Original controller owns typed offline bridge; acquisition, original-operation and subsequent verification remain distinct. No production context is issued.
**Tech Stack:** Windows PowerShell 5.1, existing .NET Framework compiler, C#, Node project verification.
**Spec:** ../f5d-m4/M5-AUTHORIZATION-PROPOSAL.md; SHA256 8DBB8A287063D65C9E3B89977D9F3D28E819F62B55FB966829973DBBBA18B9FF. Owner M5 scope is the binding authorization.

## Global constraints
Preserve M1-M4 and fixed15 scenarios, v1/v2 and accepted receipts. No native activation/provisioning/permissions/production claim writes. No M7 persistence/WAL/verdict change, reference alteration, repin, merge or release. E/T coordinator key and durable I/E/T identity unchanged. WA/IA/PS pending; all production/native gates retained.

## Review focus
- Generic coordinator publication or same bytes must never authenticate LIVE.
- Failure before full acquisition must retain partial facts without inferred values.
- Publication precedes property-policy rejection; cleanup abort never refunds seen eligibility.
- Original worker result and later verification stay separate after adverse/error paths.
- Same M3/M4 ticket retains evidence charges; no eviction or assumed heap bound.

## Tasks
- [x] T1 RED-first original-source coordinator publication/readback and reduced/concurrent capacity tests; port only required preparation source hunks and retained-handle inspection into current canonical source.
- [x] T2 RED-first original full-context M1-M4 bridge, same original ticket accounting, automatic actual-return binding; positive and copied/mismatch/replay/abort/partial/adverse tests.
- [x] T3 Native source reader closure and production-denial tests; no genuine source provider created by test data. Preserve original race RED and authentic original-operation dependency.
- [x] T4 Applicable component/project regressions, independent source/evidence review; retain all RED and repairs. Inventory, patch, resource observations, M6/native/M7 dependency map, manifest/report.
- [ ] T5 Reviewed non-destructive successor publication, exact remote and four standard CI checks; private evidence archive and final receipt.

## Interface ledger
T1 -> T2: same PhaseAEvidenceCoordinator and original Reservation own E/T state. Full I/E/T/R, session, original M1 reservation, worker/fixture/acquisition and original invocation stay separately reference-bound; generic state API grants no provenance.
T2 -> T3: offline composition remains explicitly untrusted; genuine native acquisition checks use retained original child/token and original manager/coordinator, never offline receipts. No production issuer/factory activation.
T2 -> T4: charge same M3ReceiptTicket; no new byte/count authority. Late/partial originals retained independently from eligibility and cleanup.
Owner-approved design is reused; no architecture re-approval or new requirements campaign.
