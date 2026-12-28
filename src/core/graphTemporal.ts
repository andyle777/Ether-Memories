/**
 * T3 (v0.9.0) internal temporal-graph policy: bounded interval annotation,
 * local evidence references with domain-separated digests, deterministic
 * as-of classification. ONE shared policy consumed by the standalone Core,
 * the durable mutation preparation and the persisted-state validators.
 *
 * This module is NOT part of the public package-root API.
 *
 * Honesty rules (T0 D4 / owner T3 contract §5):
 * - A temporal annotation is a caller-supplied CLAIM, never evidence that
 *   anything actually occurred. No dates are inferred from creation time,
 *   revision time, diary event time or the system clock.
 * - Absence of an annotation means UNKNOWN, never a default observation.
 * - Digests establish data consistency of a local source, not external truth.
 * - Persisted annotations are validated STRUCTURALLY at rest; digest
 *   re-verification happens at query time so a later source change never
 *   invalidates the store or rewrites history.
 */

import { createHash } from "node:crypto";
import type {
  DiaryEntry, GraphEdgeTemporal, GraphEvidenceKind, GraphEvidenceRef, GraphEvidenceStance,
  MemoryNote, MindGraphEdge, TemporalClassification
} from "../types/index.js";
import { err, ok, type Result } from "../utils/result.js";
import { cloneValue } from "../utils/clone.js";
import { canonicalJson } from "../persistence/walJson.js";
import { REPLAY_STATE_BOUNDS } from "../persistence/walOperations.js";
import { parseEventTimeInstant } from "./diaryEventTime.js";

/** T3 bounded annotation capacities (new temporal limits; existing store limits unchanged). */
export const MAX_TEMPORAL_INTERVALS_PER_EDGE = 8;
export const MAX_EVIDENCE_PER_INTERVAL = 8;
export const MAX_EVIDENCE_PER_EDGE = 32;

/** T3 bounded as-of query limits (new query limits; not store-limit changes). */
export const TEMPORAL_QUERY_DEFAULT_DEPTH = 1;
export const TEMPORAL_QUERY_MAX_DEPTH = 2;
export const TEMPORAL_QUERY_DEFAULT_MAX_NODES = 8;
export const TEMPORAL_QUERY_MAX_NODES = 32;
export const TEMPORAL_QUERY_DEFAULT_MAX_EDGES = 16;
export const TEMPORAL_QUERY_MAX_EDGES = 64;
export const TEMPORAL_QUERY_MAX_CANDIDATES = 256;
export const TEMPORAL_QUERY_MAX_RELATIONS = 16;

const EVIDENCE_KINDS: readonly GraphEvidenceKind[] = ["note", "diary", "note_revision", "graph_edge"];
const EVIDENCE_STANCES: readonly GraphEvidenceStance[] = ["supports", "disputes"];

const isRecord = (v: unknown): v is Record<string, unknown> =>
  typeof v === "object" && v !== null && !Array.isArray(v);

const isHex64 = (v: unknown): v is string => typeof v === "string" && /^[a-f0-9]{64}$/.test(v);

const invalid = (message: string) => err("INVALID_INPUT", message);

/**
 * Read-only resolution of local evidence sources over ONE consistent state
 * generation. The resolver never mutates and never fabricates a source.
 */
export interface GraphEvidenceResolver {
  resolveNote(id: string): MemoryNote | undefined;
  resolveDiary(id: string): DiaryEntry | undefined;
  resolveEdge(id: string): MindGraphEdge | undefined;
}

/** Domain-separated canonical projections; one deterministic shape per evidence kind. */
const EVIDENCE_DOMAINS: Record<GraphEvidenceKind, string> = {
  note: "ether.graph-evidence.note.v1",
  diary: "ether.graph-evidence.diary.v1",
  note_revision: "ether.graph-evidence.revision.v1",
  graph_edge: "ether.graph-evidence.edge.v1"
};

/**
 * Normalize a hydrated (Date) or persisted (canonical ISO string) instant
 * field to one canonical ISO-millisecond form (or null when absent). This
 * keeps the evidence digest projection IDENTICAL between commit-time
 * resolution over hydrated state and replay-time verification over the plain
 * persisted state — a mismatch would fail closed as corruption.
 */
const isoOf = (v: unknown): string | null => {
  if (v === undefined || v === null) return null;
  if (v instanceof Date) return Number.isNaN(v.getTime()) ? null : v.toISOString();
  if (typeof v === "string") {
    const d = new Date(v);
    return Number.isNaN(d.getTime()) ? v : d.toISOString();
  }
  if (typeof v === "number" && Number.isFinite(v)) {
    const d = new Date(v);
    return Number.isNaN(d.getTime()) ? null : d.toISOString();
  }
  return null;
};

/**
 * Recompute the domain-separated SHA-256 digest of one resolved local source.
 * note_revision binds the revision to its actual owning note (the caller
 * passes the owning note as `source` and the revision identity separately).
 * The source may be hydrated (Date instances) or plain persisted data; the
 * projection normalizes both to the same canonical form. Status mirrors the
 * hydration default so legacy notes without an explicit status agree.
 */
export function computeEvidenceDigest(
  kind: GraphEvidenceKind,
  source: MemoryNote | DiaryEntry | MindGraphEdge | Record<string, any>,
  revisionId?: string,
  revisionContent?: string
): Result<string> {
  const record = source as Record<string, any>;
  let projection: Record<string, unknown>;
  switch (kind) {
    case "note": {
      projection = {
        domain: EVIDENCE_DOMAINS.note, id: record.id, content: record.content,
        status: typeof record.status === "string" ? record.status : "active",
        expiresAt: isoOf(record.expiresAt)
      };
      break;
    }
    case "diary": {
      projection = {
        domain: EVIDENCE_DOMAINS.diary, id: record.id, content: record.content,
        eventAt: isoOf(record.eventAt)
      };
      break;
    }
    case "note_revision": {
      projection = {
        domain: EVIDENCE_DOMAINS.note_revision, noteId: record.id,
        revisionId, content: revisionContent
      };
      break;
    }
    case "graph_edge": {
      projection = {
        domain: EVIDENCE_DOMAINS.graph_edge, id: record.id,
        source: record.source, target: record.target, relationship: record.relationship
      };
      break;
    }
  }
  const canonical = canonicalJson(projection, REPLAY_STATE_BOUNDS);
  return canonical.ok
    ? ok(createHash("sha256").update(canonical.value).digest("hex"))
    : canonical;
}

interface ResolvedSource {
  readonly source: MemoryNote | DiaryEntry | MindGraphEdge;
  readonly revisionId?: string;
  readonly revisionContent?: string;
  /** Owning note for visibility evaluation (note and note_revision kinds). */
  readonly owningNote?: MemoryNote;
}

/**
 * Resolve one evidence input against the actual preceding state and recompute
 * its digest. Invented IDs, substituted sources, foreign revisions, mismatched
 * caller-supplied digests, self-references and temporal-edge dependencies are
 * all rejected here, before any commit.
 */
export function resolveEvidenceRef(
  input: unknown,
  resolver: GraphEvidenceResolver,
  options?: { readonly annotatingEdgeId?: string }
): Result<GraphEvidenceRef> {
  if (!isRecord(input)) return invalid("Evidence reference must be an object.");
  const keys = Object.keys(input).sort().join(",");
  if (keys !== "kind,sourceId,stance" && keys !== "digest,kind,sourceId,stance"
    && keys !== "kind,revisionId,sourceId,stance" && keys !== "digest,kind,revisionId,sourceId,stance") {
    return invalid("Evidence reference accepts only kind, sourceId, revisionId, stance and optional digest.");
  }
  const kind = input.kind;
  if (typeof kind !== "string" || !EVIDENCE_KINDS.includes(kind as GraphEvidenceKind)) {
    return invalid("Invalid evidence reference kind.");
  }
  const sourceId = input.sourceId;
  if (typeof sourceId !== "string" || !sourceId || sourceId.length > 256) {
    return invalid("Invalid evidence source identity.");
  }
  const stance = input.stance;
  if (typeof stance !== "string" || !EVIDENCE_STANCES.includes(stance as GraphEvidenceStance)) {
    return invalid("Invalid evidence stance.");
  }
  const revisionId = input.revisionId;
  if (kind === "note_revision") {
    if (!isHex64(revisionId)) return invalid("A note_revision reference requires its revision identity.");
  } else if (revisionId !== undefined) {
    return invalid("revisionId is only valid for note_revision evidence.");
  }
  if (input.digest !== undefined && !isHex64(input.digest)) {
    return invalid("Invalid evidence digest shape.");
  }
  // Self-reference and recursive proof graphs are rejected outright.
  if (kind === "graph_edge" && options?.annotatingEdgeId !== undefined && sourceId === options.annotatingEdgeId) {
    return invalid("An edge cannot cite itself as evidence.");
  }

  let resolved: ResolvedSource;
  switch (kind as GraphEvidenceKind) {
    case "note": {
      const note = resolver.resolveNote(sourceId);
      if (!note) return invalid(`Evidence source note not found: ${sourceId}`);
      resolved = { source: note, owningNote: note };
      break;
    }
    case "diary": {
      const entry = resolver.resolveDiary(sourceId);
      if (!entry) return invalid(`Evidence source diary entry not found: ${sourceId}`);
      resolved = { source: entry };
      break;
    }
    case "note_revision": {
      const note = resolver.resolveNote(sourceId);
      if (!note) return invalid(`Evidence source note not found: ${sourceId}`);
      const revision = (note.revisions ?? []).find(r => r.revisionId === revisionId);
      if (!revision) {
        return invalid(`Revision ${String(revisionId)} is not part of note ${sourceId}; foreign revisions are rejected.`);
      }
      resolved = { source: note, revisionId: revision.revisionId, revisionContent: revision.content, owningNote: note };
      break;
    }
    case "graph_edge": {
      const edge = resolver.resolveEdge(sourceId);
      if (!edge) return invalid(`Evidence source graph edge not found: ${sourceId}`);
      if (edge.temporal !== undefined) {
        return invalid("Temporal-annotated edges cannot serve as evidence (recursive proof graphs are rejected).");
      }
      resolved = { source: edge };
      break;
    }
  }
  const digest = computeEvidenceDigest(kind as GraphEvidenceKind, resolved.source, resolved.revisionId, resolved.revisionContent);
  if (!digest.ok) return digest;
  if (input.digest !== undefined && input.digest !== digest.value) {
    return invalid("Evidence digest does not match the resolved local source.");
  }
  const ref: GraphEvidenceRef = { kind: kind as GraphEvidenceKind, sourceId, digest: digest.value, stance: stance as GraphEvidenceStance };
  if (kind === "note_revision") {
    return ok({ ...ref, revisionId: revisionId as string });
  }
  return ok(ref);
}

/** Deep detached clone of a stored temporal annotation (plain JSON domain). */
export function cloneTemporal(temporal: GraphEdgeTemporal): GraphEdgeTemporal {
  return cloneValue(temporal) as GraphEdgeTemporal;
}

interface NormalizedInterval {
  readonly fromMs: number;
  readonly toMs: number | null;
  readonly interval: GraphEdgeTemporal["intervals"][number];
}

/**
 * Mutation-path normalization: validate the caller's temporal input, resolve
 * every evidence reference against the ACTUAL preceding state, normalize all
 * instants to canonical UTC ISO milliseconds, sort intervals into canonical
 * order and enforce the bounded non-overlapping half-open interval policy.
 * The returned annotation is the exact stored postimage form.
 */
export function normalizeTemporalInput(
  input: unknown,
  resolver: GraphEvidenceResolver,
  annotatingEdgeId: string
): Result<GraphEdgeTemporal> {
  if (!isRecord(input) || Object.keys(input).sort().join(",") !== "intervals") {
    return invalid("Temporal annotation must be an object with exactly an intervals array.");
  }
  const rawIntervals = input.intervals;
  if (!Array.isArray(rawIntervals) || rawIntervals.length < 1
    || rawIntervals.length > MAX_TEMPORAL_INTERVALS_PER_EDGE) {
    return invalid(`Temporal annotation requires between 1 and ${MAX_TEMPORAL_INTERVALS_PER_EDGE} intervals.`);
  }
  const normalized: NormalizedInterval[] = [];
  let aggregateEvidence = 0;
  for (const raw of rawIntervals) {
    if (!isRecord(raw)) return invalid("Invalid temporal interval.");
    const keys = Object.keys(raw).sort().join(",");
    if (keys !== "from,to" && keys !== "evidence,from,to") {
      return invalid("Temporal interval requires from and to (null opens the interval) with optional evidence.");
    }
    if (raw.from === undefined || raw.to === undefined) {
      return invalid("Temporal interval requires explicit from and to bounds (null opens the interval).");
    }
    const fromMs = parseEventTimeInstant(raw.from);
    if (!fromMs.ok) return err("INVALID_INPUT", `Invalid interval from bound: ${fromMs.error.message}`);
    let toMs: number | null = null;
    if (raw.to !== null) {
      const parsedTo = parseEventTimeInstant(raw.to);
      if (!parsedTo.ok) return err("INVALID_INPUT", `Invalid interval to bound: ${parsedTo.error.message}`);
      toMs = parsedTo.value;
      if (fromMs.value >= toMs) {
        return invalid("Temporal interval requires from < to; equal or reversed bounds are rejected.");
      }
    }
    const rawEvidence = raw.evidence === undefined ? [] : raw.evidence;
    if (!Array.isArray(rawEvidence) || rawEvidence.length > MAX_EVIDENCE_PER_INTERVAL) {
      return invalid(`An interval carries at most ${MAX_EVIDENCE_PER_INTERVAL} evidence references.`);
    }
    aggregateEvidence += rawEvidence.length;
    if (aggregateEvidence > MAX_EVIDENCE_PER_EDGE) {
      return invalid(`An edge carries at most ${MAX_EVIDENCE_PER_EDGE} aggregate evidence references.`);
    }
    const evidence: GraphEvidenceRef[] = [];
    // Duplicate identity+stance WITHIN one interval is rejected; the same
    // source may honestly support different intervals of the same edge, and
    // the same identity with the OPPOSITE stance is a preserved conflict.
    const seenRefs = new Set<string>();
    for (const rawRef of rawEvidence) {
      const ref = resolveEvidenceRef(rawRef, resolver, { annotatingEdgeId });
      if (!ref.ok) return ref;
      // Duplicate identity+stance is rejected within the interval; the same
      // identity with the OPPOSITE stance is an explicitly preserved conflict.
      const identity = `${ref.value.kind}|${ref.value.sourceId}|${ref.value.revisionId ?? ""}|${ref.value.stance}`;
      if (seenRefs.has(identity)) return invalid("Duplicate evidence reference identity and stance.");
      seenRefs.add(identity);
      evidence.push(ref.value);
    }
    normalized.push({
      fromMs: fromMs.value,
      toMs,
      interval: {
        from: new Date(fromMs.value).toISOString(),
        to: toMs === null ? null : new Date(toMs).toISOString(),
        evidence
      }
    });
  }
  // Canonical ordering: sort by from instant ascending (stable for equal from,
  // which the overlap check below rejects anyway).
  normalized.sort((a, b) => a.fromMs - b.fromMs);
  for (let i = 1; i < normalized.length; i++) {
    const previous = normalized[i - 1]!;
    const current = normalized[i]!;
    // An open interval is +infinity for overlap purposes: it must be unique
    // and last; any following interval overlaps it.
    if (previous.toMs === null || current.fromMs < previous.toMs) {
      return invalid("Temporal intervals must not overlap; adjacent half-open intervals are allowed.");
    }
  }
  return ok({ intervals: normalized.map(n => n.interval) });
}

/**
 * Persisted-path validation: STRUCTURAL only. Shapes, canonical instant form,
 * canonical ordering, half-open non-overlap and capacities are enforced, but
 * digests are NOT re-verified against current sources — a previously valid
 * reference may later become unavailable without invalidating the store.
 */
export function validateStoredTemporal(temporal: unknown): Result<void> {
  if (!isRecord(temporal) || Object.keys(temporal).sort().join(",") !== "intervals") {
    return invalid("Stored temporal annotation must be an object with exactly an intervals array.");
  }
  const intervals = temporal.intervals;
  if (!Array.isArray(intervals) || intervals.length < 1
    || intervals.length > MAX_TEMPORAL_INTERVALS_PER_EDGE) {
    return invalid(`Stored temporal annotation requires between 1 and ${MAX_TEMPORAL_INTERVALS_PER_EDGE} intervals.`);
  }
  let aggregateEvidence = 0;
  let previousFromMs = -Infinity;
  let previousToMs: number | null = null;
  for (let i = 0; i < intervals.length; i++) {
    const raw = intervals[i];
    if (!isRecord(raw) || Object.keys(raw).sort().join(",") !== "evidence,from,to") {
      return invalid("Stored temporal interval must have exactly from, to and evidence.");
    }
    const fromMs = parseEventTimeInstant(raw.from);
    if (!fromMs.ok || new Date(fromMs.value).toISOString() !== raw.from) {
      return invalid("Stored interval from bound must be a canonical UTC ISO-millisecond instant.");
    }
    let toMs: number | null = null;
    if (raw.to !== null) {
      const parsedTo = parseEventTimeInstant(raw.to);
      if (!parsedTo.ok || new Date(parsedTo.value).toISOString() !== raw.to) {
        return invalid("Stored interval to bound must be null or a canonical UTC ISO-millisecond instant.");
      }
      toMs = parsedTo.value;
      if (fromMs.value >= toMs) return invalid("Stored interval requires from < to.");
    }
    // Canonical ordering and non-overlap on the stored form (open = +infinity).
    if (i > 0) {
      if (previousToMs === null || fromMs.value <= previousFromMs || fromMs.value < previousToMs) {
        return invalid("Stored temporal intervals must be canonically ordered and non-overlapping.");
      }
    }
    previousFromMs = fromMs.value;
    previousToMs = toMs;
    const evidence = raw.evidence;
    if (!Array.isArray(evidence) || evidence.length > MAX_EVIDENCE_PER_INTERVAL) {
      return invalid(`A stored interval carries at most ${MAX_EVIDENCE_PER_INTERVAL} evidence references.`);
    }
    aggregateEvidence += evidence.length;
    if (aggregateEvidence > MAX_EVIDENCE_PER_EDGE) {
      return invalid(`A stored edge carries at most ${MAX_EVIDENCE_PER_EDGE} aggregate evidence references.`);
    }
    for (const ref of evidence) {
      if (!isRecord(ref)) return invalid("Invalid stored evidence reference.");
      const keys = Object.keys(ref).sort().join(",");
      if (keys !== "digest,kind,sourceId,stance" && keys !== "digest,kind,revisionId,sourceId,stance") {
        return invalid("Stored evidence reference has an invalid shape.");
      }
      if (typeof ref.kind !== "string" || !EVIDENCE_KINDS.includes(ref.kind as GraphEvidenceKind)) {
        return invalid("Invalid stored evidence kind.");
      }
      if (typeof ref.sourceId !== "string" || !ref.sourceId) return invalid("Invalid stored evidence source identity.");
      if (!isHex64(ref.digest)) return invalid("Invalid stored evidence digest.");
      if (typeof ref.stance !== "string" || !EVIDENCE_STANCES.includes(ref.stance as GraphEvidenceStance)) {
        return invalid("Invalid stored evidence stance.");
      }
      if (ref.kind === "note_revision") {
        if (!isHex64(ref.revisionId)) return invalid("A stored note_revision reference requires its revision identity.");
      } else if (ref.revisionId !== undefined) {
        return invalid("revisionId is only valid for note_revision evidence.");
      }
    }
  }
  return ok(undefined);
}

export interface TemporalClassificationResult {
  readonly classification: TemporalClassification;
  readonly reasons: readonly string[];
}

/**
 * Query-time classification of one edge at an explicit as-of instant over the
 * CURRENT canonical state. Previously committed references that have since
 * become unavailable are reported honestly (unavailable + reason codes); they
 * are never rewritten, resurrected or silently endorsed.
 *
 * Precedence: disputed > unavailable > supported > unverified, with unknown
 * (no annotation) and inactive (outside every interval) determined first.
 */
export function classifyEdgeTemporal(
  edge: MindGraphEdge,
  asOfMs: number,
  resolver: GraphEvidenceResolver
): TemporalClassificationResult {
  const temporal = edge.temporal;
  if (temporal === undefined) return { classification: "unknown", reasons: [] };
  let matching: GraphEdgeTemporal["intervals"][number] | undefined;
  for (const interval of temporal.intervals) {
    const fromMs = parseEventTimeInstant(interval.from);
    if (!fromMs.ok) return { classification: "unavailable", reasons: ["malformed_temporal"] };
    let toMs: number | null = null;
    if (interval.to !== null) {
      const parsedTo = parseEventTimeInstant(interval.to);
      if (!parsedTo.ok) return { classification: "unavailable", reasons: ["malformed_temporal"] };
      toMs = parsedTo.value;
    }
    if (asOfMs >= fromMs.value && (toMs === null || asOfMs < toMs)) { matching = interval; break; }
  }
  if (!matching) return { classification: "inactive", reasons: ["outside_interval"] };
  if (matching.evidence.length === 0) return { classification: "unverified", reasons: ["no_evidence"] };

  const unresolved: string[] = [];
  const disputes: string[] = [];
  let supports = 0;
  for (const ref of matching.evidence) {
    const label = `${ref.kind}:${ref.sourceId}${ref.revisionId ? `@${ref.revisionId}` : ""}`;
    let problem: string | undefined;
    let owningNote: MemoryNote | undefined;
    let source: MemoryNote | DiaryEntry | MindGraphEdge | undefined;
    let revisionContent: string | undefined;
    switch (ref.kind) {
      case "note": {
        const note = resolver.resolveNote(ref.sourceId);
        if (!note) { problem = "missing_source"; break; }
        source = note; owningNote = note;
        break;
      }
      case "diary": {
        const entry = resolver.resolveDiary(ref.sourceId);
        if (!entry) { problem = "missing_source"; break; }
        source = entry;
        break;
      }
      case "note_revision": {
        const note = resolver.resolveNote(ref.sourceId);
        if (!note) { problem = "missing_source"; break; }
        const revision = (note.revisions ?? []).find(r => r.revisionId === ref.revisionId);
        if (!revision) { problem = "foreign_revision"; break; }
        source = note; owningNote = note; revisionContent = revision.content;
        break;
      }
      case "graph_edge": {
        const target = resolver.resolveEdge(ref.sourceId);
        if (!target) { problem = "missing_source"; break; }
        if (target.temporal !== undefined) { problem = "temporal_edge_dependency"; break; }
        source = target;
        break;
      }
    }
    if (!problem && source) {
      const digest = computeEvidenceDigest(ref.kind, source, ref.revisionId, revisionContent);
      if (!digest.ok || digest.value !== ref.digest) problem = "digest_mismatch";
    }
    if (!problem && owningNote) {
      // Existing note visibility rules: non-active or expired sources cannot
      // silently confer support at the explicit as-of instant.
      if (owningNote.status !== "active") problem = "excluded_status";
      else if (owningNote.expiresAt && owningNote.expiresAt.getTime() <= asOfMs) problem = "expired";
    }
    if (problem) unresolved.push(`${problem}:${label}`);
    else if (ref.stance === "disputes") disputes.push(`dispute:${label}`);
    else supports++;
  }
  if (disputes.length > 0) {
    // Simultaneous support and dispute is disputed, never silently endorsed.
    return { classification: "disputed", reasons: [...disputes, ...unresolved] };
  }
  if (unresolved.length > 0) return { classification: "unavailable", reasons: unresolved };
  if (supports > 0) return { classification: "supported", reasons: [] };
  return { classification: "unverified", reasons: ["no_evidence"] };
}

/**
 * T3 replay-time verification of a temporal edge postimage against the ORIGINAL
 * preceding state in plain persisted form (owner contract §5.7: "Replay validates
 * newly applied temporal operations against their original preceding state").
 * Source existence, revision ownership, self-reference/temporal-dependency
 * exclusions and digest binding are re-verified in operation order; visibility
 * classification is NOT evaluated here (it is a query-time concept). Any
 * mismatch fails closed as PERSISTENCE_CORRUPTION. Because operations replay in
 * commit order, a reference that was valid when committed still verifies even
 * if its source was modified or deleted by a LATER operation.
 */
export function verifyTemporalAgainstPrecedingState(
  edgeId: string,
  temporal: GraphEdgeTemporal,
  state: Record<string, any>
): Result<void> {
  const notes = (Array.isArray(state.memoryNotes) ? state.memoryNotes : []) as Record<string, any>[];
  const diary = (Array.isArray(state.diary) ? state.diary : []) as Record<string, any>[];
  const graph = isRecord(state.graph) ? state.graph : {};
  const edges = (Array.isArray(graph.edges) ? graph.edges : []) as Record<string, any>[];
  for (const interval of temporal.intervals) {
    for (const ref of interval.evidence) {
      if (ref.kind === "graph_edge" && ref.sourceId === edgeId) {
        return err("PERSISTENCE_CORRUPTION", "An edge cannot cite itself as evidence.");
      }
      let source: Record<string, any> | undefined;
      let revisionContent: string | undefined;
      switch (ref.kind) {
        case "note":
          source = notes.find(n => n && n.id === ref.sourceId);
          break;
        case "diary":
          source = diary.find(d => d && d.id === ref.sourceId);
          break;
        case "note_revision": {
          const note = notes.find(n => n && n.id === ref.sourceId);
          if (note) {
            const revisions = Array.isArray(note.revisions) ? note.revisions as Record<string, any>[] : [];
            const revision = revisions.find(r => r && r.revisionId === ref.revisionId);
            if (revision) { source = note; revisionContent = revision.content; }
          }
          break;
        }
        case "graph_edge": {
          const edge = edges.find(e => e && e.id === ref.sourceId);
          if (edge && edge.temporal !== undefined) {
            return err("PERSISTENCE_CORRUPTION", "Temporal-annotated edges cannot serve as evidence.");
          }
          source = edge;
          break;
        }
      }
      if (!source) {
        return err("PERSISTENCE_CORRUPTION", `Evidence source ${ref.kind}:${ref.sourceId} is absent from the preceding replay state.`);
      }
      const digest = computeEvidenceDigest(ref.kind, source, ref.revisionId, revisionContent);
      if (!digest.ok) return digest;
      if (digest.value !== ref.digest) {
        return err("PERSISTENCE_CORRUPTION", `Evidence digest mismatch for ${ref.kind}:${ref.sourceId} against the preceding replay state.`);
      }
    }
  }
  return ok(undefined);
}
