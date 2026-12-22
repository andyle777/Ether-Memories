# Standalone snapshot migration — v0.8 development candidate

`migrateStandaloneSnapshot` is a new API in this development candidate. It is not
present in the published `ether-memories@0.7.0` npm artifact. Package/release version
metadata has not been advanced and no release publication is authorized here.

The supported standalone schema is `ether.memory_store.v0.3`: the canonical JSON
export containing `schemaVersion`, `identity`, `memoryNotes`, `diary` and `graph`.
The user identity must match. This is not a durable-directory converter, portable
record importer or WAL migration. Other schemas and envelope formats are rejected.

## Explicit copy, new lineage

Using an installed build of this development candidate:

```ts
import { migrateStandaloneSnapshot, openDurableEtherMemories } from "ether-memories";

const options = {
  userId: "my-user",
  sourcePath: "C:/MyData/standalone.json",
  directory: "C:/MyData/new-durable-store",
  // Explicit Windows process-failure opt-in. No power-loss durability claim.
  durabilityGuarantee: "recoverable" as const
};
const migration = await migrateStandaloneSnapshot(options);
if (!migration.ok) throw new Error(migration.error.message);

const opened = await openDurableEtherMemories({
  userId: options.userId,
  directory: options.directory,
  openMode: "existing",
  durabilityGuarantee: options.durabilityGuarantee
});
if (!opened.ok) throw new Error(opened.error.message);
// Use the existing durable API and caller-stable mutation IDs.
await opened.value.close();
```

The destination must be absent, including an otherwise empty existing directory.
Its parent must already exist. The source is opened read-only through the existing
bounded, checked filesystem reader; unsafe ancestors, linked files, malformed UTF-8,
oversized input, duplicate/escaped-alias JSON members and unsupported fields fail
closed. The existing checkpoint input ceiling is unchanged: 8 MiB.

All representable Notes, Diary, identity and graph fields retain their values,
IDs, timestamps, provenance and nested JSON data. Date fields retain their instant
using existing canonical Date projection. Unsupported graph relationships and
fields that Core import would discard/coerce are rejected at this explicit
migration boundary. Legacy Core import behavior is unchanged. In particular,
`expiresAt: null` is rejected rather than silently omitted.

The source bytes remain unchanged. The receipt identifies those **original file
bytes** with `sourceSha256` and `sourceBytes`; the new checkpoint has its separate
`checkpointDigest`. Neither hash authenticates the source's historical assertions.

The destination receives fresh store and epoch identities and the same bootstrap
anchor used by ordinary empty-store creation. That anchor is not an imported
transaction. The receipt says `history: "snapshot-only"`. No historical WAL
transaction, receipt, installation authority or production authorization is
manufactured. Subsequent genuine mutations use the existing WAL/receipt lifecycle.

## Guarantees and interrupted initialization

Strict durability remains the default. Windows does not silently fall back to
recoverable behavior: unsupported strict barriers return `DURABILITY_UNAVAILABLE`.
An explicit recoverable request uses the existing Windows local filesystem backend
and reports `acknowledgment: "process-recoverable"`, never strict confirmation.
Supported POSIX strict operation retains the existing directory-barrier contract.

Initialization reuses `FsDurableStore.initialize`, including exclusive creation,
writer authority, checkpoint verification and checked HEAD publication. A failed
or lost acknowledgment can leave an incomplete destination or a complete visible
store. The function does not delete it, overwrite it, refund history or retry
initialization. A repeated migration refuses an existing destination.

Use existing recovery/inspection procedures. Missing authoritative HEAD remains
an error; stale writer authority is never broken automatically. The native tests
remove only their own isolated stale test lock after observing the original
child's termination; this is not a public automatic-repair feature. Complete
visible state can be reopened in `existing` mode after the normal authority checks.
No hard preemption guarantee for an already in-flight synchronous OS call is added.

## Historical fixture provenance

- `tests/fixtures/t4-v060`: `SOURCE_BUILT_V060`, exact release commit
  `493c7b69813e71af749e34bbf950803eb8ee589b`, unchanged original source, TypeScript
  5.9.3 under Node v24.19.0. The registry has no `ether-memories@0.6.0`; the
  [owner-approved substitution](OWNER-V060-EVIDENCE-SUBSTITUTION.txt) governs.
  Generation on Windows uses the original v0.6 internal test-I/O boundary with
  real file I/O and modeled directory barriers. It does not qualify native
  Windows strict durability or claim an npm-produced/original-release binary.
- `tests/fixtures/t4-v070`: `NPM_PRODUCED_V070`, exact released npm archive,
  SHA-256 `aa9d978e97d0fdbe68d7f79d9d430d91009ba5a98f09be753e32e1107f3a89e4`.
  The original public factory produced it on native Windows with explicit
  recoverable mode. Existing authentic B24 v0.7 large-object/receipt fixtures
  remain unchanged and supplement this smaller Notes/Diary/graph master.

Master manifests pin every file and independently captured producer state/results.
Tests validate the masters and operate only on disposable copies. Missing empty
directories are recreated only in the copies. Git attributes preserve exact
fixture bytes. This is checksum sealing and controlled test use, not an OS ACL or
tamper-resistance claim.

`scripts/t4-generate-fixture.mjs` reproduces the recipe from a verified original
package/source build and provenance manifest into an **absent** output directory.
It refuses to overwrite a master. Original library clocks/UUID generation remain
active: a fresh generation has new identities/timestamps, not identical master
bytes. Compiler output identities, original artifact pins and semantic behavior
are reproducible; no clock/identity substitution is used to manufacture history.

Production authority remains DENIED; protected execution remains deferred,
disabled and unqualified; activation HOLD. No M8 qualification was reopened.
