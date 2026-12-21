> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 instrumented qualification — 2026-12-20

Status: PARTIAL. Production authority DENIED; activation HOLD.

Evidence root:
`<LOCAL_PROFILE>\AppData\Local\Temp\em8-instrument-bb8c7978063f`.
The original local worktree and all prior dirty work remain authoritative.
All 374 existing Phase A source/script files remain; four changed in this task,
with no source removal or replacement of earlier verified implementations.

## Instrumentation preparation

The original connected manager now calls `ObserveM8BeforeBootstrap` immediately
before its existing checked bootstrap resume. It reads the existing **raw live
provenance**, without publishing the immutable M5 evidence snapshot early.
Its existing native checks cover original owner, token/object identity, original
process creation time, thread association, Job and three selected endpoints.
The observed child identity is bounded to 512 bytes. Original thread ID is read
from the retained thread. No process-wide quiescence is inferred.

The original post-bootstrap acquisition-evidence read/publication, one-shot
authorization, deadlines and final resume are unchanged. The matrix log now
distinguishes pre-bootstrap native identity, primary-thread suspension, final
resume and `processWideQuiescence=NOT_ESTABLISHED`, followed by the existing
bounded provenance diagnostics. A failed pre-observation stops before resume
and uses existing reconciliation; no authorization facts are created.

`PhaseA.M8.LiveProvenance.Tests.ps1 -BootstrapBoundaryOnly` was RED exit 1
(`CP06_PRE_BOOTSTRAP_NATIVE_OBSERVATION_MISSING`), then GREEN exit 0. The
successful behavioral test uses the original manager and same-user suspended
acquisition; proves no M5 publication, authority promotion or child resume; and
confirms unchanged 16,384-byte logical evidence retention after cleanup.
Independent read-only review found no blocker in the hook delta.

Ten focused prequalification checks passed: boundary observation, bounded
diagnostics, CP-03 provenance, AL-08 shared adapter/owner, host bootstrap,
orchestration, sealing policy, modeled rights/checked rollback, held-result
sharing and held-request sharing. Full commands and observed exits are in
`prequalification-tests.json` and `prequalification-remainder2.json`.
The first rollback-test invocation lacked its output directory; the next used
an overlong test path. Both failed invocations are retained. A shorter dedicated
test-output path passed without modifying source, resource limits or policy.

## Authorized invocation and exact failure

The single authorized invocation is recorded in `qualification-invoked.json`:
original non-elevated operator SID suffix 1001, `-NoninteractiveDesktop`, fresh
evidence directory `instrumented-bb8c7978063f`. The copied execution scripts
differed from repository source only in their two exact evidence-directory
constants. The approved fixture namespace and all security policies were reused.

The invocation reached the real Runtime-primary test host, PID **24000**, native
creation UTC **2026-12-20T07:09:58.8239534Z**, Runtime SID suffix **1051**,
authentication ID `000000004496fc72`, effective thread `ERROR_NO_TOKEN`.
Broker SID suffix **1049**, Legacy **1050**. Genuine NETWORK authentication was
observed: LSA logon type 3, source token type 2, actor SID/authentication association
verified, LSA buffer released. This is not child-token verification.

The run then failed at
`scripts/t3-phase-a/PhaseA.M8.Startup.Tests.cs:114`, `M8StartupTests.Run`:

```
File.Copy(Path.Combine(scripts,"PhaseA.M8.Startup."+name+".exe"),probe.Image)
```

Observed exception: **System.IO.FileNotFoundException**, missing
`RuntimePrivate\Source\scripts\t3-phase-a\PhaseA.M8.Startup.Native.exe`.
The three startup binaries existed in the previous approved execution package,
but were omitted when this task staged only the 374 current source/script files.
This was a preparation error introduced in this task, not a native API result,
DLL initialization result, timeout or adverse token-policy decision.

The failure preceded native startup-probe acquisition. No native/CLR/worker
startup acceptance was established, no new disposable fixed worker was built,
and no matrix operation ran. `ORIGINAL_NATIVE_EVIDENCE_REQUIRED` was **not
re-exercised**; its subordinate predicate remains unknown. All 15 scenario
statuses are explicitly NOT_RUN in `scenario-results.csv` and `.json`. Prior
passing controls and adverse native evidence remain historical evidence.

| Observed command/stage | Exit/result |
|---|---|
| Initial approved provisioner | 0 |
| Runtime `LocalQualification` | 1 |
| Outer qualification driver | 1 |
| Checked administrator rollback | 0 |
| `git diff --check` | 0, existing safe.directory/line-ending warnings |

No speculative native repair or second qualification was performed under that
single-invocation authorization.

## Reconciliation and rollback

`startup-cleanup.txt` reports `allCheckedClosed=True`,
`allStartupEvidenceVerified=False`; it is not positive startup evidence.
`runtime-caller-cleanup.json` confirms restoration/closure. Original Runtime exit
and explicit outer native process-handle close were observed.

The separately held desktop provisioner, PID **3080**, creation UTC
**2026-12-20T07:09:55.8037683Z**, recorded `closed=true`, no retained original USER
custody; its process exit and explicit native handle closure were confirmed.
No existing interactive desktop permissions were changed.

The original provisioning journal records rollback complete, both temporary
Runtime rights removed, all three disposable accounts removed and the fixture
namespace removed. Before/after existing-rights policy snapshots are identical;
the existing C:\ security descriptor is unchanged. `rollback-summary.json`
records these checks. No M8 acquisition-accounting snapshot for a child exists
in this invocation: it failed before that acquisition, so none is fabricated.

## Proven package defect and corrected readiness

Package preflight reproduced all three missing required inputs in the invoked
package (`package-red.json`, failure). A separate **unexecuted** ready package
now includes the 374 exact current sources plus these three unchanged inputs:

| Fixed startup input | Bytes | Flat-file SHA-256 |
|---|---:|---|
| PhaseA.M8.Startup.Native.exe | 98304 | 23240ef9f8b0a9a324110b1c2331de31dc1b0e08f5359cb707e51a939af56cd3 |
| PhaseA.M8.Startup.Managed.exe | 5120 | 157fd3ccfa7abbc7278c6786c51339ce78a0610316ac335de4f18d90b80c7cc5 |
| PhaseA.M8.Startup.Worker.exe | 399360 | 36854ac44403abc6dd3240497bc504d23f48d7a372062decb6dec9ae96c79f50 |

The original files, prior sharing-execution manifest and new copies all match.
`package-green.json` and `startup-input-identities.json` record the successful
identity check and exact paths. Independent read-only review confirmed package
completeness, all 374 source identities, and only the two copied evidence-path
constant changes. No assembly, privilege, ACL or security policy changed.

The Native, bounded-stderr CLR and old worker startup inputs retain their
existing purposes/acceptance criteria; none is promoted to an approved protected
worker. The original invoked package/evidence remains intact. The corrected
package is under `ready-execution`, with a fresh journal target `i-bb8c`.

A replacement invocation requires renewed execution authorization: the owner's
instruction was “Authorize one instrumented native qualification,” and that
invocation ended. The ready package has not been executed. Any later disposable
fixed-worker build still requires its own exact hash/source/public-pin review
before matrix progression. Frozen production-review artifact approval, IA and
PS remain pending. No production activation or dispatch is authorized.

All four prior frozen binary sizes/hashes were recomputed unchanged before and
after this task. The designated candidate remains 207,360 bytes, SHA-256
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`.
`source-before.json`, before-images, `source-after.json`, `source-changes.json`,
task-only patch and frozen-verification records preserve exact source lineage.
