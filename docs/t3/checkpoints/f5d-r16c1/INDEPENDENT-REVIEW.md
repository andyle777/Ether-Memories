# Independent review of R16C.1

**The reviewed source and tests satisfy the bounded offline observation scope.** All three review findings are resolved. I ran the final observation suite and the copied-source fault suite independently on Windows. The normal suite passed 24 groups with 171 assertions. All 12 controlled faults passed with 69 assertions. The fault harness found the same working-core bytes before and after its run.

I reviewed the working files against commit `131fda90a3f9628ce76d8dad9894f5941d755c75` on `dev/v0.8.0-t3-r16c-integration`. The R16A JSON and published companion matched both SHA-256 values in the R16B owner approval. The R16B codec matched the baseline. My execution scope covered the two observation suites. The checkpoint regression report covers project, v1, v2 and guard runs by the implementer.

## Findings and dispositions

1. **R1. An unknown write count initially became a wire zero. Resolved.** R16A JSON lines 156–159 and companion lines 42 and 79–84 require actual byte counts and allow observed partial counts. The original adapter encoded zero on `UNVERIFIED` when `WriteByte` changed the disposable file then threw before returning. The receiver could read that zero without seeing the local uncertainty flag. The retained regression failed on that behavior. Final adapter lines 16–22 and 58–61 return `UNMAPPED_BYTE_COUNT_UNCERTAIN` with a null wire result and frame. The stages retain the original error, the confirmed-return count, and the later close result. The snapshot remains available to the caller. The independent write-return case confirmed an actual changed byte and an absent frame.
2. **R2. The clean denial branch lacked a positive test. Resolved.** R16A companion line 79 requires an original code-5 outcome with zero bytes and no successful stream open. The normal suite now uses the disposable file's Windows read-only attribute. The original write-open and Delete calls returned code 5, and the core recorded started and terminal with zero bytes and no stream. A Read succeeded on the same file. The test restored the original attribute and checked cleanup. In a separate copied-source case, a controlled code-5 exception occurred after the Read stream opened. The adapter emitted `OPERATION_ERROR` and retained the successful close. The controlled case tests classification. The attribute case supplies same-user filesystem evidence.
3. **R3. Two equal-length Reads could contribute contradictory digests to one mapped result. Resolved.** R16A JSON lines 161–165 and companion lines 76 and 81 bind a present digest to the bytes actually read. The core records the same digest in the aggregate and stage record at line 230. An in-assembly test performed two Reads on one fixture and selector with different contents of equal length. Substituting the second immutable stage record into the first aggregate passed the initial association check. The retained regression failed on this substitution. Final adapter line 52 rejects the mismatch whenever the Read digest is present. The regression passed, and the write cases still carry a zero wire digest.

## Observation boundaries

The core records start only after preflight and the before snapshot. The operation block records a terminal return or caught exception. Stream-open, returned Read counts, EOF, returned write, flush, explicit disposal and successful Read hashing are visible at their respective call sites. Entering cleanup supplies no positive fact. The snapshot helper calls the bounded reader without an operation stage record. The 15 selectors, five fixed operations, public factory, fixture inventory, payload, cleanup and legacy catch behavior are preserved.

The independent partial Read returned five bytes before failure. The growth case retained the 4,097th byte with `SIZE_LIMIT`. Both frames preserved their counts with absent digests. The combined failure retained the original Read error and a separate close error. A failed flush preserved a confirmed write. A failed close preserved an earlier flush. A subsequent write-payload hash or snapshot failure preserved the original write result and the verification diagnostic. A failed Read hash left its digest absent and the wire result unverified. For a started Read, the local `ByteCountComplete` flag describes reaching EOF. An observed returned prefix can still be serialized on an error.

The internal adapter checks the source fixture, before/after fixture labels, selector, fixed operation and target, counts and the present Read digest. A test mapped one source under two synthetic expectations with the same selector. The metadata supplied with an expectation can label a frame after the fact. The evidence class and authorization, attribution and eligibility flags retain their offline values in both mappings. Production reservation, replay enforcement and actor/fixture association remain separate dependencies. The canonical loader's explicit source list has no entry for this adapter or its tests.

## Reviewed working-file identities

| Path under `scripts/t3-phase-a` | SHA-256 |
|---|---|
| `PhaseA.FixedOperationCore.cs` | `7D6B6BEE44ABDBD0982DCFD841C9A70311E52982EF113C178BA5405015AE2D67` |
| `PhaseA.CoreObservationAdapter.cs` | `3E8C60C5DA4C27C6C15072EEF7314526B45CCB8741F9C89B3D102A21F6B25DA8` |
| `PhaseA.CoreObservation.Tests.cs` | `90795BB17939FA74C61D78860C798EAF620B859E85D02CD25E31FC6C8CAC26AA` |
| `PhaseA.CoreObservation.Tests.ps1` | `D7E47CAC289D48DFCF18B25318E163E91F6B47EE6641E92864ABEC68CFFECB44` |
| `PhaseA.CoreObservation.Faults.Tests.ps1` | `87FBC78B8C0468712219C1F8538B99F8A7291482A9EEC5FDF7114345FE21ECD6` |
