# G03 -- installation authority readiness

**Readiness: PARTIAL. IA: PENDING. No production authority is provisioned.**

This consolidates the existing independent-authority contract and frozen admission
implementation. It does not reconstruct/adopt a new authority design.

| Required item | Current production value / state | Existing evidence and exact gap |
|---|---|---|
| Authority source | Administrator-provisioned, ACL-protected machine configuration; exact location/schema/profile NOT_PROVISIONED | Existing Authority.md:15-19 and adopted R13 G03 require independent production authority; no production loader is connected |
| Configuration owner/provisioner | NOT_PROVISIONED | Must be independently controlled by the authorized administrator/provisioner and identified for the deployment |
| Expected installation identity | NOT_PROVISIONED | Must be established once per installation, stable across controller/process restarts and independent of mutable installation.id |
| Bound persistent store root | NOT_PROVISIONED | Canonical store/installation association and validated path/identity/protection must be documented before provisioning |
| Protected read/validation policy | NOT_PROVISIONED | Ordinary admission requests and descriptors must not replace authority; absent/invalid authority denies before claim/dispatch |
| Provisioning/recovery procedure | NOT_PROVISIONED | Specify create/readback/protection, existing-store compatibility and preserved consumed claims; no automatic reset, migration or deletion |
| Supported production environment | NOT_PROVISIONED | Windows/native filesystem/identity/protection assumptions require explicit environment approval; offline NTFS checks are not production certification |

## Synthetic mechanism -- evidence only

Frozen FixedTransport.cs:45-50,73-103 and112-159 implement the offline test store
under LocalApplicationData/EtherMemories/T3/FIX_005/Admission-Test and a separate
Admission-Test-Authority directory. The explicit synthetic provisioner creates
installation.id and a separate installation.expected record binding the exact
canonical store root and generated installation identity. It refuses existing
roots rather than resetting them.

Admission independently reads the authority, checks root binding, strict identity
format/content and observed installation.id before deriving the existing v1 claim
identity from the verified expected identity. Manager/worker/request/run permits
remain bound. Held identity/path handles protect the validated offline identities
during use. A well-formed substituted ID is rejected before a new claim/dispatch;
restoring the original ID leaves the original consumed claim and its bytes intact.

The claim key remains phasea-admission-v1|<verified-install>|<experiment>|<attempt>.
No production request field or release descriptor may select a replacement expected
identity. Authority is not a sixth release-configuration key: current release API
requires its exact five fields; future machine authority is external and owned.

The exact offline parser uses a versioned UTF-8 root-bound record and lowercase
nonzero 32-hex installation IDs with newline framing. These are existing synthetic
format facts, not a newly specified production configuration format. Production
schema and validation/ownership integration still need a concrete deliverable.

## Verified behavior reused

The preserved admission suite covers independently provisioned identity, missing
authority, wrong-root association, installation A/B/A, first legitimate unused
synthetic dispatch, manager/permit substitution, corrupt/incomplete/failed claim,
cross-process replay and concurrency. R9/R8 logs and source hashes identify these
offline outcomes. No provisioning or tests are rerun in R14.

ProductionStatus currently returns AUTHORITY_NOT_PROVISIONED. The native
RequireAuthoritativeClaim gate unconditionally throws ADMISSION_AUTHORITY_UNAVAILABLE.
Thus B02 is missing concrete configuration/provisioning data, and B03 is a missing
production authority/capability binding. Supplying a configuration file alone
cannot activate the current code. These deliberate hold boundaries are not a
newly demonstrated defect in the verified offline subsystem.

## Prerequisites and unsupported guarantees

IA needs a concrete identified profile: protected source location and format,
authorized provisioner/owner, stable expected ID, exact store binding, approved
protection/readback and existing-claim treatment, supported host/principal and
recovery/administration procedure. Every unavailable production value remains
NOT_PROVISIONED. No such file, ID, principal, ACL or machine setting is created here.

Synthetic authority gives logical separation in its controlled offline trust model.
It does not protect against arbitrary equivalent filesystem/manager authority,
prove production administrator isolation, establish native Windows enforcement or
prove general race-free/compromised-host security. Do not promote synthetic
provisioning or a caller-provided descriptor to production authority.

The IA ballot therefore remains pending; recommendation is deferral until B02
exists as an exact reviewable profile and the B03 binding dependency is explicitly
scoped. A future IA grant would not grant PS source changes, NV execution, FA or RA.
G03: PENDING IA APPROVAL. G05 and native execution remain HOLD.
