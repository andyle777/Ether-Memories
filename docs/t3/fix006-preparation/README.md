# FIX_006 preparation preservation checkpoint

This separate branch preserves 26 existing local source/test files over the original
2a6ee20 baseline. It does not merge incomplete FIX_006 work into FIX_005, implement
new functionality or assert final provenance/security acceptance. Artificial missing
files in the sparse local candidate are not propagated as repository deletions.

Source byte identity is recorded in SOURCE-MANIFEST.json. Generated outputs and raw
private evidence stay local. This is an INCOMPLETE preparation snapshot; reviewed
offline results and remaining limitations are recorded separately from final acceptance.
The existing producer/origin/manager binding and cleanup/restart proof gaps remain
claim-specific dependencies; synthetic tests are not native original-operation proof.

FIX_005=BLOCKED; FIX_006=INCOMPLETE; NATIVE_EXECUTION=HOLD;
T3_ACCEPTANCE=HOLD; RELEASE=NOT_AUTHORIZED. No native workflow or production
provisioning is authorized by preserving this branch.

Fresh offline check: **19 test files passed, 1 failed**. The unchanged
`PhaseA.Cont4R7RaceModel.Tests.ps1` counterexample remains RED with
`SIMULATED_CAPACITY_OVERSUBSCRIBED_129`. It is retained for review, not hidden,
reclassified as acceptance, or repaired by synchronization. General project CI does
not replace this preparation-specific evidence.

PUBLICATION-FORMATTING.json distinguishes four EOF-only public test copies from
their exact original local bytes. No non-EOF source or assertion bytes changed.
