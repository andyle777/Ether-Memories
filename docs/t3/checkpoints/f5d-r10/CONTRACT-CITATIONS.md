# Frozen contract and evidence citations

Paths below are members of the verified R9 archive. Selected files are copied
byte-for-byte under references/ with the same member paths. The R10 owner's
current request supplies the scoped compatibility decision; historical documents
are evidence and constraints, not new instructions to execute their workflows.

| Frozen member and lines | What it establishes | R10 effect |
|---|---|---|
| evidence/R8-RELEASE-CONTRACT.txt:5-7,15-16 | Release constructs RequireIndependentSupervision and requires FIXED_PROCESS_TRANSPORT | Required independently supervised release path |
| evidence/R8-RELEASE-CONTRACT.txt:45-50 | Legacy retains its non-watchdog label and original failing test; release cannot select it | Compatible with the owner's R10 compatibility-only support decision |
| source/scripts/t3-phase-a/PhaseA.AggregateIndependentWatchdog.Tests.ps1:6,12-17 | Synchronous Start sleeps 600 ms; attempt 50 ms; aggregate 2000 ms; elapsed >=500 ms fails | Actual unchanged failing assertion; no claim that it passed or was removed |
| source/scripts/t3-phase-a/PhaseA.ReleaseSupervision.ps1:14-16,42-46,53-60 | Reject incompatible/missing modes, require process-backed type, capture and validate binding | No fallback through the release interface; direct compatibility calls remain available |
| source/scripts/t3-phase-a/PhaseA.ReleaseConfiguration.Tests.ps1:23-33 | Unapproved production descriptor denied; preconstructed legacy session rejected; no fixture launch | Preserved R8 evidence supporting guard behavior |
| source/scripts/t3-phase-a/PhaseA.ReleaseSupervision.ps1:31-39 | Structurally valid production descriptor returns AUTHORITY_NOT_PROVISIONED with no session | Configuration approval alone cannot activate production execution |
| evidence/R8-RELEASE-CONTRACT.txt:52-67 | Approved offline statistics, original budgets, absolute success deadline and separate load sample | No threshold/budget change and no inference of native timing acceptance |
| readiness/EVIDENCE-REGISTER.md:27-52 | Historical LateAck failure precedes detailed timestamps; cause insufficient; passing source differs in wrapper/campaign bytes | Retain both outcomes and unknown cause; no demonstrated correction required |
| source/scripts/t3-phase-a/PROPOSED-ACCEPTANCE-ADDENDUM.md:1-5,16 | Historical frozen T3 matrix not recovered; proposal pending owner acceptance | Historical scope remains unverified; absence is not a waiver |
| source/scripts/t3-phase-a/PROPOSED-INNER-JOB-ACCEPTANCE.md:3-4,14-26,33-38 | Proposed bounded observations do not establish global last-handle proof and remain unadopted | Owner must resolve native job-closure acceptance, without inventing stronger proof |
| source/scripts/t3-phase-a/PhaseA.SyntheticAdmission.Authority.md:3-19 | Persistent offline independent authority, logical trust separation, future protected production machine configuration | Synthetic identity is not a production authority source |
| source/scripts/t3-phase-a/PhaseA.IndependentControl.BOUNDARY.md:3-5,7-12 | Earlier proposed synthetic checkpoint; future native ownership, retained cleanup and originating-context constraints | Historical component description cannot override integrated R8 behavior or authorize native execution |
| readiness/OWNER-DECISIONS.md:7-12 | R9 pending decision and missing approvals | OD-1 superseded only within reviewed R8 release scope; OD-2 through OD-6 still open |
| readiness/NATIVE-ACCEPTANCE-MATRIX.csv:2-17 | Sixteen separate native requirements and remaining observations | Matrix preserved; R10 decision supplies one part of N16, not native acceptance |

Review scope: all 49 outer source/readiness contract text documents selected by
the audit, plus 53 text documents in the pinned Git and admission-checkpoint ZIPs.
The scans and hashes are in evidence/contract-scan.json and
evidence/nested-contract-scan.json. Negative search results alone cannot prove
the contents of an unavailable historical matrix.
