> Sanitized publication copy. Historical hashes and verification identify preserved local originals; see [publication lineage](T3-GITHUB-PUBLICATION-LINEAGE.json). Authorization and observed outcomes are unchanged.

# CP-06 actor-primary candidate: focused custody preflight

2026-12-19 Australia/Sydney. **Preflight fails the required provisioner custody
condition in the existing implementation. Native candidate launch was not
attempted.** This is not a finding that Windows cannot create a restricted-own-
primary child, and it is not a new SeIncreaseQuotaPrivilege failure.

Production DENIED. Activation HOLD. CP-06/M8 PARTIAL. Existing AL/CP checkpoints,
factory, authority guards and executable artifacts remain preserved.

## Candidate and controlling distinction

The requested host would have the disposable actor B as its actual process-primary
identity. Its intended token R(B) would derive from that primary token using an
explicitly approved restriction. A different provisioner P would remain bound to
the original fixture/preparation for protected observation and cleanup. P's
credentials and authority-bearing handles must not become available to B or the
worker. That last condition applies to the actor-owned host as well as child
inheritance; private C# fields are not an OS custody boundary between principals.

This candidate would address the earlier caller/launch relationship mismatch in
principle: the caller would be B instead of P, and R(B) would still have a user SID
distinct from P. Microsoft's documented restricted-own-primary exception is
therefore relevant, unlike restricting a broker token while P remains the process
caller. It does not itself verify protection, provisioning or quota behavior.
[CreateProcessAsUserW contract](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw),
[CreateRestrictedToken contract](https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-createrestrictedtoken).

The original protected-profile contract section 3 requires actual original caller
and acquisition token checks, effective protection and selected-parent checks;
section 4 retains original fixture/claim/setup/acquisition associations. Its
logical same-principal trust allowance does not override the latest explicit
instruction excluding provisioner credentials and authority handles from the
actor. The local approval packet's former P-hosted custody arrangement is also
not authority to place P's fixture capabilities into a B-owned host.

## Exact existing source gate

`PhaseA.M8.EndToEnd.Manager.cs`, `M8OriginalFixture.BindProvisioner` (line 388)
requires original manager/preparation/request/core references and captures the
binding caller's effective token inside this same process:

1. OpenThreadToken, falling back to OpenProcessToken only on ERROR_NO_TOKEN,
   registers `provisionerTokens[0]` with rights `0x000a` (QUERY | DUPLICATE).
2. It requires that token's actual user SID to equal `Metadata.ProvisionerSid`.
3. DuplicateTokenEx registers `provisionerTokens[1]` with `0x000c`
   (QUERY | IMPERSONATE), verifies original statistics and non-inheritance, and
   retains both under the original fixture reservation.
4. `RunProvisioner` (line 426) assigns that retained P token on a joined thread
   for the three fixed observation/deletion stages. Checked reconciliation owns
   these same resources; `Ready` requires their current original association.

Consequences for an actual B-primary host, without transferring P credentials or
handles:

| Existing path | Result |
|---|---|
| Bind as B with the correct configured P SID | Captures B; fails `PROVISIONER_IDENTITY_MISMATCH`. A provisioner SID in a parsed profile is not live P custody. |
| Leave P unbound and run the protected fixture | `Ready`/Borrow and the manager execution path reject the missing original provisioner association. |
| Bind on a P-impersonated thread inside B's process | Requires P context to enter B's process and retains P's DUPLICATE/IMPERSONATE handles there. That violates the requested custody condition. Non-inheritance excludes the child but does not remove those handles from the actor-owned host. |
| Rename provisioner P to B | Fails `RequireSeparateProvisioner` (line 416) and changes the actual approved identity association. Not permitted. |

The retained P context need not be administratively elevated to be authority-
bearing: its explicit control over the protected disposable fixture is precisely
the authority used for observation and deletion. No P token or credential was
transferred to an actor to test a prohibited configuration.

The exact missing invariant is **a live, original P observation/cleanup binding
whose credentials and authority-bearing handles stay outside the B-owned host**.
The existing binding is an in-process original-reference and token lifetime; it
does not provide that placement. A serialized SID, observation receipt, later
independent probe or missing binding cannot replace it. No new provisioner
transport, owner, service or authority mechanism was introduced to evade this
gate. No actor account was recreated and no provisioning occurred.

## Revisited AL-03 evidence

Preserved evidence root:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-al08-before-8eff49aaa85645728c3fff0d9dab12a2`.

Original command recorded in `evidence\native\commands.txt`:

```powershell
powershell.exe -NoProfile -NonInteractive -File scripts\t3-phase-a\PhaseA.M8.ManagerPreparation.Tests.ps1 -SuspendedProcessOnly
```

`evidence\native\exit-codes.txt` records exit **0**;
`evidence\retests\final-mode-exit-codes.txt` also records exit **0**. Both native
logs report original suspended-process/thread ownership, active-wait deferral,
bounded reconciliation and explicit launch-failure coverage passed.

The preserved source chain is:

```text
SuspendedProcessOwnership
  -> PrepareLaunchTokenFixture -> PrepareM8Offline
  -> CaptureCaller (effective thread token, else process primary)
  -> RetainOfflineLaunchToken -> DuplicateLaunchPrimary (DuplicateTokenEx)
  -> AcquireOfflineSuspendedProcess -> original CreateProcessAsUserW
```

The archived fixture has no alternate-account authentication/impersonation step
and no CreateRestrictedToken call. Its intended token is a distinct primary token
derived from the captured ambient caller in that same host; verification requires
the original AuthenticationId and distinct TokenIds. This differs from the later
P-host calling with a LogonUser-derived B token.

**Historical limit:** these AL-03 logs contain PASS/exit evidence, not the actual
caller SID, caller privilege inventory, TokenIds or OpenThreadToken result.
Therefore they do not prove the exact historical process-primary relationship or
which native assignability/privilege rule permitted that call. They also do not
establish that a restricted-token exception was exercised: no restriction was
performed. No historical identity or privilege evidence was fabricated, and the
successful checkpoint was not relabeled as failed.

## Focused behavioral verification and classification

Current investigation evidence:
`<LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-actor-primary-preflight-0bad228838ca4da88973a0c90a14f8e4`.

From the authoritative worktree, the existing command was:

```powershell
powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.M8.EndToEnd.Tests.ps1 -EvidenceDirectory <LOCAL_PROFILE>\AppData\Local\Temp\ether-m8-cp06-actor-primary-preflight-0bad228838ca4da88973a0c90a14f8e4 -FixtureGateCase 'provisioner-unbound,provisioner-wrong-identity,provisioner-actor-rejection'
```

- Sandbox invocation: exit **1**, `FIXTURE_SETUP_UNVERIFIED` during setup. This
  was not an actor-primary launch and is not evidence of error 1314. Its log is
  preserved separately.
- Non-elevated original host invocation outside the tool sandbox: exit **0**.
  All three cases passed. No UAC, worker creation/resume or protected execution.
- Unbound fixture operation was rejected before protected use and its accounting
  reconciled to zero. Wrong actual binding identity returned
  `PROVISIONER_IDENTITY_MISMATCH`, retained its original charge until checked
  cleanup, rejected binding replay and then reconciled to zero.
- Actual same-user provisioner acquisition for the actor-token rejection case
  retained and checked closed its real token/context resources; it rejected their
  use as actor tokens with zero fixed-adapter acquisitions. Observed logical
  accounting was `9713127 -> 0`. This is ordinary disposable same-user regression
  evidence with an injected expected-identity mismatch, not qualification of a
  separate protected actor or the proposed native launch.

The runner compiled the existing test sources via Add-Type. It returned at the
fixture-test branch before disposable worker compilation. The frozen worker was
not rebuilt. Historical source/log identities, current source preservation,
artifact hashes, commands, errors and actual exits accompany this record.

## Stop and precise remaining requirement

Before source implementation or the requested single native qualification, the
arrangement must meet the original live provisioner association **and** the
explicit no-P-capabilities-in-actor condition. The current source cannot meet both
at once. Proceeding with an unbound fixture would test only a disconnected launch;
proceeding with P's token in B's host would violate the requested custody boundary.
Neither was done. No restriction policy was silently added to AL-02 and no token
was substituted after original preparation.

Native candidate qualifications attempted: **0**. Error-1314 conclusions added:
**none**. Whether SeIncreaseQuotaPrivilege would still block R(B) under B's actual
primary identity remains **untested**, not diagnosed as a new failure. The earlier
non-elevated P-token privilege absence remains preserved historical evidence.

The required prerequisite is an approved existing custody path satisfying that
original live binding without exposing P credentials/authority handles to B.
None has been established within the frozen implementation and no-redesign scope.
This record identifies the conflict rather than proposing a new architecture or
launch API. All ten protected acceptance scenarios therefore remain unmet; no
production authority, activation or additional checkpoint is implied.
