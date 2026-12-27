import { createHash } from "node:crypto";
import { resolve } from "node:path";
import { err, ok, type Result } from "../utils/result.js";
import { STORE_SCHEMA_VERSION, STORE_SCHEMA_VERSION_V04, isSupportedStoreSchema, type StoreSchemaVersion } from "../version.js";
import { FsDurableStore } from "../persistence/FsDurableStore.js";
import { PERSISTENCE_LIMITS } from "../persistence/codecs.js";
import { DirectoryIoError, type DirectoryIO } from "../persistence/directoryIO.js";
import { decodeEtherData } from "../persistence/etherData.js";
import { hydrateSnapshot, encodeSnapshotPayload } from "../persistence/snapshotPayload.js";
import { validateStateRoot } from "../persistence/stateRoot.js";
import { initializeSnapshot } from "../persistence/initializeSnapshot.js";
import { selectDirectoryIO, type DurableEtherMemoriesOptions } from "./DurableEtherMemories.js";

export interface SnapshotMigrationOptions extends Pick<DurableEtherMemoriesOptions, "userId" | "directory" | "durabilityGuarantee"> {
  /** Canonical standalone v0.3 JSON file. Read only; never converted in place. */
  readonly sourcePath: string;
  /** T1 (v0.9.0): explicit target schema for the NEW destination store. Absent = v0.3. */
  readonly schemaVersion?: StoreSchemaVersion;
}
export type SnapshotMigrationReceipt = {
  readonly sourceSha256: string;
  readonly sourceBytes: number;
  readonly sourceSchema: typeof STORE_SCHEMA_VERSION;
  readonly directory: string;
  readonly storeId: string;
  readonly epochId: string;
  readonly checkpointDigest: string;
  /** T1: schema stamped into the NEW destination store (source is always v0.3). */
  readonly targetSchemaVersion: StoreSchemaVersion;
  readonly history: "snapshot-only";
} & ({ readonly activation: "atomic"; readonly durability: "confirmed" }
  | { readonly activation: "process-recoverable"; readonly acknowledgment: "process-recoverable" });

const record = (v: unknown): v is Record<string, any> => !!v && typeof v === "object" && !Array.isArray(v);
const shape = (v: unknown, names: string) => record(v) && Object.keys(v).every(k => names.split(",").includes(k));
const optionalString = (v: unknown) => v === undefined || typeof v === "string";

/** JSON syntax has already been validated. Track object member names, including
 * escaped aliases, without requiring pretty legacy JSON to be canonical bytes. */
function duplicateKeys(text: string): boolean {
  const stack: Array<Set<string> | null> = [];
  for (let i = 0; i < text.length; i++) {
    const c = text[i];
    if (c === "{") stack.push(new Set());
    else if (c === "[") stack.push(null);
    else if (c === "}" || c === "]") stack.pop();
    else if (c === '"') {
      const start = i++;
      while (text[i] !== '"') { if (text[i] === "\\") i++; i++; }
      let next = i + 1;
      while (/\s/.test(text[next] ?? "") && next < text.length) next++;
      if (text[next] === ":") {
        const key = JSON.parse(text.slice(start, i + 1)) as string;
        const keys = stack[stack.length - 1]!;
        if (keys.has(key)) return true;
        keys.add(key);
      }
    }
  }
  return false;
}

/** Migration is deliberately stricter than legacy Core import: never discard an
 * unsupported field or coerce malformed fields into plausible replacement data. */
function representable(raw: unknown): boolean {
  if (!shape(raw, "schemaVersion,identity,memoryNotes,diary,graph") || !record(raw)) return false;
  if (!shape(raw.identity, "userId,displayName,createdAt,lastActive,preferences")
    || !optionalString(raw.identity.displayName)
    || (raw.identity.preferences !== undefined && !record(raw.identity.preferences))) return false;
  if (!Array.isArray(raw.memoryNotes) || !Array.isArray(raw.diary)
    || !shape(raw.graph, "nodes,edges") || !Array.isArray(raw.graph.nodes) || !Array.isArray(raw.graph.edges)) return false;
  for (const n of raw.memoryNotes) {
    if (!shape(n, "id,content,summary,category,tags,source,provenance,importance,confidence,pinned,status,expiresAt,createdAt,updatedAt,metadata")
      || !optionalString(n.summary) || !optionalString(n.category) || n.expiresAt === null
      || (n.pinned !== undefined && typeof n.pinned !== "boolean")) return false;
    if (n.provenance !== undefined) {
      const p = n.provenance;
      if (!shape(p, "kind,parentNoteId,parentDiaryId,parentEdgeId,importBatchId,detail,lastEditKind")
        || !["user_explicit", "diary_extract", "condensed", "inferred", "imported", "system"].includes(p.kind)
        || ![p.parentNoteId, p.parentDiaryId, p.parentEdgeId, p.importBatchId, p.detail].every(optionalString)
        || (p.lastEditKind !== undefined && !["user", "system", "import"].includes(p.lastEditKind))) return false;
    }
  }
  return raw.diary.every((d: unknown) => shape(d, "id,content,createdAt,updatedAt,tags,metadata"))
    && raw.graph.nodes.every((n: any) => shape(n, "id,type,label,data") && optionalString(n.label))
    && raw.graph.edges.every((e: any) => shape(e, "id,source,target,relationship,data") && optionalString(e.relationship));
}

/** Explicit one-way copy into an absent durable directory. No historical-format
 * rewrite, imported receipt, automatic retry or source mutation is performed. */
export function migrateStandaloneSnapshot(options: SnapshotMigrationOptions): Promise<Result<SnapshotMigrationReceipt>> {
  return migrateStandaloneSnapshotInternal(options);
}

/** Internal operation-boundary injection for fault verification, never a public capability flag. */
export async function migrateStandaloneSnapshotInternal(options: SnapshotMigrationOptions,
  dependencies: { readonly io?: DirectoryIO } = {}): Promise<Result<SnapshotMigrationReceipt>> {
  let phase = "options";
  try {
    if (!record(options) || typeof options.userId !== "string" || !options.userId.trim()
      || typeof options.directory !== "string" || !options.directory.trim()
      || typeof options.sourcePath !== "string" || !options.sourcePath.trim()) return err("INVALID_INPUT", "Migration requires a user, source file and absent destination.");
    const targetSchema = options.schemaVersion ?? STORE_SCHEMA_VERSION;
    if (!isSupportedStoreSchema(targetSchema)) return err("INVALID_INPUT", "Unsupported target store schema.");
    // Bind all caller-selected paths/identity/capability before the first await.
    const bound = { userId: options.userId, sourcePath: resolve(options.sourcePath), directory: resolve(options.directory), durabilityGuarantee: options.durabilityGuarantee };
    const selected = selectDirectoryIO(bound, dependencies.io);
    if (!selected.ok) return selected;
    const io = selected.value;
    phase = "source";
    const inspected = await new FsDurableStore({ directory: bound.sourcePath }, io).inspect();
    if (!inspected.ok) return inspected;
    if (inspected.value.state !== "legacy-json") return err("INVALID_INPUT", "Source must be a supported canonical standalone snapshot.");
    const bytes = await io.readBounded(bound.sourcePath, PERSISTENCE_LIMITS.checkpointPayloadBytes);
    const decoded = decodeEtherData(bytes, false);
    if (!decoded.ok) return decoded;
    if (duplicateKeys(new TextDecoder("utf-8", { fatal: true, ignoreBOM: true }).decode(bytes)) || !representable(decoded.value)) {
      return err("INVALID_INPUT", "Snapshot contains ambiguous, malformed or unsupported fields.");
    }
    const snapshot = hydrateSnapshot(decoded.value, bound.userId);
    if (!snapshot.ok) return snapshot;
    // T1: explicit target schema. A v0.4 destination stamps every legacy note with an
    // honest lineage origin and EMPTY revisions - no pre-upgrade history is fabricated.
    if (targetSchema === STORE_SCHEMA_VERSION_V04) {
      snapshot.value = { ...snapshot.value, schemaVersion: STORE_SCHEMA_VERSION_V04,
        memoryNotes: snapshot.value.memoryNotes.map(n => ({ ...n, revisions: [], lineageOrigin: { kind: "v0.3-schema-upgrade" } })) };
    }
    // Require the same deterministic generation construction that recovery uses.
    const root = validateStateRoot(snapshot.value);
    if (!root.ok) return root;
    const original = encodeSnapshotPayload(snapshot.value);
    if (!original.ok) return original;
    if (!Buffer.from(original.value).equals(Buffer.from(root.value.bytes))) {
      return err("UNSUPPORTED_SCHEMA", "Snapshot cannot be represented without changing graph semantics.");
    }
    phase = "initialization";
    const initialized = await initializeSnapshot(bound.directory, snapshot.value, io);
    if (!initialized.ok) return initialized;
    const { head, ...acknowledgment } = initialized.value;
    return ok({ sourceSha256: createHash("sha256").update(bytes).digest("hex"), sourceBytes: bytes.byteLength,
      sourceSchema: STORE_SCHEMA_VERSION, directory: bound.directory, storeId: head.storeId, epochId: head.epochId,
      checkpointDigest: head.checkpoint.digest, targetSchemaVersion: targetSchema, history: "snapshot-only", ...acknowledgment });
  } catch (error) {
    const native = (error as NodeJS.ErrnoException | null)?.code;
    return err(error instanceof DirectoryIoError ? error.code
      : native === "EACCES" || native === "EPERM" || native === "EROFS" ? "READ_ONLY_LOCKED" : "RECOVERY_REQUIRED",
    "Standalone snapshot migration could not establish its required guarantees.", { phase });
  }
}
