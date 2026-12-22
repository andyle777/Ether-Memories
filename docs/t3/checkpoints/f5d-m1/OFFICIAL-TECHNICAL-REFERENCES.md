# Microsoft guidance used for M1 implementation

These references guide API use; they create no adopted acceptance requirement or authorization.

- [NtCreateFile](https://learn.microsoft.com/en-us/windows/win32/api/winternl/nf-winternl-ntcreatefile): RootDirectory selects relative resolution; FILE_CREATE fails on an existing object. M1 uses the retained root and a single fixed claim-name component. NT status, object information and IO completion remain checked; no overwrite disposition is used.
- [CreateFileW](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew): requested rights/sharing, non-inherited default handles, reparse-point and directory flags guide retained file/ancestor opens. Sharing restrictions do not certify DACL protection or hostile equivalent-code resistance.
- [GetFileInformationByHandle](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-getfileinformationbyhandle): opened object attributes, link count and volume/file-index identity guide binding/revalidation. They are deployment-local observations, not universal identity or authorization.
- [GetSecurityInfo](https://learn.microsoft.com/en-us/windows/win32/api/aclapi/nf-aclapi-getsecurityinfo): handle-based owner/group/DACL reads require READ_CONTROL; returned storage is released with LocalFree. This API does not solve concurrent security changes. M1 snapshots/rechecks but does not claim effective production policy proof, SACL capture or an ACL freeze.

Consulted for this checkpoint on2026-12-07 Australia/Sydney. Current supported runtime/compiler, protocol layouts, timing targets and runtime pins are unchanged. No production permission change, privilege enablement, account creation or native worker activation follows from API availability.
