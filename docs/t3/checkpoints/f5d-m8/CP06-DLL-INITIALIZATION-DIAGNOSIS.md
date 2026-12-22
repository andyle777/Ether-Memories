> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 targeted initialization diagnosis — 2026-12-20

**Production DENIED; activation HOLD; M8/CP-06 PARTIAL.**

Follow-up: the subsequent explicit NETWORK authorization has now been exercised
once. Authentication and original-token binding passed; native/CLR startup
still failed. See [NETWORK qualification and focused desktop decision](CP06-NETWORK-QUALIFICATION-RESULT.md).
The pending-decision statements below describe the earlier investigation and
are preserved as historical evidence, not the current approval status.

Evidence directory:
`<LOCAL_PROFILE>\AppData\Local\Temp\em8-init-2e10ae847a6d`.

The original Runtime-primary launch, two temporary-right assignments, original
acquisition owner, Job/pipe factory, accounting and checked reconciliation were
preserved. The existing helpers were reused in private execution copies with
only their exact evidence path and startup-diagnostic invocation changed. No
existing account right or desktop DACL was changed.

## Observed boundary

`CreateProcessAsUserW` succeeds and returns the original suspended process and
thread handles. The actual child primary token is acquired through that process
handle, and both original tokens pass protected-bootstrap verification.

The failure is subsequently observed through `GetExitCodeProcess` on that held
process, after confirmed exit. It is **not** an API failure from process creation,
not an exception HRESULT captured inside the managed entry, and not a bootstrap
timeout. The original deadline remains current at each observed exit.

A bounded qualification used three independent preparations through the existing
CP-05/M8 owner and the same explicit-token factory, Job, selected three pipes,
sanitized environment, protected bootstrap and actual Broker identity:

| Image | Exact source / size | Observed process exit | Entry evidence |
| --- | --- | --- | --- |
| Native probe | Byte-identical Microsoft-signed System32 `whoami.exe`, 98304 bytes | `c0000142` | No username output |
| Minimal managed probe | Existing Framework64 CSC, 5632 bytes, only mscorlib/System references | `8007045a` | `M8_MANAGED_ENTRY` absent |
| Unchanged disposable worker | Previous 399360-byte artifact | `8007045a` | No bootstrap/managed failure diagnostic |

All three acquired-child snapshots record actual PID, native creation FILETIME,
primary-thread ID, intended/actual token IDs, common authentication ID and Broker
SID. These were obtained from retained original objects, not PID reopening.
For the baseline, PIDs were 27644, 18408 and 3100 respectively, Broker SID ending
1031 and authentication ID `000000002fa27dbe`.

The held-process PEB/process-parameter reads establish:

- Configured desktop `WinSta0\Default`.
- Working directory: each original registered `Temp\EtherM1-Offline\<id>`.
- Environment contains only PATH, SystemRoot, TEMP, TMP and WINDIR from the
  unchanged factory. No Runtime USERPROFILE/APPDATA/private credentials are
  present in the worker environment.
- Runtime bootstrap keeps the already reviewed no-profile-loading configuration;
  no target-user profile was provisioned or loaded by this investigation.

USER object snapshots were taken only after all suspended acquisitions. The
Runtime window station is `WinSta0`, visible flag 1; its desktop is `Default`.
Native AccessCheck on the actual retained launch-policy token returns API success
but **granted mask 0 / access false** for station rights `0x123` and `0xf037f`,
and desktop rights `0x81` and `0xf01ff`. Full original SDDL is retained in each
startup log. GetThreadDesktop for each acquired child's primary thread fails
with Win32 5. No access decision was overridden.

The configured interactive desktop is unusable by the worker. The native-only
failure also places the defect before the fixed-operation core and before CLR
entry. The particular DLL initialization routine was not identified by a loader
stack trace; it is not asserted to be a missing/corrupt DLL binary.

Application and System logs were examined around the original failing run, and
WER ReportArchive/ReportQueue were searched for the actual worker images. No
matching worker event/report was found. Reading the protected PowerShell WER
reports under the original caller found no matching worker path or HRESULT;
these unrelated reports were not relabeled as worker evidence.

## Minimal attempted correction and result

A disposable-only `lpDesktop = String.Empty` configuration was source reviewed
and qualified once. No token, process-creation API, Job, inheritance or authority
guard changed. Windows documents the empty-string connection rules separately
from NULL desktop inheritance:
[CreateProcessAsUserW](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw).

The original process-parameter reads confirmed the desktop string became empty.
Nevertheless native/managed/worker exits remained `c0000142` / `8007045a` /
`8007045a`. The minimal managed entry marker remained absent. This is a failed
correction, not GREEN evidence. Its source and results are preserved under
`Atomic.empty-desktop-attempt.cs`, `fixed-input-identities.csv`,
`fixed-2e10ae847a6d/startup-*.log` and `desktop-green.log` (actual exit **1**).
The log filename does not imply a passing result.

The ineffective Atomic source change was removed. Current `PhaseA.Atomic.cs`
again matches its authoritative starting hash:
`be129c32235e5b764cdd66610b8397c5e7ee0e5f53e5bad09deb84d5e5f1921b`.
Runtime, privilege-provisioning and acquisition repairs remain frozen.

`PhaseA.M8.Startup.Desktop.Tests.ps1` is the behavioural acceptance check. Its
baseline exits **1** (`NATIVE_BROKER_STARTUP_NOT_ESTABLISHED`), and the first
correction also exits **1**. The full protected matrix was not repeated.

## Remaining focused token-fact decision

The current actor authentication uses INTERACTIVE logon type 2. A review-only
candidate would use genuine local NETWORK logon type 3, the same newly created
standard actor, and the existing AL-02 DuplicateTokenEx primary-token path with
explicit empty desktop selection in the execution copy. It uses neither
NETCREDENTIALS_ONLY nor NEW_CREDENTIALS, adds no right, grants no desktop access,
and does not cache credentials for outbound network use. Microsoft's
[LogonUser contract](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-logonuserw)
documents the impersonation-to-primary conversion for this logon type.

This changes logon-group/session facts. The existing local packet requires the
owner to approve the exact host/actor token facts at
`CP06-NATIVE-LOCAL-FIXTURE-APPROVAL.md:152–153`. Approval of that specific
diagnostic qualification has been requested; it has **not been inferred** from
the failed empty-desktop attempt. There has been no NETWORK actor logon.

The concrete review-only files are `network-qualification-proposal.json`,
`network-logon-review.patch` and `noninteractive-desktop-review.patch` in the
evidence directory. Any subsequent qualification must establish matching actual
Runtime/launch/child sessions, medium integrity and the original privilege policy
before launch/acceptance. Any missing account right, privilege, session rewrite
or integrity mismatch stops that dependent experiment without new grants.

## Implementation and preservation

New private diagnostic source: `PhaseA.M8.Startup.Tests.cs`,
`PhaseA.M8.Startup.Process.Tests.cs` and
`PhaseA.M8.Startup.Desktop.Tests.ps1`. The existing private entry/driver only add
a startup-diagnostic branch. There is no new acquisition owner, allocator,
authority issuer, operation protocol or cleanup service.

The diagnostics reuse original accounting, native handles, process-close guards
and reconciliation. USER handles returned by GetProcessWindowStation and
GetThreadDesktop are borrowed, not independently acquired handles; Microsoft
documents that GetThreadDesktop needs no CloseDesktop. Per-owner cleanup and
evidence publication are isolated, and caller-token close is guaranteed through
an outer finally even when evidence reads/writes fail. Independent review found
and repaired that failure-path issue before native execution.

New session/integrity fact guards compile successfully but have not yet been
exercised in another native qualification. They are not reported as observed
facts of the prior process.

Both bounded qualifications report original-manager reconciliation true and
**16384 logical retained-evidence bytes per preparation**, with Job sequence
**1 → 0 → 0**. Each wrapper exits 0 for completed diagnostic observation;
each administrator rollback exits 0. These wrapper exits are not protected
acceptance or startup-success results. Both rights, all three temporary accounts
and the fixture were removed. Existing policy snapshots match and C:\ security
is unchanged. Original failures and consumed evidence remain archived.

Native probe SHA-256:
`23240ef9f8b0a9a324110b1c2331de31dc1b0e08f5359cb707e51a939af56cd3`.
Baseline managed probe SHA-256:
`835ed33e56e96135fb5ac458ce62975c60efbe66a830a3645d3eca0b1a32c117`.
Visibility-reporting managed successor SHA-256:
`ca0e9b3830ebdddd4386f5d43f1c9fb1b57325e03578cb5e1a6f2896a3d629fd`.
Unchanged worker SHA-256:
`36854ac44403abc6dd3240497bc504d23f48d7a372062decb6dec9ae96c79f50`.
Independent static reviews checked exact bytes, source/compiler identities,
entry points, references and absence of an operation core in the minimal probe.
No global DLL, Windows protection, existing account permission or frozen worker
artifact was changed. No production dispatch or provisioning was performed.
