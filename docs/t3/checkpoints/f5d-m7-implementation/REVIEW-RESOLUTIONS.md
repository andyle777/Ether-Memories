# Independent review resolutions

The original read-only review is preserved verbatim. Its disposition was PARTIAL before correction; the reviewer did not execute tests and did not re-review these repairs. The implementer verified each disposition below against retained RED and GREEN evidence. No claim of a later independent approval is made.

| Finding | Bounded repair | Regression/evidence |
|---|---|---|
| Unobserved cleanup attempt | M6 hook records actual entry; early cleanup publication rejects without consuming the slot | no-unobserved-cleanup-attempt |
| Missing Stage2 durable path | Original-context-only untrusted attachment, exact opaque bytes, frozen original/final/later snapshots; no native locator or producer | owned-stage2-path-exists; Stage2 data builders -> disk -> separate verifier |
| Current claim substituted for original | M1 retains actual consumed readback SHA; M7 compares before capture | original-consumed-claim-digest-retained |
| Inconsistent status/aborted pair | Both captured under original M5 gate in the same immutable view | copied-source actual cancellation between view and export |
| Unregistered inventory | Enumerate fixed evidence namespace, reject extras/duplicates; permit only authenticated linked later record for explicit earlier-generation historical reread | unregistered-evidence-rejected; 14 restart cases |
| Old pin advertised current | Required generation advances before attempt; pending fixture identity remains current, or current accessor denies; old verified reference explicitly historical | later-required-signing-failure-not-old-current |
| Repeated history charged as new | Bounded immutable verified-view cache under existing 16 MiB pool; every call still rereads, authenticates and validates inventory; known transient failure charges returned, OOM uncertainty retained | repeat-history-is-not-new-retention, 40 rereads |
| Header allocation order (review Minor; regraded Important because explicit contract) | Validate fixed 25-byte header, declared payload and exact file length before full artifact allocation | header-checked-before-full-artifact-read |

Follow-through on Stage2 integration: a further RED demonstrated overwrite and unreserved attachment. Capture now reserves 8 MiB from the original shared pool before copying, retains bounded immutable data, rejects repeated attachment for either phase and retains uncertain allocation charges. stage2-attachment-reserves-and-cannot-replace and the bounded Stage2 process-recovery test pass. This does not enlarge the 16 MiB pool.

Eight direct repair groups / 61 assertions, copied cancellation, copied unknown-write, Stage2 recovery, reader-close failure and all scoped suites pass. The one review repair pass and all intermediate failures are retained privately. No Critical finding or production-authority grant was found; production evidence remains UNVERIFIED.
