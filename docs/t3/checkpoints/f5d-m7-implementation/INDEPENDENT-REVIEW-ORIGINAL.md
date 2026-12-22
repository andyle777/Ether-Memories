# Original independent M7 source and evidence review

**Disposition at the time of review — PARTIAL.** Seven Important findings and one Minor finding remained open on the uncommitted candidate based on `0ea039f96a0208d97ccef98cf6871b48b7c52a97`. File and line references below identify the candidate as reviewed, before the owner's corrective pass. The review covered the approved offline FIX006 F03/F04/D05 scope.

## Findings

No Critical finding was identified. The fixed historical view classified production security as `UNVERIFIED` and dispatch eligibility as false.

| Severity | Finding and original source | Effect |
| --- | --- | --- |
| Important | Sequence 1 records an unobserved cleanup attempt. `scripts/t3-phase-a/PhaseA.M7.OfflinePublication.cs` lines 67 and 149. | Calling cleanup publication immediately after successful sequence 0 signs `attempted=true` before M6 reconciliation begins. This consumes the only cleanup observation and prevents recording the actual later result. |
| Important | Stage2 observations have no durable publication path. `scripts/t3-phase-a/PhaseA.M7.DurableEvidence.cs` lines 98 and 107. | Both capture paths supply null for Stage2 observations. The isolated mapping test retains selected fields in memory. Copied Stage2 canonical bytes, separate final inspection, launch errors and cleanup diagnostics cannot reach a recovered record through these capture paths. |
| Important | The consumed claim lacks an independent original digest. `scripts/t3-phase-a/PhaseA.M1Prelaunch.cs` lines 56–58 and `scripts/t3-phase-a/PhaseA.M7.DurableEvidence.cs` lines 91–95. | M1 verifies and closes the consumed claim. M7 later hashes the current file at the claim path for both the signed association and expectation. Divergent bytes at that path can be attributed to the original operation. |
| Important | Concurrent cancellation can produce an inconsistent source pair. `scripts/t3-phase-a/PhaseA.M7.DurableEvidence.cs` lines 88, 98 and 106–107, and `scripts/t3-phase-a/PhaseA.M5.OriginalEvidence.cs` line 43. | M7 takes status from the frozen view and reads the aborted flag later from the live binding. Cancellation between those reads can produce a pair M5 never held under its gate. |
| Important | Current-inventory recovery overlooks unregistered evidence. `scripts/t3-phase-a/PhaseA.M7.OfflinePublication.cs` lines 119–123. | The reader opens only listed files. An additional artifact or duplicate in the fixed evidence directory can coexist with a successful current-inventory result. The contract separately permits historical reread of a previously pinned generation. |
| Important | An incomplete later generation can leave the earlier pin advertised as current. `scripts/t3-phase-a/PhaseA.M7.OfflinePublication.cs` lines 63–72 and 95–98. | When sequence 1 has become required and its signing or pending-marker persistence fails, the manager can still supply the ready sequence-0 name and pin. The verifier can report successful recovery of sequence 0 without identifying the outstanding requirement. |
| Important | Repeated historical verification exhausts a process-wide pool. `scripts/t3-phase-a/PhaseA.M7.OfflinePublication.cs` lines 105, 117 and 123–125, and `scripts/t3-phase-a/PhaseA.M3.OfflineAccounting.cs` lines 28–35. | A successful read, or a handled failure after acquiring the work reservation, permanently charges at least 512 KiB. After at most 15 such charges the fixed 8 MiB reservation can no longer fit in the 16 MiB pool. A long-lived reader then rejects an unchanged artifact and pin. |
| Minor | Artifact allocation precedes validation of the header and declared payload length. `scripts/t3-phase-a/PhaseA.M7.OfflinePublication.cs` line 38. | The reader enforces the 1 MiB file ceiling, but allocates the entire file-length buffer before checking the framing. Section 8 of the approved contract requires those checks before allocation. |

## Evidence and limits

The reviewer checked baseline HEAD and independently recomputed the approved contract SHA-256 as `42C7CB18C388DBF55A81697E256EF24D165F19CE0D6198B56A4D8B6BF4F7DC3D`. The review traced the uncommitted implementation and scoped tests against the exact contract and four-task plan, including the original M1 claim, M3 accounting, M5 source and M6 cleanup ownership.

The following retained private evidence was inspected:

- `restart-campaign-01/run.log` recorded 14 independent-verifier process cases, with their expected exit codes and zero reported failures.
- `unknown-write-01/UNKNOWN-WRITE-RESULT.json` recorded distinct parent and verifier process IDs, unknown returned write count, no returned byte count, no original mapped frame, no original Read digest and production security `UNVERIFIED`.
- `recovery-close-green-resume/RECOVERY-CLOSE-FAULT-RESULT.json` recorded an injected failure after actual managed root close. Recovery remained unresolved and retained `OFFLINE_TEST_FAIL`.

The reviewer inspected retained results without independently executing the campaigns or changing candidate source. The findings above are source-derived. The review makes no determination about later corrections, production signing or custody, native provenance or dispatch, host-restart or hardware power-loss resilience, production resource limits, release readiness, or RFC 8017 new-application compliance. The RSA-3072/SHA-256 PKCS#1 v1.5 mechanism was assessed only within the approved disposable offline compatibility scope.
