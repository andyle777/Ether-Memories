import type { MEMORY_CONTEXT_SCHEMA_VERSION, PORTABLE_RECORD_SCHEMA_VERSION, StoreSchemaVersion } from "../version.js";
import type { DurableStorageOperations, PersistenceErrorCode } from "./persistence.js";
export * from "./persistence.js";
export type { DreamSelector, DreamBudgets, DreamCyclePreviewOptions, DreamPlan } from "./dreamPlan.js";
export type { DreamCycleResult, DreamProposal, DreamProposalEvidence } from "./dreamAnalysis.js";

export type MemorySource =
  | "user"
  | "conversation"
  | "diary"
  | "ai"
  | "imported"
  | "system";

export type ProvenanceKind =
  | "user_explicit"
  | "diary_extract"
  | "condensed"
  | "inferred"
  | "imported"
  | "system";

export interface MemoryProvenance {
  kind: ProvenanceKind;
  parentNoteId?: string;
  parentDiaryId?: string;
  parentEdgeId?: string;
  importBatchId?: string;
  detail?: string;
  lastEditKind?: "user" | "system" | "import";
}

export type MemoryStatus = "candidate" | "active" | "archived" | "rejected";

/** T1 (v0.9.0, store schema v0.4): one semantic content revision in a note's chain. */
export interface NoteRevision {
  /** sha256(canonicalJson({ noteId, parent, content })). Content-addressed, chain-linked. */
  readonly revisionId: string;
  /** Parent revisionId, or the note's lineage origin for the first revision. */
  readonly parent: string | NoteLineageOrigin;
  /** Canonical postimage of the semantic content at this revision. */
  readonly content: string;
  /** Revision time; distinct from event time and recorded time. */
  readonly createdAt: Date;
}

/** Honest provenance of a note's revision chain. Never fabricates pre-store history. */
export interface NoteLineageOrigin {
  readonly kind: "created" | "v0.3-schema-upgrade";
  readonly detail?: string;
}

export interface MemoryNote {
  id: string;
  content: string;
  summary?: string;
  category?: string;
  tags: string[];
  source: MemorySource;
  provenance: MemoryProvenance;
  importance: number;
  confidence: number;
  pinned: boolean;
  status: MemoryStatus;
  expiresAt?: Date;
  createdAt: Date;
  updatedAt: Date;
  metadata: Record<string, unknown>;
  /** v0.4 stores only: ordered semantic revision history. Absent on v0.3 = unavailable. */
  revisions?: NoteRevision[];
  /** v0.4 stores only: origin of the revision chain. */
  lineageOrigin?: NoteLineageOrigin;
}

/**
 * T2 (v0.9.0, store schema v0.4): honest provenance of a diary event-time claim.
 * Descriptive metadata only — never a fake identity, authenticated source,
 * confidence score or proof of occurrence. Associated only with a known eventAt.
 */
export interface DiaryEventTimeProvenance {
  readonly kind: "caller_claimed";
  readonly detail?: string;
}

export interface DiaryEntry {
  id: string;
  content: string;
  createdAt: Date;
  updatedAt: Date;
  tags: string[];
  metadata: Record<string, unknown>;
  /**
   * T2 (v0.4 stores only): caller-claimed instant of the described event,
   * distinct from createdAt/updatedAt record times. Absent means UNKNOWN —
   * never an epoch, current-time or creation-time fallback. Hydrated reads
   * detach this Date on every return.
   */
  eventAt?: Date;
  /** T2 (v0.4 stores only): descriptive provenance of the event claim. */
  eventTimeProvenance?: DiaryEventTimeProvenance;
}

/**
 * T2: bounded half-open [from, to) event-time range query over known claims.
 * from/to are strict RFC3339 instant strings with explicit timezone; limit
 * defaults to 20 and must be an integer between 1 and 100.
 */
export interface DiaryEventTimeQuery {
  readonly from: string;
  readonly to: string;
  readonly limit?: number;
}

export interface MindGraphNode {
  id: string;
  type: string;
  label?: string;
  data: Record<string, unknown>;
}

export type GraphRelation =
  | "related_to"
  | "mentions"
  | "derived_from"
  | "supports"
  | "prefers"
  | "worked_on"
  | "part_of"
  | "about";

export interface MindGraphEdge {
  id: string;
  source: string;
  target: string;
  relationship: string;
  data: Record<string, unknown>;
  /**
   * T3 (v0.9.0): optional temporal annotation, permitted only in explicit v0.4
   * state. Absence means the edge's temporal validity is UNKNOWN — never a
   * synthesized observation. Legacy and FoundationLinker edges stay undated.
   */
  temporal?: GraphEdgeTemporal;
}

/** T3: explicit stance of one local evidence reference. */
export type GraphEvidenceStance = "supports" | "disputes";

/** T3: typed local evidence source kinds (no external or invented sources). */
export type GraphEvidenceKind = "note" | "diary" | "note_revision" | "graph_edge";

/**
 * T3: one local evidence reference. digest is the SHA-256 of the deterministic
 * domain-separated canonical projection of the resolved local source; it
 * establishes data consistency, not external truth or authenticity.
 */
export interface GraphEvidenceRef {
  readonly kind: GraphEvidenceKind;
  readonly sourceId: string;
  /** Present exactly when kind is "note_revision"; bound to the owning note. */
  readonly revisionId?: string;
  readonly digest: string;
  readonly stance: GraphEvidenceStance;
}

/**
 * T3: one half-open [from, to) interval. from/to are canonical UTC ISO
 * millisecond strings; to: null is an open interval (exclusive upper bound
 * absent). evidence holds zero to eight verified local references.
 */
export interface GraphTemporalInterval {
  readonly from: string;
  readonly to: string | null;
  readonly evidence: readonly GraphEvidenceRef[];
}

/** T3: bounded temporal annotation on one directed edge (one to eight intervals). */
export interface GraphEdgeTemporal {
  readonly intervals: readonly GraphTemporalInterval[];
}

/** T3: deterministic evidence visibility classification at an explicit as-of instant. */
export type TemporalClassification =
  | "unknown"
  | "inactive"
  | "unverified"
  | "unavailable"
  | "disputed"
  | "supported";

/**
 * T3: bounded as-of temporal graph query. root must exist; asOf is a strict
 * RFC3339 instant with explicit timezone; depth 0..2 (default 1); direction
 * in|out|both (default both); relations is an optional allowlist; maxNodes
 * 1..32 (default 8, excluding the root); maxEdges 1..64 (default 16).
 */
export interface GraphAtTimeQuery {
  readonly root: string;
  readonly asOf: string;
  readonly depth?: number;
  readonly direction?: "in" | "out" | "both";
  readonly relations?: readonly string[];
  readonly maxNodes?: number;
  readonly maxEdges?: number;
}

/** T3: one bounded diagnostic entry for an evaluated non-supported edge. */
export interface GraphAtTimeDiagnostic {
  readonly edgeId: string;
  readonly classification: TemporalClassification;
  readonly reasons: readonly string[];
}

/** T3: truthful truncation accounting when query budgets are exhausted. */
export interface GraphAtTimeTruncation {
  readonly nodesOmitted: number;
  readonly edgesOmitted: number;
  readonly candidatesExhausted: boolean;
}

/** T3: detached deterministic as-of query result over one canonical generation. */
export interface GraphAtTimeResult {
  readonly asOf: string;
  readonly root: string;
  readonly nodes: MindGraphNode[];
  readonly edges: MindGraphEdge[];
  readonly citations: readonly string[];
  readonly diagnostics: readonly GraphAtTimeDiagnostic[];
  readonly truncation: GraphAtTimeTruncation;
}

/**
 * T3 input form of an evidence reference. digest is optional: when present it
 * must equal the recomputed digest of the resolved local source (substituted
 * digests are rejected); when absent the library computes it. Callers never
 * need to reproduce internal hashing logic manually.
 */
export interface GraphEvidenceRefInput {
  readonly kind: GraphEvidenceKind;
  readonly sourceId: string;
  readonly revisionId?: string;
  readonly stance: GraphEvidenceStance;
  readonly digest?: string;
}

/** T3 input form of one interval: strict RFC3339 instants, normalized to canonical UTC. */
export interface GraphTemporalIntervalInput {
  readonly from: string;
  /** Exclusive upper bound; explicit null means an open interval. Required. */
  readonly to: string | null;
  readonly evidence?: readonly GraphEvidenceRefInput[];
}

/** T3 input form of a complete edge temporal annotation (replaces the whole annotation). */
export interface GraphEdgeTemporalInput {
  readonly intervals: readonly GraphTemporalIntervalInput[];
}

export interface UserIdentity {
  userId: string;
  displayName?: string;
  createdAt: Date;
  lastActive: Date;
  preferences: Record<string, unknown>;
}

export type EtherErrorCode =
  | PersistenceErrorCode
  | "STORAGE_ERROR"
  | "INVALID_INPUT"
  | "NOT_FOUND"
  | "CONFLICT"
  | "USER_ID_MISMATCH"
  | "UNSUPPORTED_SCHEMA"
  | "UNKNOWN_ERROR";

export interface RetrievalMatch {
  memory: MemoryNote;
  score: number;
  matchClass: RetrievalMatchClass;
  matchedBy: Array<
    | "exact_phrase" | "token" | "full_token_match" | "partial_token_match" | "tag" | "category" | "metadata"
    | "graph_neighbor" | "recency" | "pinned"
    | "importance" | "explicit_id"
  >;
  evidence: RetrievalEvidence;
  graphEvidence?: GraphEvidence;
}

export interface RetrievalEvidence {
  matchClass: RetrievalMatchClass;
  score: number;
  exactPhrase?: string;
  matchedTokens: string[];
  tags: string[];
  category?: string;
  metadataFields: string[];
  explicitId: boolean;
  graph?: {
    seedMemoryId: string;
    depth: 1 | 2;
    edgeIds: string[];
    path: GraphEvidence["path"];
  };
  contributions: {
    lexical: number;
    graph: number;
    importance: number;
    confidence: number;
  };
}

export type RetrievalMatchClass =
  | "explicit_id"
  | "exact_phrase"
  | "full_token_match"
  | "partial_token_match"
  | "tag_metadata_match"
  | "graph_only";

export interface GraphEvidence {
  seedMemoryId: string;
  depth: 1 | 2;
  path: Array<{ edgeId: string; relationship: string; direction: "in" | "out"; from: string; to: string }>;
}

export type MemoryContextSchemaVersion = typeof MEMORY_CONTEXT_SCHEMA_VERSION;

export type MemoryContextPurpose =
  | "llm_turn"
  | "agent_tool"
  | "rlm_env"
  | "debug"
  | "handoff";

export interface MemoryContextBudget {
  maxNotes: number;
  maxDiary: number;
  maxNodes: number;
  maxEdges: number;
  maxChars?: number;
}

export interface MemoryContextQuery {
  text?: string;
  noteIds?: string[];
  diaryIds?: string[];
  filters?: {
    includeCandidate?: boolean;
    includeArchived?: boolean;
    includeExpired?: boolean;
    tags?: string[];
    categories?: string[];
    pinnedOnly?: boolean;
  };
  graph?: {
    enabled?: boolean;
    neighborhoodDepth?: 0 | 1 | 2;
    direction?: "in" | "out" | "both";
    maxResults?: number;
    relationAllowlist?: string[];
  };
  budget: MemoryContextBudget;
}

export interface ContextCitation {
  ref: string;
  kind: "note" | "diary" | "node" | "edge";
  id: string;
}

export interface ContextNote {
  note: MemoryNote;
  score?: number;
  matchedBy?: RetrievalMatch["matchedBy"];
  evidence?: RetrievalEvidence;
  graphEvidence?: GraphEvidence;
  excerpt?: string;
  cite: ContextCitation;
}

export interface ContextDiary {
  entry: DiaryEntry;
  score?: number;
  matchedBy?: Array<"exact_phrase" | "token" | "tag" | "recency" | "explicit_id">;
  excerpt?: string;
  cite: ContextCitation;
}

export interface ContextGraphSlice {
  nodes: MindGraphNode[];
  edges: MindGraphEdge[];
  policy: "neighborhood" | "explicit_ids" | "none";
  depth: 0 | 1 | 2;
}

export interface RetrievalTrace {
  mode: "query" | "ids" | "hybrid" | "empty";
  matchedNoteCount: number;
  matchedDiaryCount: number;
  filtersApplied: string[];
  ranking: "deterministic_v1";
  conflictFlags: Array<{
    claimKey?: string;
    noteIds: string[];
    reason: "duplicate_claim_key" | "pinned_shield" | "status_mismatch";
  }>;
}

export interface TruncationReport {
  notesOmitted: number;
  diaryOmitted: number;
  nodesOmitted: number;
  edgesOmitted: number;
  charsOmitted: number;
  hitBudget: boolean;
}

export interface MemoryContext {
  schemaVersion: MemoryContextSchemaVersion;
  libraryVersion: string;
  purpose: MemoryContextPurpose;
  producedAt: string;
  userId: string;
  identity: { userId: string; displayName?: string };
  query: MemoryContextQuery;
  retrieval: RetrievalTrace;
  notes: ContextNote[];
  diary: ContextDiary[];
  graph: ContextGraphSlice;
  citations: ContextCitation[];
  truncation: TruncationReport;
  extensions?: Record<string, unknown>;
}

export interface BuildMemoryContextInput {
  purpose: MemoryContextPurpose;
  query?: Omit<MemoryContextQuery, "budget"> & {
    budget?: Partial<MemoryContextBudget>;
  };
  /**
   * T2: explicit trusted-caller LOCAL opt-in to include diary event-time
   * claims (eventAt + provenance) in context diary projections. Default false:
   * the v1 context shape never discloses event claims. This is not external
   * consent and does not change any host disclosure gate.
   */
  includeDiaryEventTimeClaims?: boolean;
}

/** T1 result of a successful reviseMemory: the appended revision plus the postimage note. */
export interface ReviseMemoryResult {
  readonly noteId: string;
  readonly revisionId: string;
  readonly revision: NoteRevision;
  readonly note: MemoryNote;
}

export interface EtherSnapshot {
  schemaVersion: StoreSchemaVersion;
  identity: UserIdentity;
  memoryNotes: MemoryNote[];
  diary: DiaryEntry[];
  graph: {
    nodes: MindGraphNode[];
    edges: MindGraphEdge[];
  };
}

export interface StoragePort {
  load(): Promise<unknown>;
  save(snapshot: EtherSnapshot): Promise<void>;
  readonly durable?: DurableStorageOperations;
}

export interface PortableRecord {
  schema: typeof PORTABLE_RECORD_SCHEMA_VERSION;
  id: string;
  kind: "note" | "diary";
  text: string;
  citation: ContextCitation;
  tags: string[];
  category?: string;
  source?: string;
  status?: MemoryStatus;
  confidence?: number;
  createdAt: string;
  updatedAt: string;
}

export type PortableImportIssueCode =
  | "UNSUPPORTED_SCHEMA"
  | "MALFORMED_RECORD"
  | "INVALID_KIND"
  | "INVALID_ID"
  | "DUPLICATE_PAYLOAD_ID"
  | "INVALID_TIMESTAMP"
  | "INVALID_CHRONOLOGY"
  | "INVALID_STATUS"
  | "INVALID_SOURCE"
  | "INVALID_CITATION"
  | "EXISTING_ID_CONFLICT"
  | "INPUT_LIMIT_EXCEEDED";

export interface PortableImportIssue {
  code: PortableImportIssueCode;
  recordIndex?: number;
  recordId?: string;
  kind?: string;
  fieldPath?: string;
  message: string;
  incomingValue?: unknown;
  existingValue?: unknown;
  relatedIds?: string[];
  blocking: boolean;
}

export interface PortableImportReceipt {
  imported: number;
  issues: PortableImportIssue[];
}
export type { MemoryInspectionOptions, InspectionCoverage, MemoryRelationshipEvidence,
  MemoryExplanation, MemoryHealthFinding, MemoryHealthSuggestion, MemoryHealthReport } from "./memoryInspection.js";
