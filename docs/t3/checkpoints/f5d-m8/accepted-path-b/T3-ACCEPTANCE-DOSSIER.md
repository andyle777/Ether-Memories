# Trench 3 acceptance dossier — amended local-first Path B scope

**Final owner acceptance: PENDING (existing G08).**
**Protected Windows profile: DEFERRED / DISABLED / UNQUALIFIED.**
**Production M8 dispatch: DENIED. Release authorization: NOT GRANTED.**

## Controlling decision and exact scope

The owner selected Path B on 2026-12-21 and authorized recording the applicability
amendment. [T3-SCOPE-AMENDMENT-PATH-B.md](T3-SCOPE-AMENDMENT-PATH-B.md) is effective
with the original R13 adoption; no second requirements-approval ballot is needed.
The original 69 rows, 16 A selections and frozen contracts are preserved rather
than rewritten as if their full protected profile passed. The normalized owner
instruction record is documentary provenance, not runtime authorization.

The acceptance perimeter is the local-first memory persistence/retrieval/recovery
library, existing local adapters and documented platform/durability behavior.
Ordinary caller-owned library mutations remain supported. The separate protected
Windows execution/evidence profile and its production joins are not supported
by this release scope and cannot activate automatically.

## Individual requirement disposition

All 69 original IDs retain their prior classification: 8 P0, 31 P1, 28 P2, 2 P3.
The [JSON](T3-PATH-B-REQUIREMENT-DISPOSITION.json),
[CSV](T3-PATH-B-REQUIREMENT-DISPOSITION.csv) and
[human review](T3-PATH-B-REQUIREMENT-REVIEW.md) give each original wording,
amended requirement, retained essential, deferred part, dependency resolution and
evidence. The resulting dispositions are:

- 10 retained governance/evidence obligations.
- 4 retained local requirements.
- 15 requirements split into mandatory local duties and deferred profile parts.
- 28 explicitly deferred protected-profile obligations.
- 12 native-specific P1 experiments explicitly non-applicable to the disabled
  supported API/package perimeter, with ordinary local equivalents retained.

All 39 P0/P1 rows have an explicit retained duty and dependency decision. No P0
row is wholly deferred or declared non-applicable. All 30 PA rows retain
unqualified original protected outcomes; TypeScript tests are never used to
claim their native experiment passed. PA30's evidence-completeness principle is
retained for the amended scope.

## Essential evidence and reuse

The latest passing full project evidence is reused: **1,260 passed, zero failed,
one skipped**. Typecheck and build exited 0. The opt-in out-of-contract K12B
diagnostic remains the single skipped test; accepted K12C behavior is preserved.
Thirteen passing M8 component suites and the four-case startup-preflight
regression remain valid engineering evidence, not protected production approval.

Reuse is based on the same HEAD, clean `src`/`tests`/package/lock/build-config
inputs, the same Node runtime and unchanged hashes of all 375 Phase A source
files. No runtime source, dependency, persisted format or executable changed in
this amendment. Documentation-affected release integrity was rerun: **16 passed,
zero failed**. Actual package dry-run and documentary consistency results are
recorded separately; no full-suite rerun is claimed for this amendment.

[T3-PATH-B-DEPENDENCIES.md](T3-PATH-B-DEPENDENCIES.md) explains retained local
writer exclusion, mutation identity/intent, receipts, disclosure controls,
pending visibility, delayed IO, resource ownership and recovery, including every
P0/P1 dependency and the individual U07 subdependencies. The package dry-run has
134 files with no Phase A script/C#/DLL/executable. No protected worker is exposed
through the supported package API. This is an API boundary, not an OS sandbox.

## Preserved engineering and adverse findings

M1–M7 closures, all AL/CP source and tests, original native guards, historical
failures and the four frozen artifact identities are preserved. The designated
207,360-byte worker retains SHA-256
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`.
No worker was rebuilt, no principal/right/ACL/key provisioned and no native
qualification run in this amendment.

The old `ORIGINAL_NATIVE_EVIDENCE_REQUIRED` subordinate predicate remains
unproven. The later invocation failed before startup on missing staged probes;
its qualification exit 1/rollback exit 0 and all 15 NOT_RUN statuses remain.
The early packaging rejection was already repaired and tested before this
amendment. Legacy admission's recorded authority-fixture failure remains a
historical private-profile failure, not newly reported as fixed or passing.
No primary-thread suspension is treated as process-wide quiescence.

These findings remain adverse for their original profile. They do not block the
amended local release because the dependent profile is explicitly deferred, not
because the findings disappeared. No signed security evidence, original native
Read or trusted cold-verifier success is manufactured.

## Product claims and release limitations

README and SECURITY now state the owner-amended development boundary. Existing
v0.7 release/native evidence remains version-qualified and is not M8 protected
qualification. The amendment makes no privileged worker isolation, authenticated
cross-process production dispatch, independent signed native security verdict,
or equivalent-rights rollback-resistant security-evidence claim.

Existing plaintext/local trust boundaries remain: application/OS permissions and
service authentication are caller responsibilities; userId/provenance are not
authentication. Existing Windows process-recoverable versus strict/power-loss
limitations remain unchanged. Logical accounting is not measured physical
memory. Existing timed APIs keep their contracts; universal hard preemption is
not promised.

Package version is still 0.7.0 on the 0.8 development branch. No 0.8/1.0 release,
version bump, merge, repin, publication or general CI/native certification is
claimed. Ordinary later release preparation remains subject to its existing
authorization and exact artifact verification.

## Genuine blockers and final decision

No independently demonstrated retained-scope runtime defect or unresolved
P0/P1 dependency on the deferred functionality remains in this assessment.
The documentary validation and independent review must be complete and recorded
in [T3-PATH-B-VERIFICATION.json](T3-PATH-B-VERIFICATION.json); any actual failure
there remains a blocker until resolved. This is not a claim of absence of all
possible defects or of production qualification.

The remaining closure decision is **the owner's existing G08 final acceptance**
of this exact amended scope, requirement disposition and evidence. The scope
decision already given is not silently treated as that final acceptance.

Suggested decision wording for the owner to adopt or reject separately:

> I accept Trench 3 under the 2026-12-21 Path B scope amendment and the identified
> local-memory acceptance dossier. The protected Windows production-execution
> and additional high-assurance evidence profile remains deferred, disabled and
> unqualified; production M8 dispatch remains denied. This accepts the amended
> Trench 3 engineering scope only and does not authorize release, production
> activation or provisioning. Subsequent work toward Trenches 4–7 will follow
> separately specified instructions.

That text is a **proposal**, not an owner decision already received. Existing
G09 release authorization remains separate. No CP-07, M9, VM, new provisioning
campaign or mandatory security architecture is introduced.
