# T6 independent engineering review

Reviewed integrated input: `2f22a68c5cb877386b43c7e1dc69e9487844ab7b`, tree
`ac774edfb4fa1b1bb0b5a5905f037cc55a6582e7`. A fresh read-only reviewer inspected
the actual retained local-first source and existing contracts/tests. No files,
index, branches or runtime state were changed by the reviewer; no Node/test or
native campaign was launched. This is the T6 integrated review, distinct from
the earlier T5 verification-harness review.

## Integrated source scope and result

**No demonstrated unresolved Critical or Important retained-scope blocker found.**

- Host/adaptive seams: explicit disclosure permission precedes host inspection;
  request values are captured; selected evidence/minimal payloads are frozen;
  disclosure attribution differs from excerpt attribution; fallback is local
  and deterministic; timer cleanup contains late host completion.
- Migration/bootstrap seams: bounded source ingestion, duplicate/unsupported
  field rejection, identity/representability/graph checks before initialization,
  exclusive absent destination, fresh lineage and shared bootstrap; competing
  writer authority and uncertain initialization are retained.
- Mutation/history seams: trusted-host promotion guard and provenance retention,
  distinct fresh intent and narrowly limited lookup-only legacy alias; verified
  committed history precedes fresh eligibility; original effects reconstruct
  after later edits/rotation; conflicting identity and stale-base semantics
  preserve writer exclusion and explicit recovery.
- Lifecycle/publication seams: queue serialization, lifecycle recheck, detached
  reads, no publication of unconfirmed candidate state, drain-before-close and
  rejection of later submissions; facade does not expose mutable internal state.
- Relevant root exports and interface shapes were inspected. Exact declarations,
  installed-package execution and artifact verification remain separate gates.

Evidence reused: accepted T5 scope/specification/dossier, promotion and migration
contracts, host/adaptive timeout and evidence cases, migration race/capture/fidelity
cases, historical compatibility, original-result and lookup-only retry cases,
durable concurrency, close-drain and T5 public composition tests. No previously
accepted native protection claim or deferred requirement was treated as passed.

A nonblocking historical-navigation observation concerned the T0 promotion
contract's session-specific unverified v0.6/matrix wording. That original record
remains untouched; the new prospective release guide links it to accepted
T4/T5 evidence rather than rewriting history.

## Actual T6 delta follow-up

The same independent reviewer separately inspected only the new, demonstrated
toolchain and release-documentation delta. **No unresolved Critical or Important
blocker found.** Production runtime source was not changed or rereviewed.

The parent observed a current full audit with one critical Vite development
finding and a clean production audit. The official
[GHSA-p4f5-76q4-ffq7 advisory](https://github.com/advisories/GHSA-p4f5-76q4-ffq7)
was independently checked: the 7.x patch is 7.3.8 and the stated exposure is a
network-exposed development server. No repository exposure or exploitation is
asserted. The fix changes only exact Vite 7.3.7 to 7.3.8, its lock artifact
identity and the existing offline floor. Other dependency/engine fields remain.

Four subprocess tests exercise the real gate: direct/nested affected-version
rejection, stable-patch acceptance and prerelease rejection. Preserved RED logs
show two failures because the old gate accepted the affected entries; the two
controls passed. All four tests passed after repair. Fresh patched full and
production audit totals are zero.

The reviewer checked README/CHANGELOG additions, the prospective candidate guide,
T6 specification, final T5 closure and owner decision. Claims preserve unreleased
status, unchanged 0.7.0 metadata, T7 release authority, historical provenance,
trusted-host responsibility and Path B limits. Nonblocking spacing observations
in new prose were corrected. No original contract or historical result changed.

## Applicability and limitations

The integrated reviewed source remains applicable to a successor only when
production-source identity is verified unchanged. The actual T6 delta reviewed
is identified in the candidate verification manifest; no fresh source review is
claimed for arbitrary later bytes. Local/final CI, installed consumers, completed
dossier links and final freeze SHA are parent-observed gates, not claims that
the read-only reviewer executed tests. The review is finite source/evidence
inspection, not proof of absence of all possible defects or production authority.

Deferred protected execution, signing custody, cross-identity provisioning and
M8 native qualification were excluded by the explicit owner Path B scope; their
absence is not a new blocker or a silently passed requirement. Future unsupported
dependency majors are not approved by a stable-version floor; fresh audits and
the exact supported dependency tree remain distinct evidence.

**Unresolved release-blocking review findings: none.**
Protected execution DEFERRED / DISABLED / UNQUALIFIED. Production DENIED/HOLD.

## Observed local stress-budget disposition

The parent subsequently supplied a local full-run result: 1,319 PASS, one FAIL,
one existing skip. The sole failure is the unchanged 66,000-entry GC sorter
case at its 300,000 ms test ceiling (observed 300,072.4 ms); the JSON reporter
preserved a STACK_TRACE_ERROR registration stack, not a wrong-result assertion.
The same case, unchanged and isolated to one worker, passed in 126,194.6 ms
under the same ceiling. Prior accepted local durations were 119,574.6 and
159,747.7 ms. The reviewer inspected these actual records without running tests.

Disposition: no demonstrated product release blocker; a nonblocking local
execution-budget observation with final verification pending. The cause is
unproven, and host contention is not asserted as a proven root cause. The failed
full run remains failed and retained. The isolated pass does not replace the
required final four default full CI jobs at the exact committed candidate:
each must pass 1,320/0/1 before freeze. No workload, assertion, production code,
worker configuration file or test deadline was relaxed.
