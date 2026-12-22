# G04 -- supervision configuration and ownership readiness

**Readiness: PARTIAL. PS: PENDING. No production configuration/binding is activated.**

The verified release-facing implementation and R8 release contract are reused.
G01 remains closed; no adopted outcome or timing threshold is reopened.

## Existing exact interface

| Configuration item | Existing required shape/value | Deployment state |
|---|---|---|
| schema | phasea.release.supervision.v1 | Existing contract constant; not a new profile |
| executionMode | Exact FIXED_PROCESS_TRANSPORT | Mandatory independent release route |
| environment | OFFLINE_SAME_USER or PRODUCTION | Approved production environment NOT_PROVISIONED |
| workerConfiguration | Required; offline exact sealed PhaseAFixedTransportWorker with IsProcessBacked; production exact descriptor imageName/version/sha256 | Approved production descriptor/version/hash NOT_PROVISIONED |
| production imageName | PhaseA.FixedWorker.exe | Existing fixed name; approved deployment path/identity NOT_PROVISIONED |
| production version/hash | Nonblank version and lowercase 64-hex SHA-256; exact descriptor fields only | Actual approved values NOT_PROVISIONED; structural validity is not authorization |
| processSupervisionConfiguration | Exact Hashtable with aggregateBudgetMs and cleanupMs only | Actual production values and owner NOT_PROVISIONED |
| aggregateBudgetMs | Int32,1..60000 | No production default selected |
| cleanupMs | Int32,1..5000 | No production default selected |
| Request | Existing validated PhaseAWorkerRequest; BudgetMs is attempt budget, Int32,1..60000 | Approved request source/owner and actual production budget NOT_PROVISIONED |

There are no extra authority, Job-policy, executable-argument or callback fields
in this exact five-field API. External provisioning/ownership must be named and
validated without pretending that unsupported keys are already accepted.

The current immutable request parser accepts exactly schema,experiment,attempt,
operation,budgetMs,role,source, using phasea.worker.synthetic.v1, CONTROLLED_WAIT,
SYNTHETIC role/source and lower-hex experiment/attempt identifiers. Downstream
admission additionally rejects invalid/all-zero identifiers. This closed request
contract is not a generic native/LIVE command facility. A production deployment
must identify the existing designated operation/evidence path; changing role to
LIVE or treating CONTROLLED_WAIT as proof of read/write/delete/rename is unsupported.

## Startup, deadline and resource model

New-PhaseAReleaseSession constructs the existing aggregate session with
RequireIndependentSupervision. Invoke-PhaseAReleaseAttempt checks exact process
adapter type and original binding, captures the session and dispatches it. Legacy
session substitution/missing/incompatible mode is rejected. Support classification
remains COMPATIBILITY_ONLY_NON_WATCHDOG; no synchronous fallback is permitted.

The manager/controller owns the aggregate reservation and attempt deadline.
Startup creation, ACK and request transfer consume the original effective budget,
capped by aggregate remaining time. There is no separately configurable startup
extension or ACK reset in this interface. Success at or after expiry is ineligible.
Reporting scheduling tolerance never extends success eligibility.

The fixed worker/lifecycle owns request/stdout/stderr endpoints, child/process
and Job observations. Native scaffold expects IPhaseAFixedJobOwner and the fixed
image under AppDomain.CurrentDomain.BaseDirectory; creation is intended before
resume, with approved handle and Job ownership. No concrete production owner or
factory is supplied in the reviewed frozen Phase A source. The release PRODUCTION
branch returns AUTHORITY_NOT_PROVISIONED before constructing a session.

## Required process-group and ownership profile

The deployment must identify its Job owner/object provenance, approved containment
and limits, identity/membership-before-execution evidence, descendant/accounting
method, process/thread/pipe handle ownership and close/termination observations.
Exact production Job policy/limits, principal, owner and factory identity are
NOT_PROVISIONED. They are not extra processSupervisionConfiguration keys today.

Reconciliation follows controller-worker exit, then independent process wait/exit,
Job emptiness, request-writer and response-reader completion, pipe disposition and
checked child/Job close. A termination request, parent exit, empty snapshot or
worker assertion alone cannot establish complete group/resource cleanup.
Unknown launch/IO/close leaves retained state; exceptions/failed close stay failed.

The adapter retains a process lane while cleanup is RESOURCE_RETAINED/IN_PROGRESS
and releases it only after CONFIRMED reconciliation. Only then may a fresh
authorized attempt proceed; the consumed attempt remains consumed. FAILED close
requires owner review. This lane is process-local; production supervisor-restart
ownership/recovery mapping is NOT_PROVISIONED and cannot be inferred from the
independent persistent consumed-claim mechanism. Existing recovery helpers are
not assumed wired into this deployment.

## Reused validation evidence and missing implementation

R8 configuration tests cover missing/malformed configuration, exact mode/types,
limits, extra fields, invalid descriptor/hash/newline, injected-worker rejection in
PRODUCTION, unavailable authority and legacy substitution, with no fixture launch
for rejected configurations. All 11 final lifecycle cases and controller/deadline/
publication/admission suites are preserved; no rerun is performed here.

B03/B04 are actual missing production authority/factory/Job-owner bindings,
demonstrated by the guarded source/interfaces. B05 is missing concrete deployment
configuration/owners, values, restart policy and designated operation/evidence map.
This differs from E01-E03 missing or limited verification. Neither a valid
descriptor nor owner paperwork supplies missing implementation. Any correction/
connection requires a separately authorized demonstrated scope; no new architecture,
schema change, guard removal or source edit is proposed/executed in R14.

Recorded Windows/CLR/PowerShell and same-user worker results do not establish an
approved native host, runtime/architecture, required permissions or containment.
Those dependencies and NV criteria remain NOT_PROVISIONED. The approved offline
median<=25 ms,p95<=50 ms,max<=100 ms,>=100 trials and zero late-success thresholds remain
unchanged. R8 campaign 1000/10000 ms and cleanup 150 ms values are not production defaults.

The PS ballot therefore remains pending, with deferral recommended until B03-B05
are concretely resolved/scoped. PS configuration approval, authority provisioning
and NV execution authorization are separate. G04 is not closed; G05 remains HOLD.
