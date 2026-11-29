# G04 supervision candidate

**Concrete proposed profile prepared. PENDING PS APPROVAL.**

Reuse R14/G04 for the full lifecycle model. profiles/SUPERVISION-CANDIDATE.json records
field provenance. PRODUCTION-CONFIGURATION-TEMPLATE.psd1 preserves the exact five-key
existing runtime schema; unavailable values intentionally prevent acceptance. The profile
does not add authority/Job/owner/startup/callback keys to that runtime interface.

OWNER_PROPOSED: FIXED_PROCESS_TRANSPORT, independent supervision, no legacy fallback,
aggregate 10000 ms and attempt 1000 ms, Windows PowerShell 5.1 with existing compatible
.NET Framework. VERIFIED_EXISTING: worker imageName PhaseA.FixedWorker.exe; exact
production descriptor imageName/version/lowercase 64-hex sha256; Int32 aggregate
1..60000 and cleanup 1..5000. Request BudgetMs carries attempt budget, outside the
five-key configuration. Its current request type remains synthetic; protected-operation
requests require the separately approved compatibility extension in the worker spec.

Verified R8 test cleanup is 150 ms (ProcessTransport.Tests.ps1 and frozen tests).
The release contract originally grants no production default. Direct OWNER DECISION 03
now selects the proposed 10000/1000/150 ms aggregate/attempt/cleanup candidate profile.
All three are OWNER_PROPOSED_PENDING_PS_APPROVAL_AND_NATIVE_VALIDATION. This approves
proposed values only; actual production deployment and PS remain pending. The cleanup
question is resolved for preparation and is not asked again. No existing operation
budget, regression assertion or reporting threshold was changed.

Cleanup expiry cannot overwrite the original operation result or mean reconciliation
succeeded. Pending IO, process ownership and incomplete resource accounting remain
unresolved; retain ownership and block incompatible execution until confirmed. Cleanup
does not extend operation-success eligibility; consumed records persist; D05 verified
adverse facts survive incomplete cleanup. When separately authorized, measure whether
150 ms suffices under representative native conditions. If insufficient, retain the
results and request an evidence-supported adjustment; never increase silently.

Startup, ACK, transfer and execution all consume the original effective attempt deadline,
capped by aggregate remaining time. There is no independent startup-extension setting;
success at/after expiry is rejected. Timeout reporting tolerance never extends success.
Approved offline criteria remain median <=25 ms, p95 <=50 ms, max <=100 ms over >=100
normal trials and zero late successes; no R15 timing/native campaign was run.

Owner-proposed responsibilities: AUTHORIZED_REQUEST_MANAGER issues immutable admitted
requests; EXISTING_INDEPENDENT_SUPERVISION_CONTROLLER owns original session/deadlines
and retained resources; DESIGNATED_INSTALLATION_ADMINISTRATOR owns reviewed restart
recovery. Actual principal identities, caller/service entry point and approved factory/
Job owner remain NOT_PROVISIONED. ETHER_MEMORIES_PROJECT_OWNER approves configuration.
A concrete IPhaseAFixedJobOwner, factory and production authority binding are absent;
the current PRODUCTION branch denies before session creation. Preparation cannot open it.

Required lifecycle: approved image/dependencies locked to exact identity; held process,
creation time and token observations bound before resume; expected Job membership/limits;
independently correlated ACK; bounded request and response EOF; independent process exit,
Job observations, writer/reader completion, pipe and checked handle close. Retain ownership
on unknown launch, pending IO, survivor or failed close. Only CONFIRMED reconciliation
permits a fresh authorized attempt; consumed attempts stay consumed. FAILED close requires
owner review. No process-local lane is presumed durable across supervisor restart.
Use existing reconciliation APIs; approved restart-owner handoff must be connected and
verified, not replaced with a second controller or unrestricted recovery entry point.

DISCOVERED_READ_ONLY on current development host: Windows NT 10.0.26300.0, PowerShell
5.1.26100.9818, CLR 4.0.30319.42000, installed Framework version 4.8.10008/release 534296,
AMD64 64-bit process. Existing csc.exe is Framework64/v4.0.30319, product 14.8.10001.0;
evidence/HOST-INVENTORY.json pins its actual SHA-256. These facts do not identify or
approve a production host, runtime installation, principal or historical compiler binary.

Missing worker/hash/version, authority loader, Job factory, concrete principals, fixture
targets/evidence map, protection and native environment prevent deployment. The unchanged
offline configuration tests passed; accepted offline session construction launched zero
workers; structural production descriptor returned AUTHORITY_NOT_PROVISIONED. Invalid
placeholder template fails validation as intended. No native execution was activated.
