# Offline synthetic admission authority

The synthetic provisioner creates a separate `Admission-Test-Authority`
directory alongside the test store. Its record binds the generated installation
identity to the canonical store path. Admission validates this record and the
observed `installation.id` before deriving the existing v1 claim filename.
Claim and authority files are not automatically migrated or deleted. A store
without its separately provisioned authority fails closed; existing stores
need explicit owner-directed reprovisioning or a separately reviewed migration.

The validated identity and authority files and their directory chain remain
open without write or delete sharing while a manager-issued permit is used.
The worker releases these handles when its execution exits.

This authority provides logical separation for controlled offline tests. It
does not protect against arbitrary code with equivalent filesystem or manager
authority. Production requires a future administrator-provisioned,
ACL-protected machine configuration. It is not provisioned here and production
authority remains unavailable.
