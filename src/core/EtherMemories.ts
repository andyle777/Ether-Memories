import type {
  BuildMemoryContextInput, BuildMemoryContextV2Input, DiaryEntry, DiaryEventTimeQuery, EtherSnapshot, MemoryContext, MemoryContextV2, MemoryNote,
  UserIdentity, MindGraphNode, MindGraphEdge, GraphAtTimeQuery, GraphAtTimeResult,
  GraphEdgeTemporalInput, GraphEvidenceRef, GraphEvidenceRefInput
} from "../types/index.js";
import { err, ok, type Result } from "../utils/result.js";
import { FsJsonStorage } from "../utils/persistence.js";
import { MemoryNotes, type AddNoteInput } from "./MemoryNotes.js";
import { DiarySystem, type AddDiaryInput, type DiaryEntryPatch } from "./DiarySystem.js";
import { cloneDiaryEntry, queryDiaryEntriesByEventTime } from "./diaryEventTime.js";
import { MindGraphManager } from "./MindGraph.js";
import { MemoryRetriever } from "./MemoryRetriever.js";
import { FoundationLinker } from "./FoundationLinker.js";
import { CondensationEngine } from "./CondensationEngine.js";
import { MemoryContextBuilder } from "./MemoryContext.js";
import type { StoragePort } from "../types/index.js";
import { LIBRARY_VERSION, STORE_SCHEMA_VERSION, STORE_SCHEMA_VERSION_V04, isSupportedStoreSchema, type StoreSchemaVersion } from "../version.js";
import { cloneValue } from "../utils/clone.js";
import { preparePortableImport, type PortableImportInput, type PortableImportLimits } from "../adapters/portableImport.js";
import type { PortableImportReceipt } from "../types/index.js";
import { prepareSnapshot, commitSnapshot, DETACHED_PREPARATION_CORE } from "./snapshotPreparation.js";
import type { MemoryExplanation, MemoryHealthReport, MemoryInspectionOptions } from "../types/index.js";
import { explainMemory, inspectMemoryHealth } from "./memoryInspection.js";
import type { DreamSelector, DreamCyclePreviewOptions, DreamPlan } from "../types/dreamPlan.js";
import { previewDreamCycle } from "./dreamPlan.js";
import type { DreamCycleResult } from "../types/dreamAnalysis.js";
import { runDreamCycle } from "./dreamExecution.js";
import { normalizeTemporalInput, resolveEvidenceRef, type GraphEvidenceResolver } from "./graphTemporal.js";
import { queryGraphAtTime as runTemporalGraphQuery } from "./graphQuery.js";
import { buildMemoryContextV2 as runFusionV2 } from "./contextFusionV2.js";
import {
  createEvidenceBridgeV2 as createBoundEvidenceBridgeV2, fingerprintSnapshot, type EvidenceBridgeV2
} from "../adapters/evidenceBridgeV2.js";

type EtherMemoriesBaseOptions = {
  userId: string;
  displayName?: string;
  preferences?: Record<string, unknown>;
  /**
   * T2 (v0.9.0): EXPLICIT store schema for standalone Core use. Absent means
   * v0.3 legacy mode (unchanged protected default; exportData keeps emitting
   * v0.3 and the legacy import path stays v0.3-only per the T0 reader matrix).
   * Diary event-time semantics are rejected on v0.3 before write and require
   * this explicit v0.4 opt-in. This never converts an existing store in place.
   */
  schemaVersion?: StoreSchemaVersion;
};
export type EtherMemoriesOptions = EtherMemoriesBaseOptions & (
  | { storage?: StoragePort; storagePath?: never }
  | { storagePath: string; storage?: never }
  | { storage?: never; storagePath?: never }
);

export class EtherMemoriesCore {
  readonly notes = new MemoryNotes();
  readonly diary = new DiarySystem();
  readonly graph = new MindGraphManager();
  readonly identity: UserIdentity;
  readonly retriever: MemoryRetriever;
  readonly linker: FoundationLinker;
  readonly condensation: CondensationEngine;
  readonly storage?: StoragePort;
  /** T2: explicit store schema (default v0.3 legacy, protected). */
  readonly schemaVersion: StoreSchemaVersion;

  constructor(private readonly options: EtherMemoriesOptions) {
    const schemaVersion = options.schemaVersion ?? STORE_SCHEMA_VERSION;
    if (!isSupportedStoreSchema(schemaVersion)) throw new TypeError("Unsupported store schema.");
    this.schemaVersion = schemaVersion;
    this.identity = {
      userId: options.userId,
      displayName: options.displayName,
      createdAt: new Date(),
      lastActive: new Date(),
      preferences: cloneValue(options.preferences ?? {})
    };
    this.retriever = new MemoryRetriever(
      () => this.notes.valuesUnsafe(),
      () => this.diary.valuesUnsafe(),
      this.graph,
      () => this.notes.revision,
      () => this.diary.revision
    );
    this.linker = new FoundationLinker(this.graph);
    this.condensation = new CondensationEngine(input => {
      const result = this.addMemory(input);
      return result.ok ? result.value : undefined;
    });
    if (options.storagePath && options.storage) throw new TypeError("storage and storagePath are mutually exclusive.");
    this.storage = options.storage ?? (options.storagePath ? new FsJsonStorage(options.storagePath) : undefined);
  }

  touch(): void { this.identity.lastActive = new Date(); }

  explainMemory(id: string, options?: MemoryInspectionOptions): Result<MemoryExplanation> {
    return explainMemory(this.notes, this.graph, id, options);
  }

  inspectMemoryHealth(options?: MemoryInspectionOptions): Result<MemoryHealthReport> {
    return inspectMemoryHealth(this.notes, this.graph, options);
  }

  previewDreamCycle(selector: DreamSelector, options?: DreamCyclePreviewOptions): Result<DreamPlan> {
    return previewDreamCycle(this.notes, this.graph, selector, options);
  }

  runDreamCycle(plan: DreamPlan): Result<DreamCycleResult> {
    return runDreamCycle(this.notes, this.graph, plan);
  }

  addMemory(input: AddNoteInput): Result<MemoryNote> {
    const result = this.notes.add(input);
    if (result.ok) { this.linker.linkNote(result.value); this.touch(); }
    return result;
  }

  addDiaryEntry(input: AddDiaryInput): Result<DiaryEntry> {
    // T2 fail-closed gate: new event semantics are never persisted into a
    // v0.3 store; they require the explicit v0.4 opt-in.
    if (input.eventAt !== undefined && this.schemaVersion !== STORE_SCHEMA_VERSION_V04) {
      return err("INVALID_INPUT", "Diary event-time semantics require an explicit v0.4 store; this Core is in v0.3 legacy mode.");
    }
    const result = this.diary.add(input);
    if (result.ok) { this.linker.linkDiary(result.value); this.touch(); }
    return result;
  }

  updateMemory(id: string, patch: Parameters<MemoryNotes["update"]>[1]): Result<MemoryNote> {
    // T3 adjacent-guard repair (owner-authorized): on an explicit v0.4 Core a
    // semantic content change must not bypass T1 revision requirements (T0: a v1
    // note.put altering semantic content of an existing v0.4 note is fail-closed).
    // Mirrors the durable preparation guard; same-content no-ops and lifecycle-only
    // updates remain allowed. The default v0.3 legacy path is unchanged.
    if (this.schemaVersion === STORE_SCHEMA_VERSION_V04 && patch.content !== undefined
      && !(this as unknown as Record<symbol, unknown>)[DETACHED_PREPARATION_CORE]) {
      const existing = this.notes.get(id);
      if (existing.ok && patch.content.trim() !== existing.value.content) {
        return err("CONFLICT", "Altering the semantic content of an existing v0.4 note requires the revision path; direct Core content updates are fail-closed here.");
      }
    }
    const result = this.notes.update(id, patch);
    if (result.ok) { this.linker.linkNote(result.value); this.touch(); }
    return result;
  }

  deleteMemory(id: string): Result<void> {
    const result = this.notes.delete(id);
    if (result.ok) { this.linker.removeNote(id); this.touch(); }
    return result;
  }

  promoteCandidate(id: string): Result<MemoryNote> {
    const result = this.notes.promoteCandidate(id);
    if (result.ok) { this.linker.linkNote(result.value); this.touch(); }
    return result;
  }

  purgeExpired(forcePinned = false): number {
    const now = Date.now();
    const ids = this.notes.valuesUnsafe()
      .filter(note => note.expiresAt && note.expiresAt.getTime() <= now && (!note.pinned || forcePinned))
      .map(note => note.id);
    for (const id of ids) this.deleteMemory(id);
    return ids.length;
  }

  updateDiary(id: string, patch: DiaryEntryPatch): Result<DiaryEntry> {
    if (patch.eventAt !== undefined && this.schemaVersion !== STORE_SCHEMA_VERSION_V04) {
      return err("INVALID_INPUT", "Diary event-time semantics require an explicit v0.4 store; this Core is in v0.3 legacy mode.");
    }
    const result = this.diary.update(id, patch);
    if (result.ok) { this.linker.linkDiary(result.value); this.touch(); }
    return result;
  }

  /** T2: bounded half-open [from, to) event-time range query over known claims. */
  queryDiaryByEventTime(query: DiaryEventTimeQuery): Result<DiaryEntry[]> {
    return queryDiaryEntriesByEventTime(this.diary.valuesUnsafe(), query);
  }

  /** T3: read-only resolution of local evidence sources over this Core's current state. */
  private evidenceResolver(): GraphEvidenceResolver {
    return {
      resolveNote: id => this.notes.valuesUnsafe().find(n => n.id === id),
      resolveDiary: id => this.diary.valuesUnsafe().find(d => d.id === id),
      resolveEdge: id => this.graph.getAllEdges().find(e => e.id === id)
    };
  }

  /**
   * T3: replace the complete temporal annotation of one existing directed edge
   * (or clear it back to unknown with null). Validated and normalized through
   * the single shared temporal policy against the ACTUAL current state;
   * evidence references resolve real local sources only. Requires the explicit
   * v0.4 opt-in — a v0.3 legacy Core fails closed. Edge identity, endpoints,
   * relationship and data are preserved; no replacement edge is created.
   */
  setGraphEdgeTemporal(edgeId: string, temporal: GraphEdgeTemporalInput | null): Result<MindGraphEdge> {
    if (typeof edgeId !== "string" || !edgeId) return err("INVALID_INPUT", "A graph edge identity is required.");
    if (this.schemaVersion !== STORE_SCHEMA_VERSION_V04) {
      return err("INVALID_INPUT", "Temporal graph semantics require an explicit v0.4 store; this Core is in v0.3 legacy mode.");
    }
    const existing = this.graph.getAllEdges().find(e => e.id === edgeId);
    if (!existing) return err("NOT_FOUND", `Graph edge not found: ${edgeId}`);
    if (temporal === null) return this.graph.setEdgeTemporal(edgeId, null);
    const normalized = normalizeTemporalInput(temporal, this.evidenceResolver(), edgeId);
    if (!normalized.ok) return normalized;
    return this.graph.setEdgeTemporal(edgeId, normalized.value);
  }

  /**
   * T3: bounded deterministic as-of traversal over the current generation.
   * Read-only: never mutates state, WAL, receipts or timestamps. Only
   * "supported" temporal edges participate in accepted paths; other evaluated
   * edges appear as bounded diagnostics. Available on any schema (v0.3 state
   * simply has no annotations, so every edge classifies as unknown).
   */
  queryGraphAtTime(input: GraphAtTimeQuery): Result<GraphAtTimeResult> {
    return runTemporalGraphQuery({
      nodes: this.graph.getAllNodes(),
      edges: this.graph.getAllEdges(),
      resolver: this.evidenceResolver()
    }, input);
  }

  /**
   * T3: construct one typed local evidence reference against the current state.
   * The digest is recomputed from the resolved local source; callers never
   * reproduce internal hashing logic. Self-reference and temporal-edge
   * dependency are enforced when the reference is used in an annotation.
   */
  buildGraphEvidenceRef(input: GraphEvidenceRefInput): Result<GraphEvidenceRef> {
    return resolveEvidenceRef(input, this.evidenceResolver());
  }

  deleteDiary(id: string): Result<void> {
    const result = this.diary.delete(id);
    if (result.ok) { this.linker.removeDiary(id); this.touch(); }
    return result;
  }

  queryMemories(text: string, options?: Parameters<MemoryRetriever["query"]>[1]): Result<MemoryNote[]> {
    return ok(this.retriever.query(text, options).map(x => cloneNote(x.memory)));
  }

  queryMemoriesDetailed(text: string, options?: Parameters<MemoryRetriever["query"]>[1]) {
    return ok(this.retriever.query(text, options).map(x => ({
      ...x,
      memory: cloneNote(x.memory),
      matchedBy: [...x.matchedBy],
      evidence: cloneRetrievalEvidence(x.evidence),
      graphEvidence: x.graphEvidence ? { ...x.graphEvidence, path: x.graphEvidence.path.map(p => ({ ...p })) } : undefined
    })));
  }

  buildMemoryContext(input: BuildMemoryContextInput): Result<MemoryContext> {
    try {
      return ok(new MemoryContextBuilder(
        LIBRARY_VERSION, this.identity.userId, this.identity.displayName,
        this.retriever, this.graph, () => this.notes.valuesUnsafe(), () => this.diary.valuesUnsafe()
      ).build(input));
    } catch (e) {
      return err("INVALID_INPUT", e instanceof Error ? e.message : "Unable to build memory context.");
    }
  }

  /**
   * T4: additive opt-in deterministic retrieval fusion v2 over ONE synchronous
   * consistent view of the current state. Read-only: no WAL, storage, identity
   * touch or host calls; no hidden Date.now (asOf is required). The v1 context
   * builder and all v1 behavior are unchanged.
   */
  buildMemoryContextV2(input: BuildMemoryContextV2Input): Result<MemoryContextV2> {
    return runFusionV2({
      notes: this.notes.valuesUnsafe(),
      diary: this.diary.valuesUnsafe(),
      nodes: this.graph.getAllNodes(),
      edges: this.graph.getAllEdges()
    }, input);
  }

  /**
   * T5: additive opt-in runtime-bound read-only evidence bridge over this
   * Core's current canonical state (bound by deterministic canonical snapshot
   * fingerprint; A->B->A with identical state is not a historical
   * reconstruction promise). Read-only: prepare performs no host access and no
   * state mutation; host contact happens only through explicit execute
   * authorization. The v1 adapters and T4 fusion are unchanged.
   */
  createEvidenceBridgeV2(): Result<EvidenceBridgeV2> {
    const core = this;
    return ok(createBoundEvidenceBridgeV2({
      read: () => ok({
        notes: core.notes.valuesUnsafe(),
        diary: core.diary.valuesUnsafe(),
        nodes: core.graph.getAllNodes(),
        edges: core.graph.getAllEdges(),
        marker: fingerprintSnapshot(core.exportData())
      }),
      isCurrent: marker => typeof marker === "string" && fingerprintSnapshot(core.exportData()) === marker
    }));
  }

  getSystemState(): UserIdentity { return cloneIdentity(this.identity); }

  exportData(): EtherSnapshot {
    const notes = this.notes.valuesUnsafe().map(cloneNote);
    return {
      schemaVersion: this.schemaVersion,
      identity: cloneIdentity(this.identity),
      // T2: an explicit v0.4 Core stamps honest lineage on notes that lack it
      // (mirror of the durable preparation stamping) so the export satisfies
      // the v0.4 snapshot gate; the v0.3 default export is byte-unchanged.
      memoryNotes: this.schemaVersion === STORE_SCHEMA_VERSION_V04
        ? notes.map(n => n.lineageOrigin ? n : { ...n, revisions: n.revisions ?? [], lineageOrigin: { kind: "created" as const } })
        : notes,
      diary: this.diary.valuesUnsafe().map(cloneDiaryEntry),
      graph: { nodes: this.graph.getAllNodes(), edges: this.graph.getAllEdges() }
    };
  }

  async save(): Promise<Result<void>> {
    if (!this.storage) return err("STORAGE_ERROR", "No storagePath configured.");
    // T3 adjacent-guard repair (owner-authorized): fail closed BEFORE write when
    // the in-memory state carries semantics its schema cannot honestly persist.
    // Default v0.3 Cores refuse diary event-time fields; explicit v0.4 Cores
    // validate the complete export through the v0.4 snapshot gate.
    const snapshot = this.exportData();
    if (this.schemaVersion === STORE_SCHEMA_VERSION_V04) {
      const checked = prepareSnapshot(snapshot, this.identity.userId, { allowV04: true });
      if (!checked.ok) {
        return err(checked.error.code, `Refusing to persist state that fails v0.4 validation: ${checked.error.message}`);
      }
    } else if (snapshot.diary.some(d => d.eventAt !== undefined || d.eventTimeProvenance !== undefined)) {
      return err("INVALID_INPUT", "Refusing to persist diary event-time fields into a v0.3 snapshot.");
    }
    try { await this.storage.save(snapshot); return ok(undefined); }
    catch (e) { return err("STORAGE_ERROR", e instanceof Error ? e.message : "Save failed."); }
  }

  async load(): Promise<Result<void>> {
    if (!this.storage) return err("STORAGE_ERROR", "No storagePath configured.");
    try {
      const raw = await this.storage.load();
      return this.importData(raw);
    } catch (e) {
      return err("STORAGE_ERROR", e instanceof Error ? e.message : "Load failed.");
    }
  }

  async importPortableRecords(input: PortableImportInput, limits?: Partial<PortableImportLimits>): Promise<PortableImportReceipt> {
      const prepared = await preparePortableImport(
        input,
        new Set(this.notes.valuesUnsafe().map(note => note.id)),
        new Set(this.diary.valuesUnsafe().map(entry => entry.id)),
        limits
      );
      if (prepared.receipt.issues.some(issue => issue.blocking)) return prepared.receipt;
      this.notes.replaceAll([...this.notes.valuesUnsafe(), ...prepared.notes]);
      this.diary.replaceAll([...this.diary.valuesUnsafe(), ...prepared.diary]);
      for (const note of prepared.notes) this.linker.linkNote(note);
      for (const entry of prepared.diary) this.linker.linkDiary(entry);
      return prepared.receipt;
  }

  importData(raw: unknown): Result<void> {
    // T3 closure (owner-authorized bounded repair): an EXPLICITLY v0.4-opted-in
    // Core reads its own v0.4 saves. The snapshot schema must match the Core's
    // explicit schema exactly — no in-place schema conversion. The default v0.3
    // legacy import path is unchanged and still fails closed on v0.4 (T0 reader
    // matrix: v0.9 reads v0.3 and v0.4 through accepted routes only).
    const allowV04 = this.schemaVersion === STORE_SCHEMA_VERSION_V04;
    if (allowV04 && (!raw || typeof raw !== "object"
      || (raw as { schemaVersion?: unknown }).schemaVersion !== STORE_SCHEMA_VERSION_V04)) {
      return err("UNSUPPORTED_SCHEMA", "A v0.4 Core loads only exact v0.4 snapshots; in-place schema conversion is forbidden.");
    }
    const prepared = allowV04
      ? prepareSnapshot(raw, this.identity.userId, { allowV04: true })
      : prepareSnapshot(raw, this.identity.userId);
    if (!prepared.ok) return prepared;
    const before = this.exportData();
    try { commitSnapshot(this, prepared.value); return ok(undefined); }
    catch (e) {
      try {
        const rollback = allowV04
          ? prepareSnapshot(before, this.identity.userId, { allowV04: true })
          : prepareSnapshot(before, this.identity.userId);
        if (rollback.ok) commitSnapshot(this, rollback.value);
      } catch { /* best effort rollback */ }
      return err("INVALID_INPUT", e instanceof Error ? e.message : "Snapshot commit failed.");
    }
  }
}

const isRecord = (x: unknown): x is Record<string, any> => !!x && typeof x === "object" && !Array.isArray(x);
const cloneIdentity = (i: UserIdentity): UserIdentity => ({
  ...i,
  createdAt: new Date(i.createdAt),
  lastActive: new Date(i.lastActive),
  preferences: cloneValue(i.preferences)
});
const cloneNote = (n: MemoryNote): MemoryNote => ({ ...n, tags: [...n.tags], provenance: cloneValue(n.provenance), metadata: cloneValue(n.metadata), revisions: n.revisions ? n.revisions.map(r => ({ ...r, parent: cloneValue(r.parent), createdAt: new Date(r.createdAt) })) : undefined, lineageOrigin: n.lineageOrigin ? { ...n.lineageOrigin } : undefined, createdAt: new Date(n.createdAt), updatedAt: new Date(n.updatedAt), expiresAt: n.expiresAt ? new Date(n.expiresAt) : undefined });
const cloneRetrievalEvidence = (e: import("../types/index.js").RetrievalEvidence): import("../types/index.js").RetrievalEvidence => ({
  ...e,
  matchedTokens: [...e.matchedTokens],
  tags: [...e.tags],
  metadataFields: [...e.metadataFields],
  graph: e.graph ? { ...e.graph, edgeIds: [...e.graph.edgeIds], path: e.graph.path.map(step => ({ ...step })) } : undefined,
  contributions: { ...e.contributions }
});

export type EtherMemories = EtherMemoriesCore;
