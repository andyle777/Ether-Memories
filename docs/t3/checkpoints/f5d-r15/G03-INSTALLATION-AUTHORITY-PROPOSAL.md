# G03 installation-authority candidate

**Concrete review profile prepared. PENDING IA APPROVAL. Not provisioned.**

Reuse R14/G03 for frozen design/evidence; the new machine-readable review profile is
profiles/INSTALLATION-AUTHORITY-CANDIDATE.json. Its labels distinguish owner proposals,
verified format rules and unavailable production values. It is not a runtime schema.

Owner-proposed scope is SINGLE_HOST_LOCAL_WINDOWS. ETHER_MEMORIES_PROJECT_OWNER
approves configuration; AUTHORIZED_LOCAL_ADMINISTRATOR provisions under a separately
identified OS principal. No development account is nominated. Proposed independent
authority is %ProgramData%\EtherMemories\T3\FIX_005\Authority\installation-authority.json;
proposed persistent claims root is %ProgramData%\EtherMemories\T3\FIX_005\Admission.
Authority is outside the mutable claim store and outside ordinary requests.

Read-only inventory found neither exact path on this development host. This proves
only local path absence at inspection: production host identity NOT_PROVISIONED,
existing production store status UNKNOWN. No directory or identity was created there.
No compatible existing production loader was found in the bounded source. Existing
production design requires admin-provisioned ACL-protected machine configuration but
establishes no JSON schema or path contradicting these proposed locations. The current
synthetic pipe-delimited record cannot simply be saved as .json and called production
authority. Closed production serialization/loader is a separately approved source gap.

Proposed lifecycle: inventory first; identify approved installation/store/principals;
explicitly authorize provisioning; generate one unique nonzero lowercase 32-hex ID;
canonicalize and validate store identity/protection/no-reparse/required local filesystem;
bind the ID and installation scope to that exact store; create authority once under
approved administrator control; independently read back its exact bytes and protection;
authorize manager read without authority replacement rights. Persist through host and
controller restarts. Ordinary startup/recovery never regenerates identity. Any identity
transition is separately reviewed. Existing consumed claims are neither migrated nor
deleted; an existing store with unknown authority is denied pending explicit review.

Validation must independently load authority before observing installation.id; reject
absent/invalid/wrong-store/mismatched authority before claim creation or dispatch; derive
claim identity only from verified authority; retain identity/path protection across use;
preserve manager/request/worker/run/permit association. Missing production authority
returns AUTHORITY_NOT_PROVISIONED. A global enabled flag or caller descriptor is not a
capability. Exact owner SIDs, approved read/write ACL and deployment readback procedure
remain PENDING_APPROVAL, never inferred from current-user offline ACLs.

Disposable example: examples/synthetic-installation.expected and synthetic-installation.id
are exported exact files from the successful R15 isolated fixture. Their expected ID is
synthetic only, root-bound to that fixture; copying them to ProgramData is invalid.
Existing provisioner/parser confirmed first claim, mismatch, restoration/consumed bytes,
wrong root and create-once behavior without a worker dispatch. This validates existing
offline format/behavior, not the absent production JSON loader or native authority.

Unsupported: resistance to arbitrary equivalent administrator/filesystem/manager code,
compromised-host protection, multi-host/network-store identity, production enforcement
inferred from the offline fixture, or reset/migration authorization from IA preparation.
Remaining actual host/ID/principals/ACL/store inventory and loader scope are explicit in
the ballot. IA is not PS, source-change permission, NV, FA or RA.
