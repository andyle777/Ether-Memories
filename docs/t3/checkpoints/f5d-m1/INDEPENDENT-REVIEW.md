# Independent M1 review -- final disposition

No remaining blocking source finding after M1-IR-01 repair. Exact-final13 groups/145 assertions pass in inspected raw evidence. This is independent source/static and evidence review; the reviewer did not independently execute the test suite. Initial finding and all repair/final snapshots are preserved below. Local project run now passed61 files/1260 tests with1 skipped; publication/standard CI remains post-review pending and is recorded externally.

# Independent M1 source review - initial pass

Scope: read-only review of the five new M1 source/test files and the implementation plan against the supplied M1 owner request, accepted R16C.2 contracts and M1 finite roadmap row. Existing controller, authority parser/validator and original entry/decision hooks inspected. No product/docs/Git changes or native operations. No test suite execution or escalation by this reviewer.

Finding M1-IR-01 [P1]: wrong controller can close original preparation resources.
Location: scripts/t3-phase-a/PhaseA.M1Prelaunch.cs:92-95.
ReconcileM1 calls WaitForFixedProcessWorker without authenticating that this is the original manager/reservation. The existing controller helper returns true for a controller with neither retainedWorker nor retainedThread (PhaseA.IndependentControl.cs:221). Therefore a fresh second controller ReconcileM1(originalPreparation, 1) proceeds to originalPreparation.CloseOwned(), disposes the first controller lease and sets its terminal flag. In an in-flight call this bypasses the required wait for the actual owning preparation thread. A simple completed-but-unreconciled case also invalidates the original valid binding and releases authority/metadata locks via a substituted manager.
Required repair: original manager/session/registered reservation/worker association must be established before wait or close; release must be tied to the same original retained worker. Add wrong-manager reconciliation regression verifying rejection, preservation of the original binding and retained locks; retain owner-only after-exit reconciliation.

Verification gaps to examine in final suite: deterministic deadline expiration during authority or claim IO and retained ownership until actual thread exit; reparse/hardlink/ancestor substitution and security-snapshot change denial; actual flush(true) failure branch if feasible without a production fault switch. The initial reviewed tests cover expired-before-start but no deterministic in-flight boundary. These are review gaps, not claims of extra observed defects.

Checked invariants with no other concrete defect found in initial static review: independent fixture profile/authority validated before metadata; association compares expected I/host/provisioner against actual opened store identity; no production bootstrap/final issuer/dispatch route; all production/dispatch flags false; original request/manager/session/worker/run registry checks on binding validation; claim filename preserves existing durable I/E/T namespace with no run in key; root-relative FILE_CREATE; failure/unknown/existing claims never rewritten or refunded; held ancestor and file handles plus identity/security snapshots; cleanup cannot delete claims.

Trust limitation: disposable manager-provisioned profile, same-user tests and owner/DACL snapshots do not establish production independent protection. This review does not close production provisioning, authentic receipts, final context, native/ACL or FIX006 gates.

Initial exact SHA-256 inventory:
d1cbc3615a6463358dd7b3a3017188ad78cbf7551a54116ab40f2befc671e42b  scripts/t3-phase-a/PhaseA.M1Authority.cs
78f43a42cf5a313bdb87c94e49e49295cd56c95e5f1817efd5a73ef682b11a38  scripts/t3-phase-a/PhaseA.M1Prelaunch.cs
d15211f76666ded310c9d4d4d9717ecca9a2da65c38864280d25814776d0e163  scripts/t3-phase-a/PhaseA.M1.Tests.cs
c8c898ece95adc3c0b10fb76d09aae747dca41c785910e2bfe06c35b09c6b578  scripts/t3-phase-a/PhaseA.M1.Tests.ps1
d2c08228003cb2dd97b646db43add97f06ba0ce4cbdd2f16341414b29fd8ff1d  scripts/t3-phase-a/PhaseA.M1.CrossProcess.Tests.ps1

## Focused repair recheck

M1-IR-01 status: RESOLVED by inspected source change and inspected RED/GREEN evidence. This reviewer did not execute these tests.
ReconcileM1 now requires a reservation registered by this manager, this session and the exact preparation, plus exact retainedWorker identity, before calling the wait helper or CloseOwned. Failed preparation binding removes the failed second-manager reservation. The empty second-controller bypass and failed-rebind route no longer reach resource closure.
Regression source checks both empty-stranger cleanup and cleanup following rejected rebinding, then verifies the original owner binding remains current and original-owner cleanup succeeds.
Evidence read: 08-wrong-manager-red.log reports 11 passed / 1 failed / 125 assertions, with the exact original defect assertion; 10-owner-binding-green.log reports 12 passed / 0 failed / 129 assertions.
Additional inspected timeout regression acquires actual lease files, stalls the preparation at its existing private publication lock through test reflection, observes original timeout, rejects active-worker reconciliation, verifies authority remains held, then releases the stall and reconciles after exit. No production fault hook was added. This closes the initial in-flight ownership verification gap for the publication boundary. It does not simulate stalled kernel IO/durability.

Repair-stage hashes (final filesystem/resource-test deltas still pending):
a86596eafc0ec8ab5dd68e781d66427a8061e019a3a2d078217f44e9e342d3be  scripts/t3-phase-a/PhaseA.M1Prelaunch.cs
8ff436e78b71e54d2a03dadb0f7feec5c3a4f4c7d3a9e04396c33f9e5496370d  scripts/t3-phase-a/PhaseA.M1.Tests.cs

## Final six-file and evidence review

Disposition: no remaining blocking source defect found in the reviewed bounded offline implementation. M1-IR-01 remains RESOLVED. Final exact-source fresh focused run is pending for the latest test-only distinct-installation-ID change; no additional product change is present. Independent review is source/evidence inspection, not independent test execution.

Final source/test review confirms unchanged product source after ownership repair, fixed offline namespace only, no ordinary request path/ID/provisioner selection, no claim reset or overwrite, original reference/registry validation, held-root FILE_CREATE and original deadline/resource ownership. Separately created fresh fixture now proves a different expected installation ID f... can consume its own first unused I/E/T.

Raw evidence inspected:
- 13-focused-final.log: 13 groups passed, 0 failed, 145 assertions. Latest distinct-ID test-only edit requires fresh run before exact-final test claim.
- 14-filesystem-final.log and filesystem-final/FILESYSTEM-RESULTS.json: authority hardlink, store junction, authority-ancestor junction and replaced-store root all denied; zero claims; no ACL changes. Script validates move paths stay within each fresh fixture.
- 11-cross-process-final.log, cross-process-04/CROSS-PROCESS-RESULTS.json and all 11 child stdout/stderr files: exactly one of eight race children consumed, seven ATTEMPT_CONSUMED, restart replay consumed, substituted B identity mismatch, restored A consumed. All stderr files empty. Harness checks one exact historical claim path and byte equality after restoration. No operation-worker launch path is invoked.
- standalone-compile.log: combined canonical plus M1 compile passed and zero new public M1 types.
- POWERSHELL-PARSE.json: 171 repository PowerShell files, no parse failures.
- production-denial.log: release configuration distinctions and native factory denied before startup; fixture operation launch count zero.

Documents inspected: IMPLEMENTED-BOUNDARIES.md, RESOURCE-RECOMMENDATIONS-M3-M5.md, OFFICIAL-TECHNICAL-REFERENCES.md. Their offline trust and missing protected production bootstrap/effective-principal-policy source/configuration limits match the source. Proposed 16MiB aggregate encoded capacity, 2MiB worst-case pair reservation, one parse at a time, charged defensive copies and unresolved recovery/backpressure remain PENDING_PS. Existing provisional 1048576-byte individual receipt maximum, count caps32/128/128, measured resource observations and evidence retention are preserved; the proposal is not a claimed heap ceiling.

Official Microsoft Learn pages checked live:
- https://learn.microsoft.com/en-us/windows/win32/api/winternl/nf-winternl-ntcreatefile
- https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew
- https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-getfileinformationbyhandle
- https://learn.microsoft.com/en-us/windows/win32/api/aclapi/nf-aclapi-getsecurityinfo
Documented relative-root creation, sharing/noninheritance, handle identity and READ_CONTROL/security-snapshot limits are consistent with the implementation references. These checks do not establish production policy or kernel/hardware durability.

Remaining verification limits are explicit and non-promoted: injected stream write/flush/read/mismatch failures are controlled helper failures on actual files; no hardware power-loss or kernel FlushFileBuffers failure injection; timeout stall is at test-owned publication synchronization after actual acquisition; no ACL mutation/effective policy adversarial certification. Production bootstrap/protection/issuer/receipt producers, FIX006 and native activation remain absent or HOLD.

Final reviewed SHA-256 inventory:
d1cbc3615a6463358dd7b3a3017188ad78cbf7551a54116ab40f2befc671e42b  scripts/t3-phase-a/PhaseA.M1Authority.cs
a86596eafc0ec8ab5dd68e781d66427a8061e019a3a2d078217f44e9e342d3be  scripts/t3-phase-a/PhaseA.M1Prelaunch.cs
da5227285eea529c9c1c122d64ce296557d3be8f83dfe7b3de5e496e139e0877  scripts/t3-phase-a/PhaseA.M1.Tests.cs
c8c898ece95adc3c0b10fb76d09aae747dca41c785910e2bfe06c35b09c6b578  scripts/t3-phase-a/PhaseA.M1.Tests.ps1
9f422cb8ebf5b778d76a2da6042d1f34798068719fe8a130d42a45775bfe2431  scripts/t3-phase-a/PhaseA.M1.CrossProcess.Tests.ps1
d09ec2dff60ce84b5be08d27acd88930f33845cadfe2405ea69a84e730a35a11  scripts/t3-phase-a/PhaseA.M1.Filesystem.Tests.ps1
97ef4fb53022dc012f0f64f3b10166972c1c044ab35c5a23d807d68e9acaf189  docs/t3/checkpoints/f5d-m1/IMPLEMENTED-BOUNDARIES.md
905baab436810d980d11868b16f5b0e6131875a1f45346ffa9f3375beb4a959e  docs/t3/checkpoints/f5d-m1/RESOURCE-RECOMMENDATIONS-M3-M5.md
73eaaf19bc87e6993e43aa45d71ba4e6a9da93f73f1dbb134e4415733fc16717  docs/t3/checkpoints/f5d-m1/OFFICIAL-TECHNICAL-REFERENCES.md

## Exact-final focused evidence closure

Inspected 15-exact-final-focused.log after the distinct f... installation test strengthening: M1_GROUPS_PASSED=13 FAILED=0 ASSERTIONS=145. The current exact six-file source/test hashes below match the prior final review snapshot. No remaining blocking source finding.
This is independent source/static plus raw-evidence review. This reviewer did not independently execute the test suite. Project-wide npm test and public delivery artifacts remain outside this closure and will be assessed from their actual conclusions.

Exact-final six-file SHA-256:
d1cbc3615a6463358dd7b3a3017188ad78cbf7551a54116ab40f2befc671e42b  scripts/t3-phase-a/PhaseA.M1Authority.cs
a86596eafc0ec8ab5dd68e781d66427a8061e019a3a2d078217f44e9e342d3be  scripts/t3-phase-a/PhaseA.M1Prelaunch.cs
da5227285eea529c9c1c122d64ce296557d3be8f83dfe7b3de5e496e139e0877  scripts/t3-phase-a/PhaseA.M1.Tests.cs
c8c898ece95adc3c0b10fb76d09aae747dca41c785910e2bfe06c35b09c6b578  scripts/t3-phase-a/PhaseA.M1.Tests.ps1
9f422cb8ebf5b778d76a2da6042d1f34798068719fe8a130d42a45775bfe2431  scripts/t3-phase-a/PhaseA.M1.CrossProcess.Tests.ps1
d09ec2dff60ce84b5be08d27acd88930f33845cadfe2405ea69a84e730a35a11  scripts/t3-phase-a/PhaseA.M1.Filesystem.Tests.ps1

## Final artifact review

# Independent final M1 artifact review

Disposition: NO_BLOCKING_FINDING in the reviewed public checkpoint snapshot. This is bounded independent source/static plus raw-evidence and artifact-integrity review; this reviewer did not independently execute tests or publication. No product/document/Git changes made by this review.

Verified independently with read-only file/Git-blob calculations:
- SHA256-MANIFEST.json has exactly20 public entries; every current file length and SHA-256 matches. Coverage equals the21-file public inventory excluding the manifest itself.
- CHANGED-FILES.json inventories exactly21 staged additions:14 checkpoint documents, one six-file source/test patch, six source/test files. No old tracked file modification is included.
- Parsed unified addition patch payloads and reconstructed all six source/test byte arrays in memory; all six equal the exact current files. No product/test source file hash changed from exact-final source review.
- All17 referenced baseline/FIX006 Git-blob SHA-256 values match SOURCE-REFERENCE-HASHES.json.
- Exit-criteria CSV has10 rows; each PASS_SCOPED_OFFLINE row maps to inspected focused/raw filesystem/race/deadline/production-denial evidence and repeats explicit nonproduction limits.
- All21 public additions decode as strict UTF-8 without BOM. Scan found no actual user-home paths, user SID or private owner-attachment identifier. Public review copy preserves historical snapshots and sanitizes actual paths.

Evidence/outcome consistency:
- Exact-final focused13 groups/145 assertions/0 failures, original wrong-manager RED and repaired ownership guard remain correctly represented.
- Four actual filesystem negatives and eight-process one-consume/seven-denial plus restart/B/A byte-preservation results agree with inspected raw outputs; no operation launch route is created.
- Read project-test-outside.log summary:61 test files passed;1260 passed,1 skipped;417.48seconds. npm update availability notice is not a toolchain change or failing test.
- Compilation/171PowerShell parse/typecheck/build and release/native-factory denials are reported with the actual source/evidence scope. All intermediate environment/source/harness failures remain disclosed.
- Standard CI and remote commit identity are explicitly PENDING_POST_PUSH, with actual conclusion assigned to later external publication receipt; no pending remote result is promoted into a verified result.

Scope/resource/blocker review:
- Report/README/boundaries/owner record keep M1 source-only/offline and absent production bootstrap/effective policy/principal configuration explicit. No synthetic profile, PRODUCTION claim format literal, checksum or same-user run is represented as production authorization.
- No final context, authentic producer, dispatch, child factory, provisioning/ACL modification, FIX006 expansion, runtime repin, merge or release is claimed. WA/IA/PS pending and remaining native/T3/release gates agree with owner request.
- Resource proposals retain1048576-byte individual maximum and32/128/128 counts;16MiB encoded aggregate,2MiB pair reservation and concurrency/retention/recovery proposals remain PENDING_PS. No measured production heap ceiling is invented.

Reviewed snapshot identifiers (parent plans to append sanitized artifact review and regenerate manifest before publication):
1cb15c8e939501f10e453775e4a0e446f8a9c9b2ebb08f7373d4c3c3c37af94a  docs/t3/checkpoints/f5d-m1/SHA256-MANIFEST.json
d80ce9028da78d4249fd58e5da187cf3a96b8869355d70c0b125ec6668cabe2c  docs/t3/checkpoints/f5d-m1/CHANGED-FILES.json
c595572932f536c4a9cbfa6a3957a8c604c681ed28401fbdd8abb15c829f6446  docs/t3/checkpoints/f5d-m1/M1-IMPLEMENTATION-REPORT.txt
f06958e3bb5ee0d2b9afae429b1fa154f8e104d0fe0e84d18d61404d06c94820  docs/t3/checkpoints/lineage/M1-authority-admission-prelaunch-source-tests.patch
d1cbc3615a6463358dd7b3a3017188ad78cbf7551a54116ab40f2befc671e42b  scripts/t3-phase-a/PhaseA.M1Authority.cs
a86596eafc0ec8ab5dd68e781d66427a8061e019a3a2d078217f44e9e342d3be  scripts/t3-phase-a/PhaseA.M1Prelaunch.cs
da5227285eea529c9c1c122d64ce296557d3be8f83dfe7b3de5e496e139e0877  scripts/t3-phase-a/PhaseA.M1.Tests.cs
c8c898ece95adc3c0b10fb76d09aae747dca41c785910e2bfe06c35b09c6b578  scripts/t3-phase-a/PhaseA.M1.Tests.ps1
9f422cb8ebf5b778d76a2da6042d1f34798068719fe8a130d42a45775bfe2431  scripts/t3-phase-a/PhaseA.M1.CrossProcess.Tests.ps1
d09ec2dff60ce84b5be08d27acd88930f33845cadfe2405ea69a84e730a35a11  scripts/t3-phase-a/PhaseA.M1.Filesystem.Tests.ps1

Publication follow-up: the nonblocking plan checkbox wording was corrected to leave T6 pending at this prepublication snapshot. Actual post-push remote/CI outcomes are recorded in the external final delivery receipt. No source/test changes occurred.
