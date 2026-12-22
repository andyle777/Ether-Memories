# M7 focused durable evidence contract checkpoint

Disposition: **CONTRACT_READY_FOR_OWNER_REVIEW**. Date: 2026-12-09 (Australia/Sydney).

Exact parent: `61d32b18ff1aa07c85de2656095bb121a428cb34` (M6); parent CI `48186934976`. The approved M7 proposal file has SHA-256 `D94DFA67C6705BF5D9119A2AAE8CDB55B624797714433AD826504DCA8794820A`, matching the owner-supplied identity. That value identifies the proposal document, rather than the M6 aggregate manifest.

The owner request explicitly says: "Obtain focused owner approval before implementing an unapproved durable artifact contract." Inspection found no compatible existing authenticated pre-cleanup/restart envelope. Consequently this checkpoint publishes a concrete contract and bounded implementation sequence for that approval; it does not implement or claim M7 durability.

- [Exact proposed contract](DURABLE-EVIDENCE-CONTRACT-OWNER-REVIEW.md): bytes, closed data shapes, authority, publication, recovery, retention and compatibility.
- [Existing component and authentication review](EXISTING-COMPONENT-REVIEW.md).
- [Observation mapping](OBSERVATION-MAPPING.csv).
- [Exit criteria and current evidence](EXIT-CRITERIA.csv).
- [Implementation sequence after approval](BOUNDED-IMPLEMENTATION-PLAN.md).
- [Resource and retention assessment](RESOURCE-RETENTION-ASSESSMENT.md).
- [One consolidated M8 dependency assessment](M8-REMAINING-DEPENDENCIES.md).
- [Owner decisions](OWNER-DECISION-REGISTER.md), [independent review](INDEPENDENT-REVIEW.md), [report](M7-IMPLEMENTATION-REPORT.txt).
- [Technical references](OFFICIAL-REFERENCES.md), [inventory](CHANGED-FILE-INVENTORY.json), [manifest](SHA256SUMS.txt).

All pre-existing source, tests, protocol bytes, final.v1 validation, timings and historical evidence remain unchanged. A contract cannot establish authentic production provenance or satisfy an unperformed restart campaign. Standard repository CI and documentation checks have narrower meanings than M7 F03/F04/D05 implementation acceptance.
