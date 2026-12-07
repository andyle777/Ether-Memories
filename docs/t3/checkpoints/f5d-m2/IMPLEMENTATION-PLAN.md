# M2 fixed worker and typed transport implementation plan

**Goal:** actual bounded disposable core/v2/observation/M1/controller composition, with original invocation binding and no production entry activation.
**Architecture:** separate explicit offline typed configuration/worker/transport. Reuse original M1 manager/session/reservation and its exact attempt start in the existing RunWorker, with retained M1 state restored only after M2 thread exit and disposable fixture reconciliation. No second controller or native factory.
**Tech Stack:** existing Windows PowerShell5.1/.NET Framework/compiler and unchanged fixed core/v1/v2 codecs, observation adapter, authority/claim/receipt components.
**Spec:** existing M2 row in ../f5d-r16c3b/FINITE-INTEGRATION-SEQUENCE.md and current owner M2 request over c639686ba88fa160445cb965efcfbb3c66b3a3a1.

## Global constraints

Existing branch dev/v0.8.0-t3-r16c-integration. Preserve M1 and M1-IR-01 repair/RED, all15 scenarios/5 operations, v1 74/71 and v2 172/220, unknown-write-count no-frame, actual partial/adverse facts, original deadlines and ownership. No arbitrary paths/commands/scripts/executable selection or callback fallback. No provisioning, production claims/permissions, native/privileged factory, final production issuer, FIX006 expansion, repin, force push, merge or release. WA/IA/PS pending.

## Implementation decisions within adopted scope

- New PhaseA.M2.FixedWorker.cs: sealed internal offline worker/descriptor/configuration/data/invocation/observation types. Disposable core created only through existing fixed factory. Typed untrusted receipt inputs reuse closed formats; hashes are correlation only. No authentic producer, final context or production artifact approval.
- New PhaseA.M2.TypedTransport.cs: additive controller partial for bounded request feed/EOF/run/result/reconcile methods. Original manager registries and exact M1 request/preparation/binding/descriptor/worker refs are required. Result envelope is registered at actual original Execute return and cannot be remapped from supplied CoreResult. Original actual facts retained even on map/transport failure; unknown write count emits no frame.
- Necessary M1 integration: two optional partial hooks, recording its exact original attempt start after successful bind and preventing cleanup while M2 owns a fixture/operation. Hooks erase when M2 is not compiled. Existing M1 behavior, identity/claim logic and original-owner guard remain unchanged. M2 uses existing RunWorker with the original start/budget; it preserves/restores original retained M1 fields after actual M2 exit/cleanup. No M1 setup/dispatch permit advances.
- New explicit PhaseA.M2.OfflineLoader.ps1 validates a complete same-assembly canonical/M1/core/v2/adapter/receipt/M2 typeset and fixed marker/type references, rejects partial/duplicate/mixed types and preloaded v1-only state. Existing canonical loader and strict production release configuration stay unchanged; no runtime pin or deployable worker artifact is introduced.
- Test runners create only fresh disposable admission/core fixtures and explicitly untrusted receipt samples. Copied-source observation faults reuse prior controlled test seams, with source identity preserved and no product fault switches.

## Review focus

- Identical wire fields/digests cannot substitute an invocation, original manager, worker descriptor, observation or cleanup owner.
- M1 cleanup must reject active/pending/unreconciled M2 ownership; M1-IR-01 remains rejected even after failed rebind.
- Original deadline includes admission/encoding/transport/core; no fresh budget or late successful publication. Late/partial/adverse observations survive.
- Malformed/trailing/truncated/v1 inputs never enter the fixed core; no EOF inference from a full buffer.
- Source operation observations cannot be inferred from supplied receipts, expected denial, later snapshots, cleanup, payload hash or a throwing write's unknown count.

## Tasks

- [x] T1 Write missing-component RED and focused positive/negative tests before implementation.
- [x] T2 Implement fixed offline worker/configuration/data/typed transport and minimal M1 hooks; all15 mappings, original request/result association and owner/clock invariants.
- [x] T3 Implement strict separate offline loader; verify fresh/repeated, old canonical coexistence, partial/duplicate/mismatched type and production configuration rejection.
- [x] T4 Run M2 copied-source partial/error/unknown-write/late/cleanup fault cases; preserve initial failures/repairs. Run applicable core/codec/adapter/authority/claim/receipt/M1/guard regressions, parsing/combined compilation/typecheck/build/project tests. No repeated full timing campaign.
- [x] T5 Independent source/evidence review; exact source/test patch replay, inventory, exit map, loader/configuration evidence, M3 dependencies, report and manifest. Preserve source/history/pins/private evidence.
- [ ] T6 Reviewed commit/push existing branch; exact remote/full-tree/protected-reference readback and four standard CI jobs; private final evidence archive and delivery receipt.

Ruling: use the existing adopted design and continuous authorized implementation, not another requirements/approval campaign. Snapshot/optional-hook mechanics are implementation choices needed to compose the single existing controller while preserving M1. Production success remains unavailable until genuine dependencies and later separate scopes/approvals exist. M1 receipt-resource candidates1/16/2MiB, one parse and unresolved retention remain PENDING_PS; no resource profile activation.

T6 is post-review publication/evidence closure; exact results are recorded privately after push to avoid self-referential commit identities.
