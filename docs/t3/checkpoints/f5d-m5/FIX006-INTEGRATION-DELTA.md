# Reviewed FIX006 integration delta

The exact reference is d3b837fc75754c388586b4f922fab2af6b679223; see FIX006-COMPONENT-INVENTORY.json for original hashes and exact reused/extended status. No wholesale branch merge occurred. The preserved preparation checkout remains unchanged.

- Reuse standalone coordinator and its original E/T,32active/128seen/128pending+completed semantics. Add bounded individual snapshot, original record/reservation publication and exact-reference reader, without granting LIVE authority.
- Port original owner/token/child/record binding, reserve-before-inspect and retained-handle finalization from Stage2; close its unavailable publication/reader path and guard successful publication from finally abort. Retain partial diagnostics, including a third-only adverse inspection.
- Extend current canonical Atomic.cs and Native.ps1 with reviewed retained-handle inspection/owned-close synchronization. Do not port obsolete embedded Atomic.ps1 or replace current process/pipe/controller implementation.
- Reuse existing manager injection into Stage2 and verifier; pass the same instance through the existing offline TestHooks boundary for its unchanged preparation wiring test.
- Add internal original M1-M4 source association hooks and same-ticket retained accounting. No new admission identity, native factory, producer activation or production issuer.
- Port focused preparation regressions. B2Reservation's old exact unconditional-abort source literal is incompatible with correct pending-only abort; its adapted AST assertion checks the guarded call and cleanup-failure catch. All original behavioral owner/launcher/replay/capacity/order checks remain. The original version is preserved at the preparation reference.

Independent review found and repaired an accidentally omitted historical rename cleanup-list extension, a pending-reservation cleanup leak and third-inspection observation loss. Their RED and repaired results remain in private evidence. No legacy watchdog threshold, protocol, receipt format, operation budget or historical failure was changed.
