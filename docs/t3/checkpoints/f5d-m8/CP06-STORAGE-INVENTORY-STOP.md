> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 storage inventory: environment dependency and stop

2026-12-18. Status: **insufficient available workspace; STOP**.
Production DENIED. Activation HOLD. M8 PARTIAL. No CP-07.

One read-only inventory of attached disks, partitions, volumes and existing
filesystem drives was performed. No user directories were scanned, files deleted,
partitions mounted/resized, disks formatted, software installed or protections
changed. There was no repeated virtualization discovery or source redevelopment.

## Existing budget and observed capacity

The prior VirtualBox plan remains unchanged, SHA-256
`7990cd2e30722525505f0dc5b7a520aa3ac76ba1731ad8af127ff399f96b8e9a`:
**160 GiB free VM workspace plus up to 80 GiB independent backup capacity on
separate storage**. This assessment applies those numbers without reducing the
snapshot allowance, backup requirement or working margin. It does not approve a
new storage budget.

Inventory timestamp: `2026-12-18T07:16:59.8777247Z`.

| Volume | Physical association | Filesystem | Total GiB | Free bytes / GiB | Budget comparison |
|---|---|---|---:|---|---|
| C: `OS` | Disk 0, partition 3, Samsung 512GB NVMe SSD; disk unique ID `eui.0025387841012510` | NTFS | 456.502 | 62,120,730,624 / 57.854 | Neither 160 GiB workspace nor 80 GiB backup capacity |
| D: `Omega Drive` | Disk 1, partition 1; SDXC, SD bus, removable media; physically distinct from Disk 0 | exFAT | 233.015 | 88,541,233,152 / 82.460 | Meets 80 GiB backup capacity only; fails 160 GiB workspace |

D: volume identity from its partition:
`\\?\Volume{3bb6f593-a50e-11f1-84df-806e6f6e6963}\`.
Disk 1 reports online/healthy and not read-only. Its serial field is not a useful
stable identifier, so the partition/volume/device associations are retained in
the raw evidence; drive letter alone must not authorize future writes.

Get-Volume did not list D: in this observation. Its existing drive, exFAT capacity
and removable classification were obtained from Win32_LogicalDisk, and the Disk 1
partition independently maps to D:. This API enumeration difference is retained,
not hidden or resolved by mounting/formatting the device.

The unlettered system/recovery/support volumes are not available VM storage and
were not repurposed. No other attached disk, lettered data volume or existing
network filesystem drive was reported. This is an attached/accessible inventory,
not proof that no disconnected or remote storage exists elsewhere.

C: plus D: have about 140.314 GiB free in aggregate, less than the 160 GiB workspace
budget alone. Combining their free space would neither satisfy that workspace
budget nor leave the separate 80 GiB backup allocation. No pooling, file movement,
budget reduction or reliance on dynamic-disk overcommit was proposed as a fix.

D: has about 2.460 GiB capacity above the 80 GiB backup budget. That is a capacity
candidate, not a provisioned or integrity-tested backup. Existing contents remain
untouched. No write benchmark, full-capacity test, image copy, custody approval or
backup readback was performed; filesystem type alone does not establish backup
integrity or eligibility.

## Exact remaining environment dependency

Provide an owner-designated workspace target with at least **160 GiB currently
free**, physically separate from whichever storage holds the independent backup.
D: could be considered for the existing **80 GiB** backup allocation after owner
approval and subsequent identity, custody and actual copy/readback verification.
Alternatively, identify another storage pair meeting both unchanged allocations.
No purchase, deletion, formatting or storage preparation is authorized by this
report. A revised budget would need measured justification, documented rollback
and explicit owner approval as instructed.

**No adequate workspace/backup pair is currently available in the inventory.**
Accordingly there is no provisioning action to approve against the present pair;
execution stops at this environment dependency. Installation, guest creation,
fixture provisioning, remaining trusted-context implementation and protected
scenario execution were not attempted.

## Commands, evidence and preservation

Evidence root:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-storage-inventory-76eca79c8ffd4fb88839c0be9d02f6ae`.

Command:
`powershell.exe -NoProfile -NonInteractive -File <evidence>\Storage-ReadOnly.ps1`.
Process exit **0**; all seven query groups individually report success. The
authorized read-only queries ran outside the tool sandbox to avoid its previously
observed CIM restrictions; no UAC elevation or host configuration change occurred.
The script, full `storage-readonly.json`, derived `capacity-comparison.json`, exit
record and artifact/source preservation results are retained with SHA-256s.

All **354 existing source/script files** match their preserved hashes. All three
frozen artifacts and the separate 389632-byte disposable successor were rehashed
unchanged. The designated 207360-byte worker remains flat-file SHA-256
`7987d2ed64d71732a9341400605c37ec6081a87adf8bf52e6ad2523481dfbcce`.
This report is the only worktree addition in this task. No existing approved plan,
source, artifact or historical evidence was overwritten.
