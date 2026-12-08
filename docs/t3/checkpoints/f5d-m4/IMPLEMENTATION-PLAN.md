# M4 fixture attachment and original-operation association implementation plan

**Goal:** bounded disposable fixture consumer/attachment and original-invocation association using existing M1-M3, fixed core/inventory and receipt format.
**Architecture:** optional disposable-factory origin/cleanup hooks capture actual factory-created directory and seed identities. The same original controller attaches M4 to the original M3/M2 references and exact supplied receipt object. Pre-operation validation holds directory leases and compares bounded actual observations to factory origin and untrusted supplied data. Actual M2 original-operation envelopes and one subsequent verification snapshot remain separate immutable records. No authentic producer, production fixture path or native process authority is introduced.
**Tech Stack:** existing Windows PowerShell5.1/.NET Framework/compiler; unchanged v1/v2 formats, receipt encoding and fixed operations.
**Spec:** current owner M4 request over b5108ba2621ffc29aa676545584b0999f6957f42; existing M3 M4 dependencies and finite M1-M8 roadmap. Execute inline with TDD and independent review. Existing adopted design/scope is authorized; no architecture or requirements campaign.

## Bounded changes

- PhaseA.FixedOperationCore.cs: partial declaration and optional origin/cleanup hooks plus internal cloned fixed-inventory access. Existing operation behavior and public factory perimeter remain; no supplied filesystem path. Hooks erase when M4 is absent.
- New PhaseA.M4.CoreOrigin.cs: original disposable core/root/protected/control and seed observations captured at the existing factory. Independent of supplied receipt fields. Actual read metadata/digests are pre-operation observations, never worker Read facts. Cleanup revalidates original directory identities before existing path-based cleanup.
- New PhaseA.M4.FixtureAttachment.cs: actual bounded handle-based metadata/security/read observations; original-owner registration, complete receipt consistency consumer, held-directory lifetime, partial/error retention, immutable original worker association and distinct one-shot later verification. Original physical identity is not inferred from a path/checksum/receipt. File read handles close before the fixed operation so all five operations retain existing behavior. No claim of handle-bound native original-operation provenance or race-free hostile filesystem protection.
- Minimal optional hooks in M3 ResourceComposition coordinate before/prepared/return/publication/cleanup; original M3 closing intent guards attachment/start and verification/cleanup. Actual validation and handle release stay outside controller gate; original retained-thread checks/deadlines remain. Direct M2 cleanup cannot bypass an attached unresolved M4 lease.
- Reuse M3 receipt ticket, parse gate and capacity. Charge at most four retained fixed-snapshot envelope reservations (factory origin, preflight, immediate revalidation, follow-up) using the existing1MiB unit inside16MiB candidate capacity. Preserve2MiB pair reservation/count limits/copy charges; no eviction. This is additional engineering backpressure for retained M4 observations, not approved heap/install-wide configuration. Preexisting factory observations and native/managed overhead are disclosed.
- Strict separate fixed-source M4 loader; source/test files for positive15 mappings, ownership/substitution/partial/deadline/cleanup, observation separation and controlled copied-source failures. No arbitrary commands/images/scripts/targets.

## Review focus

Missing/copied/stale/substituted original associations cannot mutate another owner's attachment. A failed original attachment is terminal for offline execution, with original attempt/evidence retained. Constructor-time identities belong to the exact core object, not user-provided records. Root/reparse/hardlink/type/security/content changes reject when observed. No live filesystem IO under the controller gate. Pending validation/verification cannot race lease release or M3 reconciliation. Later verification cannot replace the original observation; unknown-write no-frame remains. Cleanup failures and subsequent actual completion retain earlier facts; M3 expiry/count/backpressure behavior stays intact.

## Tasks

- [x] T1 Preserve baseline and missing-component RED; write meaningful positive/negative tests before product implementation.
- [x] T2 Implement bounded origin/consumer/controller/accounting hooks; preserve every actual RED and repair; verify partial and adverse data.
- [x] T3 Run exact M4 positive15/negative cases, copied-source faults, strict loader, applicable M1-M3/core/protocol/authority/receipt/accounting/denial regressions, compile/parse/project. No repeated complete timing campaign.
- [x] T4 Independent source/evidence review; patch replay, exact inventory/exit map/resource observations/M5 proposal/report/manifest and preservation checks.
- [ ] T5 Reviewed commit/push existing development branch; exact remote tree/reference readback/four standard CI jobs; private evidence archive/receipt.

WA/IA/PS PENDING; authority NOT_PROVISIONED; authentic producers/context issuer NOT_IMPLEMENTED; production integration/native/T3 HOLD; LIVE UNVERIFIED; FIX005 BLOCKED; FIX006 INCOMPLETE; RELEASE NOT_AUTHORIZED. M5-M8 and FIX006 implementation are not authorized by M4. No production provisioning/claims/permissions/privileged activation/repin/force push/merge/release.

T5 remains post-review publication/evidence closure; exact remote/CI/archive outcome is recorded externally after publication.
