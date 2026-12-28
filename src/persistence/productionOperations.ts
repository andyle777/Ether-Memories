import type { EtherSnapshot } from "../types/index.js";
import type { CommittedTip, MutationId, WalOperation } from "../types/persistence.js";
import { join } from "node:path";
import { STARTER_RELATIONS } from "../core/MindGraph.js";
import { intentDigest, matchesCommittedIntent, prepareCoreMutation, validatedCommand, type ProductionMutationCommand } from "./mutationPreparation.js";
import { err, ok, type Result } from "../utils/result.js";
import { ETHER_DATA_PROFILE, encodeEtherData, decodeEtherData } from "./etherData.js";
import { referenceFor, validateReference, digestBytes, PayloadObjects, OBJECT_REFERENCE } from "./payloadObjects.js";
import { createReplayRegistry, REPLAY_STATE_BOUNDS } from "./walOperations.js";
import { canonicalJson, type JsonObject } from "./walJson.js";

import { createHash } from "node:crypto";

import { MAX_NOTE_REVISIONS } from "../core/snapshotPreparation.js";
import { STORE_SCHEMA_VERSION_V04 } from "../version.js";
import { validateDiaryEventFields } from "../core/diaryEventTime.js";
import { validateStoredTemporal, verifyTemporalAgainstPrecedingState } from "../core/graphTemporal.js";
import { WAL_LIMITS, encodeWalFrame } from "./wal.js";
import { FsWalStore, commitUnderRecoveryAuthority, type InternalCommitResult } from "./FsWalStore.js";
import { withRecoveryAuthority, required, type RecoveryAuthority } from "./recoveryAuthority.js";
import { acknowledgmentFor, nodeDirectoryIO, type DirectoryIO } from "./directoryIO.js";
import { nodeWalIO, type WalFileHandle, type WalIO } from "./walIO.js";
import { decodeStoreHead, PERSISTENCE_LIMITS, verifyCheckpoint, WAL_FORMAT, WAL_VERSION } from "./codecs.js";
import { WalFileScan } from "./walFileScan.js";
import { validateStateRoot, type StateRoot } from "./stateRoot.js";
import { MAX_ACTIVE_WAL_BYTES, openAuthoritativeReceiptLedger } from "./receiptLedger.js";
import { snapshotData, hydrateSnapshot, decodeCheckpointSnapshotPayload } from "./snapshotPayload.js";
import { parseTransactionSequenceId } from "../utils/durablePersistence.js";
import { sameCommittedTip } from "../utils/durablePersistence.js";
import { MutationHistoryVerifier } from "./mutationHistoryVerification.js";
import type { ReceiptEntry } from "./receiptLedger.js";
import type { WalTransaction } from "./wal.js";

export const PRODUCTION_OPERATIONS = ["ether.note.put", "ether.note.remove", "ether.note.revise", "ether.diary.put", "ether.diary.remove",
  "ether.graph-node.put", "ether.graph-node.remove", "ether.graph-edge.put", "ether.graph-edge.remove", "ether.identity.put"] as const;
export type ProductionOperationType = typeof PRODUCTION_OPERATIONS[number];
export interface SemanticOperation { readonly type: ProductionOperationType; readonly version: "1"; readonly payload: unknown }
/** Tranche 6 live-runtime commit outcome: frozen receipt plus the prevalidated candidate generation and the exact committed effect set. */
export interface MutationOutcome {
  readonly receipt: InternalCommitResult;
  readonly after?: EtherSnapshot;
  readonly root?: StateRoot;
  readonly effects: readonly SemanticOperation[];
}
/** Dormant package-internal T3 admission seam. No public entry point delegates here. */
export async function runPrivateT3Admission(input: { directory: string; io: DirectoryIO; base: CommittedTip;
  snapshot: EtherSnapshot; mutationId: MutationId; command: ProductionMutationCommand }): Promise<Result<MutationOutcome>> {
  return runAuthorityHeldAdmission(input, nodeWalIO, MAX_ACTIVE_WAL_BYTES);
}

async function runAuthorityHeldAdmission(input: { directory: string; io: DirectoryIO; base: CommittedTip;
  snapshot: EtherSnapshot; mutationId: MutationId; command: ProductionMutationCommand },
  files: WalIO, maxActiveWalBytes: number, publicPrecommit = false): Promise<Result<MutationOutcome>> {
  const precommit = <T>(result: Result<T>): Result<T> => {
    if (result.ok || !publicPrecommit) return result;
    const details = record(result.error.details) ? result.error.details : {};
    return err(result.error.code, result.error.message, { ...details, phase: "precommit-validation" });
  };
  const command = precommit(validatedCommand(input.command));
  if (!command.ok) return command;
  const intent = precommit(intentDigest(command.value));
  if (!intent.ok) return intent;
  const snapshotDataValue = snapshotData(input.snapshot);
  if (!snapshotDataValue.ok) return snapshotDataValue;
  const snapshot = hydrateSnapshot(snapshotDataValue.value, input.snapshot.identity.userId, { allowV04: true });
  if (!snapshot.ok) return snapshot;
  const base = { ...input.base }, mutationId = input.mutationId, directory = input.directory, io = input.io;
  if (!parseTransactionSequenceId(base.txId).ok) return err("INVALID_INPUT", "Invalid exact transaction base.");
  const objects = new PayloadObjects(io, files);
  return withRecoveryAuthority<MutationOutcome>(directory, io, async authority => {
    const { head } = authority;
    const checkpoint = await io.readBounded(join(authority.directory, "checkpoints", `checkpoint-${head.checkpoint.checkpointId}.bin`),
      PERSISTENCE_LIMITS.checkpointHeaderBytes + 1 + PERSISTENCE_LIMITS.checkpointPayloadBytes);
    required(verifyCheckpoint(checkpoint, head));
    const separator = Buffer.from(checkpoint).indexOf(10);
    if (separator < 0) return err("PERSISTENCE_CORRUPTION", "Checkpoint header is truncated.");
    const selectedSnapshot = required(decodeCheckpointSnapshotPayload(checkpoint.subarray(separator + 1), snapshot.value.identity.userId, { allowV04: true }));
    let selectedState = required(snapshotData(selectedSnapshot)) as JsonObject;
    const ledger = required(await openAuthoritativeReceiptLedger(authority.directory, head.storeId, head.epochId, head.checkpoint.checkpointId, files));
    let historical: ReceiptEntry | undefined;
    if (ledger) required(await ledger.verify(async entry => {
      for (const operation of entry.operations) required(await resolveOperation(operation, authority, objects));
      if (entry.mutationId === mutationId) historical = entry;
    }));
    await authority.verify();
    const walPath = join(authority.directory, "wal", `wal-${head.checkpoint.digest}.bin`);
    const kind = await io.kind(walPath);
    if (kind === "directory") return err("RECOVERY_REQUIRED", "Unsafe WAL path.");
    const verifier = new MutationHistoryVerifier(authority.directory, io, files);
    let active: WalTransaction | undefined;
    let tip = head.checkpoint.tip;
    try {
      if (kind === "file") {
        const file = await files.open(walPath, false);
        try {
          const scan = required(await WalFileScan.open(walPath, file, head, productionRegistry, files,
            {mode:"authority-held",verifyAuthority:authority.verify}));
          let cursor = scan.cursor();
          do {
            const batch = required(await scan.next(cursor)); cursor = batch.continuation;
            for (const tx of batch.transactions) {
              required(await verifier.recordWal({mutationId:tx.mutation.mutationId,intentDigest:tx.mutation.digest,txId:tx.identity.txId}));
              for (const operation of tx.operations) {
                const semantic = required(await resolveOperation(operation, authority, objects));
                selectedState = required(reduceProduction(selectedState, operation.type, semantic));
                required(encodeEtherData(selectedState));
              }
              selectedState = required(snapshotData(required(validateCandidate(selectedState, snapshot.value.identity.userId)))) as JsonObject;
              if (tx.mutation.mutationId === mutationId) active = tx;
            }
          } while (!cursor.ended);
          if (cursor.tail !== "none") return err("RECOVERY_REQUIRED", "Incomplete active WAL history.");
          required(await scan.checkSource()); tip = cursor.tip;
        } finally { await file.close(); }
      }
      required(await verifier.verify(ledger));
    } finally {
      // Scratch cleanup must not issue further writes after loss of authority.
      await authority.verify();
      required(await verifier.cleanup());
    }
    await authority.verify();
    // A caller's later observed base is evidence that the selected history is
    // incomplete or inconsistent; a matching older receipt cannot repair it.
    if (base.epochId !== tip.epochId ||
        BigInt(base.txId) > BigInt(tip.txId) || (base.txId === tip.txId && base.digest !== tip.digest)) {
      return err("RECOVERY_REQUIRED", "Previously observed committed history is not present.");
    }
    const committed = historical ?? active;
    if (committed) {
      const digest = historical ? historical.intentDigest : active!.mutation.digest;
      if (!matchesCommittedIntent(command.value, digest)) return err("PERSISTENCE_CORRUPTION", "Incompatible mutation identity reuse.");
      const operations = historical ? historical.operations : active!.operations;
      const effects: SemanticOperation[] = [];
      for (const operation of operations) effects.push({type:operation.type as ProductionOperationType,version:"1",payload:required(await resolveOperation(operation,authority,objects))});
      const identity = historical ? {epochId:head.epochId,txId:historical.txId as CommittedTip["txId"],digest:historical.transactionDigest} : active!.identity;
      if (historical && io.guarantee !== "recoverable") {
        // Receipt v1 does not record the original writer's durability. Establish
        // current strict barriers for the selected artifacts before acknowledging.
        const syncFile = async (filePath: string) => {
          await authority.verify();
          const file = await files.open(filePath, false);
          try { await file.sync(); } finally { await file.close(); }
          await authority.verify();
        };
        await syncFile(join(authority.directory,"checkpoints",`checkpoint-${head.checkpoint.checkpointId}.bin`));
        await syncFile(ledger!.path);
        let referenced = false;
        for (const operation of operations) {
          if (operation.payload.encoding !== OBJECT_REFERENCE) continue;
          const ref = required(validateReference(operation.payload));
          await syncFile(join(authority.directory,"objects",`${ref.digest}.bin`)); referenced = true;
        }
        await authority.verify(); await io.syncDirectory(join(authority.directory,"checkpoints"));
        await authority.verify(); await io.syncDirectory(join(authority.directory,"receipts"));
        if (referenced) { await authority.verify(); await io.syncDirectory(join(authority.directory,"objects")); }
        await authority.verify(); await io.syncDirectory(authority.directory);
      }
      // A visible active-WAL frame may be a lost acknowledgment. Reuse the
      // existing WAL path to re-sync the file and directory before reporting it.
      const receipt: InternalCommitResult = active
        ? required(await commitUnderRecoveryAuthority(new FsWalStore({directory,registry:productionRegistry},io,files), authority,
            {expectedBase:active.expectedBase,mutation:active.mutation,operations:active.operations}, active.identity))
        : {status:"already-committed",identity,mutation:{mutationId,digest},...acknowledgmentFor(io)};
      await authority.verify();
      return ok({receipt,effects});
    }
    if (!sameCommittedTip(base, tip)) return err("STALE_TRANSACTION_BASE", "Expected base differs; automatic rebase is forbidden.");
    const selectedBytes = required(encodeEtherData(selectedState));
    const suppliedBytes = required(encodeEtherData(snapshotDataValue.value));
    if (!Buffer.from(selectedBytes).equals(Buffer.from(suppliedBytes))) return err("STALE_TRANSACTION_BASE", "Snapshot differs from the selected committed state.");
    const prepared = required(precommit(prepareCoreMutation(snapshot.value, command.value)));
    const root = required(precommit(validateStateRoot(prepared.after)));
    const transport = required(planTransport(prepared.operations));
    const next = (BigInt(base.txId) + 1n).toString() as CommittedTip["txId"];
    const frame = (operations: readonly WalOperation[]) => encodeWalFrame({storeId:head.storeId,format:head.walFormat,
      expectedBase:base,identity:{epochId:base.epochId,txId:next},mutation:{mutationId,digest:intent.value},operations,audit:null},productionRegistry);
    const inline = transport.inlinePossible ? frame(transport.inline) : undefined;
    const operations = inline?.ok ? transport.inline : transport.references;
    const encoded = required(frame(operations));
    const currentSize = kind === "file" ? (await files.stamp(walPath)).size : 0;
    if (!Number.isSafeInteger(maxActiveWalBytes) || maxActiveWalBytes <= 0) return err("INVALID_INPUT", "Invalid active WAL envelope.");
    if (currentSize + encoded.bytes.byteLength > maxActiveWalBytes) return err("RECOVERY_REQUIRED", "Active WAL envelope exhausted.",
      { reason: "resource-limit", phase: "precommit-validation", activeWalBytes: currentSize, envelope: maxActiveWalBytes });
    if (operations === transport.references) {
      for (let i = 0; i < prepared.operations.length; i++) {
        await authority.verify();
        const bytes = required(encodeEtherData(prepared.operations[i]!.payload));
        if (digestBytes(bytes) !== transport.references[i]!.payload.digest) return err("INVALID_INPUT", "Semantic input changed during preparation.");
        await objects.install(authority, bytes);
      }
    }
    await authority.verify();
    const receipt = required(await commitUnderRecoveryAuthority(new FsWalStore({directory,registry:productionRegistry},io,files),authority,
      {expectedBase:base,mutation:{mutationId,digest:intent.value},operations}));
    return ok({receipt,after:prepared.after,root,effects:prepared.operations});
  });
}
const record = (v: unknown): v is Record<string, any> => !!v && typeof v === "object" && !Array.isArray(v);

/**
 * The single transport planner for a prepared production operation set: the
 * exact inline-vs-references decision the commit path performs. The precommit
 * active-WAL envelope uses the same plan, so it measures the EXACT frame
 * bytes that will be appended - never a different transport of the same
 * mutation. Inline is chosen per transaction only when every envelope fits the
 * frozen per-op and aggregate inline bounds.
 */
function planTransport(captured: readonly SemanticOperation[]): Result<{
  readonly inline: readonly WalOperation[]; readonly references: readonly WalOperation[]; readonly inlinePossible: boolean
}> {
  const references: WalOperation[] = [], inline: WalOperation[] = [];
  let inlinePossible = true, inlineBytes = 0;
  for (const op of captured) {
    if (op.version !== "1") return err("UNSUPPORTED_PERSISTENCE_FORMAT", "Unsupported production operation version.");
    const valid = validateSemantic(op.type, op.payload);
    if (!valid.ok) return valid;
    const encoded = encodeEtherData(op.payload);
    if (!encoded.ok) return encoded;
    references.push({ type: op.type, version: op.version, payload: referenceFor(encoded.value) });
    if (inlinePossible) {
      const envelope = { encoding: ETHER_DATA_PROFILE, data: Buffer.from(encoded.value).toString("utf8") };
      const size = canonicalJson(envelope, { bytes: WAL_LIMITS.payloadBytes, depth: WAL_LIMITS.metadataDepth, nodes: WAL_LIMITS.jsonNodes });
      if (!size.ok || (inlineBytes += size.value.byteLength) > WAL_LIMITS.aggregatePayloadBytes) {
        inlinePossible = false;
        inline.length = 0;
      } else inline.push({ type: op.type, version: op.version, payload: envelope });
    }
  }
  return ok({ inline, references, inlinePossible });
}
/** T1 revision identity: sha256(canonicalJson({ noteId, parent, content })). */
export function computeRevisionId(noteId: string, parent: unknown, content: string): Result<string> {
  const canonical = canonicalJson({ noteId, parent, content }, REPLAY_STATE_BOUNDS);
  return canonical.ok ? ok(createHash("sha256").update(canonical.value).digest("hex")) : canonical;
}

const isHex64 = (v: unknown): v is string => typeof v === "string" && /^[a-f0-9]{64}$/.test(v);

function validateRevisePayload(payload: Record<string, any>): Result<void> {
  if (Object.keys(payload).sort().join(",") !== "note,noteId,revision") return err("INVALID_INPUT", "Invalid revision effect shape.");
  if (typeof payload.noteId !== "string" || !payload.noteId) return err("INVALID_INPUT", "Missing revision target id.");
  const revision = payload.revision;
  if (!record(revision) || Object.keys(revision).sort().join(",") !== "content,createdAt,parent,revisionId") {
    return err("INVALID_INPUT", "Invalid revision record.");
  }
  if (!isHex64(revision.revisionId)) return err("INVALID_INPUT", "Invalid revision identity.");
  if (typeof revision.content !== "string") return err("INVALID_INPUT", "Invalid revision content.");
  if (typeof revision.createdAt !== "string") return err("INVALID_INPUT", "Invalid revision timestamp.");
  const parentOk = isHex64(revision.parent)
    || (record(revision.parent) && (revision.parent.kind === "created" || revision.parent.kind === "v0.3-schema-upgrade"));
  if (!parentOk) return err("INVALID_INPUT", "Invalid revision parent reference.");
  if (!record(payload.note) || payload.note.id !== payload.noteId) return err("INVALID_INPUT", "Revision postimage target mismatch.");
  const expected = computeRevisionId(payload.noteId, revision.parent, revision.content);
  if (!expected.ok) return expected;
  if (expected.value !== revision.revisionId) return err("INVALID_INPUT", "Revision identity does not match its content address.");
  return ok(undefined);
}

export function validateSemantic(type: string, payload: unknown): Result<void> {
  if (!PRODUCTION_OPERATIONS.includes(type as ProductionOperationType)) return err("UNSUPPORTED_PERSISTENCE_FORMAT", "Unknown production operation.");
  if (!record(payload)) return err("INVALID_INPUT", "Semantic operation body must be an object.");
  if (type === "ether.identity.put") return typeof payload.userId === "string" ? ok(undefined) : err("INVALID_INPUT", "Missing identity user.");
  if (type === "ether.note.revise") return validateRevisePayload(payload);
  if (typeof payload.id !== "string" || !payload.id) return err("INVALID_INPUT", "Missing semantic object id.");
  if (type.endsWith(".remove") && Object.keys(payload).length !== 1) return err("INVALID_INPUT", "Removal requires only id.");
  // T2: diary postimages carrying event-time claims must be well-formed
  // (claim and provenance travel together, canonical instant, honest kind).
  if (type === "ether.diary.put") return validateDiaryEventFields(payload);
  // T3: graph-edge postimages carrying a temporal annotation must be
  // structurally well-formed (canonical instants, ordering, capacities).
  // Digest binding against the preceding state is verified in reduceProduction.
  if (type === "ether.graph-edge.put" && payload.temporal !== undefined) {
    return validateStoredTemporal(payload.temporal);
  }
  return ok(undefined);
}
export function decodeInline(payload: unknown) {
  if (!record(payload) || payload.encoding !== ETHER_DATA_PROFILE) return err("UNSUPPORTED_PERSISTENCE_FORMAT", "Unsupported inline semantic encoding.");
  if (Object.keys(payload).sort().join(",") !== "data,encoding" || typeof payload.data !== "string"
    || Buffer.byteLength(payload.data) > WAL_LIMITS.payloadBytes) return err("INVALID_INPUT", "Invalid bounded inline envelope.");
  return decodeEtherData(Buffer.from(payload.data, "utf8"));
}
export function validateEnvelope(payload: unknown): Result<void> {
  const result = record(payload) && payload.encoding === OBJECT_REFERENCE ? validateReference(payload) : decodeInline(payload);
  return result.ok ? ok(undefined) : result;
}
/** Postimages capture all policy decisions, generated IDs, links and times before commit. */
export function reduceProduction(state: JsonObject, type: string, payload: unknown): Result<JsonObject> {
  const valid = validateSemantic(type, payload);
  if (!valid.ok) return valid;
  const body = payload as Record<string, any>;
  const current = state as Record<string, any>;
  if (type === "ether.identity.put") return ok({ ...state, identity: body });
  if (type === "ether.note.revise") return reduceNoteRevise(state, body);
  const collection = type.startsWith("ether.note.") ? "memoryNotes" : type.startsWith("ether.diary.") ? "diary"
    : type.startsWith("ether.graph-node.") ? "nodes" : "edges";
  const graph = collection === "nodes" || collection === "edges";
  const items = (graph ? current.graph?.[collection] : current[collection]) as Record<string, any>[];
  if (!Array.isArray(items)) return err("INVALID_INPUT", "Invalid candidate collection.");
  const index = items.findIndex(x => x.id === body.id);
  // T1 fail-closed guard: on a v0.4 store a v1 note.put may never alter the semantic
  // content or revision history of an existing note, and a new note must carry an
  // honest lineage origin with empty history.
  if (type === "ether.note.put" && current.schemaVersion === STORE_SCHEMA_VERSION_V04) {
    const guard = guardV04NotePut(items, index, body);
    if (!guard.ok) return guard;
  }
  // T2 fail-closed guard: a v0.3 store can never carry diary event-time fields.
  // (Well-formedness of the fields themselves was already enforced by
  // validateSemantic above; this is the schema-matrix refusal.)
  if (type === "ether.diary.put" && current.schemaVersion !== STORE_SCHEMA_VERSION_V04
    && (body.eventAt !== undefined || body.eventTimeProvenance !== undefined)) {
    return err("PERSISTENCE_CORRUPTION", "A v0.3 store cannot carry diary event-time fields.");
  }
  // T3 fail-closed guard: a v0.3 store can never carry temporal graph
  // annotations, and a v0.4 temporal postimage is re-verified against its
  // ORIGINAL preceding replay state (existence + digest binding, in operation
  // order). Structural well-formedness was enforced by validateSemantic above.
  if (type === "ether.graph-edge.put" && body.temporal !== undefined) {
    if (current.schemaVersion !== STORE_SCHEMA_VERSION_V04) {
      return err("PERSISTENCE_CORRUPTION", "A v0.3 store cannot carry graph temporal annotations.");
    }
    const verified = verifyTemporalAgainstPrecedingState(body.id, body.temporal, current);
    if (!verified.ok) return verified;
  }
  let next: Record<string, any>[];
  if (type.endsWith(".remove")) {
    if (index < 0) return err("NOT_FOUND", "Replay removal target is absent.");
    next = items.filter(x => x.id !== body.id);
  } else {
    next = [...items];
    if (index < 0) next.push(body); else next[index] = body;
  }
  if (!graph) {
    // Generic effect applicator only. The reducer never reconstructs Core
    // mutation policy (FoundationLinker decisions, generated IDs, conflict
    // resolution): preparation executes the real Core mutation once on
    // detached state and WALs the exact captured effect set.
    return ok({ ...state, [collection]: next });
  }
  if (collection === "edges") {
    // Same relationship normalization the runtime graph applies on insert.
    next = next.map(e => e.id === body.id ? { ...e, relationship: normalizeGraphRelationship(e.relationship) } : e);
  }
  const nextGraph = { ...current.graph, [collection]: next };
  if (collection === "nodes" && type.endsWith(".remove")) {
    nextGraph.edges = current.graph.edges.filter((e: any) => e.source !== body.id && e.target !== body.id);
  }
  return ok({ ...state, graph: nextGraph });
}

function normalizeGraphRelationship(relationship: string): string {
  return STARTER_RELATIONS.includes(relationship as never) ? relationship : "related_to";
}

const canonicalEqual = (a: unknown, b: unknown): boolean => {
  const x = canonicalJson(a, REPLAY_STATE_BOUNDS), y = canonicalJson(b, REPLAY_STATE_BOUNDS);
  return x.ok && y.ok && Buffer.from(x.value).equals(Buffer.from(y.value));
};

function guardV04NotePut(items: Record<string, any>[], index: number, body: Record<string, any>): Result<void> {
  if (index >= 0) {
    const existing = items[index];
    if (body.content !== existing.content) {
      return err("PERSISTENCE_CORRUPTION", "A v1 note.put cannot alter the semantic content of an existing v0.4 note; use ether.note.revise.");
    }
    if (!canonicalEqual(body.revisions ?? [], existing.revisions ?? [])) {
      return err("PERSISTENCE_CORRUPTION", "A v1 note.put cannot alter the revision history of an existing v0.4 note.");
    }
    if (!canonicalEqual(body.lineageOrigin ?? null, existing.lineageOrigin ?? null)) {
      return err("PERSISTENCE_CORRUPTION", "A v1 note.put cannot alter the lineage origin of an existing v0.4 note.");
    }
    return ok(undefined);
  }
  const validOrigin = record(body.lineageOrigin) && (body.lineageOrigin.kind === "created" || body.lineageOrigin.kind === "v0.3-schema-upgrade");
  if (!validOrigin || !Array.isArray(body.revisions) || body.revisions.length !== 0) {
    return err("PERSISTENCE_CORRUPTION", "A new v0.4 note must carry a lineage origin and an empty revision history.");
  }
  return ok(undefined);
}

/** T1 reducer for ether.note.revise: chain-linked, content-addressed, capacity-bounded. */
function reduceNoteRevise(state: JsonObject, body: Record<string, any>): Result<JsonObject> {
  const current = state as Record<string, any>;
  if (current.schemaVersion !== STORE_SCHEMA_VERSION_V04) {
    return err("PERSISTENCE_CORRUPTION", "Revision operations require a v0.4 store.");
  }
  const items = current.memoryNotes as Record<string, any>[];
  if (!Array.isArray(items)) return err("INVALID_INPUT", "Invalid candidate collection.");
  const index = items.findIndex(x => x.id === body.noteId);
  if (index < 0) return err("PERSISTENCE_CORRUPTION", "Replay revision target is absent.");
  const existing = items[index];
  const revisions = Array.isArray(existing.revisions) ? existing.revisions : [];
  if (revisions.length >= MAX_NOTE_REVISIONS) {
    return err("PERSISTENCE_CORRUPTION", "Revision capacity exceeded at replay.");
  }
  const revision = body.revision;
  if (revisions.some((r: any) => r.revisionId === revision.revisionId)) {
    return err("PERSISTENCE_CORRUPTION", "Duplicate revision identity at replay.");
  }
  const parent = revisions.length ? revisions[revisions.length - 1].revisionId : existing.lineageOrigin;
  // Missing parents and cycles both fail here: the parent must be exactly the chain head.
  if (!canonicalEqual(revision.parent, parent)) {
    return err("PERSISTENCE_CORRUPTION", "Revision parent does not match the chain head (missing parent or cycle).");
  }
  const note = body.note;
  if (note.content !== revision.content) {
    return err("PERSISTENCE_CORRUPTION", "Revision postimage content mismatch.");
  }
  if (!canonicalEqual(note.revisions, [...revisions, revision])) {
    return err("PERSISTENCE_CORRUPTION", "Revision postimage history mismatch.");
  }
  const next = [...items];
  next[index] = note;
  return ok({ ...state, memoryNotes: next });
}
export const productionRegistry = required(createReplayRegistry(PRODUCTION_OPERATIONS.map(type => ({
  type, version: "1",
  validate: (payload: JsonObject) => {
    const valid = validateEnvelope(payload);
    if (!valid.ok || payload.encoding === OBJECT_REFERENCE) return valid;
    const semantic = decodeInline(payload);
    return semantic.ok ? validateSemantic(type, semantic.value) : semantic;
  },
  reduce: (state: JsonObject, payload: JsonObject) => {
    const semantic = decodeInline(payload);
    return semantic.ok ? reduceProduction(state, type, semantic.value) : semantic;
  }
}))));

export async function resolveOperation(operation: WalOperation, authority: RecoveryAuthority, objects: PayloadObjects) {
  if (operation.version !== "1" || !PRODUCTION_OPERATIONS.includes(operation.type as ProductionOperationType)) {
    return err("UNSUPPORTED_PERSISTENCE_FORMAT", "Unsupported production operation/version.");
  }
  let decoded;
  if (operation.payload.encoding === OBJECT_REFERENCE) {
    const reference = validateReference(operation.payload);
    if (!reference.ok) return reference;
    decoded = decodeEtherData(await objects.read(authority, reference.value));
  } else decoded = decodeInline(operation.payload);
  if (!decoded.ok) return decoded;
  const valid = validateSemantic(operation.type, decoded.value);
  return valid.ok ? decoded : valid;
}

/**
 * Internal semantic transport only; it does not mutate a live Core. Inline is
 * chosen only if the complete frozen transaction fits; otherwise all bodies are
 * referenced. A second encoding verifies input stability without retaining 128
 * large buffers. Reconciliation still belongs to the frozen coordinator.
 */
export class ProductionWalStore {
  private readonly wal: FsWalStore;
  private readonly objects: PayloadObjects;
  private readonly files: WalIO;
  constructor(private readonly directory: string, private readonly io: DirectoryIO = nodeDirectoryIO,
    files: WalIO = nodeWalIO, private readonly maxActiveWalBytes: number = MAX_ACTIVE_WAL_BYTES) {
    this.wal = new FsWalStore({ directory, registry: productionRegistry }, io, files);
    this.objects = new PayloadObjects(io, files);
    this.files = files;
  }
  async commit(base: CommittedTip, mutationId: MutationId, input: readonly SemanticOperation[]): Promise<Result<InternalCommitResult>> {
    return this.commitOperations(base, mutationId, input);
  }

  /**
   * High-level durable mutation flow (process-restart-safe idempotency):
   * stable mutationId + stable command intent
   *   -> authoritative active-WAL committed-mutation lookup FIRST
   *   -> if already committed with the same intent digest: return that receipt
   *      (no re-preparation, no new random IDs, no new objects)
   *   -> different intent digest under the same mutationId: fail closed
   *   -> only if definitely absent: detached Core execution, exact effect
   *      capture, durable object preparation, WAL commit bound to the stable
   *      intent digest.
   */
  async commitMutation(base: CommittedTip, baseSnapshot: EtherSnapshot, mutationId: MutationId,
    command: ProductionMutationCommand): Promise<Result<InternalCommitResult>> {
    // Accessor-safe validation and canonical copy FIRST; every later step
    // (digest, receipt lookup, preparation) consumes this copy, never the
    // caller's original object.
    const validated = validatedCommand(command);
    if (!validated.ok) return validated;
    const stableCommand = validated.value;
    const intent = intentDigest(stableCommand);
    if (!intent.ok) return intent;
    const found = await this.wal.readCommittedMutation(mutationId);
    if (!found.ok) return found;
    if (found.value) {
      if (!matchesCommittedIntent(stableCommand, found.value.mutation.digest)) {
        return err("PERSISTENCE_CORRUPTION", "Incompatible mutation identity reuse.");
      }
      return ok(found.value);
    }
    const prepared = prepareCoreMutation(baseSnapshot, stableCommand);
    if (!prepared.ok) return prepared;
    return this.commitOperations(base, mutationId, prepared.value.operations, intent.value);
  }

  /**
   * Tranche 6 live-runtime commit outcome. Identical durable flow to
   * commitMutation, plus the prevalidated candidate generation and the exact
   * committed effect set so the caller can publish and reconstruct results
   * without a second execution. For an already-committed receipt the effects
   * are resolved from the active WAL (see resolveCommittedEffects); `after`
   * and `root` are absent there by construction.
   */
  async commitMutationDetailed(base: CommittedTip, baseSnapshot: EtherSnapshot, mutationId: MutationId,
    command: ProductionMutationCommand): Promise<Result<MutationOutcome>> {
    return runAuthorityHeldAdmission({ directory: this.directory, io: this.io, base,
      snapshot: baseSnapshot, mutationId, command }, this.files, this.maxActiveWalBytes, true);
  }

  /**
   * Internal active-WAL envelope observation (Tranche 10). The exact HEAD ->
   * selected `wal-<checkpointDigest>.bin` -> stamp-size read the precommit
   * envelope check performs, together with the CONFIGURED instance envelope
   * (`this.maxActiveWalBytes`, never an independent constant) and the HEAD
   * store identity the precommit exact-frame encoding also needs. Read-only,
   * unlocked, never persisted; the observation itself grants no writer or
   * destructive authority (races remain caught by each operation's own
   * authority verification, exactly as in the precommit path).
   */
  async observeActiveWalEnvelope(): Promise<Result<{ activeWalBytes: number; envelopeBytes: number; storeId: string }>> {
    let activeWalBytes = 0;
    let storeId = "";
    try {
      const headBytes = Buffer.from(await this.io.readBounded(join(this.directory, "HEAD"), PERSISTENCE_LIMITS.headBytes));
      const head = decodeStoreHead(headBytes);
      if (!head.ok) return head;
      storeId = head.value.storeId;
      const walPath = join(this.directory, "wal", `wal-${head.value.checkpoint.digest}.bin`);
      if (await this.io.kind(walPath) === "file") {
        activeWalBytes = (await this.files.stamp(walPath)).size;
      }
    } catch {
      return err("RECOVERY_REQUIRED", "Active WAL envelope check could not read the store.");
    }
    return ok({ activeWalBytes, envelopeBytes: this.maxActiveWalBytes, storeId });
  }

  /**
   * Precommit active-WAL envelope check (Tranche 7). Reads HEAD and the WAL
   * stamp conservatively (unlocked: any concurrent-authority race is caught
   * by the commit's own authority verification) and computes the EXACT
   * prospective frame bytes through the frozen encoder and the same transport
   * plan the commit performs, encoded with the store's real identity fields.
   * The mutation digest placeholder is byte-length-identical to the real one.
   */
  private async assertActiveWalEnvelope(base: CommittedTip, mutationId: MutationId,
    operations: readonly SemanticOperation[]): Promise<Result<undefined>> {
    // Any positive safe integer is a legal envelope: a small envelope simply
    // rejects crossing frames precommit (rotation remains available). The
    // default (MAX_ACTIVE_WAL_BYTES) guarantees restart/rotatability under the
    // frozen working budget; the derivation lives in receiptLedger.ts.
    if (!Number.isSafeInteger(this.maxActiveWalBytes) || this.maxActiveWalBytes <= 0) {
      return err("INVALID_INPUT", "Invalid active WAL envelope.");
    }
    const observation = await this.observeActiveWalEnvelope();
    if (!observation.ok) return observation;
    const segmentBytes = observation.value.activeWalBytes;
    const storeId = observation.value.storeId;
    const plan = planTransport(operations);
    if (!plan.ok) return plan;
    const frameInput = (transport: readonly WalOperation[]) => ({
      storeId, format: { format: WAL_FORMAT, version: WAL_VERSION },
      expectedBase: base, identity: { epochId: base.epochId, txId: (BigInt(base.txId) + 1n).toString() as CommittedTip["txId"] },
      mutation: { mutationId, digest: "0".repeat(64) }, operations: transport, audit: null
    });
    // The commit chooses inline only when the complete frozen transaction
    // fits; otherwise it appends the references transport.
    let exact: ReturnType<typeof encodeWalFrame> | undefined;
    if (plan.value.inlinePossible) {
      const inlineFrame = encodeWalFrame(frameInput(plan.value.inline), productionRegistry);
      if (inlineFrame.ok) exact = inlineFrame;
    }
    if (!exact) exact = encodeWalFrame(frameInput(plan.value.references), productionRegistry);
    if (!exact.ok) return exact;
    if (segmentBytes + exact.value.bytes.byteLength > this.maxActiveWalBytes) {
      return err("RECOVERY_REQUIRED", "The active WAL envelope is exhausted; an explicit rotate() is required before further commits.",
        { reason: "resource-limit", phase: "precommit-validation", activeWalBytes: segmentBytes, envelope: this.maxActiveWalBytes });
    }
    return ok(undefined);
  }

  /**
   * Tranche 7 historical receipt lookup: reconcile a mutation identity
   * against the authoritative cumulative receipt ledger (reclaimed history).
   * The COMPLETE lookup - HEAD observation, required-ledger derivation,
   * receipt lookup and effect resolution - runs under writer authority
   * (Copilot AMBER Finding 3): HEAD and the receipt ledger are observed as
   * one coherent authoritative lineage, and a concurrent rotation necessarily
   * serializes entirely before or entirely after this lookup. A required
   * ledger missing while this authority is held is genuine corruption; a
   * ledger that vanished because another runtime rotated and reclaimed it is
   * impossible inside this window. Same intent digest -> the original
   * committed receipt with effects resolved from the receipt's exact
   * committed operations (OBJECT_REFERENCEs resolve through the immutable
   * payload-object machinery). Conflicting intent -> corruption. Absent ->
   * undefined.
   */
  private async lookupHistoricalMutation(mutationId: MutationId, command: ProductionMutationCommand): Promise<Result<MutationOutcome | undefined>> {
    return withRecoveryAuthority(this.directory, this.io, async authority => {
      const head = authority.head;
      const ledger = await openAuthoritativeReceiptLedger(authority.directory, head.storeId, head.epochId,
        head.checkpoint.checkpointId, this.files);
      if (!ledger.ok) return ledger;
      const reader = ledger.value;
      if (!reader) return ok(undefined);
      const found = await reader.lookup(mutationId);
      if (!found.ok) return found;
      if (!found.value) return ok(undefined);
      const entry = found.value;
      if (!matchesCommittedIntent(command, entry.intentDigest)) {
        return err("PERSISTENCE_CORRUPTION", "Incompatible mutation identity reuse.");
      }
      const effects: SemanticOperation[] = [];
      for (const operation of entry.operations) {
        const semantic = required(await resolveOperation(operation, authority, this.objects));
        effects.push({ type: operation.type as ProductionOperationType, version: "1", payload: semantic });
      }
      const receipt: InternalCommitResult = {
        status: "already-committed",
        identity: { epochId: authority.head.epochId, txId: entry.txId as CommittedTip["txId"], digest: entry.transactionDigest as CommittedTip["digest"] },
        mutation: { mutationId, digest: entry.intentDigest },
        // Ledger v1 records identity/effects only. This invocation cannot infer
        // the original writer's durability capability from historical bytes.
        ...acknowledgmentFor(this.io)
      };
      return ok({ receipt, effects } satisfies MutationOutcome);
    });
  }

  /**
   * Resolve the exact committed effect set of an already-committed mutation
   * from the active WAL of the HEAD lineage (Tranche 6 result
   * reconstruction). Bounded single pass under writer authority; inline and
   * object-referenced bodies resolve through the same production decode path
   * recovery uses. No Core re-execution, no regenerated IDs/timestamps. RAM
   * stays bounded: only the matching transaction's effects are retained.
   */
  async resolveCommittedEffects(mutationId: MutationId): Promise<Result<readonly SemanticOperation[]>> {
    return withRecoveryAuthority(this.directory, this.io, async authority => {
      const headBytes = Buffer.from(await this.io.readBounded(join(authority.directory, "HEAD"), PERSISTENCE_LIMITS.headBytes));
      const head = required(decodeStoreHead(headBytes));
      const checkpoint = await this.io.readBounded(join(authority.directory, "checkpoints", `checkpoint-${head.checkpoint.checkpointId}.bin`),
        PERSISTENCE_LIMITS.checkpointHeaderBytes + 1 + PERSISTENCE_LIMITS.checkpointPayloadBytes);
      required(verifyCheckpoint(checkpoint, head));
      const path = join(authority.directory, "wal", `wal-${head.checkpoint.digest}.bin`);
      const kind = await this.io.kind(path);
      if (kind === "directory") return err("RECOVERY_REQUIRED", "Unsafe WAL path.");
      if (kind !== "file") return err("PERSISTENCE_CORRUPTION", "Committed mutation effects absent from the active WAL.");
      let handle: WalFileHandle | undefined;
      const effects: SemanticOperation[] = [];
      let seen: string | undefined;
      try {
        handle = await this.files.open(path, false);
        const scan = required(await WalFileScan.open(path, handle, head, productionRegistry, this.files,
          { mode: "authority-held", verifyAuthority: authority.verify }));
        let cursor = scan.cursor();
        do {
          const batch = required(await scan.next(cursor));
          cursor = batch.continuation;
          for (const tx of batch.transactions) {
            if (tx.mutation.mutationId !== mutationId) continue;
            if (seen !== undefined && tx.identity.txId !== seen) {
              return err("PERSISTENCE_CORRUPTION", "Mutation identity reused by distinct committed transactions.");
            }
            seen = tx.identity.txId;
            for (const operation of tx.operations) {
              const semantic = required(await resolveOperation(operation, authority, this.objects));
              effects.push({ type: operation.type as ProductionOperationType, version: "1", payload: semantic });
            }
          }
        } while (!cursor.ended);
      } finally {
        if (handle) await handle.close();
      }
      if (seen === undefined || effects.length === 0) {
        return err("PERSISTENCE_CORRUPTION", "Committed mutation effects absent from the active WAL.");
      }
      return ok(effects);
    });
  }

  private async commitOperations(base: CommittedTip, mutationId: MutationId, input: readonly SemanticOperation[],
    mutationDigest?: string): Promise<Result<InternalCommitResult>> {
    if (!base || !parseTransactionSequenceId(base.txId).ok) return err("INVALID_INPUT", "Invalid exact transaction base.");
    if (!input.length || input.length > WAL_LIMITS.operations) return err("INVALID_INPUT", "Invalid production operation count.");
    const capturedBase = { ...base };
    const captured = input.map(op => ({ ...op }));
    // One transport planner (shared with the precommit envelope check) picks
    // the exact inline-vs-references decision for this transaction.
    const plan = planTransport(captured);
    if (!plan.ok) return plan;
    const { inline, references, inlinePossible } = plan.value;
    // This new production operation convention binds semantic bytes, not transport choice.
    const intent = encodeEtherData(references);
    if (!intent.ok) return intent;
    // The mutation digest represents the caller's STABLE input at this API
    // boundary (pre-preparation command intent via commitMutation, or the
    // exact stable operation set via commit); the transaction digest continues
    // to bind the exact prepared effects.
    const mutation = { mutationId, digest: mutationDigest ?? digestBytes(intent.value) };
    const check = (operations: readonly WalOperation[]) => encodeWalFrame({
      storeId: "preparation", format: { format: "ether.wal", version: "1" },
      expectedBase: capturedBase, identity: { epochId: capturedBase.epochId, txId: (BigInt(capturedBase.txId) + 1n).toString() as CommittedTip["txId"] },
      mutation, operations, audit: null
    }, productionRegistry);
    const operations = inlinePossible && check(inline).ok ? inline : references;
    const valid = check(operations); if (!valid.ok) return valid;
    if (operations === references) {
      const installed = await withRecoveryAuthority(this.directory, this.io, async authority => {
        for (let i = 0; i < captured.length; i++) {
          const bytes = encodeEtherData(captured[i]!.payload);
          if (!bytes.ok) return bytes;
          if (digestBytes(bytes.value) !== references[i]!.payload.digest) return err("INVALID_INPUT", "Semantic input changed during preparation.");
          await this.objects.install(authority, bytes.value);
        }
        return ok(undefined);
      });
      if (!installed.ok) return installed;
    }
    return this.wal.commit({ expectedBase: capturedBase, mutation, operations });
  }
}

export function validateCandidate(state: JsonObject, userId: string): Result<EtherSnapshot> {
  const snapshot = hydrateSnapshot(state, userId, { allowV04: true });
  if (!snapshot.ok) return snapshot;
  const canonical = snapshotData(snapshot.value);
  return canonical.ok ? snapshot : canonical;
}
