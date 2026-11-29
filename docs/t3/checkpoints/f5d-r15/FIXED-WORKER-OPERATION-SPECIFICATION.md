# Fixed protected-operation worker specification -- proposal only

**Scope selected by R15 Owner Decision 02. Source implementation NOT AUTHORIZED.**

Use R13's exact adopted requirement IDs and gate map, not the old unselected draft
status. ADOPTED-OPERATION-EVIDENCE-MAP.csv specifies 15 fixed operation scenarios,
their original requirement text/gates, targets, outcomes, worker/manager observations,
attribution, pass/fail/unverified rules, cleanup and F01-F04 dependencies. Proposed
operation names are interface identifiers, not invented acceptance requirement IDs.
CONTROLLED_WAIT and all legacy/late-ACK/timing failures remain unchanged lifecycle evidence.

## Perimeter and reuse

The only targets are the existing approved disposable Stage3 fixture mapping:
protected/original.bin, protected/committed.bin, protected/rejected.bin,
protected/witness-authorized.bin, control/original.bin and control/witness-permissive.bin;
Rename uses only the existing fixed .renamed suffix. Delete/Rename controls use fresh
authorized control fixtures. Exact native fixture root/identities/security/principals
are NOT_PROVISIONED; no relative path is permission to execute. The fixture root is
distinct from Admission and Authority: no operation targets claim/authority records,
project/source files, arbitrary user files, network paths or caller-supplied executables.

Reuse Actor.ps1's five operation bodies as reviewed source semantics, not as dynamic
PowerShell invocation: Read retrieves actual stream bytes and digest; Create uses
CreateNew and writes the existing single byte 0x41; Overwrite opens existing file,
writes that fixed byte at the beginning, flushes and closes; Delete requires a verified
existing source; Rename has a verified source and absent fixed-suffix destination.
Stage3 already models broker authorized Read/Create/Readback, legacy denied
Read/Overwrite/Create/Delete/Rename and permissive controls. It also retains an
independent before/after inventory. Reuse those preconditions and helpers where their
actual scope suffices. No arbitrary payload, path selector, shell, script or plugin.

## Minimal missing implementation

Add a non-test fixed worker main and closed operation dispatch for these allowlisted
operation/role/target combinations. It must perform the actual operation, preserve exact
result/error/byte observations, and report after operation completion, never encode
synthetic success as protected security proof. Bind all work to the original admitted
installation/E/T/run and real held process/token acquisition. Reuse the existing
independent controller, monotonic deadline, fixed pipes and resource-reconciliation
lifecycle; keep production guards closed until approved authority/permit/Job wiring exists.
Freeze remains intact: any future work starts in an isolated candidate, not R9 source.

## Demonstrated protocol incompatibility and separate approval

Current PhaseAWorkerRequest.Parse accepts exactly seven fields, operation CONTROLLED_WAIT,
role/source SYNTHETIC. It stores only experiment, attempt and budget. The 74-byte v1
request is 4-byte length + version=1/kind=1 + two 32-byte IDs + Int32 budget; it carries
no protected operation, target or role binding. The 71-byte v1 response carries the
IDs and one synthetic success bit, with no native error, byte count or content proof.
Therefore substituting an operation string or reinterpreting the success bit is invalid.

Proposed smallest compatibility change, pending separate approval: a separately versioned,
exact bounded production request/response codec and typed boundary alongside v1. Add only
allowlisted operation/target/role selectors and binding to the same immutable admitted
operation context; response binds the same context plus exact outcome/native error and,
where applicable, actual byte count/digest. Trusted manager supplies the already reserved
context; a caller-provided hash/Verified flag never creates authority. Physical target
root and allowed fixed mapping come from the approved deployment context, never arbitrary
request paths. A separate unauthenticated file or global bool is not a substitute.

Do not change v1 bytes/parser/decoder or frozen synthetic tests; v1 and production versions
reject cross-version, unknown enum, trailing/truncated/overflow/mismatched-context frames.
The production release boundary accepts only its approved typed context, keeping the
existing five-key supervision shape and no callback fallback. Exact new wire layout,
maximum lengths, canonical context representation and trusted child acquisition path
require a focused compatibility design before implementation approval. This proposal
identifies the indispensable fields and touched seams; it does not pretend an unreviewed
codec or child context loader exists. No new general execution/protocol framework is proposed.

## Original-operation evidence and D05

Each CSV row requires an independent observation tied to the SAME original worker/actor
operation and target, not a later manager probe. Worker self-report, response correlation,
pre/post inventory and a digest alone do not authenticate the actor's original operation.
Reuse existing trusted observation/capture only when its operation-specific coverage can
be demonstrated. Selection/approval of sufficient original-operation corroboration is
outstanding; no new audit infrastructure or privileged provider is implicitly authorized.
Access-open differs from byte retrieval; write-open differs from mutation. Missing setup,
wrong path, unrelated IO error, timeout or provenance gap is UNVERIFIED, never denial PASS.

F01-F04 are claim-specific requirements: same coordinator reservation/publication/verification,
real acquisition origin, authenticated durable pre-cleanup evidence and adverse-fact retention
over cleanup exception/verifier restart. They remain FIX_006 dependencies, not R15 work.
The existing exact final.v1 15-field/30-case schema is unchanged. Delete/Rename and broader
annex claims use separate reconciliation evidence; do not add final fields/cases silently.
SECURITY FAIL persists even with incomplete cleanup and blocked overall acceptance; later
cleanup never converts FAIL to PASS. Plain artifact SHA-256 is not authentication.

## Completion boundary

The listed primitive reuse does not establish a buildable production worker or native PASS.
Native fixtures/accounts, identity/ACL policy, trusted original-operation evidence and
actual factory/Job binding are separately approved prerequisites. No source edit, native
invocation or FIX_006 change is part of this specification.

## Proposed edit locations for separate source approval

Names below identify bounded future changes; these files/edits were not created.

| Proposed location | Purpose and preserved boundary |
|---|---|
| New PhaseA.FixedWorker.cs / PhaseA.FixedOperations.cs | Non-test main and five allowlisted operation bodies extracted from Actor.ps1; no runtime script execution or caller target paths |
| New PhaseA.ProtectedOperationProtocol.cs | Separately versioned exact bounded request/result types and closed selectors/context binding; frozen PhaseA.TransportProtocol.cs v1 remains unchanged |
| Existing PhaseA.IndependentControl.cs / PhaseA.FixedTransport.cs production boundary | Minimum typed admission/adapter connection required for the approved production context; preserve existing monotonic decision/reconciliation algorithms, synthetic types and exact old behavior |
| New PhaseA.ProductionAuthority.cs and existing PhaseAFixedAdmission seam | Independently read the approved machine record, bind canonical store/installation and issue a context-bound capability; no global switch or unconditional guard deletion |
| Existing PhaseA.Atomic.cs IPhaseAFixedJobOwner / PhaseAAtomicFixedProcessOperations seam | Supply concrete production Job owner/factory and thread/process/pipe ownership using current atomic primitives; every close/wait remains checked |
| Existing PhaseA.ReleaseSupervision.ps1 production branch | Connect only approved descriptor, authority and typed factory/context; preserve five configuration keys, no legacy fallback and absent-authority denial |
| Existing PhaseA.Stage3.ps1 fixture inventory/cleanup allowlist | Add only fixed control/original.bin.renamed for the proposed permissive rename control, with original identity continuity and checked cleanup; existing helpers do not already cover this destination |

Before implementing the typed adapter connection, inventory every current concrete
PhaseAWorkerRequest type check and method signature in controller/adapter/aggregate/release
boundaries. A new codec alone cannot satisfy them. The focused design must state the exact
added overloads/types and regression impact; it must not widen the old synthetic parser or
label its accepted frames LIVE. The independent observation/FIX_006 seams require their
own authorization and are not folded into this source scope.

The existing fixed native scaffold calls CreateSelfWithRequestPipes. It cannot establish
broker/legacy role separation merely from a selector. Existing token-based creation and
fixed request-pipe creation are separate paths. A bounded private factory must compose
the held approved role token with the three explicit request/stdout/stderr handles and
atomic Job assignment, then independently bind actual suspended child token/process
observations before resume. Current token wrappers have no request pipes, and CreateCore's
token branch sets handle inheritance false; do not claim this combination already works.
Its exact source change and native compatibility verification need separate approval.

## Broader adopted dependencies outside the fixed file-operation table

The 15 scenarios are the fixed filesystem operations and their controls, not all 69
requirements or a complete T3 acceptance campaign. R11-P01/P02/P03/H01/U07 retain
the selected old-writer exclusion, protected-read authorization, pending-data visibility,
delayed-IO disposition, durable intent/attribution, compatibility and designated production
integration outcomes. They require the actual approved application mutation/read path,
legacy interface/version and claim-specific evidence identified by the R13 map; no general
mutation executor is added to the worker to simulate those outcomes. Exact production
integration/evidence bindings remain unavailable and are not satisfied by direct file IO.
Process/account/ACL/setup/cleanup and N01-N16 also require their own independent observations.
Retain every inherited G07 dependency and the unchanged FIX_006 dependency map; this
file-operation scope neither defers mandatory claims by implication nor certifies them.
