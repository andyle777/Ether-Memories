# Official technical references

Consulted 2026-12-04 (Australia/Sydney), through Microsoft Learn. All seven supplied pages returned substantive article text (some also carried a generic authorization banner). These are technical guidance, not adopted requirements. The implications below are this review's engineering inferences, to be approved within the existing six-requirement scope. No production correctness or native verification follows from consulting documentation.

## Access tokens

[Access tokens](https://learn.microsoft.com/en-us/windows/win32/secauthz/access-tokens)

Microsoft guidance (paraphrase): Tokens describe process/thread security context, including identity and privileges; primary and impersonation contexts differ.

Project implication (inference): A supplied SID/role is insufficient for F02. Bind actual held acquisition and relevant token-instance observations; do not infer thread context solely from the process label.

## How AccessCheck Works

[How AccessCheck Works](https://learn.microsoft.com/en-us/windows/win32/secauthz/how-dacls-control-access-to-an-object)

Microsoft guidance (paraphrase): Access checks compare requested rights with applicable ordered DACL ACEs and effective token SIDs; absent DACL and denied access are distinct.

Project implication (inference): Authority protection needs approved effective rights including groups/inheritance and parent replacement, not different pathnames or an ACL text hash.

## Security descriptors

[Security descriptors](https://learn.microsoft.com/en-us/windows/win32/secauthz/security-descriptors)

Microsoft guidance (paraphrase): Descriptors include owner/group, DACL, SACL and control information; Windows provides APIs to retrieve and manipulate them.

Project implication (inference): Inspect actual object owner/protection through supported APIs. Descriptors or SACL presence alone do not authenticate application evidence or prove no substitution.

## Process Security and Access Rights

[Process Security and Access Rights](https://learn.microsoft.com/en-us/windows/win32/procthread/process-security-and-access-rights)

Microsoft guidance (paraphrase): Process objects are securable; default descriptors derive from creator tokens. Specific rights govern query, synchronization, duplication and modification; request minimum rights.

Project implication (inference): Retain original process/launcher identity and explicit rights/ownership contracts. A PID or copied descriptor is not a held-resource capability; native composition is deferred.

## Job Objects

[Job Objects](https://learn.microsoft.com/en-us/windows/win32/procthread/job-objects)

Microsoft guidance (paraphrase): Jobs manage process groups. Membership, nesting, inheritance and breakaway settings affect containment; OS support differs.

Project implication (inference): Do not equate an empty sample or one process exit with complete reconciliation. Preserve actual deployment/Job/accounting dependencies; do not infer token identity from membership.

## Job Object Security and Access Rights

[Job Object Security and Access Rights](https://learn.microsoft.com/en-us/windows/win32/procthread/job-object-security-and-access-rights)

Microsoft guidance (paraphrase): Job descriptors and requested rights govern access; default descriptors derive from creator context. Assign, query, configure and terminate are separate rights.

Project implication (inference): Approved Job ownership and non-leaked handles remain necessary future native bindings. Job security is not an independent installation-authority mechanism.

## Reparse Points and File Operations

[Reparse Points and File Operations](https://learn.microsoft.com/en-us/windows/win32/fileio/reparse-points-and-file-operations)

Microsoft guidance (paraphrase): Reparse points can alter normal filesystem behavior; opening a reparse point requires explicit flag handling.

Project implication (inference): Validate actual opened objects and full chain, retain/revalidate identities and protection. A leaf-only check or normalized pathname does not prove a stable protected root.
