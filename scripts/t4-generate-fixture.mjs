/** Reproducible historical fixture recipe. Never imports the candidate library.
 * Inputs are independently verified release artifacts; output must be absent.
 * Fixture masters are read-only reference inputs after this one-time creation. */
import assert from "node:assert/strict";
import * as fs from "node:fs/promises";
import { createHash } from "node:crypto";
import { resolve, join } from "node:path";
import { pathToFileURL, fileURLToPath } from "node:url";
import { verifyProducerArchive } from "./b24-producer.mjs";

const sha = bytes => createHash("sha256").update(bytes).digest("hex");
const json = v => JSON.parse(JSON.stringify(v));
const value = r => { assert.equal(r.ok, true, JSON.stringify(r)); return r.value; };

export async function generateFixture({ packageRoot, output, evidence, archive }) {
  packageRoot = resolve(packageRoot); output = resolve(output);
  const pkg = JSON.parse(await fs.readFile(join(packageRoot, "package.json"), "utf8"));
  const provenance = JSON.parse(await fs.readFile(evidence, "utf8"));
  let release;
  if (pkg.version === "0.6.0") {
    assert.equal(provenance.classification, "SOURCE_BUILT_V060");
    assert.equal(provenance.sourceCommit, "493c7b69813e71af749e34bbf950803eb8ee589b");
    assert.equal(provenance.ownerApprovedSubstitution, true);
    assert.equal(provenance.sourceFilesUnchanged, true); assert.equal(provenance.exitCode, 0);
    for (const file of provenance.artifacts) assert.equal(sha(await fs.readFile(join(packageRoot, "dist", file.path))), file.sha256);
    release = { classification: "SOURCE_BUILT_V060", npmProduced: false, ownerApprovedSubstitution: true,
      sourceCommit: provenance.sourceCommit, sourceTree: provenance.sourceTree, sourceArchiveSha256: provenance.sourceArchiveSha256,
      compiler: provenance.compilerFiles, dependencies: provenance.dependencies, command: provenance.command,
      nodeExecutableSha256: provenance.nodeExecutableSha256, buildNode: provenance.node, artifactIdentities: provenance.artifacts,
      evidenceLimitation: "No ether-memories@0.6.0 npm version exists; exact released source was built without functional changes under explicit owner approval." };
  } else {
    assert.equal(pkg.version, "0.7.0");
    const identity = provenance.find(p => p.version === "0.7.0"); assert.ok(identity);
    verifyProducerArchive(await fs.readFile(archive));
    for (const file of identity.identities) assert.equal(sha(await fs.readFile(join(packageRoot, file.path))), file.sha256);
    release = { classification: "NPM_PRODUCED_V070", npmProduced: true, version: pkg.version,
      archiveSha256: identity.sha256, npmIntegrity: identity.integrity, tarball: identity.tarball,
      dependencies: identity.dependencies, artifactIdentities: identity.identities };
  }
  const original = await import(pathToFileURL(join(packageRoot, "dist/core/DurableEtherMemories.js")).href);
  const options = { userId: "t4-historical-user", directory: join(output, "store"), displayName: "Historical fixture",
    preferences: { exact: [false, null, "Café 測試"] }, durabilityGuarantee: "recoverable" };
  let open = original.openDurableEtherMemories;
  let execution = "RELEASE_PUBLIC_FACTORY_NATIVE_FILESYSTEM";
  if (pkg.version === "0.6.0" && process.platform === "win32") {
    // v0.6 never claimed native Windows strict directory durability. Reuse its
    // original test boundary; all encoding, state, IDs, receipts and file I/O
    // remain original. These bytes are not strict-Windows certification.
    const { nodeDirectoryIO } = await import(pathToFileURL(join(packageRoot, "dist/persistence/directoryIO.js")).href);
    const io = { ...nodeDirectoryIO, syncDirectory: async () => {},
      activateFile: async (a, b) => { await fs.rename(a, b); return "atomic"; } };
    open = input => original.openDurableEtherMemoriesInternal(input, { io });
    execution = "RELEASE_INTERNAL_FACTORY_REAL_FILE_IO_MODELED_DIRECTORY_BARRIERS_V060_WINDOWS";
  }
  // mkdir without recursive/overwrite is the master-immutability boundary.
  await fs.mkdir(output);
  const runtime = value(await open(options)); const operations = [];
  const perform = async (method, args, mutationId) => {
    const result = value(await runtime[method](...args, mutationId));
    operations.push({ method, args: json(args), mutationId, result: json(result) }); return result;
  };
  try {
    const diary = await perform("addDiaryEntry", [{ content: "Historical diary source", tags: ["journal"], metadata: { original: true } }], "t4-diary");
    const note = await perform("addMemory", [{ content: "Historical source note Café", summary: "Original summary", category: "project",
      tags: ["historic", "測試"], source: "diary", provenance: { kind: "diary_extract", parentDiaryId: diary.id, detail: "Original provenance", lastEditKind: "import" },
      importance: 0.2, confidence: 0.9, pinned: true, status: "active", expiresAt: "2035-01-01T00:00:00.000Z", metadata: { nested: { nil: null, keep: false }, count: 0 } }], "t4-note");
    const other = await perform("addMemory", [{ content: "Second historical note", tags: ["historic"], metadata: { original: [1, "two"] } }], "t4-other");
    await perform("addGraphEdge", ["t4-edge", "memory:" + note.id, "memory:" + other.id, "supports", { weight: 0, rawRelation: "source-owned" }], "t4-edge-mutation");
    const rotation = value(await runtime.rotate());
    await perform("updateMemory", [note.id, { summary: "Updated after rotation" }], "t4-active-update");
    const expected = json(value(runtime.exportData())), tip = value(runtime.tip);
    value(await runtime.close());
    const reopened = value(await open({ ...options, openMode: "existing" }));
    try { assert.deepEqual(json(value(reopened.exportData())), expected); } finally { value(await reopened.close()); }
    await fs.writeFile(join(output, "expected-snapshot.json"), JSON.stringify(expected, null, 2) + "\n", { flag: "wx" });
    const files = [];
    async function walk(relative) {
      for (const e of await fs.readdir(join(options.directory, relative), { withFileTypes: true })) {
        const p = relative ? relative + "/" + e.name : e.name;
        if (e.isDirectory()) await walk(p);
        else { assert.equal(e.isFile(), true); const bytes = await fs.readFile(join(options.directory, p)); files.push({ path: p, bytes: bytes.length, sha256: sha(bytes) }); }
      }
    }
    await walk(""); files.sort((a, b) => a.path.localeCompare(b.path));
    const expectedBytes = await fs.readFile(join(output, "expected-snapshot.json"));
    const manifest = { schema: "ether.t4.historical-fixture.v1", version: pkg.version, release,
      generatedUtc: new Date().toISOString(), generatorNode: process.version, generatorPlatform: process.platform, execution,
      immutableMaster: true, testPolicy: "Verify master hashes; run only disposable copies. Recreate missing empty .private only in the disposable copy.",
      userId: options.userId, operations, rotation, tip, expectedSnapshotSha256: sha(expectedBytes), files };
    const bytes = Buffer.from(JSON.stringify(manifest, null, 2) + "\n");
    await fs.writeFile(join(output, "manifest.json"), bytes, { flag: "wx" });
    console.log(JSON.stringify({ version: pkg.version, classification: release.classification, execution, files: files.length, manifestSha256: sha(bytes), sourceUnmodified: true }));
    return manifest;
  } finally { value(await runtime.close()); }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const [packageRoot, output, evidence, archive] = process.argv.slice(2);
  assert.ok(packageRoot && output && evidence, "package-root output evidence [archive] required");
  await generateFixture({ packageRoot, output, evidence, archive });
}
