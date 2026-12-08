# Microsoft technical guidance -- retrieved 2026-12-08

These references guide lifecycle modeling; they are not newly adopted requirements, permission for native activation, or evidence that the offline models exercised Windows containment.

- [Job Objects](https://learn.microsoft.com/en-us/windows/win32/procthread/job-objects): group membership and process-wide management must be established by actual Job observations. A process exit alone does not prove group reconciliation.
- [Process Creation Flags](https://learn.microsoft.com/en-us/windows/win32/procthread/process-creation-flags): suspended creation and later resume are separate lifecycle stages. M3 models those stages without making the native call.
- [Inheritance](https://learn.microsoft.com/en-us/windows/win32/procthread/inheritance): inherited resources require explicit handle selection/ownership. M3 reuses the existing exactly-three-role helper with symbolic values; no real inheritance is verified.
- [CancelIoEx](https://learn.microsoft.com/en-us/windows/win32/api/ioapiset/nf-ioapiset-cancelioex): cancellation is a request; associated operation storage cannot be released until completion is established. M3 retains each unresolved endpoint and never infers completion from cancellation.
- [Canceling Pending I/O Operations](https://learn.microsoft.com/en-us/windows/win32/fileio/canceling-pending-i-o-operations): cancellation support and completion depend on the actual operation/device. M3 symbolic completion signals are untrusted test data, not native cancellation evidence.

No native process/Job/token/IO campaign, production account/permission change or provisioning was performed. Original source/native acceptance requirements and Microsoft platform limitations remain distinct.
