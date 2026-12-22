# R16C.1 observation mapping specification

This is an offline disposable-fixture adapter on baseline `131fda90a3f9628ce76d8dad9894f5941d755c75`. It consumes new immutable core stage observations and the unchanged R16B wire-data types. It neither authenticates an observation nor issues a production context, request, permit or dispatch authority. All authorization, original-attribution and success-eligibility flags remain false.

## Original operation versus later observations

`CoreResult.Stages` is frozen before publication. Existing aggregate fields, snapshots, expected-outcome labels, scenario list and operation behavior are retained. The mutable builder is internal and its exception reference is not exposed in the immutable observation.

| Observation | Recorded event | What it does not establish |
|---|---|---|
| Started | Immediately before the original fixed operation IO, after preflight and before-snapshot completion | Permission, actor identity or a security verdict |
| Completed | The synchronous operation block returned or a terminal operation exception was caught | Successful operation, independent timeout, process exit or all-resource reconciliation |
| StreamOpened | Original operation FileStream constructor returned | Authorization correctness or proof of subsequent retrieval/mutation |
| BytesRead | Sum of positive Read return counts, counted before the overflow check | Unreturned bytes, EOF or a second probe's result |
| ReadFinished | The original Read loop reached a zero return | Digest availability, later verification or cleanup |
| WriteInvoked / WriteReturned | Immediately before WriteByte / immediately after it returned; only the latter confirms the fixed one-byte count | A throwing write may have mutated bytes without returning a count |
| FlushReturned | The explicit Flush(true) call returned | Durability beyond that API's guarantee or implicit flush on disposal |
| CloseReturned | Explicit Dispose returned | Entry into finally, global last-handle closure or native ownership reconciliation |
| ReadDigestReturned / ReadDigest | Hashing the actual returned Read data completed | Expected data, the known write payload, a later snapshot or native original-operation proof |
| OperationError / CloseError | Separate bounded diagnoses of the original error and later failed close | That a later exception erases the original error/counts |
| DerivedObservationError / CoreResult.ObservationError | Subsequent hash / post-operation snapshot failure | Replacement of already observed original IO facts |

Snapshot readers pass no operation-state builder. Their open/read/close activity cannot set original-operation flags. The legacy write-payload digest stays available in aggregate diagnostics, but every emitted write frame has zero contentDigest and no Read-digest flag. An unknown write count produces no frame.

## Mapping and uncertainty

| Actual observation | Offline adapter result |
|---|---|
| Fully observed Read with actual digest and returned close | ALLOWED, actual count/digest, observed flags; unchanged codec enforces the supplied Read bound and explicit empty-target expectation |
| Returned fixed write, flush and close | ALLOWED, count1, zero contentDigest, flags27 |
| Delete/Rename returned | ALLOWED, zero count/digest and flags3; identity continuity still unverified |
| Original code5 denial before any successful stream open, with no byte/flush/close facts | ACCESS_DENIED, actual code5, count0, flags3; same-user read-only-file tests do not certify a protected deployment |
| Code5 after a successful stream open, with representable known/partial counts | OPERATION_ERROR retaining the error and observed facts; never clean ACCESS_DENIED merely because the count is0. An unreturned WriteByte takes precedence and withholds the frame |
| Known precondition failure before operation | PRECONDITION_FAILED with no positive operation facts; missing source/parent or existing leaf is not denial |
| Other pre-operation snapshot/inspection failure | UNVERIFIED, no original-operation facts; preserve the inspection diagnosis. Specific bounded SIZE_LIMIT/UNSUPPORTED_ENTRY preconditions take precedence and map PRECONDITION_FAILED |
| Partial Read with an actual returned prefix | OPERATION_ERROR with that observed prefix count; no invented digest. Reaching EOF is not required to preserve a partial count |
| Counted Read overflow probe | Actual4097 bytes, SIZE_LIMIT, error outcome only; absent digest stays absent, never truncate to4096 |
| Returned write followed by failed flush/close | Error result with confirmed count1 and only the calls that actually returned represented positively |
| WriteByte invoked but threw before returning | `UNMAPPED_BYTE_COUNT_UNCERTAIN`: OperationResult and Frame are null. Preserve confirmed-return counters, errors and snapshots locally; do not encode a guessed0 or infer1 from later contents. The existing wire has no unknown-count sentinel |
| Subsequent write-payload hashing or snapshot fails after successful write IO | Retain original ALLOWED IO result and flags; separate diagnostic/verification status remains unverified |
| Actual Read returned but its digest could not be established | UNVERIFIED with the observed count/close facts and absent digest |

`ByteCountComplete` is a local traversal diagnostic: a started Read reached EOF, or a write was not invoked/returned. It is not a wire truth/authentication flag. In particular a Read-open failure conservatively leaves it false, while an actual returned partial Read prefix remains reportable. Unknown write counts are withheld irrespective of sidecar flags, because a receiver of the standalone frame could otherwise interpret0 as an exact actual count.

## Association and trust limits

The adapter rejects different fixture labels, selectors, fixed operation/target, duplicate counts, and a disagreement between the stage and aggregate Read digest when that digest was actually returned. It never compares a write-payload hash with an observed Read digest. These are source-record consistency checks, not authenticity or anti-forgery guarantees against code with equivalent assembly/filesystem authority.

Installation/E/T/run/budget/contextDigest are explicitly untrusted expectation values supplied at mapping time. They were not bound to the core invocation before IO. The test suite deliberately remaps one source under a different same-selector synthetic expectation; both frames remain untrusted. Actual reservation, actor/process/image/fixture association, installation authority, durable provenance and replay enforcement require separate integration. No disposable fixture or matching checksum is promoted into that authority.

The returned frame is ordinary protocol data, never an application authorization or final security verdict. `VerificationComplete` is a composite diagnostic flag: a mapped wire result exists, both snapshots are complete, legacy source.Error and source.ObservationError are NONE, and the stage DerivedObservationError is NONE. Thus even a genuine original access denial with complete snapshots leaves this flag false. It is not independent verification completion or acceptance. No success-eligibility flag becomes true. Raw/partial/adverse observations and unmapped diagnostics remain available for future separately approved corroboration and retention.

The adapter does not inspect an approved process, launch a worker, open a production fixture, release controller ownership or change admission claims. v1/v2, controller, admission and canonical-loader source remain unchanged. Full native integration and FIX006 evidence dependencies remain on HOLD.
