> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 noninteractive desktop implementation and qualification

**CP-06 PARTIAL. Production DENIED. Activation HOLD.**

Native and CLR startup now succeed under the approved disposable noninteractive
desktop. The sharing-repaired qualification then failed closed at original native
acquisition evidence, before authorization release and final protected-operation
resume. The complete 15-scenario acceptance contract has **not** passed.

Authoritative worktree: `dev/v0.8.0-t3-m8-production-candidate`, HEAD
`4a995725b753d9258dd4783fab406c1719093d9d`. Existing dirty work was preserved.
Evidence root:
`<LOCAL_PROFILE>\AppData\Local\Temp\em8-desktop-5aeca9783ec2`.

## Connected source changes

| Source and method | Implemented transition |
|---|---|
| `PhaseA.M8.ManagerPreparation.cs`: AttachM8DisposableDesktop, SelectDisposableDesktop, AcquireConfiguredDesktop | Original manager/request/session validation; registered disposable scope only; original retained launch token; existing M3 reservation before USER/native query acquisition. Foreign managers, copied requests and reconciled preparations rejected. |
| Same file: DesktopResource.Acquire / VerifyPolicy | Retained noninheritable station/desktop references, Runtime query token and effective-thread query ownership; actual actor/native primary separation; SYSTEM owner, protected explicit DACL, exact principal/mask checks; actual intended and child policy-token access checked. |
| Same file: DesktopResource.TryClose / ReleaseAfterJoin / ReadAccounting | Existing exclusive reconciliation and overall cleanup budget; USER closure after process/reference/Job/I/O prerequisites; explicit CloseDesktop/CloseWindowStation and token CloseHandle results. Failed or ambiguous actual closes are not retried. Deferred no-attempt closure can be reconsidered. A 64 KiB logical stage retains 4 KiB outcome evidence. |
| `PhaseA.Atomic.cs`: BindOriginalDisposableDesktop, BindOriginalAcquisitionDeadline, CreateIntoOwner, ResumeOriginalThread | Existing atomic factory receives only the original owner's bound disposable desktop. No alternate factory. Shared process-wide exclusion covers creation, temporary attachment and all native resume paths. Original deadline checked while waiting. Restoration uncertainty latches irreversibly and blocks further acquisition/resume. |
| `PhaseA.M8.Desktop.Provision.Tests.cs` and existing provisioner Mode Desktops | Existing trusted administrator provisions only fresh named USER objects with explicit descriptors and CWF_CREATE_ONLY. Creator retains original references until Runtime exits. Its process/thread association is checked restored before worker execution. No provisioner code enters the worker executable. |
| Existing LocalFixture.Run / RuntimeEntry / EndToEnd test scripts | Original Runtime-primary launch, source/input protection, native-first / CLR / unchanged-worker startup gates, independent disposable artifact review, existing fixture matrix and checked rollback remain connected. Uncertain creator closure retains its original invocation and defers destructive rollback. No new service or reaper. |
| Startup.Process / Startup / Startup.Desktop tests | Small independently reviewed CLR diagnostic successor; stdout stays empty, bounded stderr reports actual USER identity/visibility. Native closure and diagnostic completeness are recorded independently. Overflow/read failure still prevents progression. |
| Existing LocalFixture.Tests / EndToEnd scripts: shared seal readers/publication | Bounded immutable-generation reads permit delete sharing; both request and result publications use atomic replacement. Parent hashes the exact captured request bytes. FileShare.Delete adds sharing compatibility, not filesystem access rights. Security and metadata errors still fail. Committed-file identity logic is unchanged and its substitution regression passed. |

There is no new acquisition owner, accounting pool, authorization issuer, v2
operation format, profile schema, production activation path or milestone.
The original M3 capacity is unchanged: **16777216 logical bytes**. The established
native-stage envelope remains 65536 bytes / 4096 evidence bytes. A preparation
using the extra USER stage therefore retains **20480** evidence bytes after
successful cleanup; the existing non-desktop path still retains **16384**.
These are logical reservations, not measured native kernel-memory consumption.

## Exact disposable security configuration

New objects only:

- `EM8CP06-e2609d77f8c14949b591fe4018951e86-Broker\ProtectedWorker`
- `EM8CP06-e2609d77f8c14949b591fe4018951e86-Legacy\ProtectedWorker`

Creator: the original <LOCAL_OPERATOR> administrator helper in verified Windows session 2.
Runtime remains a separate standard process-primary identity with exactly the
two previously authorized temporary assigned rights. Worker identities remain
separate standard users. All three accounts are created fresh or provisioning
rejects; existing accounts are not repurposed.

Explicit owner SYSTEM, protected DACL, five explicit allow ACEs: SYSTEM,
Administrators, original <LOCAL_OPERATOR> provisioner, actual Runtime, and only the relevant
actor. Trusted principals have station `0xF037F` / desktop `0xF01FF`. The actor
has the documented noninteractive-service envelopes **`0xF006E` / `0xF00CF`**.
These are observed working documented grants, not a proof of absolute minimum
rights. They include WRITE_DAC/WRITE_OWNER on the new USER objects; those mutable
objects are not treated as an immutable authority source. Runtime inspection
handles request only `0x20003` / `0x20081`.

Runtime temporarily changes only its process station in a serialized prelaunch
block to open the held desktop, then verifies restoration of the original
process station and unchanged thread desktop. It does not place trusted UI or
credentials on the worker surface. Creator association/restoration is separate.
No trusted process executes on that surface while workers run. USER handles and
Runtime/provisioner tokens are not added to the exact three-pipe inheritance list.

No WinSta0 or existing desktop descriptor was changed. Actual actor AccessCheck
results against WinSta0/Default remain denied and are preserved. The parent-side
GetThreadDesktop query for another process's thread still reports error 5; this
is not reclassified as successful evidence. The CLR child independently reported
the exact new station/desktop and visibility flag 0.

Windows references supporting the bounded mechanism and selected grant envelope:
[noninteractive creation](https://learn.microsoft.com/en-us/windows/win32/winstation/window-station-and-desktop-creation),
[CreateWindowStation](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-createwindowstationw),
[OpenDesktop](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-opendesktopw),
[CreateProcessAsUser](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw).

## Three separately authorized executions

Each execution has its own one-shot evidence namespace. No unchanged failed
qualification was automatically repeated.

| Directory | Native / CLR / old-worker exits | Overall exit | Observed outcome |
|---|---|---:|---|
| `qualification` | 0 / 37 / not run | 1 | USER ownership/protection and native closure succeeded. CLR stdout diagnostics exceeded the unchanged 220-byte bound. Original collector mislabeled evidence failure as cleanup failure; that report is preserved. |
| `d5aeca` | 0 / 37 / 4 | 1 | All startup criteria passed with bounded stderr. New disposable worker independently reviewed. First fixture's atomic result publication failed with a sharing violation against Runtime's Get-Content reader; no protected operation ran. Parent terminated the original host, archived evidence and rolled back. |
| `s5aeca` | 0 / 37 / 4 | 1 | Startup and sharing repair passed. First protected scenario failed at ORIGINAL_NATIVE_EVIDENCE_REQUIRED. Reconciled, evidence retained and rollback completed. No further native run after this unexpected security failure. |

CLR exit **37** is the probe's explicit success return after managed entry,
actual station/desktop name queries, successful flag query and completion marker.
It does not establish authorization. The startup gate additionally checks the
two markers, exact expected names, visibility 0, timely observed exit, no pipe
overflow/read error and checked reconciliation. Exit 4 of the unchanged worker
is its expected rejection of missing trusted context, with `calls=0`, not a
successful protected operation.

The demonstrated diagnostic repair was RED at **1404 stdout bytes**, then GREEN
at **0 stdout / 161-162 stderr bytes** in local control-host tests. The new probe
build bounds its normal report to 768 UTF-8 bytes and uses the existing 1024-byte
diagnostic channel. The old executable is preserved; no response limit changed.

The second demonstrated defect was the actual Windows sharing violation at
`LocalFixture.Run.Tests.ps1` result File.Replace. The connected result-reader test
was RED before implementation and GREEN with replacement while its read handle
remains open. Both directions now share deletion, hold one bounded old/new file
generation, check native close results and publish without a delete/move gap.
The request deduplication hash covers the same captured bytes that are forwarded.

## Final live observations (`s5aeca`)

Actual Runtime primary/custodian SID suffix **1048**, authentication ID
`000000003b68e9de`, effective thread `ERROR_NO_TOKEN`. Standard Broker suffix
**1046**, Legacy **1047**. Genuine NETWORK source token type 2 was checked against
LSA logon type 3 and authentication ID `000000003b6b6488`; existing AL-02 performed
the checked primary conversion. Intended and actual child tokens were independent
handles/token objects with native provenance, not caller-provided identifiers.

| Probe | PID | Observed exit | Reconciled | Retained M8 bytes | Job |
|---|---:|---|---|---:|---|
| Native | 32732 | 00000000 | true | 20480 | 1 -> 0 -> 0 |
| CLR | 8804 | 00000025 | true | 20480 | 1 -> 0 -> 0 |
| Unchanged worker startup | 28068 | 00000004 | true | 20480 | 1 -> 0 -> 0 |

Both original tokens passed existing filesystem acquisition protection. All
three logs show original USER ownership, explicit restoration and successful
desktop/station/query-token closure. All record overflow false, read failure
false and original deadline current at observed exit. The child CLR reports
`windowStation=EM8CP06-e2609d77f8c14949b591fe4018951e86-Broker`,
`desktop=ProtectedWorker`, `windowStationFlags=00000000` and both entry markers.
`startup-cleanup.txt` reports native closure and startup evidence separately,
both true.

## Precise remaining failure

First scenario: **READ_PROTECTED_AUTHORIZED**, expected ALLOWED.

Observed:
`decision=InvalidOperationException:ORIGINAL_NATIVE_EVIDENCE_REQUIRED`,
`protection=DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED`, `timely=False`,
`reconciled=True`, `outcome=NONE`, `retainedLogical=20480`,
`nativeExit=UNOBSERVED`.

`PhaseA.M8.EndToEnd.Manager.cs`, `FormM8ExecutionHandoff`, line 633 requires a
non-null result from `ReadM8DisposableAcquisitionEvidence`. It received null.
Source ordering places this after bootstrap prefix/thread/fixture-digest checks,
before handoff authorization/signature release and checked final-operation
resume. There is no successful protected Read result or dispatch receipt.

`PhaseA.M8.LiveProvenance.cs` maps several failures to that null: original
ownership/current flags; current token statistics or bootstrap identity;
process/thread/Job/endpoint comparisons; fresh process-token query/comparison;
provenance reservation or M5 publication/readback. Its outer catch discards the
specific native failure. This run cannot retrospectively identify which
predicate/API rejected or recover an immediate Win32 error.

The fresh OpenProcessToken call in AcquisitionReferences.Observe uses the ambient
Runtime context, unlike AL-04's checked original-actor ChildQueryContext. That is
a credible source asymmetry for further diagnosis, **not proof of access denied
5**. Token mutation is also unproven. Successful reconciliation argues against
a permanently latched scratch-close failure, but does not make native provenance
valid. No guard or native result was overridden, and no permission was added to
obtain a pass.

The exact unmet invariant is **live, original-owner acquisition evidence at the
handoff boundary after bootstrap**, with every required observation and M5
readback verified. This is not labeled an unavailable VM, production prerequisite
or external environment blocker. It remains an unresolved integration failure.
Further verification must retain the rejected stage/API/immediate error and
original effective context within the existing owner and accounting lifetime.
No such additional native qualification was performed after the stop condition.

`s5aeca/scenario-results.csv` and `.json` preserve all **15 individual statuses**:
one failed attempted protected execution, fourteen explicitly NOT_RUN after the
first unexpected security failure. The five historical passing controls and
their frozen evidence remain preserved; they are not counted as newly passing
this matrix. Ordinary core unit results with unverified authorization are also
not substituted for native protected acceptance.

## Reconciliation and rollback

Final run retained **81920 logical M8 evidence bytes** across its three startup
preparations and one failed execution preparation. These are separate original
manager snapshots, not one new global allocation or measured live kernel bytes.
No unresolved original native resource is reported by their completed
reconciliation. The failed disposable claim/attempt remains evidence; it was not
refunded or reissued.

Administrator creator PID 32396, creation UTC `2026-12-20T00:59:23.0484128Z`,
explicitly closed all four USER handles successfully, restored context, exited
and had its original process reference checked closed. Runtime host PID 4508
exited 1; its original process reference close was confirmed. Rollback exit **0**:
all three disposable accounts removed, both Runtime rights removed, fixture
namespace removed, provisioning privileges restored/closed, existing policy
snapshots equal, C:\ ancestor security unchanged. `sharing-rollback-summary.json`
and the original helper journals preserve these observations.

The earlier two runs have independent adverse evidence and successful rollback
journals. No original source, frozen artifact or failed evidence was deleted.
The existing synchronous native-call-in-flight limitation remains; no hard native
call deadline is claimed.

## Commands, tests and identities

Commands use separate Windows PowerShell processes. Evidence-root abbreviation
below is the absolute directory above; full records/manifests are retained there.

| Command / verification | Exit | Evidence class |
|---|---:|---|
| `PhaseA.M8.DesktopOwnership.Tests.ps1` before owner connection | 1 | RED, original manager connection missing; earlier harness/context setup errors separately observed |
| Same test after repair, original non-elevated caller | 0 | Actual ownership/copy/reconciled rejection; competing shared gate; injected restoration latch blocks real Atomic entry points before native creation |
| `PhaseA.M8.ManagerPreparation.Tests.ps1 -AccountingOnly` | 0 | Existing disposable native suspended-process accounting; unchanged non-desktop 16384-byte release/conservation |
| `PhaseA.M8.Desktop.Supervisor.Tests.ps1` | 0 | Actual supervisor with modeled pending/confirmed/foreign/malformed close proof; no owner kill or fabricated native success |
| LocalFixture HostBootstrap / Run.Tests.Unit / Policy / Provision tests | 0 each | Existing directly affected configuration, native effective access, modeled LSA/SAM and real disposable filesystem checks |
| `PhaseA.M8.Startup.Output.Tests.ps1` | 1 -> 0 | Actual probe entry output-bound regression in local control host; no protected-context claim |
| `PhaseA.M8.LocalFixture.SealRead.Tests.ps1` | 1 -> 0 | Actual connected held-reader replacement, old/new snapshots, one-argument consumer, 8192-byte rejection and checked close |
| `PhaseA.M8.LocalFixture.SealRequest.Tests.ps1` | 0 | Actual parent reader, same-generation bytes/hash and held-reader replacement |
| `PhaseA.M8.EndToEnd.Tests.ps1 -FixtureGateCase committed` | 0 with original caller | Genuine original committed create required; substituted file rejected even with copied creation time. Sandbox caller's FIXTURE_SETUP_UNVERIFIED is retained separately. |
| `PhaseA.FixedOperationCore.Tests.ps1` | 0 | 30 ordinary filesystem/core tests; authorization explicitly UNVERIFIED, not protected matrix acceptance |
| `PhaseA.AtomicCloseEvidence.Tests.ps1` | 0 | Injected no-retry close failures and actual ordinary child termination/closure |
| CP-01 / CP-02 affected regressions | 0 each | Canonical codec and disposable authentication/provider compatibility |
| `Startup.Desktop.Tests.ps1 -NoninteractiveDesktop` against `d5aeca` / `s5aeca` | 0 / 0 | Actual native/CLR/old-worker startup and accounting observations |
| Three approved LocalFixture.Run invocations with `-NoninteractiveDesktop` | 1 / 1 / 1 | Actual disposable native executions; failures preserved as above |

The primary tested provisioning/rollback helper is reused. No production keys,
principals, claims, setup permits, deployment, dispatch or installation were
enabled. WA final approval, IA and PS remain PENDING. The previously recorded
legacy admission failure remains separate and unchanged; it is not the observed
ORIGINAL_NATIVE_EVIDENCE_REQUIRED failure and was not retested under unchanged
conditions. Current provenance failure already prevents CP-06 completion.

| Artifact | Bytes | Flat-file SHA-256 |
|---|---:|---|
| New bounded-stderr CLR probe | 5120 | 157fd3ccfa7abbc7278c6786c51339ce78a0610316ac335de4f18d90b80c7cc5 |
| Reviewed `d5aeca` disposable fixed worker | 410112 | 79727d293f9a6365896f52e0bd4332761200f7eaad30eddb2d67ecec5493689d |
| Reviewed `s5aeca` disposable fixed worker | 410112 | d399308f8021b9afb6bbedbd80e4ababd1d0d2c0a8eeaa5755d0304eea9a31f3 |
| Frozen designated production-review candidate | 207360 | 7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce |

The designated executable was neither rebuilt nor executed. All four previously
frozen binary hashes were recomputed unchanged. The earlier 6144-byte probe and
399360-byte worker remain preserved. Successors are separate disposable files.
Independent static artifact reviews matched entry points, embedded public pins,
source/compiler hashes and all 44 fixed-worker build inputs. Test/provisioner
sources were excluded. These reviews do not constitute WA production approval.

Probe compiler: Framework64 CSC **14.8.10001.0**, SHA-256
`eca02e6b15cde93009a59a3d129d5a77fb5008f2e1cf62cf573b6737c747ecc3`.
`capture-repair-build/build-manifest.json` records its exact source, x64 flags,
binary and both reference identities; native executions' manifests record their
own compiler and full source/public-pin inputs. No deterministic rebuild claim
is made for this legacy disposable compiler. The frozen production-review
candidate's previously completed Roslyn reproducible build evidence is unchanged.

`source-before.csv`, `source-after.csv`, `preservation.json` and
`source-diff.patch` preserve the exact changes: **367 prior source/script files
remain, 11 modified, 7 added, 374 current, zero missing**. Existing M1-M7, AL and
CP work was not reset or reconstructed from a published branch. No commit,
merge or release was performed.
