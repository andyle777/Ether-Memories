# Independent review: guarded manager preparation partial

Disposition: PASS FOR THE CURRENT NO-IO, UNTRUSTED PARTIAL ONLY. This is not a protected bootstrap, production authority lease, setup permit, successful preparation or complete M8 implementation. No original retained token, protected profile or authority object, consumed claim or downstream production accounting is bound.

Independently ran PhaseA.M8.ManagerPreparation.Tests.ps1 in a fresh PowerShell process: exit 0, covering actual original manager/request identity, foreign manager/request rejection, 8 MiB logical reservation retention, owner-only reconciliation, actual byte-capacity exhaustion (eight 2 MiB tickets), pre-start aggregate expiry and explicit AUTHORITY_NOT_PROVISIONED denial. Tests create no privileged processes, production paths, authority or claim.

The manager owns its preparation object, session and one M3OfflineAccounting instance, reserves its in-memory E/T attempt before RunWorker, and reuses the existing controller gate, aggregate Stopwatch, effective deadline and worker ownership path. It accepts no caller-provided pool or authority callback. The current worker has no bootstrap input, filesystem I/O, result copies or authority; it always denies after reservation. The new session/registry is not an existing M1Reservation or production authority and no downstream production path consumes the accounting pool. Existing offline M1/M3 code is not modified.

The earlier cleanup-order concern is corrected: after successful join, resource and retained-thread release are attempted before the registry entry is removed. Exceptions return false with the entry retained. The current Complete(0) is defensible only for this specific code, which has made no bootstrap allocations or IO; the source explicitly requires actual object and uncertainty accounting before integrating such work. This review does not certify its use in an expanded worker.

Outstanding verification: aggregate expiry test expires before worker start; no controlled mid-flight timeout, cancellation, allocation failure, cleanup exception, concurrency race, real protected filesystem, original token, claim/lease, or positive authority test exists. The logical 8 MiB reservation and 16 MiB pool are not measured CLR/native total costs. The parser busy and byte exhaustion cases are separate concepts; this revision tests actual byte exhaustion. Once production composition exists it must use the same original manager-owned accounting lifetime; there is no shared end-to-end production budget yet. Current denial is not positive authority integration and cannot meet M8_PROTECTED_BOOTSTRAP_AND_AUTHORITY_LEASE_IMPLEMENTED_OFFLINE.

Exact current input SHA-256:
- PhaseA.M8.ManagerPreparation.cs: 3CF5802FAE6DABF29FABD1A87C7A0D872FF24A38DDE739A05C892CD051B2E9EB
- PhaseA.M8.ManagerPreparation.Tests.cs: 9377BFE11613C40F71580ABE0AA34A08F20A88A0A28FFD81F3ED6E78278B4501
- PhaseA.M8.ManagerPreparation.Tests.ps1: E690025826090F7CA9BF56AED56C7DFF443140A76E61C905DE64D4C36CE345AE

All production authorization, native execution, WA/IA/PS, T3 acceptance and release gates remain held.
