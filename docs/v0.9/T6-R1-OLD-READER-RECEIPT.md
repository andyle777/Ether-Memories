# T6-R1 F01 — Old-Reader Control Evidence Receipt (sanitized)

Finding F01 repair of `scripts/t6-v080-old-reader-control.mjs` (+ child).
Executed on the verification host (win32, Node v24.19.0) against the isolated
scripts-disabled install of the exact released `ether-memories@0.8.0` npm
artifact and the freshly built candidate `dist` (pinned SHA-256
`07e2bfbc1d2d872548e3f5b889eb6641c1ce561d1cffeb802f419219bb628908`).
All outputs below are verbatim sanitized program output: no absolute local
paths, no account identifiers, no credentials. Raw outputs retained externally
in the operator temp directory with these SHA-256 digests recorded at
assembly time.

## 1. Oracle self-test — exit code 0 (PASS)

Proves the PASS predicate is derived from actual comparisons and cannot be
fooled: 13 discriminating mutations (wrong reader schema/version, substituted
artifact, unverified candidate build, unbound archive, open failure, failed
close, state/tip mismatch, changed bytes, missing rejection, incorrect error
code) are all refused, plus a REAL tampered-install binding check on a
disposable copy and an untampered control copy.

```json
{
  "selfTest": "PASS",
  "results": {
    "genuine passing observation": "PASS (expected)",
    "wrong reader schema": "refused (reader schema ether.memory_store.v0.4 != trusted ether.memory_store.v0.3)",
    "wrong reader version": "refused (reader version 0.7.0 != trusted 0.8.0)",
    "substituted released artifact": "refused (released install failed cryptographic binding to the authentic released package)",
    "unverified candidate build": "refused (candidate build failed cryptographic binding to the pinned build SHA-256)",
    "unbound archive": "refused (released archive failed cryptographic binding to trusted registry/receipt hashes)",
    "v0.3 open failure": "refused (released reader failed to open its own v0.3 control)",
    "failed close": "refused (v0.3 control close did not succeed (observed LOCK_HELD))",
    "v0.3 state mismatch": "refused (v0.3 control state does not match the sealed expectation)",
    "v0.3 tip mismatch": "refused (v0.3 control tip does not match the sealed expectation)",
    "v0.3 changed bytes": "refused (v0.3 authoritative bytes changed during the control open/close)",
    "v0.4 opened (no rejection)": "refused (released reader did NOT reject the candidate v0.4 store)",
    "incorrect error code": "refused (v0.4 rejection code INVALID_INPUT != exact UNSUPPORTED_PERSISTENCE_FORMAT)",
    "v0.4 changed bytes": "refused (v0.4 authoritative bytes changed during the rejected open)",
    "REAL tampered install copy": "refused (binding mismatch detected)",
    "untampered disposable copy (control)": "bound (expected)"
  }
}
```

## 2. Actual isolated old-reader control — exit code 0 (PASS)

All seven F01 predicates derived from actual comparisons: genuine released
v0.8.0 package and v0.3 schema identity; successful v0.3 control open AND
close; matching expected state and tip; unchanged v0.3 authoritative bytes;
EXACT v0.4 rejection code `UNSUPPORTED_PERSISTENCE_FORMAT`; unchanged v0.4
authoritative bytes after the rejected open; cryptographic binding to the
authentic released package (all sealed dist identities re-hashed), the pinned
candidate build, and the released archive (SHA-256/SHA-1/SHA-512 vs trusted
receipt/registry values).

```json
{
  "control": "CE-C05 actual released v0.8.0 reader, separate spawned process, isolated scripts-disabled install",
  "guarantee": "recoverable",
  "bindings": {
    "releasedInstall": {
      "bound": true,
      "comparisons": {
        "packageJsonVersion": {
          "actual": "0.8.0",
          "expected": "0.8.0",
          "match": true
        },
        "dist/index.js": {
          "actualSha256": "fb5b1dabe4b1c1334a70fa898ebc16849d34c44afa5a8b3d7cd1bcc6a3a85551",
          "expectedSha256": "fb5b1dabe4b1c1334a70fa898ebc16849d34c44afa5a8b3d7cd1bcc6a3a85551",
          "match": true
        },
        "dist/core/DurableEtherMemories.js": {
          "actualSha256": "977a4fdf0afb06a3548f5bae215bf92f31e0ddd81aea7e548ed8da4b4174558f",
          "expectedSha256": "977a4fdf0afb06a3548f5bae215bf92f31e0ddd81aea7e548ed8da4b4174558f",
          "match": true
        },
        "dist/persistence/FsDurableStore.js": {
          "actualSha256": "4dd5944ded74aaca0f09f93745fefe4ebf7d55c823f36dd72928047e57499d43",
          "expectedSha256": "4dd5944ded74aaca0f09f93745fefe4ebf7d55c823f36dd72928047e57499d43",
          "match": true
        },
        "dist/persistence/snapshotPayload.js": {
          "actualSha256": "433bbd9ff18c8bb87e261ab8eb4f282a09a73093d15f0ad625ebab4e14900782",
          "expectedSha256": "433bbd9ff18c8bb87e261ab8eb4f282a09a73093d15f0ad625ebab4e14900782",
          "match": true
        }
      }
    },
    "candidateBuild": {
      "bound": true,
      "sha256": "07e2bfbc1d2d872548e3f5b889eb6641c1ce561d1cffeb802f419219bb628908",
      "pinnedExpectedSha256": "07e2bfbc1d2d872548e3f5b889eb6641c1ce561d1cffeb802f419219bb628908"
    },
    "archive": {
      "present": true,
      "bound": true,
      "comparisons": {
        "sha256": {
          "actual": "653d3a1fb347baa0b3c742c4f8aa0240fd8025c29cff32f11ba4f6b21907f214",
          "expected": "653d3a1fb347baa0b3c742c4f8aa0240fd8025c29cff32f11ba4f6b21907f214",
          "match": true
        },
        "sha1": {
          "actual": "56812faeef880855b187d05ac86346e903ddbbff",
          "expected": "56812faeef880855b187d05ac86346e903ddbbff",
          "match": true
        },
        "sha512": {
          "actual": "sha512-kLsCJOZ/fOT4lcXNTHN8Rn6aKp+YBBzSTgLrlexim7zOPTuHyocEqgsEYOX3A+9DCpMPDBcsoWXAVYcnXlRA2Q==",
          "expected": "sha512-kLsCJOZ/fOT4lcXNTHN8Rn6aKp+YBBzSTgLrlexim7zOPTuHyocEqgsEYOX3A+9DCpMPDBcsoWXAVYcnXlRA2Q==",
          "match": true
        }
      }
    }
  },
  "observation": {
    "readerVersion": "0.8.0",
    "readerSchema": "ether.memory_store.v0.3",
    "v030Open": {
      "ok": true
    },
    "v030Close": "ok",
    "v030StateMatch": true,
    "v030TipMatch": true,
    "v030BytesUnchanged": true,
    "v040Open": {
      "ok": false,
      "code": "UNSUPPORTED_PERSISTENCE_FORMAT",
      "message": "Unsupported schema or digest algorithm."
    },
    "v040BytesUnchanged": true
  },
  "result": "PASS",
  "problems": []
}
```

## 3. Substituted-artifact negative — exit code 1 (FAIL, as required)

A disposable copy of the isolated install with one byte flipped in
`dist/index.js` was presented to the same control. The control refused at the
released-install binding stage, detecting exactly the tampered file
(`dist/index.js match: false`) while the other identities still matched.
A substituted artifact cannot produce PASS.

```json
{
  "result": "FAIL",
  "stage": "released-install binding",
  "comparisons": {
    "packageJsonVersion": {
      "actual": "0.8.0",
      "expected": "0.8.0",
      "match": true
    },
    "dist/index.js": {
      "actualSha256": "0a09008158c1821352a4da797670fbf09e93c427c7a87ca9a9c31ef6e2d70116",
      "expectedSha256": "fb5b1dabe4b1c1334a70fa898ebc16849d34c44afa5a8b3d7cd1bcc6a3a85551",
      "match": false
    },
    "dist/core/DurableEtherMemories.js": {
      "actualSha256": "977a4fdf0afb06a3548f5bae215bf92f31e0ddd81aea7e548ed8da4b4174558f",
      "expectedSha256": "977a4fdf0afb06a3548f5bae215bf92f31e0ddd81aea7e548ed8da4b4174558f",
      "match": true
    },
    "dist/persistence/FsDurableStore.js": {
      "actualSha256": "4dd5944ded74aaca0f09f93745fefe4ebf7d55c823f36dd72928047e57499d43",
      "expectedSha256": "4dd5944ded74aaca0f09f93745fefe4ebf7d55c823f36dd72928047e57499d43",
      "match": true
    },
    "dist/persistence/snapshotPayload.js": {
      "actualSha256": "433bbd9ff18c8bb87e261ab8eb4f282a09a73093d15f0ad625ebab4e14900782",
      "expectedSha256": "433bbd9ff18c8bb87e261ab8eb4f282a09a73093d15f0ad625ebab4e14900782",
      "match": true
    }
  }
}
```

## Custody

- Script under test: `scripts/t6-v080-old-reader-control.mjs` + `scripts/t6-v080-old-reader-child.mjs` (T6-R1 F01 repair).
- Trusted reference inputs: published RELEASE-RECEIPT.json, npm registry metadata, existing sealed manifest `tests/fixtures/t6-v080/manifest.json` (never the artifact under test).
- Master fixture `tests/fixtures/t6-v080/` untouched by these runs (disposable copies only).
