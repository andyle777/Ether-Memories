# T7 HANDOFF — release preparation items (NOT EXECUTED)

Date: 2026-12-30 (Australia/Sydney) · Owner: Andy Le · Engineering lead: Kushina

**Status: PREPARATION ONLY. No T7 action has been executed. T7 awaits separate
explicit owner authorization.** The frozen T6 engineering candidate is
`58b951ffa81b8a34520365141c1e82f84f643980` (CI run #232, all six jobs GREEN
under LeiaGPT's independent inspection). The documentation-only closure commit
that carries this handoff is distinct from that SHA and is recorded in the T6
freeze completion packet.

## Preparation items for the T7 release order

1. **Version bump to 0.9.0** — `package.json` `version` (currently 0.8.0).
2. **Lockfile and library-version synchronization** — lockfile root version and
   `LIBRARY_VERSION` in `src/version.ts` (currently `"0.8.0"`) updated
   together with item 1; keep all historical release records unchanged.
3. **README and changelog promotion** — promote the clearly-labeled
   development-preview block and the draft v0.9.0 changelog in
   `docs/v0.9/T6-RELEASE-CANDIDATE.md` to released status; do not relabel
   historical v0.8.0 facts.
4. **Final release-package verification** — clean build, `npm pack`,
   installed-consumer and declaration verification, public API counts
   (expected 37 root runtime exports, 32 durable facade members, 75 blocked
   internal paths unless T7 itself changes the surface), packed-file inventory.
5. **Main branch integration** — merge `dev/v0.9.0-cognitive-evolution` into
   `main` (main is currently at `1916df4dfd137c47ae5f31e46012eeef16b9311b`,
   the released v0.8.0 commit).
6. **Six-job release CI** — Windows/Ubuntu/macOS × Node 22/24 on the exact
   release commit, including installed-package, declarations, worker-exit and
   Windows native recovery controls.
7. **Git tag and GitHub release** — tag the exact release commit (v0.9.0) and
   create the GitHub release with the final changelog.
8. **npm publication** — publish `ether-memories@0.9.0` to the npm registry
   from the verified release package.
9. **Clean registry installation** — install the published artifact in a clean
   disposable environment and re-verify the public API surface, declarations
   and blocked internal paths from the registry copy.
10. **Final release receipt** — publish the release receipt (artifact hashes,
    integrity, tag/commit identity, CI links) following the v0.8.0 receipt
    convention.

## Boundaries that carry into T7 unless the T7 order explicitly changes them

- No production runtime modification beyond the version constants in items 1–2
  without full revalidation of the frozen candidate.
- No new dependencies or features; no protected-execution activation
  (remains DEFERRED / DISABLED / UNQUALIFIED; production authority DENIED;
  activation HOLD).
- Preserve all T0 bounds, WAL/receipt framing, recovery semantics, EAB consent
  model, historical fixtures and their sealed hashes, and the six-job matrix
  with Windows native controls.
- Any runtime edit after the T6 freeze requires full revalidation, not a
  documentation-only follow-up.
