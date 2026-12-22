> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 NETWORK qualification and focused desktop decision

Historical packet: the owner subsequently authorized the disposable desktop
configuration. Actual implementation, qualification outcomes and the remaining
native-provenance failure are recorded in
[CP06-NONINTERACTIVE-DESKTOP-RESULT.md](CP06-NONINTERACTIVE-DESKTOP-RESULT.md).
The NOT APPLIED / pending decision text below describes this earlier packet.

Status: **NETWORK authentication verified; native startup NOT qualified.**
Production DENIED. Activation HOLD. M8 PARTIAL. No protected dispatch was attempted.

## Authorized execution and actual results

This records the single owner-authorized genuine local NETWORK qualification,
not a new checkpoint. Existing Runtime-primary launch, two temporary Runtime
rights, original M8 preparation/AL-02 conversion/atomic factory/AL-04 query and
checked rollback were reused. No account privilege or existing ACL was added.

Evidence base:
`<LOCAL_PROFILE>\AppData\Local\Temp\em8-init-2e10ae847a6d`.
Run directory: `network-2e10ae847a6d`. Execution copy: `network-execution`.
The original Runtime host was PID 22288, creation UTC
`2026-12-19T16:37:53.8169967Z`; its actual primary SID ended in **1039**, with
authentication ID `0000000034a6eaeb` and `ERROR_NO_TOKEN` on its effective thread.
The original factory guard required both authorized Runtime privileges enabled.

The standard Broker SID ended in **1037**; Legacy ended in **1038**. The actual
Broker LSA authentication ID was `0000000034a9bddd`. Under that genuinely
authenticated actor's effective context, LsaGetLogonSessionData independently
reported **LogonType 3**, matching user SID and authentication LUID. The original
LogonUser token was type **2 (impersonation)**. Existing AL-02 produced type
**1 (primary)** tokens; this was token conversion, not merely handle duplication.
The three independently opened actual child tokens retained that original
authentication ID and actor SID. Intended and actual TokenId values differ;
that difference is not used as a security-policy mismatch.

Runtime, source and intended tokens were in Windows session **2**; intended and
actual child integrity was **S-1-16-8192**. Both retained original tokens passed
the existing acquisition protection policy in all three preparations, including
the protected filesystem objects and ancestors. Token groups, enabled
privileges and zero restricting SID counts are retained in the three logs.
No extra privilege was granted to the actor. The LSA buffer was explicitly
freed with status 0; the original actor handle was checked closed.

| Probe | Original PID | Intended TokenId | Actual TokenId | CreateProcessAsUserW | Observed process exit |
|---|---:|---|---|---|---|
| Native whoami copy | 9028 | 0000000034aeeb9d | 0000000034aeebe6 | success | C0000142 |
| Minimal CLR | 4752 | 0000000034aeee6b | 0000000034aeefbe | success | 8007045A |
| Unchanged disposable worker | 9940 | 0000000034aef23b | 0000000034af1462 | success | 8007045A |

These are **process exit statuses**, not native creation API failures or caught
managed exceptions. No `M8_MANAGED_ENTRY` marker appeared. No operation request
was dispatched; there is no successful protected-operation receipt. The native
probe has no fixed operation core. All original deadlines were still current
when exits were observed. The bounded diagnostics do not establish a hard
deadline for synchronous native calls already in flight.

The execution copy used the previously reviewed five-line **disposable-only**
empty `STARTUPINFO.lpDesktop` selection. Original process parameters confirmed
an empty configured desktop string. This did not establish an actual connected
noninteractive desktop. The original child thread's GetThreadDesktop query
returned error 5. Live AccessCheck against the Runtime's WinSta0/Default returned
API success but access denied / granted mask 0 for both tested masks. Those are
genuine adverse results and were not overridden. They support the desktop
hypothesis; they do **not identify the failing DLL or conclusively prove its
initialization failed because of desktop access**. The Application event query
for the exact host interval returned no matching events. Prior event/WER
investigation remains in `CP06-DLL-INITIALIZATION-DIAGNOSIS.md`.

The user-authorized success condition was not reached. The ten protected
scenarios and five controls were consequently **not rerun under this failed
configuration**. Prior five passing control results and the separately recorded
legacy admission/`AUTHORITY_NOT_PROVISIONED` failure remain historical evidence,
not new successful matrix evidence.

## Behavioural verification and preservation

`network-commands-and-exits.json` records commands, exits and evidence classes.
Paths abbreviated below resolve under the evidence base or authoritative repo.

| Command / check | Exit | Classification and observation |
|---|---:|---|
| Startup.Network.Tests.ps1 against prior `fixed-2e10ae847a6d` logs | 1 | RED; genuine NETWORK session not established |
| EndToEnd.Tests.ps1 -LocalRuntimeGuardOnly, rendered execution copy | 0 | Compilation; actual token/foreign-primary rejection and injected checked-close tests |
| LocalFixture.Run.Tests.ps1, NETWORK invocation | 0 | Observation transaction and rollback completed; **not startup success** |
| Startup.Network.Tests.ps1 against NETWORK logs | 0 | Disposable native authentication, primary conversion, original child and protection |
| Startup.Desktop.Tests.ps1 against NETWORK logs | 1 | `NATIVE_BROKER_STARTUP_NOT_ESTABLISHED` |
| LocalFixture.HostBootstrap.Tests.ps1 | 0 | Configuration/decoder behaviour and actual disposable compiler process |
| LocalFixture.Run.Tests.Unit.ps1 | 0 | Actual filesystem and injected orchestration/cleanup behaviour |
| LocalFixture.Policy.Tests.ps1 | 0 | Native effective access against sealing-policy descriptors; no installed ACL change |
| LocalFixture.Provision.Tests.ps1, initial long evidence path | 1, 1 | Harness output directory missing, then MAX_PATH; no native qualification retried |
| LocalFixture.Provision.Tests.ps1, fresh short `%TEMP%\em8np-2e10` | 0 | Modeled LSA/SAM and actual disposable filesystem rollback |
| git diff --check | 0 | Existing unrelated line-ending/config warnings retained |

Source changes for this transaction are limited to the diagnostic
`PhaseA.M8.Startup.Tests.cs` and new behavioural
`PhaseA.M8.Startup.Network.Tests.ps1`. The former now uses genuine NETWORK logon,
checks LSA under the authenticated actor with checked restoration, checks the
actual child's original authentication association, and latches any uncertain
LSA buffer release into cleanup evidence. Static independent review repaired
the LSA caller-context, cleanup-status and SID-label issues before execution.

`network-source-preservation.json`: all **366** prior source/script files remain;
only Startup.Tests.cs changed and one test was added (**367** files now).
AL-01 through AL-08 and CP-01 through CP-05 source was not changed. Repo
`PhaseA.Atomic.cs` remains frozen; the execution-copy desktop delta is retained
separately, not applied to the production/default path.

| Identity | SHA-256 |
|---|---|
| Repo/execution Startup.Tests.cs | 222de6b5be0ab5ab7ae030c8f659fba02645175115b953949ae4f2ca948f69b6 |
| New Startup.Network.Tests.ps1 | f7dd2f61b79634cf2db98dbad539d2fe9b61844b681d8ed150dce15a1fc71d13 |
| Frozen repo Atomic.cs | be129c32235e5b764cdd66610b8397c5e7ee0e5f53e5bad09deb84d5e5f1921b |
| Disposable execution Atomic.cs | 6e662af2e253764417bca486f60641374d4349eda23b3d0b9a08c006d945b01a |
| Native probe, 98304 bytes | 23240ef9f8b0a9a324110b1c2331de31dc1b0e08f5359cb707e51a939af56cd3 |
| Minimal CLR probe, 6144 bytes | ca0e9b3830ebdddd4386f5d43f1c9fb1b57325e03578cb5e1a6f2896a3d629fd |
| Existing disposable worker, 399360 bytes | 36854ac44403abc6dd3240497bc504d23f48d7a372062decb6dec9ae96c79f50 |
| Frozen designated worker, 207360 bytes | 7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce |

These are flat-file hashes. The frozen designated worker was not rebuilt or
executed. All four previously frozen binary identities were recomputed unchanged
in `network-frozen-artifacts-after.json`. Full execution source identities are in
`network-execution-identities.csv`; before/after repo inventories are preserved.

Each of the three original managers independently reported reconciliation true,
Job **1 -> 0 -> 0**, pending-I/O completion and **16384 logical retained-evidence
bytes**, for **49152 logical bytes total**, with live native resource reservations
released by their existing owner. These are logical accounting reservations,
not measured kernel-memory consumption. The native observations and adverse exit
evidence remain retained; they are not converted into successful startup receipts.

`network-rollback-summary.json` and original helper journals confirm:
both Runtime rights removed, all three disposable accounts removed, fixture
namespace removed, original host exited and its native handle explicitly closed,
helper privileges restored/closed, existing policy snapshots equal, and C:\
ancestor security unchanged. No unresolved acquired native resource is reported
by this run. Retained evidence is intentionally not deleted or refunded.

## Focused decision: new noninteractive USER objects (NOT APPLIED)

The remaining invariant is **native and CLR initialization in a verified,
usable noninteractive desktop under the genuine original actor token**. The
automatic empty-desktop route did not satisfy it. Microsoft permits an explicit
window-station/desktop name, with corresponding access, in the existing
[CreateProcessAsUserW contract](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw).
This is a falsifiable next diagnostic configuration, not a proven repair.

Proposed approval is limited to the following fresh objects and necessary
disposable source integration, followed by one startup qualification. The
existing ten-plus-five acceptance matrix remains gated on successful startup.

1. **Creator and names.** The existing reviewed UAC helper, running as <LOCAL_OPERATOR>'s
   administrator token in the same verified Windows session as Runtime and both
   actors, creates only these new station/desktop pairs:
   `EM8CP06-e2609d77f8c14949b591fe4018951e86-Broker\ProtectedWorker` and
   `EM8CP06-e2609d77f8c14949b591fe4018951e86-Legacy\ProtectedWorker`.
   Use `CWF_CREATE_ONLY`; reject any existing station, mismatched session or
   substituted binding. Only administrators may explicitly name a station.
   No object at WinSta0/Default is opened for mutation, and no existing object
   descriptor, account, assigned right or host setting is changed.

2. **Exact proposed security policy.** Explicit owner SYSTEM and protected
   DACLs on the new objects. Allow SYSTEM, BUILTIN\Administrators, the original
   <LOCAL_OPERATOR> provisioner SID and the freshly bound Runtime SID full station access
   `0x000F037F` and full desktop access `0x000F01FF`. On Broker's pair, additionally
   allow only the freshly verified Broker SID those same masks; on Legacy's
   pair, allow only Legacy those masks. No Everyone, Users, Authenticated Users
   or cross-actor ACE; no default/null security descriptor; all handles
   noninheritable. This explicitly follows the documented full-access launch
   precondition rather than claiming an untested minimum mask. **It includes
   WRITE_DAC/WRITE_OWNER on those new USER objects for that actor.** Their DACLs
   therefore cannot be described as actor-immutable or used as trusted authority.
   If that local USER-object authority is unacceptable, this proposal must be
   rejected or revised by the owner; no smaller working mask has been proven.
   It grants no filesystem mutation or provisioner-token authority.

3. **Custody and original ownership.** Creator retains original noninheritable
   USER handles across Runtime attachment. The original preparation reserves
   logical bytes from the existing M3 pool **before** any Runtime open, and its
   existing resource gate owns the checked station/desktop references. Bind
   exact current session, original fixture/preparation/actor SID and retained
   creator lifetime; validate held object names/security/visibility and actual
   token access before launch. Names alone are insufficient. Do not allow the
   creator to exit or close its originals until attachment is confirmed. Do not
   introduce another acquisition owner or accounting pool. The existing atomic
   factory selects only this internally bound disposable desktop name. Job-list
   atomic association and the exact three inherited pipe ends remain unchanged;
   USER, provisioner and token handles are not inherited.

   **Documented Runtime attachment step, also requiring focused approval:**
   OpenDesktop cannot open a desktop in another current window station simply
   by passing a qualified name. Before any disposable actor process may resume,
   a serialized, non-GUI Runtime block saves its original borrowed station,
   opens the held fresh station noninheritable, temporarily calls
   SetProcessWindowStation on that new station, opens `ProtectedWorker` with
   OpenDesktop (flags 0, inherit false), reads the held-object evidence, and
   restores its original process station in a checked finally. It does **not**
   call SetThreadDesktop, create trusted windows, access clipboard data or
   dispatch callbacks there. Block other acquisition/USER transitions during
   this process-wide change; all relevant children must still be suspended,
   with no independently running disposable-actor process. A restoration failure
   blocks all resumes and retains resources/evidence. No undocumented USER-handle
   DuplicateHandle transfer is assumed. Subsequent trusted execution uses the
   restored original station and thread desktop; only the worker connects to
   the new desktop when resumed. This temporary Runtime association is a new
   proposed test-only exception, **not an already authorized or verified step**.

4. **Trusted execution isolation.** In addition to the explicit prelaunch Runtime
   attachment above, the narrow administrator helper may temporarily associate
   only its own process/thread with a fresh station to create its desktop.
   Capture its original borrowed station/desktop, check all association calls and
   restore both before any worker resumes. During worker execution, Runtime's
   trusted manager/observation/cleanup code remains outside the worker-accessible
   station. No trusted UI, credentials, authority-bearing handles or clipboard
   data is placed there. No SwitchDesktop or interactive desktop ACL adjustment.
   Failure to restore either process blocks resume and preserves original evidence.

5. **Lifetime and rollback.** Extend only the existing fixture/preparation
   resource lifetime and exclusive reconciliation. Use explicit CloseDesktop and
   CloseWindowStation results, not CloseHandle/Dispose as closure evidence.
   Restore associations and independently confirm child termination, Job
   emptiness and pending I/O before dependency-sensitive USER release. Borrowed
   Get* handles remain borrowed. Failed/ambiguous actual closes are not retried;
   original ownership, live charges and adverse evidence remain. Check object
   disappearance after final reference release, then perform the already verified
   rights/account/filesystem rollback on every outcome. No background cleanup
   service or permanent object is authorized by this proposal.

6. **One bounded qualification.** Native probe must exit 0 as the actual actor;
   CLR probe must reach both markers and exit 37, report the exact fresh station
   and desktop with visibility flag 0; unchanged disposable worker must reach its
   existing managed rejection of missing trusted context without any operation.
   Original-token protection, session, deadline, containment, inheritance,
   accounting and checked cleanup must still pass. Reject substitutions,
   pre-existing objects, missing custody and uncertainty. Do not automatically
   widen masks, add a privilege, alter DLLs or retry unchanged failed conditions.

The relevant Windows contracts are
[CreateWindowStationW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-createwindowstationw),
[CreateDesktopW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-createdesktopw),
[OpenDesktopW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-opendesktopw),
[SetProcessWindowStation](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setprocesswindowstation),
[process connection rules](https://learn.microsoft.com/en-us/windows/win32/winstation/process-connection-to-a-window-station),
[CloseDesktop](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-closedesktop)
and [CloseWindowStation](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-closewindowstation).
They establish a candidate mechanism, not observed compatibility.

**Focused owner approval is required before this security/source delta is
implemented or these objects are created**, as required by the latest NETWORK
authorization's instruction to present additional desktop security changes.
No such USER objects have been created. Production approvals and all admission
guards remain independently unchanged.
