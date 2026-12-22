# Security

Ether Memories is a local memory library, not an authentication or authorization system.

## Boundaries

- `provenance` describes origin; it is **not authentication**.
- `userId` mismatch protection prevents accidental cross-user imports; it is not access control.
- Callers are responsible for OS file permissions and secret hygiene.
- Imported JSON should be treated as untrusted input.
- `MemoryContext` may contain sensitive user memory; callers must control where it is sent.
- No provider SDK is imported by the core.
- No model is called automatically.
- No autonomous memory promotion or deletion occurs.

For deployment involving multiple users or hostile inputs, put an authenticated service boundary around the library.

## Trench 3 Path B development scope

The owner has deferred the disabled protected Windows production-execution and
additional high-assurance evidence profile. It is not a supported authorization,
process-isolation or independent security-attestation service in this release
scope. Production dispatch remains denied. Preserved fixtures, signatures,
profiles and historical native experiments do not establish production authority
or a successful protected qualification.

Local writer exclusion, stable mutation identity/intent, validation, data
integrity, resource ownership and the documented crash-recovery guarantees remain
required. Deferral does not grant model data write authority or permit pending I/O
to be treated as completed. Internal scratch-record integrity is not external
actor authentication. No protection against an equivalent-rights writer rolling
back security evidence is claimed. Existing platform durability limitations,
including Windows process-recoverable versus power-loss guarantees, still apply.

The controlling scope and retained/deferred requirements are recorded in
[the Path B amendment](docs/t3/checkpoints/f5d-m8/T3-SCOPE-AMENDMENT-PATH-B.md).
The owner separately [accepted Trench 3 within Path B](docs/t3/checkpoints/f5d-m8/T3-G08-CLOSURE.md).
That G08 acceptance does not grant release or production activation; the deferred
protected profile is not qualified.
