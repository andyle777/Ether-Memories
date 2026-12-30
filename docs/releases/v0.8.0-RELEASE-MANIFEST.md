# Ether Memories v0.8.0 Release Manifest

Version: 0.8.0
Tag: v0.8.0

Release: **Adaptive Continuity**. Scope: owner-accepted local-first T1–T6,
with final T7 integration/publication authorized on 2026-12-23.
This is the release-source manifest, not proof of completed publication.

- Frozen accepted engineering candidate: `621644103a285a3515364b67929be0ce87db9a46`.
- Engineering tree: `531275b20261f19094f39c66803871aa44616791`.
- Accepted final engineering CI: [51072258760](https://github.com/andyle777/Ether-Memories/actions/runs/51072258760).
- [Final T6 acceptance](docs/t6/T6-FINAL-CLOSURE.md).
- [Release guide and limitations](docs/releases/v0.8.0.md).
- [Historical v0.7 manifest](docs/releases/v0.7.0-RELEASE-MANIFEST.md) preserves its original bytes; its links use the original repository-root context at the frozen T6 commit.
- Final main/tag SHA, required exact-main CI, tarball SHA-256/SHA-512 integrity,
  registry publication and independent download checks belong to the final
  `RELEASE-RECEIPT.json` GitHub release asset. A pending or failed publication
  must remain explicit in that receipt.

## Preserved identities and verification

Store schema: ether.memory_store.v0.3
WAL version: 1
Receipt version: 1
HEAD version: 1
Checkpoint version: 1
MemoryContext schema: ether.memory_context.v1
Portable Record schema: ether.portable_record.v1
Dream algorithm: ether.dream.v1

Store `ether.memory_store.v0.3`; WAL/receipt/HEAD/checkpoint v1;
MemoryContext/Portable Record v1; Dream `ether.dream.v1`. No format conversion.
Release changes affect package/lock/library version and current documentation,
not persistent schemas, native ownership, trusted-host boundaries or dependencies.
The four accepted native binaries remain frozen and excluded from the npm package.

Required verification: typecheck, build, focused metadata/schema/fixture gates,
installed tarball consumer/declarations/private-export denial, fresh dependency
audit, and four required Windows/Ubuntu Node22/24 checks for the release and main.
Existing CI includes native process recovery and migration interruption on Windows;
it does not qualify the deferred protected-execution profile.

## Retained limitations

Strict durability remains default. Windows recoverable mode is explicit process
failure coverage, not power-loss/kernel-failure certification. A
repairable incomplete final WAL tail may be repaired under writer authority; complete or
structural authoritative corruption always fails closed. Locks are not auto-broken.
Historical v0.6 evidence is owner-approved SOURCE_BUILT_V060, not npm-produced.
The existing K12B diagnostic skip and historical T6 local parallel stress-budget
failure remain recorded; passing final CI does not erase that failed observation.
Performance measurements are baselines, not new SLAs. Host calls already in flight
cannot be synchronously preempted or disclosure retracted.

Protected Windows execution remains DEFERRED / DISABLED / UNQUALIFIED.
Protected-execution production authority DENIED; activation HOLD.
