# G02 worker candidate review

**IMPLEMENTATION_GAP_IDENTIFIED. Production candidate not built. WA PENDING.**

R14 G02 is the reused readiness reference; this is the R15 source determination.
The retained fixed main is PhaseA.ProcessTransport.Worker.Tests.cs, calling
RunControlledWait. Its only exact request contract is synthetic CONTROLLED_WAIT.
Renaming that main or its EXE cannot satisfy the owner's protected-operation scope.
The fixture remains unchanged at SHA-256
400F52074E6F61B3DD07F775B0542A097319028F809D46730B6E29C4D90D6351 (70,656 bytes).

There is reusable operation source: Actor.ps1 implements Read (actual stream digest),
Create, Overwrite (one 0x41 byte plus durable flush), Delete and Rename (fixed suffix).
Stage3 supplies scenario ordering, allowed/denied prerequisites and inventory checks.
Those are not a fixed production worker: Actor accepts a caller target and file-based
ready/gate/result paths, waits against UTC, and is not connected to fixed transport,
independently provisioned production admission or trusted original-operation evidence.
ReadPipeWitness opens/closes a requested handle and emits its own named-pipe record;
it does not retrieve protected bytes or prove a different actor's original operation.
Other ETL TestWorker/decoder/controller executables implement separate test/research
protocols. They cannot be selected as PhaseA.FixedWorker merely because they build.

Bounded read-only inventories cover 342 frozen source/config files, 329 current FIX005
files and 113 current .upstream files. SOURCE-SEARCH.json records every examined file
hash and relevant entry/guard match, including ignored source files. Current worktree
content is preserved separately; it is not silently treated as identical to R9.
Frozen source identity: tested-source archive
B953A8C7143CF06F85100EB8A796B5976BB05AEF20840A3EF964619CBB4641C0.

No suitable protected-operation production main/closed request/response integration
was found in these sources. No production artifact exists to build or review, so its
hash, version, reproducibility and artifact approval are unavailable. No fixture build
was rerun to manufacture a candidate. Canonical sources were compiled only as a
disposable in-memory validation assembly; this is not a worker artifact build.

See FIXED-WORKER-OPERATION-SPECIFICATION.md and WORKER-IMPLEMENTATION-GAP-REGISTER.md
for the smallest proposed correction and exact adopted claims. Independent source and
proposal review is recorded separately under evidence/INDEPENDENT-REVIEW.md; no
production artifact review or WA grant is implied.
