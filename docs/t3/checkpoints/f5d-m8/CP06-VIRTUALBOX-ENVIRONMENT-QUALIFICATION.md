> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 VirtualBox alternative: qualification and approval plan

2026-12-18. Read-only assessment. Status: **CONDITIONALLY FEASIBLE; NOT QUALIFIED**.
No installer, ISO, VM, account or security change was made. No CP-07. Production
authority DENIED; activation HOLD; M8 PARTIAL.

This is an environment supplement to the unchanged approved fixture plan, SHA-256
`2f071816d411d689ebcd9165f53f8658de94a9c58542d169daa577a2b0310d7e`.
It neither changes its security/token policy nor resolves the remaining trusted
fixture-manager association by creating a VM.

## Observed host and existing installation

Evidence root:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-virtualbox-qualification-c74d414e854249c99266142729c3dbb0`.

Exact discovery command, executed outside the tool sandbox because the prior run
established sandbox CIM denial:
`powershell.exe -NoProfile -NonInteractive -File <evidence>\VirtualBox-ReadOnly.ps1`.
Process exit **0**. Every query records its own success/error; all queries in this
run succeeded. The script performs only inventory reads and does not invoke a VM
manager, installer or guest. No Sandbox or native Hyper-V deployment scan was repeated.

| Item | Current observation | Qualification |
|---|---|---|
| Host | HP ProBook 430 G6; Windows 11 Home x64, build 26300 | Oracle lists Windows 11 x86_64 hosts; this exact host build/driver combination has not been tested. |
| CPU | Intel Core i3-8145U; Architecture=9, 64-bit, two physical cores / four logical processors | Suitable architecture and CPU count for the proposed two-vCPU guest. |
| Hardware virtualization | Intel specifies VT-x and EPT. CIM returns VMMonitorModeExtensions=False, VirtualizationFirmwareEnabled=False, SLAT=False, while HypervisorPresent=True | CPU capability exists; direct VT-x availability to VirtualBox is not established. These values are not proof that BIOS virtualization is disabled. |
| Existing protections | Win32_DeviceGuard: VirtualizationBasedSecurityStatus=2, SecurityServicesRunning={2} | VBS and memory integrity are running. Preserve both. |
| RAM | Two 16 GiB DIMMs: 32 GiB installed; about 31.85 GiB visible, 16.57 GiB free at observation | A 6 GiB guest is reasonable at this snapshot; availability must be rechecked before starting it. |
| Fixed storage | Only C: returned; NTFS, 456.5 GiB total, 57.78 GiB free (62,042,460,160 bytes) | Insufficient for the conservative workspace/rollback budget below. This is not a claim that an initial dynamic disk could never boot. |
| VirtualBox | No PATH command, default x64/x86 executable, uninstall entry, driver, service, process or current-user inventory | No existing installation found in inspected locations. No custom-location installation elsewhere is ruled out. |
| Guest | No registered VirtualBox guest identified | No actual VM UUID, provisioner, isolation state or snapshot exists in this evidence. |

CPU capability: [Intel specifications](https://www.intel.com/content/www/us/en/products/sku/149090/intel-core-i38145u-processor-4m-cache-up-to-3-90-ghz/specifications.html).
VBS values: [Microsoft memory-integrity documentation](https://learn.microsoft.com/en-us/windows/security/hardware-security/enable-virtualization-based-protection-of-code-integrity).
Host category: [Oracle installation guide](https://docs.oracle.com/en/virtualization/virtualbox/7.2/user/installation.html).

Oracle documents automatic use of the Windows hypervisor backend when its
prerequisites are present, with potential substantial performance degradation.
The required Windows Hypervisor Platform availability is not established here.
No feature-state re-probe or enablement was performed. Post-install launch and
backend logs are necessary; a hypervisor-present flag alone is insufficient.
If that backend cannot work with the existing enabled protections and features,
stop: this plan does not authorize disabling VBS/HVCI, changing boot/BIOS settings,
or enabling another host feature. The guest paravirtualization setting called
Hyper-V is distinct from the host execution backend; selecting it proves neither.
[Oracle coexistence requirements](https://docs.oracle.com/en/virtualization/virtualbox/7.2/user/AdvancedTopics.html#using-hyper-v-with-oracle-virtualbox).

## Proposed media, installation and resource budget

**All steps below are proposed, not executed.**

1. After owner approval, acquire Oracle's Windows x64 base package from its
   official download page. The page currently designates 7.2.24, revision 175303.
   Proposed filename: `VirtualBox-7.2.24-175303-Win.exe`.
   Oracle's published SHA-256 is
   `689ce8e01977ebbc083ff2b7ba330f827d96e4a2d571738ef7882edf2a454bb5`.
   This is an independently published expectation, **not a local file verification**;
   the installer has not been downloaded. Before execution, record actual size,
   flat-file hash, Authenticode chain/status, signer and timestamp. Reject a mismatch
   or untrusted driver; do not click through signature warnings. Any successor
   package or required redistributable receives its own identity and approval.
   [Oracle downloads](https://www.oracle.com/virtualization/technologies/vm/downloads/virtualbox-downloads.html),
   [published checksums](https://download.virtualbox.org/virtualbox/7.2.24/SHA256SUMS).
2. Use the normal protected Program Files installation location. Proposed minimal
   Windows installer feature is `VBoxApplication` (including its required core
   virtualization driver). Exclude bridged/host-only network drivers, USB support,
   Python bindings and Extension Pack. Install no Guest Additions initially.
   Do not manually alter host directory ACLs or accept a security-disable workaround.
   Installer elevation/driver changes and any required reboot need explicit owner
   approval first. Missing runtime dependencies stop installation until reviewed.
   [Oracle component selection](https://docs.oracle.com/en/virtualization/virtualbox/7.2/user/installation.html).
3. Proposed guest media is **Windows 11 Enterprise LTSC 2024 evaluation, x64**, from
   Microsoft's Evaluation Center, not a third-party appliance or modified ISO.
   It is offered as a 90-day evaluation. Owner/operator handles registration and
   licensing; record the exact ISO filename, bytes, SHA-256, edition/build, published
   verification information and evaluation expiry before use. No ISO was downloaded
   and no specific ISO hash is claimed.
   [Official evaluation media and conditions](https://www.microsoft.com/en-us/evalcenter/evaluate-windows-11-enterprise).
4. Installation must use a supported guest-local account setup and satisfy the
   chosen evaluation's activation terms while preserving the disconnected guest
   contract. Microsoft's evaluation page mentions online account/activation
   requirements; generic unattend LocalAccount support alone does not prove that
   this specific evaluation supports the desired fully offline setup. Confirm the
   selected media's documented setup/activation route before creation. No personal,
   host or production account credentials enter the guest; no OOBE/licensing bypass.
   If an online step is required, stop for a focused owner decision rather than
   silently granting guest networking or substituting an OS image.
   [Microsoft LocalAccount deployment setting](https://learn.microsoft.com/en-us/windows-hardware/customize/desktop/unattend/microsoft-windows-shell-setup-useraccounts-localaccounts-localaccount).
5. Proposed sizing: **two vCPUs, 6 GiB RAM, 80 GiB dynamically allocated VDI**,
   NTFS guest system disk, EFI/Secure Boot and virtual TPM 2.0. No Windows hardware
   requirement bypass, raw host disk, nested virtualization or PCI passthrough.
   Validate all selected guest requirements against the actual image and VirtualBox
   settings after approval. [Windows 11 requirements](https://learn.microsoft.com/en-us/windows/whats-new/windows-11-requirements).

Planning storage envelope: 80 GiB guest maximum + 40 GiB snapshot-change allowance
+ 10 GiB media/install files + 10 GiB evidence + 20 GiB working margin = **160 GiB
free workspace**, plus capacity for an independent powered-off clean-image copy
(budget up to another 80 GiB on separate storage). These are conservative planning
estimates, not new CP-06 acceptance conditions, measured consumption or M3 charges.
Recalculate from actual media/disk sizes before approval. A dynamic VDI or a snapshot
does not reserve host capacity or replace the independent image copy.

C: currently has only 57.78 GiB free. Owner must designate sufficient existing
storage or approve a separately reviewed capacity plan. No files were removed,
disk formatted, storage purchased or new volume created. VM/media/backup locations
remain unassigned; do not quietly place them in the authoritative source worktree.

## Guest isolation, custody and compatibility with the approved fixture contract

Proposed VM name: `Ether-M8-CP06-Disposable`, with refusal if the actual target
already exists. The actual UUID, VDI UUIDs/paths, installed OS identity, backend,
administrator and clean snapshot must be recorded after creation and presented
for focused confirmation before fixture provisioning.

Configure **all virtual NICs absent/disabled** (no NAT, bridged, internal or
host-only network), clipboard disabled, drag-and-drop disabled, no shared folders,
no USB/webcam passthrough, no remote-display listener and no automatic host login
or credential injection. Keep 3D acceleration off; use the console. Import exact
source/artifact copies through a hash-verified read-only virtual optical ISO.
VirtualBox isolation settings must be read back, not assumed from defaults.

Guest evidence export needs an approved controlled channel with no host mount:
propose a separate guest-only evidence VDI, detached after guest shutdown and
preserved/hash-verified as an untrusted artifact. This suffices to retain raw
evidence but not to trust actor output. Any later host-side extraction requires
an approved read-only method; do not mount guest filesystems into the host or
enable clipboard/network sharing to simplify export. Keep failed state until
evidence custody is confirmed. This does not change the typed operation transport.

VirtualBox can supply an isolated Windows machine; the CP-06 owner, native handles,
tokens, Job, pipes, M3 reservations and clock associations remain **inside that same
guest**, using the existing implementations. No guest identity, authority or resource
association is reconstructed from a host PID or a VM configuration file.

The existing plan's guest-only provisioner `M8CP06Provisioner` remains distinct from
ordinary `M8CP06Broker` and `M8CP06Legacy`. Account creation and credentials are
deferred until approved. Use the exact existing standard-token policy and namespace
`C:\M8CP06`; do not transfer administrator tokens/passwords to manager or worker.
The original manager starts directly as the selected actor before preparation,
preserving frozen launch-token provenance. If the original explicit-token launch
fails, retain the actual error and stop; grant no workaround privileges.

Before eligibility, the actual base-image C:\ ancestor and every held object must
satisfy the unchanged owner/DACL/parent-mutation and both-original-token checks.
An Enterprise edition label or SYSTEM-owned leaf alone is insufficient. Reject an
unsuitable base image rather than changing the existing guest root security to
force acceptance. The provisioner's genuine independent observations and cleanup
must bind to the original fixture/preparation/held objects through the remaining
authorized source association. That implementation is still outstanding; this
environment proposal does not supply it or introduce a privileged broker.

Windows PowerShell 5.1, the actual .NET Framework 4.8-or-later implementation,
compiler/dependency identities, required native APIs, CNG provider and same-guest
QPC mapping must be checked in the guest. Do not pause/save/restore a VM while an
original preparation is live or reinterpret elapsed time as a renewed deadline.
Collect backend timing behavior without claiming a hard deadline for synchronous
native calls already in flight. No CP-06 tests were executed during this assessment.

## Proposed approval and execution sequence

1. Owner approves the exact host installer/driver scope, selected media and lawful
   isolated setup route, sufficient storage/backup destinations and named operator.
   An approval of this report's review alone is not installation authorization.
2. Verify installer/ISO identities; install only approved components. If host
   protections reject drivers or a feature/BIOS change is required, stop. Record
   native errors and preserve protection settings. Test basic guest boot only
   after guest-creation/execution authorization; retain VBox.log backend evidence.
3. Create only the approved isolated guest, record actual identity and settings,
   verify runtime compatibility, then power off and make a clean snapshot plus
   independent clean-image copy. A VirtualBox snapshot is the checkpoint analogue,
   not independent backup or proof of resource reconciliation. Present actual VM,
   trusted guest provisioner and rollback identities for focused confirmation.
4. After that confirmation, provision only the approved guest accounts and fresh
   namespaces under the original plan. Complete the already authorized trusted
   fixture association with RED-first focused tests; independently review any new
   disposable PE/hash before execution. Preserve all prior checkpoints/artifacts.
5. Only when source and protection prerequisites actually pass, verify both original
   tokens and run the existing ten protected scenarios and five controls through
   connected CP-06. Preserve adverse results, accounting, exclusive reconciliation,
   native observations and the separate legacy-admission evidence. No readiness
   declaration from VM boot or signature/guard denial alone.
6. Export/preserve evidence, perform the original checked resource reconciliation,
   shut down, and restore only the positively identified disposable guest or delete
   its approved private files. A VM rollback does not prove native closure or refund
   a consumed claim. Removing VirtualBox or its drivers is a separate approved host
   change, not an automatic cleanup action.

## Preservation and current decision

All **354** existing source/script file hashes match their prior preserved baseline.
All three frozen artifacts and the separately built 389632-byte disposable successor
were rehashed unchanged; see `source-preservation.json` and `artifact-preservation.json`.
The designated 207360-byte worker remains flat-file SHA-256
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`.
No source implementation, build, protected-matrix run, installation or account
creation occurred. This report is the only worktree addition in this task.

**Current outcome:** CPU architecture and RAM are adequate for the proposed small
guest. Storage for the proposed rollback/evidence budget is not yet designated;
VirtualBox is not installed; coexistence with the current protected host and the
exact evaluation's isolated setup route remain unverified. This is a concrete
approval plan, not a qualified running environment or CP-06 completion.
