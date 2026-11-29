# Consolidated G02-G04 deployment owner ballot

**WA: PENDING. IA: PENDING. PS: PENDING. No choice is selected.**

R13 granted RQ only. This preparation request grants none of these approvals.
The adopted v1.0 contract, 69 IDs and 16 A selections remain intact; this ballot
does not ask the owner to repeat G01 adjudication.

Readiness is PARTIAL because concrete production targets/profiles are missing.
The exact approval forms below are deliberately ineligible for a production grant
while their required identities are NOT_PROVISIONED. Approval of this document's
hash alone cannot approve an unspecified future image/configuration or operate
as a standing conditional authorization. Once the missing target is supplied,
verify its exact identity and obtain an explicit decision referencing that target.

## WA -- G02 worker artifact approval

**Exact proposed decision:** Approve only the specifically identified fixed-worker
deployment image, its version/hash/source/build/trust/dependencies/deployment
manifest and supported operation scope. There is currently no complete production
approval target. The recommended present decision is DEFER, pending B01.

**Exact identity:** The observed offline fixture is
f5d-r9/build-artifacts/offline-PhaseA.FixedWorker.exe, 70,656 bytes, SHA-256
400F52074E6F61B3DD07F775B0542A097319028F809D46730B6E29C4D90D6351.
Its original retained name is evidence/pfa1db47/PhaseA.FixedWorker.exe.
The production-selected image/version/hash, signing or approved unsigned policy,
deployment path/dependency manifest and approved runtime/architecture are
NOT_PROVISIONED. The fixture identity does not fill those missing fields.

**Supporting evidence:** G02-WORKER-APPROVAL.md and
evidence/WORKER-ARTIFACT-IDENTITY.json identify the eight historical build sources,
fixture-root instrumentation, recorded compiler procedure/environment, retained
11-case lifecycle, protocol and independent source/content review evidence.

**Limitations:** CONTROLLED_WAIT synthetic protocol only; Real is an ordinary
same-user exchange, not native Job/suspension/descendant proof. EXE byte-for-byte
reproduction/original compiler pin is not established. Embedded certificate-table
size is zero; no signer or unsigned deployment policy is approved. These are
recorded limitations, not an automatic new signing/determinism requirement.

**Choices (all unselected):**

- APPROVE_EXACT_TARGET: only after a complete actual target packet is supplied,
  verified and explicitly referenced. This choice is not currently eligible and
  cannot approve the NOT_PROVISIONED fields.
- REJECT_TARGET: decline use of this test fixture as the production target;
  identify the missing/different deliverable without changing the adopted contract.
- DEFER: keep WA pending until B01 and the required E01/E02 assurance disposition
  are sufficiently defined. Recommended now.

**Scope and consequence of a later valid approval:** WA approves that artifact
identity/supported use only. It does not grant IA provisioning, PS binding/source
changes, NV execution, native PASS, FA or RA. Signing/rebuilding/replacing bytes
requires a new verified identity and explicit approval.

**Rejection/deferral consequence:** G02 remains open and its G04/G05 closure
dependencies remain blocked. Existing offline source/evidence is preserved.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## IA -- G03 installation authority provisioning

**Exact proposed decision:** Approve only a concrete independently controlled,
administrator-provisioned protected machine-authority profile and its bounded
provisioning/readback procedure, bound to the exact intended installation/store.
The profile is currently absent; recommended present decision is DEFER, pending B02.

**Exact configuration identity:** Authority location/schema/profile hash,
provisioner/configuration owner, expected installation ID, canonical store root,
protection/permissions, supported host/principal, recovery/administration procedure
and existing-store treatment are all NOT_PROVISIONED. The existing synthetic
Admission-Test-Authority record is evidence only and is not the production profile.

**Supporting evidence:** G03-INSTALLATION-AUTHORITY.md, frozen Authority.md and
FixedTransport.cs:73-159; preserved independent-authority, A/B/A, first-dispatch,
manager/permit, replay/race and claim-failure regressions.

**Limitations:** Synthetic authority provides logical separation within its
offline trust model, not protection from equivalent filesystem/manager authority.
Current production authority/capability binding is absent and deliberately denied
(B03). A future configuration file alone cannot make the existing code dispatch.
No migration/deletion/reset of consumed claims is approved or proposed.

**Choices (all unselected):**

- APPROVE_EXACT_PROFILE: only after a complete actual profile/procedure is supplied,
  identified and explicitly approved. This is not a present provisioning grant.
- REJECT_PROFILE: decline promotion of the synthetic fixture design/identity to
  production, or reject a later concrete profile with specific reasons; independent
  authority remains an adopted requirement.
- DEFER: keep IA pending until B02 is exact and B03's implementation/ownership
  dependency is explicitly addressed. Recommended now.

**Scope and consequence of a later valid approval:** Only the specified authority
provisioning/protection/readback scope in the approved environment. No arbitrary
account/ACL/machine changes, no PS implementation authorization, no native execution
or final/release acceptance follows. Any new or existing-store compatibility
change must preserve consumed claims and be explicitly scoped.

**Rejection/deferral consequence:** G03 remains open; no production authority is
created and related G04/G05 dependencies remain blocked. Synthetic tests remain
separate and unchanged.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## PS -- G04 supervision configuration and ownership

**Exact proposed decision:** Approve only a concrete five-field release profile,
its exact worker/authority linkage, request source, caller/session/configuration
owner, Job/process/group policy and retained-resource/recovery ownership. No such
complete production profile/binding packet is currently present. Recommended
present decision: DEFER, pending B03-B05 and concrete G02/G03 targets.

**Exact configuration identity:** Existing schema is phasea.release.supervision.v1
and executionMode is FIXED_PROCESS_TRANSPORT. Actual approved environment, worker
descriptor values, aggregate/attempt/cleanup budgets, caller/request source,
owner identities, native factory/Job policy and configuration/binding hashes are
NOT_PROVISIONED. Existing structural rules are detailed in
G04-SUPERVISION-CONFIGURATION.md; no production values are populated here.

**Supporting evidence:** Frozen release configuration tests, exact process adapter/
binding guards, controller/deadline/publication tests, 11-case lifecycle evidence,
admission suites and scoped independent review. Native scaffold/interface and
the deliberate authority guard are identified by exact retained source hashes.

**Limitations:** B03/B04 are real missing production bindings, not just absent
test logs. The process-local lane does not prove restart recovery of native owned
resources. Test-controlled Job/suspension observations are not native proof.
Production descriptors still return AUTHORITY_NOT_PROVISIONED before a session.
Actual production operation/evidence mapping is not established by CONTROLLED_WAIT.

**Choices (all unselected):**

- APPROVE_EXACT_PROFILE: only once the concrete complete configuration/ownership
  packet and dependency identities are supplied and verified. Any intended
  existing-interface source correction/binding authorization must be separately
  explicit and bounded; configuration approval alone does not grant it.
- REJECT_PROFILE: reject a concrete proposed profile or promotion of the offline
  fixture as production configuration, with reasons; do not change independent
  supervision or reopen G01 without a demonstrated contradiction.
- DEFER: keep PS pending until B03-B05 are sufficiently concrete for informed
  adjudication. Recommended now.

**Scope and consequence of a later valid approval:** Only the named configuration/
ownership scope. No legacy fallback, budget/threshold weakening, authority bypass,
unsupported new fields, automatic guard removal, FIX_006 implementation or NV
execution is granted. G05 authorization still requires its separate environment,
criteria and exact test scope.

**Rejection/deferral consequence:** G04 remains open, native execution stays held,
and no production session/factory is activated. Verified R8/R9 behavior stays frozen.

Owner selection: NOT_SELECTED. Approval reference: NOT_PROVIDED.

## Current boundary

G01 CLOSED -- RQ ONLY. G02 PENDING WA APPROVAL. G03 PENDING IA APPROVAL.
G04 PENDING PS APPROVAL. G05 HOLD. NV/FA/RA remain ungranted. No production
source changes, provisioning, native execution, FIX_006 implementation or Git/
publication action is authorized by preparing or acknowledging this packet.
