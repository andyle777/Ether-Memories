/**
 * Deterministic Core mutation preparation (structural detachment + exact capture).
 *
 * canonical committed StateRoot/snapshot
 *   -> construct a fresh ephemeral detached Core internally (no caller Core
 *      reference, no storage, no callbacks, no durable writes)
 *   -> import the base persisted snapshot
 *   -> snapshot the persisted BEFORE state
 *   -> execute the actual existing Core mutation ONCE (all FoundationLinker
 *      policy, generated IDs, conflict resolution and timestamps happen inside
 *      Core, exactly as in live operation)
 *   -> snapshot the persisted AFTER state
 *   -> derive the complete deterministic persisted effect set (notes, diary,
 *      graph nodes, graph edges, identity)
 *   -> WAL that effect set; replay applies the explicit effects only.
 *
 * Isolation is structural: prepareCoreMutation accepts only immutable data
 * (an EtherSnapshot and a plain command object), so no call path can mutate a
 * published canonical Core. The reducer never reconstructs Core policy: if
 * Core retained an existing user edge instead of creating a linker edge, the
 * effect set contains no invented edge.
 *
 * Core may generate values at mutation time (linker edge IDs, note IDs,
 * timestamps). They are generated exactly once, here, and become explicit
 * transaction semantic data. The stable caller intent is the COMMAND; its
 * canonical digest is the mutation intent digest used for durable
 * committed-mutation reconciliation, computed BEFORE any random value exists.
 * The transaction digest continues to bind the exact prepared effects.
 */

import type { EtherSnapshot, MemoryNote, NoteLineageOrigin, GraphEdgeTemporalInput } from "../types/index.js";
import type { SemanticOperation } from "./productionOperations.js";
import { err, ok, type Result } from "../utils/result.js";
import { EtherMemoriesCore } from "../core/EtherMemories.js";

import { prepareSnapshot, commitSnapshot, DETACHED_PREPARATION_CORE } from "../core/snapshotPreparation.js";
import type { AddNoteInput, ReviseNoteInput, UpdateNoteInput } from "../core/MemoryNotes.js";
import type { AddDiaryInput, DiaryEntryPatch } from "../core/DiarySystem.js";
import { encodeEtherData, decodeEtherData } from "./etherData.js";
import { digestBytes } from "./payloadObjects.js";

import { computeRevisionId } from "./productionOperations.js";
import { MAX_NOTE_REVISIONS } from "../core/snapshotPreparation.js";
import { STORE_SCHEMA_VERSION_V04 } from "../version.js";

/** Stable, pre-execution caller intent. Contains no Core-generated values. */
export type ProductionMutationCommand =
  | { readonly kind: "note.put"; readonly input: AddNoteInput }
  | { readonly kind: "note.update"; readonly id: string; readonly patch: UpdateNoteInput }
  | { readonly kind: "note.revise"; readonly id: string; readonly patch: ReviseNoteInput }
  | { readonly kind: "note.promote"; readonly id: string }
  | { readonly kind: "note.remove"; readonly id: string }
  | { readonly kind: "diary.put"; readonly input: AddDiaryInput }
  | { readonly kind: "diary.update"; readonly id: string; readonly patch: DiaryEntryPatch }
  | { readonly kind: "diary.remove"; readonly id: string }
  | { readonly kind: "graph-edge.put"; readonly id: string; readonly source: string; readonly target: string;
    readonly relationship: string; readonly data: Record<string, unknown>;
    /** T3: optional atomic create+annotate; validated in detached execution. */
    readonly temporal?: GraphEdgeTemporalInput }
  | { readonly kind: "graph-edge.temporal"; readonly id: string;
    /** T3: complete replacement annotation, or explicit null to clear to unknown. */
    readonly temporal: GraphEdgeTemporalInput | null };

export interface PreparedMutation {
  readonly operations: readonly SemanticOperation[];
  /** The detached execution result as plain data; never aliases a live Core. */
  readonly after: EtherSnapshot;
}

/** Canonical persisted projection: Dates become ISO strings, undefined drops. */
function project(value: unknown): unknown {
  if (value instanceof Date) return value.toISOString();
  if (Array.isArray(value)) return value.map(project);
  if (value && typeof value === "object" && Object.getPrototypeOf(value) === Object.prototype) {
    const out: Record<string, unknown> = {};
    for (const key of Object.keys(value).sort()) {
      const projected = project((value as Record<string, unknown>)[key]);
      if (projected === undefined) continue;
      // defineProperty keeps dangerous names ("__proto__") as own data
      // properties; assignment would silently set the prototype instead.
      Object.defineProperty(out, key, { value: projected, writable: true, enumerable: true, configurable: true });
    }
    return out;
  }
  return value;
}

function signature(value: unknown): Result<string> {
  const encoded = encodeEtherData(project(value));
  return encoded.ok ? ok(Buffer.from(encoded.value).toString("utf8")) : encoded;
}

/**
 * Accessor-safe command validation and canonical snapshot.
 *
 * The command must belong to the established production plain-data domain
 * BEFORE it is hashed, prepared or dispatched: encodeEtherData inspects own
 * property descriptors BEFORE any value is read, so getters/setters, symbol
 * keys, sparse arrays, unsupported prototypes, cycles, undefined, NaN and
 * non-finite numbers are all rejected WITHOUT ever invoking user code. The
 * canonical bytes are then decoded into a fresh plain-data copy; that copy —
 * not the caller's original object — is what is digested and executed, so a
 * caller cannot change intent between validation and preparation.
 */
export function canonicalCommandBytes(command: ProductionMutationCommand): Result<Uint8Array> {
  if (!command || typeof command !== "object") return err("INVALID_INPUT", "Invalid mutation command.");
  return encodeEtherData(command);
}

/** The stable, validated plain-data copy of a mutation command. */
export function validatedCommand(command: ProductionMutationCommand): Result<ProductionMutationCommand> {
  const bytes = canonicalCommandBytes(command);
  if (!bytes.ok) return bytes;
  const decoded = decodeEtherData(bytes.value);
  if (!decoded.ok) return decoded;
  const copy = decoded.value as unknown as ProductionMutationCommand;
  if (!copy || typeof copy !== "object" || typeof (copy as { kind?: unknown }).kind !== "string") {
    return err("INVALID_INPUT", "Invalid mutation command.");
  }
  return ok(Object.freeze(copy));
}

export function intentDigest(command: ProductionMutationCommand): Result<string> {
  const bytes = canonicalCommandBytes(command);
  return bytes.ok ? ok(digestBytes(bytes.value)) : bytes;
}

/**
 * Only committed-history lookup may use this legacy identity. v0.7 promotion
 * and ordinary status-active updates were byte-identical; their originating
 * method cannot be inferred. Fresh promotion always commits note.promote.
 * Require the exact new command shape so extra claims cannot gain an alias.
 */
export function matchesCommittedIntent(command: ProductionMutationCommand, digest: string): boolean {
  const current = intentDigest(command);
  if (current.ok && current.value === digest) return true;
  if (command.kind !== "note.promote" || Object.keys(command).sort().join(",") !== "id,kind") return false;
  const legacy = intentDigest({ kind: "note.update", id: command.id, patch: { status: "active" } });
  return legacy.ok && legacy.value === digest;
}

interface Item { readonly id: string }

function diffById<T extends Item>(before: readonly T[], after: readonly T[],
  put: (item: T) => SemanticOperation, remove: (id: string) => SemanticOperation): Result<SemanticOperation[]> {
  const operations: SemanticOperation[] = [];
  const beforeMap = new Map(before.map(item => [item.id, item]));
  const afterMap = new Map(after.map(item => [item.id, item]));
  for (const id of [...beforeMap.keys()].sort()) {
    if (!afterMap.has(id)) operations.push(remove(id));
  }
  for (const id of [...afterMap.keys()].sort()) {
    const item = afterMap.get(id)!;
    const previous = beforeMap.get(id);
    if (previous) {
      const a = signature(previous), b = signature(item);
      if (!a.ok) return a;
      if (!b.ok) return b;
      if (a.value === b.value) continue;
    }
    operations.push(put(item));
  }
  return ok(operations);
}

const notePut = (note: Item): SemanticOperation => ({ type: "ether.note.put", version: "1", payload: project(note) });
const noteRemove = (id: string): SemanticOperation => ({ type: "ether.note.remove", version: "1", payload: { id } });
const diaryPut = (entry: Item): SemanticOperation => ({ type: "ether.diary.put", version: "1", payload: project(entry) });
const diaryRemove = (id: string): SemanticOperation => ({ type: "ether.diary.remove", version: "1", payload: { id } });
const nodePut = (node: Item): SemanticOperation => ({ type: "ether.graph-node.put", version: "1", payload: project(node) });
const nodeRemove = (id: string): SemanticOperation => ({ type: "ether.graph-node.remove", version: "1", payload: { id } });
const edgePut = (edge: Item): SemanticOperation => ({ type: "ether.graph-edge.put", version: "1", payload: project(edge) });
const edgeRemove = (id: string): SemanticOperation => ({ type: "ether.graph-edge.remove", version: "1", payload: { id } });

/** Executes the real Core mutator once on the detached Core. */
function executeCommand(core: EtherMemoriesCore, command: ProductionMutationCommand): Result<unknown> {
  switch (command.kind) {
    case "note.put": return core.addMemory(command.input);
    case "note.update": return core.updateMemory(command.id, command.patch);
    case "note.revise": return core.updateMemory(command.id, { content: command.patch.content, allowPinnedEdit: command.patch.allowPinnedEdit });
    case "note.promote": return core.promoteCandidate(command.id);
    case "note.remove": return core.deleteMemory(command.id);
    case "diary.put": return core.addDiaryEntry(command.input);
    case "diary.update": return core.updateDiary(command.id, command.patch);
    case "diary.remove": return core.deleteDiary(command.id);
    case "graph-edge.put": {
      // T3: atomic create+annotate in ONE detached execution. If annotation
      // validation fails, preparation aborts and NOTHING is committed.
      const added = core.graph.addEdgeWithId(command.id, command.source, command.target, command.relationship, command.data);
      if (!added.ok) return added;
      if (command.temporal !== undefined) return core.setGraphEdgeTemporal(command.id, command.temporal);
      return added;
    }
    case "graph-edge.temporal": return core.setGraphEdgeTemporal(command.id, command.temporal);
  }
}

type Persisted = { memoryNotes: Item[]; diary: Item[]; identity: unknown; graph: { nodes: Item[]; edges: Item[] } };

/** T1 pre-commit revision planning: policy gates evaluated before any effect capture. */
interface RevisionPlan {
  readonly revisionId: string;
  readonly parent: string | NoteLineageOrigin;
  readonly content: string;
}

function planRevision(base: EtherSnapshot, command: { readonly kind: "note.revise"; readonly id: string; readonly patch: ReviseNoteInput }): Result<RevisionPlan> {
  const note = base.memoryNotes.find(n => n.id === command.id);
  if (!note) return err("NOT_FOUND", `Memory note not found: ${command.id}`);
  if (note.pinned && !command.patch.allowPinnedEdit) {
    return err("CONFLICT", "Pinned memory cannot be edited without allowPinnedEdit=true.");
  }
  const content = command.patch.content?.trim();
  if (!content) return err("INVALID_INPUT", "Memory content cannot be empty.");
  const revisions = note.revisions ?? [];
  const lineageOrigin: NoteLineageOrigin = note.lineageOrigin ?? { kind: "created" };
  // C5 ordering: expectedRevisionId validation precedes no-op evaluation, so a stale
  // guard is always reported as CONFLICT even when the content would be a no-op.
  if (command.patch.expectedRevisionId !== undefined) {
    const head = revisions.length ? revisions[revisions.length - 1]!.revisionId : undefined;
    if (head !== command.patch.expectedRevisionId) {
      return err("CONFLICT", "expectedRevisionId does not match the current revision head.", { reason: "stale-expected-revision" });
    }
  }
  if (content === note.content) return err("INVALID_INPUT", "Revision would not change semantic content; no revision is created.");
  if (revisions.length >= MAX_NOTE_REVISIONS) {
    return err("CONFLICT", `Note revision capacity (${MAX_NOTE_REVISIONS}) reached; no silent eviction.`, { reason: "revision-capacity" });
  }
  const parent = revisions.length ? revisions[revisions.length - 1]!.revisionId : lineageOrigin;
  const revisionId = computeRevisionId(command.id, parent, content);
  if (!revisionId.ok) return revisionId;
  if (revisions.some(r => r.revisionId === revisionId.value)) {
    return err("CONFLICT", "This revision is already recorded at the chain head; duplicate semantic history is rejected.", { reason: "duplicate-revision" });
  }
  return ok({ revisionId: revisionId.value, parent, content });
}

/**
 * Detached preparation. The base is immutable snapshot data; the ephemeral
 * Core is constructed internally with no storage and no callbacks, so the
 * caller has no reference capable of mutating any live canonical Core.
 */
export function prepareCoreMutation(base: EtherSnapshot, command: ProductionMutationCommand): Result<PreparedMutation> {
  if (!base || typeof base !== "object") return err("INVALID_INPUT", "Invalid committed base snapshot.");
  // Accessor-safe validation first; preparation consumes the validated
  // plain-data copy, never the caller's original object.
  const validated = validatedCommand(command);
  if (!validated.ok) return validated;
  const stableCommand = validated.value;
  const isV04 = base.schemaVersion === STORE_SCHEMA_VERSION_V04;
  // T1 pre-commit policy gates, before any Core execution or effect capture.
  if (stableCommand.kind === "note.revise" && !isV04) {
    return err("INVALID_INPUT", "Revision semantics require a v0.4 store; this store is v0.3 legacy mode.");
  }
  if (stableCommand.kind === "note.update" && isV04 && stableCommand.patch.content !== undefined) {
    const existing = base.memoryNotes.find(n => n.id === stableCommand.id);
    if (existing && stableCommand.patch.content.trim() !== existing.content) {
      return err("CONFLICT", "Altering the semantic content of an existing v0.4 note requires note.revise; v1 note.put is fail-closed here.");
    }
  }
  // T2 pre-commit gate: diary event-time semantics are never persisted into a
  // v0.3 store. Any presence of the eventAt key (instant string or explicit
  // null clear) is rejected before Core execution; omitted stays omitted.
  if (!isV04 && (stableCommand.kind === "diary.put" || stableCommand.kind === "diary.update")) {
    const carriesEventSemantics = stableCommand.kind === "diary.put"
      ? stableCommand.input.eventAt !== undefined
      : stableCommand.patch.eventAt !== undefined;
    if (carriesEventSemantics) {
      return err("INVALID_INPUT", "Diary event-time semantics require a v0.4 store; this store is v0.3 legacy mode.");
    }
  }
  // T3 pre-commit gate: temporal graph semantics are never persisted into a
  // v0.3 store, mirroring the diary event-time matrix. Annotation commands and
  // create+annotate puts are rejected before any Core execution.
  if (!isV04 && stableCommand.kind === "graph-edge.temporal") {
    return err("INVALID_INPUT", "Temporal graph semantics require a v0.4 store; this store is v0.3 legacy mode.");
  }
  if (!isV04 && stableCommand.kind === "graph-edge.put" && stableCommand.temporal !== undefined) {
    return err("INVALID_INPUT", "Temporal graph semantics require a v0.4 store; this store is v0.3 legacy mode.");
  }
  const revisionPlan = stableCommand.kind === "note.revise" ? planRevision(base, stableCommand) : undefined;
  if (revisionPlan && !revisionPlan.ok) return revisionPlan;
  // Fresh ephemeral detached Core: no storagePath/storage, no callbacks.
  // T2: the base store's schema is threaded explicitly so the real Core
  // mutation executes under the same schema permission as the durable path.
  // T3: the internal marker exempts this already-guard-validated executor from
  // the direct-caller v0.4 content gate (revision planning happened above).
  const core = new EtherMemoriesCore({ userId: base.identity.userId, schemaVersion: base.schemaVersion });
  (core as unknown as Record<symbol, unknown>)[DETACHED_PREPARATION_CORE] = true;
  const prepared = prepareSnapshot(base, base.identity.userId, { allowV04: isV04 });
  if (!prepared.ok) return prepared;
  commitSnapshot(core, prepared.value);
  const before = project(core.exportData()) as Persisted;
  const outcome = executeCommand(core, stableCommand);
  if (!outcome.ok) return outcome;
  const after = { ...core.exportData(), schemaVersion: base.schemaVersion };
  if (isV04) {
    // The postimage snapshot must satisfy v0.4 note shape exactly like the WAL effects.
    const beforeIds = new Set(base.memoryNotes.map(n => n.id));
    after.memoryNotes = after.memoryNotes.map(n => beforeIds.has(n.id) ? n
      : { ...n, revisions: [], lineageOrigin: { kind: "created" as const } });
  }
  const afterPersisted = project(after) as Persisted;
  const notes = diffById(before.memoryNotes, afterPersisted.memoryNotes, notePut, noteRemove);
  if (!notes.ok) return notes;
  let noteOps = notes.value;
  if (isV04) {
    // New v0.4 notes carry an honest lineage origin and an empty revision history.
    const beforeIds = new Set(before.memoryNotes.map(n => n.id));
    noteOps = noteOps.map(op => op.type === "ether.note.put" && !beforeIds.has((op.payload as Item).id)
      ? { ...op, payload: { ...(op.payload as Record<string, unknown>), revisions: [], lineageOrigin: { kind: "created" } } }
      : op);
  }
  if (revisionPlan?.ok) {
    // Replace the target note's put effect with the atomic ether.note.revise effect:
    // revision append + current-state postimage travel in ONE WAL operation.
    const plan = revisionPlan.value;
    const revisionDate = new Date();
    const revisionRecord = { revisionId: plan.revisionId, parent: plan.parent, content: plan.content, createdAt: revisionDate.toISOString() };
    const target = stableCommand as { readonly id: string };
    const idx = noteOps.findIndex(op => op.type === "ether.note.put" && (op.payload as Item).id === target.id);
    if (idx < 0) return err("INVALID_INPUT", "Revision produced no note effect.");
    const putPayload = noteOps[idx]!.payload as Record<string, unknown>;
    const postimage = { ...putPayload, revisions: [...((putPayload.revisions as unknown[]) ?? []), revisionRecord] };
    const reviseOp: SemanticOperation = { type: "ether.note.revise", version: "1",
      payload: project({ noteId: target.id, revision: revisionRecord, note: postimage }) };
    noteOps = [...noteOps.slice(0, idx), reviseOp, ...noteOps.slice(idx + 1)];
    // The published post-state snapshot carries the same appended revision.
    after.memoryNotes = after.memoryNotes.map(n => n.id === target.id
      ? { ...n, content: plan.content, revisions: [...(n.revisions ?? []), { revisionId: plan.revisionId, parent: plan.parent, content: plan.content, createdAt: revisionDate }] }
      : n);
  }
  const diary = diffById(before.diary, afterPersisted.diary, diaryPut, diaryRemove);
  if (!diary.ok) return diary;
  const edges = diffById(before.graph.edges, afterPersisted.graph.edges, edgePut, edgeRemove);
  if (!edges.ok) return edges;
  const nodes = diffById(before.graph.nodes, afterPersisted.graph.nodes, nodePut, nodeRemove);
  if (!nodes.ok) return nodes;
  // Deterministic order: edge removals, node removals, node puts (so edge
  // endpoints exist), then edge puts. Removes precede puts so a replaced
  // object never conflicts with its own prior state.
  const operations: SemanticOperation[] = [
    ...noteOps,
    ...diary.value,
    ...edges.value.filter(op => op.type === "ether.graph-edge.remove"),
    ...nodes.value.filter(op => op.type === "ether.graph-node.remove"),
    ...nodes.value.filter(op => op.type === "ether.graph-node.put"),
    ...edges.value.filter(op => op.type === "ether.graph-edge.put")
  ];
  const identityBefore = signature(before.identity), identityAfter = signature(afterPersisted.identity);
  if (!identityBefore.ok) return identityBefore;
  if (!identityAfter.ok) return identityAfter;
  if (identityBefore.value !== identityAfter.value) {
    operations.push({ type: "ether.identity.put", version: "1", payload: afterPersisted.identity as Record<string, unknown> });
  }
  if (operations.length === 0) return err("INVALID_INPUT", "Mutation produced no deterministic effects.");
  return ok({ operations, after });
}
