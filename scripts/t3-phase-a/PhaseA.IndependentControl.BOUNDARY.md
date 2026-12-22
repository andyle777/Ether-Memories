# Independent control: proposed isolated-worker boundary

Status: synthetic-only; not connected to the aggregate supervisor or native execution.

The current allowlist accepts only a sealed, controlled C# test worker and a seven-field synthetic request supplied in an exact Hashtable and copied into an immutable request. The sole dispatch operation accepts only the sealed synthetic worker; direct untyped dispatch is unavailable. Scriptblocks, runspace objects, handles and arbitrary worker implementations are rejected. A synthetic ownership flag is test input, not identity or provenance evidence. Attempt replay protection is limited to one in-memory controller instance.

A future production adapter must establish manager-owned process and Job Object handles before dispatch, use a bounded versioned primitive request, independently correlate process identity and lifetime, and keep its monotonic deadline outside the worker. If creation can block before control handles are acquired, ownership remains unconfirmed and the attempt must fail closed.

Timeout is a terminal operation decision, not evidence that a child or descendant stopped. Keep process and Job handles, pending I/O and associated resources until independent exit, job/accounting and I/O-completion observations support release. Missing or contradictory observations block retry. Completion-port notifications and process lists are supporting observations, not proof that no unobserved process exists. Worker-reported cleanup cannot establish manager cleanup.

This contract is not adopted security acceptance, does not authorize accounts or tracing, and does not activate the existing native gate. The original synchronous PowerShell callback path remains unbounded; arbitrary originating-runspace closures must not be invoked concurrently from a foreign runspace.
The controller serializes each terminal decision under one lock. Its managed completion event can be released only after the supervisor has made its decision and the worker thread has exited. This release is not native-resource cleanup; unconfirmed native resources must remain retained.
