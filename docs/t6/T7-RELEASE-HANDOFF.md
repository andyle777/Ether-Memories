# T7 handoff from the T6 engineering candidate

T7 is not started or authorized by this document. It remains final main
integration, version update, v0.8.0 tag and explicitly authorized release.

## Exact input

Use the final external T6-FROZEN-CANDIDATE.json receipt and its immutable Git
commit/tree, exact-SHA CI URL, review record and package/build identities.
The receipt is generated only after all required final jobs succeed; do not
infer freeze from a prospective tracked dossier or moving branch name.
Local evidence location: `.local-checkpoint-evidence/t6-20261222/`.
The companion final T7 handoff there includes the observed exact SHA and CI.

Tracked context: [candidate dossier](T6-CLOSURE-DOSSIER.md),
[verification](T6-VERIFICATION-RESULTS.json),
[identities](T6-CANDIDATE-IDENTITIES.json),
[independent review](INDEPENDENT-REVIEW.md) and
[prospective release guide](V080-RELEASE-CANDIDATE.md).
T5's final owner acceptance is separately [recorded](../t5/T5-FINAL-CLOSURE.md).

## Existing T7 work, when authorized

1. Confirm owner T6 acceptance/T7 instructions and the exact frozen input.
   Preserve T1–T6 accepted behavior, historical failures and the four native
   binaries. Inspect actual main/development ancestry; no force push or reset.
2. Perform only the authorized normal main integration and version changes.
   Package/library metadata is still0.7.0 during T6; update the appropriate
   package/lock/library version and current release-facing documentation to0.8.0
   only under T7 authorization. Preserve historical v0.7 lineage records.
3. Record new release-integration/tag/source/build/package identities. A version
   change alters runtime/package bytes: the pre-versioning T6 tarball SHA is not
   the published v0.8 artifact SHA. Run appropriate exact-candidate regression,
   declaration and installed-package verification using existing tooling, and
   evaluate reuse of unchanged evidence explicitly.
4. Tag, npm-publish and create a GitHub Release only as specifically authorized.
   Verify the resulting tag/commit and registry/release artifact identities;
   do not infer publication success from a local tarball or green pre-release CI.
5. Deliver a finite release receipt with observed commands/exits, publication
   identities, compatibility limits and supported local-first claims.

## Boundaries carried forward

No schema/WAL/receipt redesign, new product feature, new performance SLA,
additional native qualification campaign, VM, account/privilege/ACL change or
protected-profile activation. Reuse applicable T1–T6 evidence and investigate
only a demonstrated relevant regression.

The one existing K12B diagnostic skip and the local T6 parallel GC stress-budget
failure remain visible. The same GC workload passed isolated without budget or
assertion changes; final default CI must separately pass before T6 freeze.
Do not reclassify that old failed run as green.

The host supplies authentication/authorization/redaction; Windows recoverability
is process-failure scope, not power-loss or hard synchronous-call preemption.
v0.6 source-built fixture provenance and modeled producer barriers remain explicit.
Performance observations are baselines rather than new release SLAs.

Protected Windows execution remains DEFERRED / DISABLED / UNQUALIFIED.
A local-first SDK release does not create protected-worker production authority.
Production authority DENIED. Activation HOLD.
