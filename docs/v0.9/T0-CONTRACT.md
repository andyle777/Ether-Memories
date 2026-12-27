# Ether Memories v0.9.0 "Cognitive Evolution" — T0 Contract (FINAL, owner-accepted 2026-12-26)

Owner: Andy Le (sole authority for scope, release, security). Base: tag v0.8.0 =
commit 1916df4dfd137c47ae5f31e46012eeef16b9311b (annotated tag object
ef566e84beb1198a37cd83c0f7aac37d764226f5), main HEAD, verified via GitHub
2026-12-23 and 2026-12-26. Dev branch: dev/v0.9.0-cognitive-evolution from that
commit, created by the owner from a fresh checkout of the v0.8.0 release source.

## Decisions (accepted)
D1 Store schema v0.4 for new canonical semantics; explicit v0.3 compatibility; WAL v1 framing retained.
D2 Legacy op semantics, receipt identities, intent digests, exact historical retry results preserved.
D3 Max 32 semantic revisions/note (provisional); encoded capacity enforced before commit; no silent eviction.
D4 Event time, recorded time, revision time distinct; bounded event-time filtering only; no bitemporal.
D5 Directed single-edge-per-ordered-pair graph model preserved.
D6 Existing deletion/expiry semantics; no tombstones, no physical-erasure claims.
D7 Additive Retrieval Fusion v2; optional non-authoritative evidence assistance.
D8 All v0.8 compatibility, local-first and Path B boundaries preserved
   (protected execution DEFERRED/DISABLED/UNQUALIFIED, authority DENIED, activation HOLD).

## Format ADR
- Reader matrix: v0.9 reads v0.3 AND v0.4; existing v0.8 readers fail closed on v0.4
  (existing compatibility()/prepareSnapshot guards). v0.3 stores open read/write in
  legacy mode (v1 ops, v1 semantics, no revision semantics). v0.4 is reached only via
  explicit, owner-authorized, NON-DESTRUCTIVE migration into a NEW v0.4 destination
  (T4B migrateStandaloneSnapshot precedent): source bytes preserved, new honest lineage,
  no in-place schema-conversion engine.
- Legacy v1 op types are preserved unchanged for unaffected behavior (Notes lifecycle,
  Diary, Graph, identity) on v0.3 and v0.4 alike; NEW op types (type-scoped version "1")
  only where the revision contract requires, e.g. T1: ether.note.revise. A v1 note.put
  that would alter semantic content of an existing v0.4 note is rejected fail-closed.
  WAL v1 framing unchanged; no WAL v2. Replay verifies historical and new effect reconstruction.
- Revision identity: revisionId = sha256(canonicalJson({ noteId, parent: parentRevisionId
  | lineageOrigin, content: canonicalPostimage })). Chain-linked, content-addressed;
  cycles/duplicates/missing parents rejected at replay validation.
- Legacy absence: v0.3 notes have no revision history; upgrade stamps lineage origin
  { kind: "v0.3-schema-upgrade" } with empty revisions. No pre-upgrade history is fabricated; absence = unavailable, not proof no changes occurred.
- Commit order (fail-closed, before mutation): receipt/mutationId reconciliation (same ID +
  same intent = original committed effects; changed intent = fail) -> expectedRevisionId
  check for unseen IDs (mismatch = CONFLICT, no mutation) -> capacity check -> atomic commit.
- Limit sets (never conflate, never raise): WAL envelope (frame 1 MiB, op list 768 KiB,
  128 ops, payload 64 KiB, aggregate 512 KiB, stream 8 MiB, 1024 frames, metadataDepth 16);
  canonical data (HEAD 16 KiB, checkpoint header 4 KiB, checkpoint payload 8 MiB,
  MAX_ETHER_DATA_BYTES 8 MiB, metadataDepth 8); detached replay harness (1 MiB, depth 32,
  65,536 nodes — a replay-time check on detached state, NOT a live-store limit). Each limit
  applies only to its governing mechanism; capacity enforced before commit per mechanism.
- Referenced-payload transport preserved: exceeding the inline WAL payload limit alone
  must NOT reject a valid referenced payload (owner EXECUTE-T1 note, 2026-12-26).

## Acceptance IDs
T1: CE-N01..CE-N10 (dossier matrix, verbatim). Later tranches: CE-DY01..09, CE-G01..10,
CE-F01..11, CE-E01..10, T6 compatibility matrix. RED-first per ID; existing frozen
fixtures immutable.

## Execution plan
T1 Memory Notes v2 only, on dev/v0.9.0-cognitive-evolution @ 1916df4..., RED-to-GREEN
per Annex B prompt. Baseline: local VS Code run then CI. T2-T6 only after T1 acceptance.
T7 release only by explicit owner authorization. No general architecture review; no T3
reopening. Leia Protocol v1.0.0 + anti-loop throughout. Andy performs all git operations.
