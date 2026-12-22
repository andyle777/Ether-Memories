# Prospective v0.8 release candidate — local-first Path B

**UNRELEASED engineering candidate. No merge, version change, tag or release is
authorized by this document. Production DENIED. Activation HOLD.**

The owner accepted T1–T5 and authorized T6 verification/freeze. Current candidate
identity and observed gates belong in [the T6 dossier](T6-CLOSURE-DOSSIER.md)
and its external final exact-SHA freeze receipt. The historical root
[v0.7 release manifest](../../RELEASE-MANIFEST.md) remains a record of that
published release, not the v0.8 candidate's current API/package inventory.

## Capabilities and compatibility

The three foundations remain Notes, Diary and Mind Graph. Existing deterministic
retrieval, bounded MemoryContext, portable import/export, local inspection,
Dream v1 and opt-in durable runtime remain supported. Condensation is a processor;
Dream results are ephemeral proposals, not autonomous memory writes.

The v0.8 development lineage adds:

- `summarizeWithHost`: an explicitly supplied host summary capability with
  permission-controlled disclosure and deterministic local fallback. It does
  not impose a provider deadline. No model/provider SDK is built into the core.
- `summarizeAdaptive`: explicit local, host-assisted or selected-evidence routing,
  bounded immutable payloads, local fallback only when permitted, and truthful
  deadline/pending-host outcomes. Timeout cannot cancel a host, retract disclosed
  data or preempt synchronous code already executing.
- Fresh promotion/graph corrections under the existing trusted-host contract,
  with narrowly scoped lookup-only compatibility for genuine historical retries.
- `migrateStandaloneSnapshot`: explicit lossless import of supported canonical
  standalone Store v0.3 snapshots into a previously absent durable directory.

T6 makes no product-source/API/schema change. Its demonstrated repair updates
only the compatible Vite dev-tool patch and existing offline advisory floor.
The [unreleased changelog](../../CHANGELOG.md) separates this work from v0.7.

The intended current inventory is 35 runtime exports, 134 emitted JS/declaration
files, 138 package files and 68 blocked private module paths. Existing v0.7 release
counts in historical manifests describe different bytes and must not be reused
as current inventory. Actual observed counts/identities are in the T6 evidence.
Private persistence/capability/migration helpers remain unavailable as package
deep imports or public dependency-injection entry points.

## Using the candidate without misidentifying its version

The published npm 0.7.0 artifact is historical; its identity remains unchanged.
The development package and `LIBRARY_VERSION` still read 0.7.0 because T7 owns
the v0.8 version update. These matching version strings do not make the two
artifacts interchangeable. Use an explicitly identified local candidate tarball
to test new APIs; do not publish it over the old version.

```text
npm run build
npm pack --pack-destination /absolute/disposable/evidence
npm run verify:packed -- /absolute/disposable/evidence/ether-memories-0.7.0.tgz
```

Install that exact tarball in a disposable consumer as the existing gate does.
The root-only runtime/declaration smoke includes this permission-denied example:

```ts
import { summarizeWithHost, summarizeAdaptive } from "ether-memories";

const local = await summarizeWithHost({
  text: "Selected caller text", maxChars: 8, allowHostDisclosure: false
});
const routed = await summarizeAdaptive({
  operation: "local_excerpt", text: "Selected caller text", maxChars: 8
});
```

These new imports require the candidate tarball; the ordinary published 0.7.0
installation instructions in the README refer to the older released artifact.

## Migration, durable identity and recovery

Supported standalone input is canonical `ether.memory_store.v0.3`, within the
existing 8 MiB ceiling. Every representable Notes/Diary/graph field is preserved;
malformed, duplicate-member, unsupported or lossy data fails closed. The source
bytes remain unchanged, the destination must be absent, and initialization uses
the existing authority/checkpoint path. Failed/lost acknowledgement can leave an
incomplete or complete visible destination; neither is silently overwritten.
Migration creates a new store/epoch lineage and no historical WAL/receipt fiction.
It does not convert/rewrite historical durable stores.

Compatibility evidence includes original npm-produced v0.7 stores and the
owner-approved exact-release-source v0.6 fixture substitution. No 0.6 npm artifact
was available in the recorded investigation. `SOURCE_BUILT_V060` is format
evidence with modeled Windows producer directory barriers, not an original
npm-produced binary or native strict-durability qualification.

Store v0.3, WAL/receipt/HEAD/checkpoint v1, MemoryContext/Portable Record v1 and
Dream `ether.dream.v1` identities remain unchanged. Source fixture masters and
historical mutation effects remain authoritative. See [T4 migration limits](../t4/T4-MIGRATION.md)
and the accepted [T4](../t4/T4-FINAL-CLOSURE.md)/[T5](../t5/T5-FINAL-CLOSURE.md)
records. Earlier session-specific caveats in [the promotion contract](../promotion-contract.md)
remain historical evidence rather than current unverified-state assertions.

## Security and platform limits

The writable-runtime holder is the trusted host. Applications supply user
authentication, authorization, OS permissions, disclosure consent and redaction.
Actor names, provenance, approval strings and model output confer no authority.
User identity mismatch checks prevent accidental mixing, not unauthorized access
by a hostile caller with runtime/file access. The library does not promise
encryption, OS sandboxing or protection from an equivalent-rights writer.

Strict durability remains default and fails closed when platform barriers are
unavailable. Explicit Windows recoverable mode supports tested process failure
while OS/filesystem continue operating; it does not certify power loss, kernel
failure, network/cloud drives or every Windows filesystem. Writer locks are not
automatically broken. Cancellation is not confirmed I/O/closure; synchronous
native calls already in flight have no new hard-preemption guarantee.

The actual verification matrix is Windows/Ubuntu Node 22/24. Candidate-specific
results, native child-termination proof and installed-consumer outcomes must be
read at the final frozen SHA. Prior accepted evidence can be reused only where
its actual inputs remain applicable. The one existing K12B diagnostic skip stays
visible. Performance measurements remain declared observational baselines,
not latency, throughput, peak-memory or kernel-memory SLAs.

The protected Windows execution/high-assurance evidence profile remains deferred,
disabled and unqualified under accepted T3 Path B. Four frozen binaries and
historical AL/CP failures are preserved. No claim of protected-profile native
qualification, production trust, privileged isolation or signed authorization is
made by the library release candidate.

## Freeze versus T7 release bytes

T6 freezes an exact engineering commit and records source, dependencies, compiler,
build and package identities plus observed final CI. It does not publish a tag or
release. A subsequent authorized T7 version update/main integration changes
source/package/artifact identities; record those successor hashes and perform
appropriate final package/consumer verification. Do not attribute pre-versioning
tarball hashes to the eventual published v0.8 artifact. T7 requires its own
authorization; no release action follows automatically from a passing T6 gate.
