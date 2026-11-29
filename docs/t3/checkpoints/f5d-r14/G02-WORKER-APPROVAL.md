# G02 -- worker artifact approval readiness

**Readiness: PARTIAL. WA: PENDING. G02 is not closed.**

This consolidates the existing R13 gate definition, R9 build manifest, retained
R8 fixture build and source/review evidence. It creates no new worker build.

## Actual retained artifact and intended deployment target

| Item | Verified record |
|---|---|
| Intended fixed image name | PhaseA.FixedWorker.exe, from the existing production descriptor/native scaffold |
| Actual retained artifact | <LOCAL_PROFILE>\Documents\ether-memories-main\f5d-r9\build-artifacts\offline-PhaseA.FixedWorker.exe |
| Original test image | <LOCAL_PROFILE>\Documents\ether-memories-main\f5d-r9\evidence\pfa1db47\PhaseA.FixedWorker.exe |
| Exact SHA-256 / size | 400F52074E6F61B3DD07F775B0542A097319028F809D46730B6E29C4D90D6351 / 70656 bytes; both retained copies match |
| Actual supported operation | CONTROLLED_WAIT only, using the fixed synthetic request/response protocol |
| Existing main | PhaseA.ProcessTransport.Worker.Tests.cs:1-9 calls RunControlledWait on stdin/stdout/stderr |
| Actual semantics | Emits startup marker, reads one bounded exact request frame plus EOF, emits a correlated synthetic success response; not arbitrary command execution or proof of protected filesystem operations |
| Production-selected artifact/path/version/hash | NOT_PROVISIONED; the fixture hash above is not an approved production identity |
| Signing/trust/deployment manifest | NOT_PROVISIONED; observed embedded certificate table size is 0 bytes; no signature-chain approval asserted |

No suitable production deployment artifact is established by the reviewed
records. This is not a machine-wide absence claim. The exact missing deliverable
is B01: an owner-designated immutable deployment candidate packet, including
source/build/trust/dependency/deployment identity and supported operation scope.
The existing fixture must not silently become that deliverable.

## Source revision and actual build lineage

Git base: 2a6ee20fbf1142e06813278916dbcf9ac221596a plus the preserved R6/process/R7/R8
content lineage. Git base alone does not identify the added uncommitted worker.
Exact frozen source identity is the R9 tested-source archive SHA-256
B953A8C7143CF06F85100EB8A796B5976BB05AEF20840A3EF964619CBB4641C0 and its source manifest.

The retained historical driver is PhaseA.ProcessTransport.Tests.ps1:27-48.
It copies the source into a disposable fixture, verifies two root anchors, replaces
only the fixture copy's LocalApplicationData expressions with the isolated run
path, then invokes RuntimeEnvironment.GetRuntimeDirectory()/csc.exe with /nologo,
/target:exe and /out:<run>/PhaseA.FixedWorker.exe. This is a recorded procedure,
not an instruction to execute under R14.

The eight actual compilation inputs and exact hashes are listed in
evidence/WORKER-ARTIFACT-IDENTITY.json. They are Atomic, IndependentControl,
TransportProtocol, SyntheticOwnership, RequestChannel, FixedTransport,
CanonicalBinding and ProcessTransport.Worker.Tests C# files. Seven match the
frozen files byte-for-byte; FixedTransport has the documented fixture-path
instrumentation. Actual retained build-source copies are included under inputs/.

Recorded R8 environment: Windows NT 10.0.26300.0, CLR 4.0.30319.42000,
Windows PowerShell 5.1.26100.9818 and4 logical processors. The compiler path is
recorded, but its original binary/version pin is not established by the retained
worker build record. These observations do not approve a production environment.

## Reused verification and review

- Final R8 lifecycle matrix: all 11 cases passed through the release interface,
  including the ordinary same-user Real child exchange and configuration guards.
- Canonical C# compilation, controller, reservation/publication-boundary,
  authority/manager/permit/replay/race/claim-failure and protocol evidence retained.
- R9 independently reviewed source/content/manifest and current-artifact hashes.
  Its review is scoped offline source/evidence review, not production image approval,
  a native deployment/signing review or native containment certification.
- Existing source reconstruction is exact. The 130 reproduced TypeScript dist
  outputs are separate from this managed EXE. Byte-for-byte worker EXE
  reproducibility is NOT_ESTABLISHED; no rebuild is run here.
- Real fixture source uses Process.Start and test-controlled Job/suspension
  abstractions. It does not prove native Job containment, descendant termination
  or production cleanup. Timing uses injected Blocked operations, not native kill
  measurements. Native evidence remains unverified.

## Adopted dependencies and decision

G02 supplies the artifact prerequisite for G04/G05 and adopted R11-N01-N16
lifecycle/identity/transport claims, plus relevant protected-security controls.
Full per-ID mapping is G02-G04-REQUIREMENT-TRACEABILITY.csv; all 69 adopted IDs
retain their provenance and point back to the existing R13 gate map.

WA entry in DEPLOYMENT-OWNER-BALLOT.md identifies the exact observed fixture and
the missing production target. Approval of an unspecified future image is not
available. Recommended present disposition: defer production WA pending B01 and
the necessary assurance decision on E01/E02. No signing policy or approved image
identity is invented. G01 remains closed; G02 remains PENDING WA APPROVAL.
