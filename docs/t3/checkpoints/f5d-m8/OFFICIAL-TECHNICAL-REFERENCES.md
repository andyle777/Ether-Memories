# Official technical references

Consulted2026-12-11. Technical guidance only; no new adopted requirement or approval. Actual provider observations are separate from documentation.

- [RSACng](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rsacng?view=netframework-4.8.1)
- [RSACryptoServiceProvider.SignHash](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rsacryptoserviceprovider.signhash?view=netframework-4.8.1)
- [Create processes](https://learn.microsoft.com/en-us/windows/win32/procthread/creating-processes)
- [Job objects](https://learn.microsoft.com/en-us/windows/win32/procthread/job-objects)
- [Access tokens](https://learn.microsoft.com/en-us/windows/win32/secauthz/access-tokens)

CNG and CSP are different implementations and must not be silently substituted. The offline compatibility test uses ephemeral keys and a test-domain payload only. The actual production provider, key protection and identity, algorithm/framing, independently protected recovery expectations and rotation policy remain owner decisions.

- [Explicit inherited handle lists](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-updateprocthreadattribute): the selected-handle attribute requires inheritance enabled; managed copied-source checks cover only arguments, not an actual launch.
- [Windows access-check semantics](https://learn.microsoft.com/en-us/windows/win32/secauthz/how-dacls-control-access-to-an-object): effective original tokens and ordered DACL checks cannot be replaced by descriptor hashes or path separation.
- [Security descriptors](https://learn.microsoft.com/en-us/windows/win32/secauthz/security-descriptors)
- [Reparse points and file operations](https://learn.microsoft.com/en-us/windows/win32/fileio/reparse-points-and-file-operations)

Rechecked relevant Microsoft guidance for the private factory argument repair, CNG/CSP distinction and protection review. Documentation defines API behavior, not adopted acceptance or evidence of actual production custody/protection.
