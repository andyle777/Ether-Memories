# Independent review of the R16B offline codec

The reviewed source has zero open critical, important or minor findings within the approved offline scope. A fresh Windows PowerShell process ran 34 test groups and 2,304 assertions with zero failures and exit code 0.

## Review identities

Reviewed on 2026-11-30 against development branch `dev/v0.8.0-t3-r16b-protocol-review`, starting commit `779138d4fb2a61103a78bd0592c2e71301410388`, parent `8143b121ac9a68e770313d62d022493e56322952`. The implementation was uncommitted at review time. The hashes identify the exact files inspected and tested.

| File | SHA-256 |
| --- | --- |
| `docs/t3/checkpoints/f5d-r16a/PRODUCTION-PROTOCOL-v2-PROPOSAL.json` | `79965CAA93777A8A0D4487B28F40F380DE75B90EF35B3B5DCB487B940EB4B2E6` |
| `docs/t3/checkpoints/f5d-r16a/PRODUCTION-PROTOCOL-COMPATIBILITY.md` | `2BF3316A7E128D5D606529105ADF16BBDA643A0D00A041F6F04EC3275026C414` |
| `scripts/t3-phase-a/PhaseA.OperationProtocolV2.cs` | `27300FC883351CE09B46AB40A3E13AB4BC7CC5EE3609E729DA65674182704619` |
| `scripts/t3-phase-a/PhaseA.OperationProtocolV2.Tests.cs` | `B2B83918AF465409FA1BF98573480B91E936B0212B12DA1031F1B239811D24FF` |
| `scripts/t3-phase-a/PhaseA.OperationProtocolV2.Tests.ps1` | `265D903FE42B37F1AE5ADC6BE3395EECE04C2D09771151F842D96C7FD1770669` |

## Findings and dispositions

1. **Important, repaired.** The initial adverse Read paths accepted a positive byte count with the SHA-256 of the empty byte sequence. The companion at lines 81 and 84 binds a present digest to all counted bytes on every outcome. The regression at test line 157 exercises this with the adverse outcomes. The reviewer inspected the retained failing result and confirmed the fix at source line 140 runs before outcome dispatch. The separate empty-target approval check still applies to a successful zero-byte Read.
2. **Important, repaired.** The initial positive overflow test paired 4,097 counted bytes with the hash of the single byte `0x41`. The test at lines 146–154 now constructs an explicit 4,097-byte sample, hashes it, checks a pinned digest and checks the decoded bytes and flags for both present and absent digests. Both OPERATION_ERROR and UNVERIFIED preserve the overflow count with SIZE_LIMIT.
3. **Minor, repaired.** The counts of outcome, reason and flag names originally allowed renamed or exchanged ordinals to pass round trips. Test lines 60–72 pin each assignment from the approved table and check nonzero unsigned little-endian fields on the wire.
4. **Minor, repaired.** Whole-array decoding originally cloned the bounded array before validating its declared size. Source lines 107–112 now check the declared size before the clone and verify all header fields again on that private copy. This satisfies the ordering in companion line 7.
5. **Bounded allocation, repair confirmed.** The implementer identified and repaired the internal buffer constructor's unrestricted size/kind pair. A retained failing run accepted an invalid pair. Source lines 186–188 now validate the two exact pairs before allocation. Final tests starting at line 171 exercise four invalid combinations.

## Coverage and trust boundary

- Checked field offsets, unsigned widths, reserved values, 15 selector-to-operation mappings, five outcomes, fourteen reasons and five observation flags against the approved pair. Request and result objects clone mutable digest data on ingress and egress. Result validation retains supplied counts, error codes and admissible partial flush/close facts. It never derives an outcome from the selector name.
- Fixed-capacity decoders reject truncation, overflow, trailing data and duplicate frames. Filling a frame requires an explicit subsequent EOF notification to yield a decoded value. Expiry, successful completion and failed completion terminate the decoder. Tests exercise every truncation point and two-part split on both message types.
- Checked the SHA-256 domain, LF byte, field order, 261-byte suffix and nonzero binding values. Results echo the four identifiers, selector and opaque digest. The result has no wire budget field. Its decoded correlation object carries the expectation's budget. Identical bytes replayed into a fresh decoder using the identical expectation would be indistinguishable from the first copy. Freshness across sessions, authenticated associations and consumed claims remain the responsibility of a future trusted owner.
- The canonical loader uses an explicit source list at `PhaseA.CanonicalLoader.ps1` line 11. The release guard requires the original request type and returns `AUTHORITY_NOT_PROVISIONED` on the production-configured path at `PhaseA.ReleaseSupervision.ps1` lines 30–39. The codec has no issuer, factory, native launch, actor/token acquisition, Job ownership, fixture binding or FIX_006 evidence adapter. The separate test assembly compiles the unchanged v1 transport for both cross-version rejection directions.
- `PhaseA.FixedOperationCore.cs` lines 24–39 and 123–171 show the remaining observation gap. The core counts reads before testing for overflow. It publishes no distinct returned flush/close facts, and its write branch hashes the fixed payload. A future adapter needs separately reviewed stage observations and actual Read content before claiming those protocol facts. The reviewed codec adds no adapter.

## Verification evidence

Independent command from the development worktree:

```powershell
powershell.exe -NoProfile -NonInteractive -File .\scripts\t3-phase-a\PhaseA.OperationProtocolV2.Tests.ps1
```

Observed final summary: `V2 SUMMARY 34 passed / 0 failed; 2304 assertions; UNTRUSTED_WIRE_DATA_ONLY`. An independent scoped Git diff against the starting commit also found the v1 transport, independent controller, fixed core, canonical loader, production guard, aggregate supervisor and fixed transport unchanged.

I inspected the separate compatibility and core transcripts. They record the unchanged v1 transport regression body, the in-memory CONTROLLED_WAIT marker and production denial checks, and 30 passing core cases. The independent execution above covers the offline wire suite. Native execution, temporal eligibility, trusted issuance, live authorization and original-operation attribution remain outside this review.
