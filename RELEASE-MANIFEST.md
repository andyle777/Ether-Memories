# Ether Memories v0.9.0 Release Manifest

Version: 0.9.0
Tag: v0.9.0

Release: **Cognitive Evolution**. Scope: owner-accepted local-first T1–T6 and
the narrow T7 product-identity, documentation, integration, verification, and
publication actions. This is a release-source manifest, not proof of completed
publication or independent registry readback.

## Frozen engineering lineage

- Frozen accepted engineering candidate: `58b951ffa81b8a34520365141c1e82f84f643980`.
- Formal T6 closure checkpoint: `b4c6e6e22895a3f5ebb1a130130ec7fafcc1962d`.
- Accepted historical engineering CI: [run #232](https://github.com/andyle777/Ether-Memories/actions/runs/52736964400).
- Accepted historical closure CI: [run #233](https://github.com/andyle777/Ether-Memories/actions/runs/52753175275).
- These CI records and the T6 documents are frozen historical evidence, not new
  T7 execution evidence. The T6 freeze and its records remain unchanged.

The T7 development checkpoint, final main commit and tree, annotated tag object
and peeled commit, exact-development and exact-main six-job CI results, package
inventory and cryptographic identities, GitHub release URL, npm metadata,
publication timestamps, and independent registry-download results belong to the
final external `RELEASE-RECEIPT.json`. They are recorded only after the
corresponding gate actually executes; no pending value here is publication
proof.

## Qualification baseline

The required local-first baseline is 84 test files, 1,535 passed, zero failed,
one existing diagnostic skip, zero leaked Node workers, 152 packed files, 37
root runtime exports, 32 durable facade members, and 75 blocked internal paths.
These are expected counts, not a claim that T7 qualification has already run.
Any version-assertion difference must be explained in the final receipt; tests
may not be removed to preserve a count. Actual local, development CI, and main
CI results are recorded separately in the final receipt.

## Preserved protocol and format identities

Store schema: ether.memory_store.v0.3
Opt-in store schema: ether.memory_store.v0.4
WAL version: 1
Receipt version: 1
HEAD version: 1
Checkpoint version: 1
MemoryContext schema: ether.memory_context.v1
Portable Record schema: ether.portable_record.v1
Dream algorithm: ether.dream.v1

Fusion v2 additionally uses the additive `ether.memory_context.v2` projection;
it does not replace MemoryContext v1. The product release 0.9.0 is not a
persistence-schema increment. Existing v0.3 stores retain legacy behavior by
default, v0.4 remains explicit opt-in, and no in-place schema conversion engine
is introduced. Golden digests, canonical receipt and Dream identities, sealed
fixtures, historical package identities, and frozen T6 records are preserved.

## Release documentation and historical archives

- [Current v0.9.0 release guide and limitations](docs/releases/v0.9.0.md).
- [Current changelog](CHANGELOG.md).
- [Historical v0.8.0 release guide](docs/releases/v0.8.0.md).
- [Archived v0.8.0 root manifest](docs/releases/v0.8.0-RELEASE-MANIFEST.md),
  preserved byte-for-byte with SHA-256
  `b9430a3746f8130031f3073ffcf5ffb12b4f69fe7ba721487ce41dc1486e8245`.
- [Historical v0.7.0 manifest](docs/releases/v0.7.0-RELEASE-MANIFEST.md).

## Verification and publication boundaries

Required qualification includes a clean install, focused release-integrity and
metadata tests, the full tracked suite, typecheck, build, toolchain and
worker-exit verification, fresh full and production npm audits, Windows native
recovery and negative controls, exact tarball packed-consumer and declaration
checks, installed examples, historical fixture and available frozen-artifact
hash verification, secret/private-path/artifact inventory review, and
CRLF-aware plus ordinary whitespace reporting. Accepted historical benchmark
workloads are not rerun merely because the product version changed.

Development and main publication require the exact six-job matrix: Windows,
Ubuntu, and macOS × Node 22 and Node 24. Branch protections may not be bypassed,
history may not be force-pushed, and a tag or npm version may not be overwritten.
The exact verified tarball must be retained for publication; registry metadata
alone is insufficient without independent downloaded-byte and installed-consumer
verification.

## Retained limitations

1. Windows strict durability fails closed with `DURABILITY_UNAVAILABLE`;
   explicit `recoverable` is the tested process-failure contract, not strict
   durability or power-loss/kernel-failure certification.
2. Native macOS/Linux strict qualification is limited to the tested canonical
   trusted-namespace contract. No `F_FULLFSYNC`, power-loss, or universal
   filesystem guarantee is made.
3. Retention/GC is not secure erasure; no power-loss or physical-erasure
   guarantee is made.
4. Applications retain authentication, authorization, filesystem permissions,
   disclosure consent, and redaction. No sandbox, encryption, universal
   host-authentication, prompt-injection-prevention, or equivalent-rights tamper
   defense is claimed.
5. Evidence-assisted host proposals are never applied automatically. Model
   output remains untrusted data.
6. Historical absence is unavailable, not permission to fabricate historical
   memory, revisions, event times, transactions, or receipts.
7. Performance numbers are uncontrolled-laptop observations with high variance,
   not universal improvement claims, SLAs, thresholds, or benchmark-determinism
   claims.
8. F01 remains accepted with its limitation: the standalone old-reader control
   verifies selected artifact identities and the candidate entry point, not
   complete executable-tree authentication. Complete adversarial artifact
   authentication was not independently demonstrated.
9. The existing K12B diagnostic skip, three historical local 5000 ms contention
   timeouts, and one unreproduced transient local chunk failure remain recorded;
   later passes do not erase those observations.
10. CI run #231 attempts 1–2 were historical infrastructure failures. The final
    accumulated matrix was successful; attempt 3 is not represented as having
    executed all six jobs.
11. The v0.8 fixture lost-ACK scenario is an honest simulation, not native
    interruption evidence. Native interruption evidence is the Windows
    crash-probe harness within its stated process-recoverable contract.
12. A repairable incomplete final WAL tail may be truncated at the last complete
    transaction under writer authority, synchronized, and rescanned. Complete or
    structural authoritative corruption always fails closed and requires explicit
    recovery. Writer locks are never auto-broken.

## Archived protected-artifact custody limitation

The designated historical `PhaseA.FixedWorker.exe` research-archive artifact is
`ARCHIVED_ARTIFACT_UNAVAILABLE_NOT_REVERIFIED`: expected size 207,360 bytes and
SHA-256 `7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`.
The observed custody failure is preserved. A same-sized worker with SHA-256
`67901bfabde35011a93a5b3805f98376c1b9b54532e58923092730c7c943ac75` is not a
substitute. No worker was rebuilt, executed, substituted, modified, or
requalified for T7.

Andy Le's narrow owner amendment classifies this deferred v0.8.0 research
artifact as non-blocking for the local-first product only after discriminating
checks found no enabled production or mandatory local-first test dependency.
Actual v0.9.0 tarball and registry-download inventories must confirm exclusion;
the final receipt records that result and this custody limitation. The original
artifact manifest and historical M8 evidence remain unchanged. The other three
available frozen artifacts and all historical fixture identities were
reverified read-only during preflight.

## Protected execution

Protected execution remains **DEFERRED / DISABLED / UNQUALIFIED**. Production
authority remains **DENIED**; activation remains **HOLD**. Nothing in this
release qualifies or activates protected execution.
