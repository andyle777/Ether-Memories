# Trench 3 acceptance scope amendment — Path B, 2026-12-21

**OWNER-AUTHORIZED SCOPE AMENDMENT RECORDED. FINAL T3 ACCEPTANCE PENDING.**
Production dispatch remains DENIED. The protected Windows production-execution
and additional high-assurance evidence profile is DEFERRED, DISABLED and
UNQUALIFIED. No production activation, provisioning, release or next-trench
execution is authorized by this document.

## Authority, precedence and immutable originals

The owner selected Path B in the current conversation on 2026-12-21.
[OWNER-PATH-B-SCOPE-DECISION.txt](OWNER-PATH-B-SCOPE-DECISION.txt) records a
normalized transcription. Its content hash identifies this record; it is not
an external digital signature, a timestamp attestation or a runtime capability.
The selection is effective for requirements applicability now; it does not need
another requirements-approval ballot. Existing final acceptance G08 and release
authorization G09 remain separate.

This is an explicit applicability amendment to the R13-adopted
T3-PROSPECTIVE-ACCEPTANCE-v1.0, its exact 69 R12 rows and 16 A selections. The
original draft, CSV, adoption record, profile/evidence contracts, outcomes and
hashes remain unchanged. The controlling amended contract is the original
adoption **plus this amendment and its individual 69-row disposition**, not a
replacement history or a claim that the original protected experiment passed.
If an older checkpoint says every protected gate is mandatory for this release,
this amendment controls current applicability. Its old statement remains a
historical record of the former scope.

## Retained release perimeter

The release is the existing local-first JavaScript/TypeScript memory library:
in-memory and durable memory APIs, deterministic retrieval and local processing,
existing persistence/recovery formats, supported adapters and compatibility.
Existing supported Windows process-recoverable behavior remains included. It is
distinct from the deferred Windows privileged/protected worker experiment.

All applicable P0/P1 obligations remain mandatory: correct memory content and
retrieval; stable mutation identity and intent; receipt/replay integrity;
exclusive ordinary writer authority; crash-consistent recovery within documented
platform guarantees; malformed/oversized-data rejection; pending-I/O ownership;
correct resource disposal; bounded admitted work and existing API limits;
truthful failure/uncertainty reporting; controlled model-data disclosure and
application-owned mutation; and existing local/legacy compatibility.

No new universal deadline, authentication service, OS-enforced append-only
claim, new WAL/HEAD/receipt format or stronger power-loss guarantee is created.
Existing synchronous/in-flight-call limitations remain. A deadline or confirmed
durability must not be claimed where the existing API/backend cannot establish it.
Caller-supplied provenance, userId, hashes or model content do not become authority.

## Deferred perimeter

The following functionality is outside this release's acceptance perimeter:

- Protected Windows production-worker entry/dispatch and its manager-issued
  production bootstrap/claim/setup/final-context joins.
- Distinct broker/legacy/runtime principals, privileged token launch, Job and
  pipe isolation, protected NTFS fixture/desktop experiments and the native
  15-scenario security qualification matrix.
- Production execution-authorization signing/key provisioning, independent
  protected child verification-key deployment and authenticated native handoff.
- Genuine production F01/F02/native-Read corroboration and the separate recovery
  authority for authenticated production F03/F04/D05 security evidence, current
  selection, protected FAIL custody and rollback-resistant security attestation.
- Production-profile WA/IA/PS installation, custody, overhead/retention and
  native latency certification. In particular, the profile's >=100-trial
  25/50/100ms reporting benchmark is not a local-library acceptance gate.

This is owner-approved deferral and non-applicability, not successful completion
of these requirements. Original security FAIL, UNVERIFIED, incomplete cleanup,
legacy RED, unknown root causes and NOT_RUN results retain their exact meaning.
The unchanged profile's production authority and admission guards must not be
relaxed to make the local release run. All source, tests, fixtures, frozen
executables and reusable owners/accounting remain preserved.

## Individual requirements and P0/P1 dependency resolution

[T3-PATH-B-REQUIREMENT-DISPOSITION.json](T3-PATH-B-REQUIREMENT-DISPOSITION.json)
and its CSV review all 69 IDs individually. They retain exact original wording
and the existing 8 P0 / 31 P1 / 28 P2 / 2 P3 classification. Each states amended
wording, retained essentials, deferred or non-applicable parts, practical impact,
source/test references and dependency resolution. Classification alone is not
the amendment; the owner decision and these explicit dispositions are.

Native-specific P1 duties such as observing a Job/child/account cleanup are
non-applicable to the local release because that supported API creates none of
those profile resources. This is demonstrated by build/package/export/call-path
evidence, not presumed from a P2 label. If preserved native components are
explicitly tested or used later, their ownership and adverse-state rules still
apply. They cannot be silently exposed or activated by this amendment.

P0 N12/N13/N14 remain enforced as local mutation identity/intent/store association,
validation and application-controlled mutation obligations. The separate Windows
I/E/T claim/setup/worker permit experiment is deferred, without refunding or
altering any historical consumed claims. The library is not retrofitted into a
universal authorization boundary for existing caller-owned local APIs.

P0 U07 is split explicitly:

| Dependency | Retained essential | Deferred part / non-applicability |
|---|---|---|
| Old-writer exclusion | Existing writer authority, retry barrier, store/intent checks and uncertainty handling | Hostile old-writer exclusion under separate Windows principals/privileged profile |
| Read authorization | Existing local read/disclosure controls, validation and caller-managed OS/service permissions | Broker/legacy OS-token protected-read authorization and independent native witness |
| Pending visibility | Do not publish a new committed generation or accept success from unsettled writes | Separate protected-process pending-data experiment |
| Delayed I/O | Retain exclusion/ownership and existing recovery/error state until actual disposition | Native process/pipe/Job timing certification, not ordinary storage correctness |
| Production integration / FIX_006 | Preserve the actual public memory path, local receipt/intent/recovery invariants and valid scoped evidence | Dormant private seam becoming a production protected service; full native FIX_006 claims |

Neither F03/F04 deferral nor U07 splitting removes ordinary WAL/receipt durability,
crash recovery, data-integrity checks or known adverse facts. C01 retains truthful
separation of operation/security findings, cleanup and acceptance; successful
cleanup cannot erase a prior failure. It does not promise the deferred signed
independent security-verdict service.

## Existing gate disposition

G01 records this explicit amendment to applicability. G02/G03 and the protected
parts of G04–G07 remain pending **for the deferred profile** and are not hidden
prerequisites for local-scope T3 acceptance. Their removal from this acceptance
perimeter does not approve a worker, install a key, provision an identity or grant
native execution. Local correctness, bounds, recovery and security limitations
formerly covered by applicable parts of G04/G07 are retained and verified in
the dossier. G08 still requires the owner's final decision on this exact amended
scope and evidence. G09 still requires separate release authorization.

## Product claims and acceptance rule

The release must not claim protected worker isolation, privileged production
dispatch, authenticated cross-process execution, independently signed native
security attestation or security-evidence rollback resistance against an
equivalent-rights writer. It also must not relabel the deferred native profile
GREEN. Existing v0.7 historical release evidence remains version/scope-qualified.
The README and SECURITY document now state this boundary explicitly.

Acceptance is assessed only for the identified retained local scope, with every
retained essential supported or an actual blocker recorded. Deferred and
non-applicable results are never counted as native PASS. The final owner may
accept or reject the dossier under G08; scope amendment alone is not that decision.
Progression toward Trenches 4–7 follows legitimate T3 acceptance and subsequent
instructions. No CP-07, M9, VM or new mandatory security architecture is introduced.
