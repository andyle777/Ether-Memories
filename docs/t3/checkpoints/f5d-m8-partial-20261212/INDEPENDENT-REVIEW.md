# Independent review: M8 untrusted partial source, 2026-12-12

Disposition: PASS WITH EXPLICIT SCOPE LIMITATION for publication of the twelve reviewed files as an **untrusted, unintegrated partial implementation only**. This is not approval of the protected bootstrap, production authority lease, authenticated production evidence, F01/F02 or M8 completion. No independently reviewed code here can issue a dispatch capability. Production provisioning and all existing gates remain held.

## Prior findings and fixes

The prior field-by-field review found control characters U+007F/U+0085 accepted in contract fields specified without controls, and an undocumented UInt32 limit on host version component syntax. Both were independently reproduced before repair. Current S() uses Char.IsControl and Version() checks canonical decimal digits without an invented numeric ceiling. Existing tests now cover both controls, canonical 4294967296.0, plus signs, negative signs and leading zeros. The previously recorded fixture/admission path equality check is present. This review did not establish held-object alias equivalence, which cannot be inferred from paths.

## Independent verification in this review

Four separate fresh PowerShell processes ran the source tests: profile envelope eight rejects and immutable ownership; profile schema fictional/large version, eighteen negative cases and immutable ownership; frame six invalid cases; CNG RSA-PSS verified disposable signed preimages and rejected altered payload/signature, PKCS1, invalid exponent, and salt lengths 20 and 48 while accepting 32. All four commands returned zero. The published fictional profile and all-zero signature are not authority. These checks do not establish genuine producer, public authority, deployment protection, native operation or full M8 verification.

## Remaining findings and limitations

IMPORTANT, OUTSTANDING SCOPE: the requested protected bootstrap and production lease are not implemented. M1AuthorityLease.Load requires a registered M1OfflineScope and constructs OfflineValidatedAuthorityData; its ProductionAuthorityVerified and ProtectionVerified are fixed false (M1Authority.cs lines 79?96). M1AuthorityLoader exposes AUTHORITY_NOT_PROVISIONED and only an offline scope loader (lines 103?105). M1Native can open/revalidate held objects and deny reparse/single-link/path mismatches, but it does not by itself establish fixed bootstrap deployment provenance, selected-chain effective Windows access checks, protected DACL/owner, authorized profile/authority/source associations, approved actual host/runtime/worker/provisioner, substitution readback through each dispatch boundary, or original manager/claim/deadline binding. The actual production positive lease path is absent; do not claim it exists or introduce a permissive stand-in. Existing sources honestly keep production unavailable. The user's requested task remains partial.

IMPORTANT, OUTSTANDING SCOPE: EvidenceSignature.VerifyUntrusted returns an ephemeral-key signature result, not approved authority or full production artifact acceptance. It accepts caller-provided public parameters intentionally for diagnostics; it does not parse the signed production payload, obtain an independently protected public authority/profile, assess key lifecycle/scope, verify original producer/corroboration, implement F03/F04 retention or grant an acceptance verdict. This boundary is internally documented and no original manager/loader invokes it. Those checks remain required before any use as production authentication.

IMPORTANT, OUTSTANDING VERIFICATION: the profile test suite does not cover every closed field, legal bound, or nested relationship. The test labeled verificationAuthorities empty also makes the JSON syntactically invalid, so it does not independently test an otherwise valid empty array. No protected loader tests for absent, substituted, unprotected or mutated actual deployment objects exist. Additional valid-form negative vectors, independent-path/object alias tests, effective-access and restart tests are required for completed bootstrap. Working-directory source names and exact hashes below identify the review inputs; a later mutation requires re-review of that mutation.

RESOURCE LIMITATION: the frame and signature diagnostics use several bounded immutable copies but do not charge allocations to the 16MiB shared M3 accounting owner, and do not measure concurrency/retention. They are not an implemented production verifier and must not be wired into one as if resource limits are complete.

No production-facing caller, authority provisioning, privileged process launch, production claim write, runtime repin, merge or release was observed in the reviewed source or focused tests. Existing production denial guards and M1/M7 code remain unchanged. No private production key is produced. The ephemeral PSS tests sign with a disposable CNG key for tests only.

## Exact reviewed file identities

- PhaseA.M8.ProfileEnvelope.cs SHA256 7B3B34FF56737E69FC42EA08ED1E19227BF8E67B2332E28EDD87784E5177D097
- PhaseA.M8.ProfileEnvelope.Tests.cs SHA256 449C91F5C97EC533B06367F75C7EB71D4FCCBC5FFC8D7AEB8FE3C6A506944C0D
- PhaseA.M8.ProfileEnvelope.Tests.ps1 SHA256 3A7938697185BEE81D3A8EB692FEC5885D7A5328B7D9D1680BB80E9B458FB39D
- PhaseA.M8.ProfileSchema.cs SHA256 52DE7128AE91B85120D9C74C867F8464517FEA30AFE62069A945DF1B5B14F942
- PhaseA.M8.ProfileSchema.Tests.cs SHA256 4C920938BBB47240F687E68A3866AB08938BE4FC40558568282AFB804978E249
- PhaseA.M8.ProfileSchema.Tests.ps1 SHA256 AF68264E5C1E3BA10FFE399DE9F6D8BA8C89233A3C4268ADAF9CAA858485D907
- PhaseA.M8.EvidenceFrame.cs SHA256 F1DC85F9B09E2BEEC812550A95CD879A034A14298DFF71D8A363981AFE0C342A
- PhaseA.M8.EvidenceFrame.Tests.cs SHA256 B7693CA46A919B0A17AAAAE287FADB0BF3CA53A10A3F0C271B802B1EE0A03E59
- PhaseA.M8.EvidenceFrame.Tests.ps1 SHA256 B5C338B8AFC7878607EE6E6766CDE63FAD6FAF21B93EF902712384B46A43A39A
- PhaseA.M8.EvidenceSignature.cs SHA256 6373D7530443BE0959D5A1F366F0759242DA58EDEB9412706EF327DC396F9C0D
- PhaseA.M8.EvidenceSignature.Tests.cs SHA256 AE00BF67370F56D7CDA50645773E89305387A9E2E74C4810D43C72F854682945
- PhaseA.M8.EvidenceSignature.Tests.ps1 SHA256 32AFA8539983EF40CB8CE7872F76E576B9A70C0A149E212F3F91A6060202C707

## Post-fix independent final partial recheck

The sole changed reviewed source since the original report is PhaseA.M8.ProfileSchema.Tests.cs. Its verificationAuthorities test now removes the contents between the original array brackets while preserving all surrounding JSON. Independently reconstructed that input, decoded it successfully with the actual generic canonical reader, and observed the schema parser reject it specifically with PROFILE_VERIFIERS. A fresh full profile test script passed. The prior finding that the empty-array test was syntactically invalid is CLOSED. All other eleven identities match the original review exactly. This confirms the previously stated scoped disposition for the exact twelve final files below; all bootstrap, production trust, resource and integrated coverage limitations remain open.

- PhaseA.M8.ProfileEnvelope.cs SHA256 7B3B34FF56737E69FC42EA08ED1E19227BF8E67B2332E28EDD87784E5177D097
- PhaseA.M8.ProfileEnvelope.Tests.cs SHA256 449C91F5C97EC533B06367F75C7EB71D4FCCBC5FFC8D7AEB8FE3C6A506944C0D
- PhaseA.M8.ProfileEnvelope.Tests.ps1 SHA256 3A7938697185BEE81D3A8EB692FEC5885D7A5328B7D9D1680BB80E9B458FB39D
- PhaseA.M8.ProfileSchema.cs SHA256 52DE7128AE91B85120D9C74C867F8464517FEA30AFE62069A945DF1B5B14F942
- PhaseA.M8.ProfileSchema.Tests.cs SHA256 26372EB3B7B99A8383206968E8054E79F3EA882AA130D6E500F40502DFD86AFD
- PhaseA.M8.ProfileSchema.Tests.ps1 SHA256 AF68264E5C1E3BA10FFE399DE9F6D8BA8C89233A3C4268ADAF9CAA858485D907
- PhaseA.M8.EvidenceFrame.cs SHA256 F1DC85F9B09E2BEEC812550A95CD879A034A14298DFF71D8A363981AFE0C342A
- PhaseA.M8.EvidenceFrame.Tests.cs SHA256 B7693CA46A919B0A17AAAAE287FADB0BF3CA53A10A3F0C271B802B1EE0A03E59
- PhaseA.M8.EvidenceFrame.Tests.ps1 SHA256 B5C338B8AFC7878607EE6E6766CDE63FAD6FAF21B93EF902712384B46A43A39A
- PhaseA.M8.EvidenceSignature.cs SHA256 6373D7530443BE0959D5A1F366F0759242DA58EDEB9412706EF327DC396F9C0D
- PhaseA.M8.EvidenceSignature.Tests.cs SHA256 AE00BF67370F56D7CDA50645773E89305387A9E2E74C4810D43C72F854682945
- PhaseA.M8.EvidenceSignature.Tests.ps1 SHA256 32AFA8539983EF40CB8CE7872F76E576B9A70C0A149E212F3F91A6060202C707
