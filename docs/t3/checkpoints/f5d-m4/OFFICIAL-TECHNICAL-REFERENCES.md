# Microsoft technical guidance -- retrieved 2026-12-08

These references guide actual disposable filesystem validation. They add no adopted requirement, production approval or authentic evidence class.

- [GetFileInformationByHandle](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-getfileinformationbyhandle): identity observations require a valid file handle; failures/partial platform information cannot be treated as successful validation.
- [BY_HANDLE_FILE_INFORMATION](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/ns-fileapi-by_handle_file_information): volume/file index, attributes and link count describe the opened object. File identifiers have filesystem/lifetime limits and are not independent authority; M4 scope is local disposable NTFS.
- [Reparse points and file operations](https://learn.microsoft.com/en-us/windows/win32/fileio/reparse-points-and-file-operations): opens must account for reparse behavior. M4 uses existing no-follow validation and rejects unsupported links/types; its actual junction test does not certify production protection.
- [GetSecurityInfo](https://learn.microsoft.com/en-us/windows/win32/api/aclapi/nf-aclapi-getsecurityinfo): security descriptors are queried by handle with required access and returned-memory ownership. M4 observes descriptor bytes; matching them to untrusted expected data is not authorization or principal verification.

Actual production protection/principal identity remains unverified. Directory lifetime/pre-op file observations do not turn the existing path-based operation into fully authenticated handle-bound provenance.
