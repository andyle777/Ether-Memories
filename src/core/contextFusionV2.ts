/**
 * T4 (v0.9.0) Retrieval Fusion v2 — ONE shared internal deterministic fusion
 * implementation over one consistent detached generation snapshot, consumed by
 * the standalone Core and the durable facade through buildMemoryContextV2.
 *
 * This module is NOT part of the public package-root API (type-only public
 * surface lives in types/index.js; the method is additive on Core/facade).
 *
 * Policy contract (owner-approved T4 policy card):
 * - Eligibility ALWAYS precedes ranking, expansion and disclosure. v2 defaults
 *   admit active notes only; expired-at-asOf (including pinned), candidate,
 *   archived and rejected notes are ineligible; records created/updated after
 *   the supplied asOf are ineligible; explicit IDs never bypass eligibility.
 * - One frozen evaluation clock: asOf is required, strict RFC3339 with explicit
 *   offset; no Date.now anywhere in this module. historyAt selects real chain
 *   revisions (latest revision with createdAt <= cutoff, chain order breaking
 *   equal timestamps); no pre-upgrade history is ever inferred. eventRange is a
 *   T2 half-open [from,to) filter over KNOWN claimed event instants only.
 * - Transparent ranking classes, no incomparable weighted sums: explicit ID,
 *   exact phrase, full token, partial token, tag/metadata, then supported
 *   graph/provenance-only. Within class, source-local deterministic order per
 *   pillar; importance/confidence only participate in the note pillar's
 *   established within-class ordering and never leapfrog a better class.
 * - Exact typed-identity dedup; cross-pillar links only from actual local
 *   provenance or admitted supported graph paths — never text similarity.
 * - Conflict handling via existing claimKey conventions: distinct alternatives
 *   stay visible, pinned alternatives are annotated, nothing is overwritten.
 * - Path-closed atomic budget admission for graph contributions (T4 P0 repair
 *   reused); evidence descriptors are bounded typed identities/stances only.
 * - Controlled trace: enum/count fields and stable citations only — never raw
 *   T3 reason strings, excluded source IDs, digests, labels or query echo.
 * - Read-only: no WAL, receipts, identity touch, storage writes or host calls.
 *   Results are fully detached; repeat queries over the same state/asOf are
 *   byte-identical after normalization.
 */

import type {
  BuildMemoryContextV2Input, DiaryEntry, GraphEvidenceKind, GraphEvidenceStance, MemoryContextV2,
  MemoryContextV2Budget, MemoryContextV2Conflict, MemoryContextV2EvidenceRef, MemoryContextV2Item,
  MemoryNote, MindGraphEdge, MindGraphNode, RetrievalMatchClass
} from "../types/index.js";
import { err, ok, type Result } from "../utils/result.js";
import { codeUnitCompare, tokenize } from "./Tokenizer.js";
import {
  classifyLexical, containsPhrase, documentForDiary, documentForNote, type LexicalDocument
} from "./lexicalMatch.js";
import { parseEventTimeInstant } from "./diaryEventTime.js";
import type { GraphEvidenceResolver } from "./graphTemporal.js";
import {
  compareGraphPathIds, pathMissingResources, traverseGraphPaths,
  type GraphQueryState, type OrderedGraphPath, type ParsedGraphQuery
} from "./graphQuery.js";

/** One consistent detached generation view for a read-only v2 fusion query. */
export interface FusionV2State {
  readonly notes: readonly MemoryNote[];
  readonly diary: readonly DiaryEntry[];
  readonly nodes: readonly MindGraphNode[];
  readonly edges: readonly MindGraphEdge[];
}

const V2_SCHEMA = "ether.memory_context.v2" as const;

/** Bounded v2 input limits (query-time only; persisted limits unchanged). */
const MAX_TEXT_UNITS = 12000;
const MAX_EXPLICIT_IDS_TOTAL = 32;
const MAX_ID_UNITS = 256;
const MAX_STRING_UNITS = 128;
const MAX_FILTER_STRINGS = 16;
const MAX_RELATIONS = 16;

/** Bounded v2 query-time caps (not persisted limits). */
const DIRECT_SHORTLIST_CAP = 64;
const MAX_SEEDS = 8;
const PROVENANCE_LINK_CAP = 16;
const MAX_LINKS_PER_ITEM = 8;

const BUDGET_DEFAULTS: Readonly<MemoryContextV2Budget> = {
  maxNotes: 12, maxDiary: 4, maxItems: 16, maxNodes: 24, maxEdges: 32, maxChars: 12000, maxEvidenceRefs: 32
};
const BUDGET_MAXIMA: Readonly<MemoryContextV2Budget> = {
  maxNotes: 32, maxDiary: 16, maxItems: 48, maxNodes: 32, maxEdges: 64, maxChars: 12000, maxEvidenceRefs: 64
};
const BUDGET_KEYS = Object.keys(BUDGET_DEFAULTS) as (keyof MemoryContextV2Budget)[];

/** Global deterministic class order (lower is better). */
const CLASS_ORDER: Readonly<Record<RetrievalMatchClass, number>> = {
  explicit_id: 0, exact_phrase: 1, full_token_match: 2,
  partial_token_match: 3, tag_metadata_match: 4, graph_only: 5
};

const isRecord = (v: unknown): v is Record<string, unknown> =>
  typeof v === "object" && v !== null && !Array.isArray(v);

const invalid = (message: string) => err("INVALID_INPUT", message);

interface NormalizedQuery {
  readonly asOfMs: number;
  readonly asOf: string;
  readonly text: string | undefined;
  readonly queryTokens: readonly string[];
  readonly noteIds: readonly string[];
  readonly diaryIds: readonly string[];
  readonly historyAtMs: number | undefined;
  readonly historyAt: string | undefined;
  readonly eventFromMs: number | undefined;
  readonly eventToMs: number | undefined;
  readonly tags: readonly string[];
  readonly categories: readonly string[];
  readonly pinnedOnly: boolean;
  readonly graphEnabled: boolean;
  readonly graphDirection: "in" | "out" | "both";
  readonly graphDepth: number;
  readonly graphRelations: readonly string[] | undefined;
  readonly includeEventClaims: boolean;
  readonly budget: MemoryContextV2Budget;
}

const isNonEmptyString = (v: unknown, maxUnits: number): v is string =>
  typeof v === "string" && v.length > 0 && v.length <= maxUnits;

const parseStringArray = (v: unknown, maxEntries: number, maxUnits: number): string[] | undefined => {
  if (!Array.isArray(v) || v.length > maxEntries) return undefined;
  if (v.some(item => !isNonEmptyString(item, maxUnits))) return undefined;
  return [...new Set(v as string[])].sort(codeUnitCompare);
};

/** Validate the complete v2 input BEFORE any projection work. Typed INVALID_INPUT, never throws. */
function normalizeQuery(input: unknown): Result<NormalizedQuery> {
  if (!isRecord(input)) return invalid("Memory context v2 input must be an object.");
  const allowed = ["asOf", "text", "noteIds", "diaryIds", "historyAt", "eventRange", "filters", "graph", "includeDiaryEventTimeClaims", "budget"];
  if (Object.keys(input).some(k => !allowed.includes(k))) {
    return invalid(`Memory context v2 input accepts only ${allowed.join(", ")}.`);
  }
  const asOf = parseEventTimeInstant(input.asOf);
  if (!asOf.ok) return invalid("Memory context v2 requires an explicit strict RFC3339 asOf instant with timezone.");
  const asOfMs = asOf.value;

  let text: string | undefined;
  if (input.text !== undefined) {
    if (typeof input.text !== "string" || input.text.length > MAX_TEXT_UNITS) {
      return invalid(`Memory context v2 text must be a string of at most ${MAX_TEXT_UNITS} UTF-16 units.`);
    }
    text = input.text;
  }
  const queryTokens = text === undefined ? [] : tokenize(text);

  const noteIds = input.noteIds === undefined ? [] : parseStringArray(input.noteIds, MAX_EXPLICIT_IDS_TOTAL, MAX_ID_UNITS);
  if (input.noteIds !== undefined && !noteIds) return invalid("Memory context v2 noteIds must be bounded non-empty strings.");
  const diaryIds = input.diaryIds === undefined ? [] : parseStringArray(input.diaryIds, MAX_EXPLICIT_IDS_TOTAL, MAX_ID_UNITS);
  if (input.diaryIds !== undefined && !diaryIds) return invalid("Memory context v2 diaryIds must be bounded non-empty strings.");
  if ((noteIds?.length ?? 0) + (diaryIds?.length ?? 0) > MAX_EXPLICIT_IDS_TOTAL) {
    return invalid(`Memory context v2 accepts at most ${MAX_EXPLICIT_IDS_TOTAL} explicit IDs in total.`);
  }

  let historyAtMs: number | undefined;
  let historyAt: string | undefined;
  if (input.historyAt !== undefined) {
    const parsed = parseEventTimeInstant(input.historyAt);
    if (!parsed.ok) return invalid("Memory context v2 historyAt must be a strict RFC3339 instant with timezone.");
    if (parsed.value > asOfMs) return invalid("Memory context v2 historyAt must not be after asOf.");
    historyAtMs = parsed.value;
    historyAt = new Date(parsed.value).toISOString();
  }

  let eventFromMs: number | undefined;
  let eventToMs: number | undefined;
  if (input.eventRange !== undefined) {
    if (!isRecord(input.eventRange) || Object.keys(input.eventRange).some(k => k !== "from" && k !== "to")) {
      return invalid("Memory context v2 eventRange accepts only from and to.");
    }
    const from = parseEventTimeInstant(input.eventRange.from);
    if (!from.ok) return invalid("Memory context v2 eventRange from must be a strict RFC3339 instant with timezone.");
    const to = parseEventTimeInstant(input.eventRange.to);
    if (!to.ok) return invalid("Memory context v2 eventRange to must be a strict RFC3339 instant with timezone.");
    if (from.value >= to.value) return invalid("Memory context v2 eventRange requires from < to.");
    eventFromMs = from.value;
    eventToMs = to.value;
  }

  let tags: readonly string[] = [];
  let categories: readonly string[] = [];
  let pinnedOnly = false;
  if (input.filters !== undefined) {
    if (!isRecord(input.filters) || Object.keys(input.filters).some(k => k !== "tags" && k !== "categories" && k !== "pinnedOnly")) {
      return invalid("Memory context v2 filters accept only tags, categories and pinnedOnly.");
    }
    if (input.filters.tags !== undefined) {
      const parsed = parseStringArray(input.filters.tags, MAX_FILTER_STRINGS, MAX_STRING_UNITS);
      if (!parsed) return invalid("Memory context v2 filter tags must be bounded non-empty strings.");
      tags = parsed;
    }
    if (input.filters.categories !== undefined) {
      const parsed = parseStringArray(input.filters.categories, MAX_FILTER_STRINGS, MAX_STRING_UNITS);
      if (!parsed) return invalid("Memory context v2 filter categories must be bounded non-empty strings.");
      categories = parsed;
    }
    if (input.filters.pinnedOnly !== undefined) {
      if (typeof input.filters.pinnedOnly !== "boolean") return invalid("Memory context v2 pinnedOnly must be a boolean.");
      pinnedOnly = input.filters.pinnedOnly;
    }
  }

  let graphEnabled = false;
  let graphDirection: "in" | "out" | "both" = "both";
  let graphDepth = 1;
  let graphRelations: readonly string[] | undefined;
  if (input.graph !== undefined) {
    if (!isRecord(input.graph) || Object.keys(input.graph).some(k => !["enabled", "direction", "depth", "relations"].includes(k))) {
      return invalid("Memory context v2 graph accepts only enabled, direction, depth and relations.");
    }
    if (input.graph.enabled !== undefined) {
      if (typeof input.graph.enabled !== "boolean") return invalid("Memory context v2 graph enabled must be a boolean.");
      graphEnabled = input.graph.enabled;
    }
    if (input.graph.direction !== undefined) {
      if (input.graph.direction !== "in" && input.graph.direction !== "out" && input.graph.direction !== "both") {
        return invalid("Memory context v2 graph direction must be in, out or both.");
      }
      graphDirection = input.graph.direction;
    }
    if (input.graph.depth !== undefined) {
      if (typeof input.graph.depth !== "number" || !Number.isInteger(input.graph.depth)
        || input.graph.depth < 0 || input.graph.depth > 2) {
        return invalid("Memory context v2 graph depth must be an integer between 0 and 2.");
      }
      graphDepth = input.graph.depth;
    }
    if (input.graph.relations !== undefined) {
      const parsed = parseStringArray(input.graph.relations, MAX_RELATIONS, MAX_STRING_UNITS);
      if (!parsed) return invalid(`Memory context v2 graph relations must be at most ${MAX_RELATIONS} non-empty strings.`);
      graphRelations = parsed;
    }
  }

  let includeEventClaims = false;
  if (input.includeDiaryEventTimeClaims !== undefined) {
    if (typeof input.includeDiaryEventTimeClaims !== "boolean") {
      return invalid("Memory context v2 includeDiaryEventTimeClaims must be a boolean.");
    }
    includeEventClaims = input.includeDiaryEventTimeClaims;
  }

  const budgetMutable: { -readonly [K in keyof MemoryContextV2Budget]: number } = { ...BUDGET_DEFAULTS };
  if (input.budget !== undefined) {
    if (!isRecord(input.budget) || Object.keys(input.budget).some(k => !BUDGET_KEYS.includes(k as keyof MemoryContextV2Budget))) {
      return invalid(`Memory context v2 budget accepts only ${BUDGET_KEYS.join(", ")}.`);
    }
    for (const key of BUDGET_KEYS) {
      const raw = input.budget[key];
      if (raw === undefined) continue;
      if (typeof raw !== "number" || !Number.isInteger(raw) || raw < 0 || raw > BUDGET_MAXIMA[key]) {
        return invalid(`Memory context v2 budget ${key} must be an integer between 0 and ${BUDGET_MAXIMA[key]}.`);
      }
      budgetMutable[key] = raw;
    }
  }
  const budget: MemoryContextV2Budget = budgetMutable;

  return ok({
    asOfMs, asOf: new Date(asOfMs).toISOString(), text, queryTokens,
    noteIds: noteIds ?? [], diaryIds: diaryIds ?? [],
    historyAtMs, historyAt, eventFromMs, eventToMs,
    tags, categories, pinnedOnly,
    graphEnabled, graphDirection, graphDepth, graphRelations,
    includeEventClaims, budget
  });
}

/** One eligible note projection: current content or one real historical revision. */
interface NoteProjection {
  readonly note: MemoryNote;
  readonly content: string;
  readonly revisionId: string | undefined;
  readonly document: LexicalDocument;
}

interface DiaryProjection {
  readonly entry: DiaryEntry;
  readonly document: LexicalDocument;
}

/** One ranked candidate over a typed identity. */
interface Candidate {
  readonly kind: "note" | "diary";
  readonly id: string;
  readonly revisionId: string | undefined;
  readonly identity: string;
  readonly projection: NoteProjection | DiaryProjection;
  readonly matchClass: RetrievalMatchClass;
  readonly score: number;
  readonly matchedCount: number;
  readonly timestampMs: number;
  classRank: number;
  viaGraph: boolean;
  viaProvenance: boolean;
}

const identityOf = (kind: "note" | "diary", id: string, revisionId: string | undefined): string =>
  revisionId === undefined ? `${kind}:${id}` : `${kind}:${id}@${revisionId}`;

const citeOf = (kind: "note" | "diary", id: string, revisionId: string | undefined): string =>
  revisionId === undefined ? `${kind}:${id}` : `${kind}:${id}@${revisionId}`;

/** Historical lexical document: the ADMITTED REVISION TEXT only (never today's summary/metadata). */
const historicalDocument = (note: MemoryNote, content: string): LexicalDocument => {
  const tokens = tokenize(content);
  return {
    id: note.id, tokens, tokenSet: new Set(tokens), phraseText: tokens.join(" "),
    tagTokens: new Set<string>(), metadataTokens: new Set<string>()
  };
};

/** Diary lexical classification: exact/full/partial only (no fabricated tag class). */
const classifyDiary = (document: LexicalDocument, queryTokens: readonly string[]): {
  matchClass: RetrievalMatchClass; matchedCount: number;
} | undefined => {
  const matchedCount = queryTokens.filter(token => document.tokenSet.has(token)).length;
  if (matchedCount === 0) return undefined;
  if (containsPhrase(document.tokens, queryTokens as string[])) return { matchClass: "exact_phrase", matchedCount };
  if (matchedCount === queryTokens.length) return { matchClass: "full_token_match", matchedCount };
  return { matchClass: "partial_token_match", matchedCount };
};

/** Never split a Unicode surrogate pair when truncating. */
const safeSlice = (value: string, maxUnits: number): string => {
  if (value.length <= maxUnits) return value;
  let end = Math.max(0, maxUnits);
  if (end > 0 && end < value.length) {
    const code = value.charCodeAt(end - 1);
    if (code >= 0xd800 && code <= 0xdbff) end--;
  }
  return value.slice(0, end);
};

/** The active (asOf-containing) interval of an edge, mirroring classifyEdgeTemporal's first-match rule. */
const activeIntervalOf = (edge: MindGraphEdge, asOfMs: number) => {
  const temporal = edge.temporal;
  if (temporal === undefined) return undefined;
  for (const interval of temporal.intervals) {
    const from = parseEventTimeInstant(interval.from);
    if (!from.ok) return undefined;
    let toMs: number | null = null;
    if (interval.to !== null) {
      const to = parseEventTimeInstant(interval.to);
      if (!to.ok) return undefined;
      toMs = to.value;
    }
    if (asOfMs >= from.value && (toMs === null || asOfMs < toMs)) return interval;
  }
  return undefined;
};

const descriptorKeyOf = (kind: GraphEvidenceKind, sourceId: string, revisionId: string | undefined, stance: GraphEvidenceStance): string =>
  `${kind}|${sourceId}|${revisionId ?? ""}|${stance}`;

const descriptorCiteOf = (kind: GraphEvidenceKind, sourceId: string, revisionId: string | undefined, stance: GraphEvidenceStance): string =>
  `evidence:${kind}:${sourceId}${revisionId ? `@${revisionId}` : ""}:${stance}`;

interface GraphContribution {
  readonly seedRank: number;
  readonly seedIdentity: string;
  readonly path: OrderedGraphPath | undefined; // undefined = provenance-only contribution
  readonly targetIdentity: string | undefined;
  readonly targetKind: "note" | "diary" | undefined;
  readonly targetProjection: NoteProjection | DiaryProjection | undefined;
  readonly linkKind: "provenance" | "verified_temporal";
  readonly anchorIdentity: string | undefined;
}

/**
 * Build one detached deterministic v2 fusion result over one consistent
 * generation view. Synchronous, read-only, no host calls, no Date.now.
 */
export function buildMemoryContextV2(state: FusionV2State, input: unknown): Result<MemoryContextV2> {
  const normalized = normalizeQuery(input);
  if (!normalized.ok) return normalized;
  const q = normalized.value;
  const budget = q.budget;
  const historyMode = q.historyAtMs !== undefined;

  // ---- Phase 1: eligibility projection (ALWAYS before ranking/expansion) ----
  const noteEligible = (note: MemoryNote): boolean =>
    note.status === "active" &&
    (!note.expiresAt || note.expiresAt.getTime() > q.asOfMs) &&
    note.createdAt.getTime() <= q.asOfMs &&
    note.updatedAt.getTime() <= q.asOfMs &&
    (!q.pinnedOnly || note.pinned) &&
    (q.tags.length === 0 || q.tags.every(tag => note.tags.includes(tag))) &&
    (q.categories.length === 0 || (note.category !== undefined && q.categories.includes(note.category)));

  const diaryEligible = (entry: DiaryEntry): boolean => {
    if (entry.createdAt.getTime() > q.asOfMs || entry.updatedAt.getTime() > q.asOfMs) return false;
    if (q.eventFromMs !== undefined && q.eventToMs !== undefined) {
      const eventAt = entry.eventAt;
      if (!(eventAt instanceof Date)) return false; // unknown dates omitted when a range is requested
      const ms = eventAt.getTime();
      if (Number.isNaN(ms) || ms < q.eventFromMs || ms >= q.eventToMs) return false;
    }
    return true;
  };

  const noteProjections = new Map<string, NoteProjection>();
  const eligibleNoteById = new Map<string, MemoryNote>();
  let historyUnavailable = 0;
  for (const note of state.notes) {
    if (!noteEligible(note)) continue;
    eligibleNoteById.set(note.id, note);
    if (!historyMode) {
      noteProjections.set(note.id, { note, content: note.content, revisionId: undefined, document: documentForNote(note) });
      continue;
    }
    // Historical selection: latest ACTUAL chain revision with createdAt <= cutoff;
    // chain order breaks equal timestamps. No revision => honest unavailable.
    const revisions = note.revisions ?? [];
    let selected: { revisionId: string; content: string; createdAtMs: number } | undefined;
    for (const revision of revisions) {
      const createdAtMs = revision.createdAt.getTime();
      if (createdAtMs <= q.historyAtMs!) selected = { revisionId: revision.revisionId, content: revision.content, createdAtMs };
    }
    if (!selected) { historyUnavailable++; continue; }
    noteProjections.set(note.id, {
      note, content: selected.content, revisionId: selected.revisionId,
      document: historicalDocument(note, selected.content)
    });
  }

  const diaryProjections = new Map<string, DiaryProjection>();
  const eligibleDiaryById = new Map<string, DiaryEntry>();
  for (const entry of state.diary) {
    if (!diaryEligible(entry)) continue;
    if (historyMode && (entry.createdAt.getTime() > q.historyAtMs! || entry.updatedAt.getTime() > q.historyAtMs!)) {
      // Diary has no revision chain: only record times <= cutoff are honestly known.
      historyUnavailable++;
      continue;
    }
    eligibleDiaryById.set(entry.id, entry);
    diaryProjections.set(entry.id, { entry, document: documentForDiary(entry) });
  }

  // ---- Phase 2: direct candidates (explicit + lexical), dedup by typed identity ----
  const candidates = new Map<string, Candidate>();
  const registerCandidate = (candidate: Candidate): void => {
    const existing = candidates.get(candidate.identity);
    if (!existing) { candidates.set(candidate.identity, candidate); return; }
    // Retain the best class; merge discovery flags; never duplicate or boost.
    if (CLASS_ORDER[candidate.matchClass] < CLASS_ORDER[existing.matchClass]) {
      candidates.set(candidate.identity, {
        ...candidate,
        viaGraph: existing.viaGraph || candidate.viaGraph,
        viaProvenance: existing.viaProvenance || candidate.viaProvenance
      });
    } else {
      existing.viaGraph = existing.viaGraph || candidate.viaGraph;
      existing.viaProvenance = existing.viaProvenance || candidate.viaProvenance;
    }
  };

  for (const id of q.noteIds) {
    const projection = noteProjections.get(id);
    if (!projection) continue; // missing/ineligible explicit IDs are not evidence
    registerCandidate({
      kind: "note", id, revisionId: projection.revisionId, identity: identityOf("note", id, projection.revisionId),
      projection, matchClass: "explicit_id",
      score: projection.note.importance * 0.05 + projection.note.confidence * 0.025,
      matchedCount: 0, timestampMs: projection.note.updatedAt.getTime(),
      classRank: 0, viaGraph: false, viaProvenance: false
    });
  }
  for (const id of q.diaryIds) {
    const projection = diaryProjections.get(id);
    if (!projection) continue;
    registerCandidate({
      kind: "diary", id, revisionId: undefined, identity: identityOf("diary", id, undefined),
      projection, matchClass: "explicit_id", score: 0, matchedCount: 0,
      timestampMs: projection.entry.updatedAt.getTime(),
      classRank: 0, viaGraph: false, viaProvenance: false
    });
  }
  if (q.queryTokens.length > 0) {
    for (const projection of noteProjections.values()) {
      const lexical = classifyLexical(
        projection.document.tokens, projection.document.tokenSet,
        projection.document.tagTokens, projection.document.metadataTokens,
        q.queryTokens as string[]
      );
      if (!lexical) continue;
      const note = projection.note;
      registerCandidate({
        kind: "note", id: note.id, revisionId: projection.revisionId,
        identity: identityOf("note", note.id, projection.revisionId),
        projection, matchClass: lexical.matchClass,
        score: lexical.score + note.importance * 0.05 + note.confidence * 0.025,
        matchedCount: lexical.matchedTokens.length,
        timestampMs: (note.updatedAt ?? note.createdAt).getTime(),
        classRank: 0, viaGraph: false, viaProvenance: false
      });
    }
    for (const projection of diaryProjections.values()) {
      const lexical = classifyDiary(projection.document, q.queryTokens);
      if (!lexical) continue;
      const entry = projection.entry;
      registerCandidate({
        kind: "diary", id: entry.id, revisionId: undefined, identity: identityOf("diary", entry.id, undefined),
        projection, matchClass: lexical.matchClass, score: lexical.matchedCount,
        matchedCount: lexical.matchedCount, timestampMs: entry.updatedAt.getTime(),
        classRank: 0, viaGraph: false, viaProvenance: false
      });
    }
  }

  // ---- Phase 3: source-local ranks, global order, shortlist caps, direct selection ----
  const kindOrder = (kind: "note" | "diary"): number => kind === "note" ? 0 : 1;
  const sourceLocalCompare = (a: Candidate, b: Candidate): number => {
    if (a.kind !== b.kind) return 0; // ranks are per pillar
    if (a.kind === "note") {
      return b.score - a.score || b.timestampMs - a.timestampMs || codeUnitCompare(a.id, b.id);
    }
    return b.matchedCount - a.matchedCount || b.timestampMs - a.timestampMs || codeUnitCompare(a.id, b.id);
  };
  const globalCompare = (a: Candidate, b: Candidate): number =>
    CLASS_ORDER[a.matchClass] - CLASS_ORDER[b.matchClass] ||
    a.classRank - b.classRank ||
    kindOrder(a.kind) - kindOrder(b.kind) ||
    codeUnitCompare(a.identity, b.identity);

  const assignRanks = (pillar: readonly Candidate[]): void => {
    const byClass = new Map<RetrievalMatchClass, Candidate[]>();
    for (const candidate of pillar) {
      const arr = byClass.get(candidate.matchClass) ?? [];
      arr.push(candidate);
      byClass.set(candidate.matchClass, arr);
    }
    for (const arr of byClass.values()) {
      arr.sort(sourceLocalCompare);
      arr.forEach((candidate, index) => { candidate.classRank = index + 1; });
    }
  };

  const noteCandidates = [...candidates.values()].filter(c => c.kind === "note");
  const diaryCandidates = [...candidates.values()].filter(c => c.kind === "diary");
  assignRanks(noteCandidates);
  assignRanks(diaryCandidates);

  const shortlist = (pillar: Candidate[]): { kept: Candidate[]; exhausted: boolean } => {
    const sorted = [...pillar].sort(globalCompare);
    return { kept: sorted.slice(0, DIRECT_SHORTLIST_CAP), exhausted: sorted.length > DIRECT_SHORTLIST_CAP };
  };
  const noteShortlist = shortlist(noteCandidates);
  const diaryShortlist = shortlist(diaryCandidates);
  const directOrdered = [...noteShortlist.kept, ...diaryShortlist.kept].sort(globalCompare);

  const selected = new Map<string, Candidate>();
  let noteCount = 0, diaryCount = 0;
  for (const candidate of directOrdered) {
    if (selected.size >= budget.maxItems) break;
    if (candidate.kind === "note") {
      if (noteCount >= budget.maxNotes) continue;
      noteCount++;
    } else {
      if (diaryCount >= budget.maxDiary) continue;
      diaryCount++;
    }
    selected.set(candidate.identity, candidate);
  }
  const selectedDirect = [...selected.values()];

  // ---- Phase 4: graph + provenance contributions (opt-in, path-closed) ----
  const nodeById = new Map(state.nodes.map(n => [n.id, n]));
  const edgeById = new Map(state.edges.map(e => [e.id, e]));
  const contributions: GraphContribution[] = [];
  const graphClassificationCounts = { supported: 0, disputed: 0, unavailable: 0, inactive: 0, unknown: 0, unverified: 0 };
  const seenDiagnosticEdges = new Map<string, string>();
  let graphCandidatesEvaluated = 0;
  let graphCandidatesExhausted = false;
  let excludedPathsIneligible = 0;
  let graphNodesExcludedIneligible = 0;
  let seedsUsed = 0;

  // Node eligibility for traversal: memory:/diary: endpoints must resolve to
  // eligible sources (never traverse a hidden source as a bridge); plain
  // entities must be genuinely present.
  const nodeEligibleForTraversal = (nodeId: string): boolean => {
    if (nodeId.startsWith("memory:")) return eligibleNoteById.has(nodeId.slice(7));
    if (nodeId.startsWith("diary:")) return eligibleDiaryById.has(nodeId.slice(6));
    return nodeById.has(nodeId);
  };

  const historyExpansionRefused = historyMode && q.graphEnabled;
  if (q.graphEnabled && !historyMode && selectedDirect.length > 0 && budget.maxNodes > 0 && budget.maxEdges > 0) {
    // Eligibility-wrapped resolver: ineligible sources resolve as missing, so
    // dependent edges classify unavailable and never participate (fail-closed).
    const eligibleResolver: GraphEvidenceResolver = {
      resolveNote: id => eligibleNoteById.get(id),
      resolveDiary: id => eligibleDiaryById.get(id),
      resolveEdge: id => {
        const edge = edgeById.get(id);
        if (!edge) return undefined;
        if (!nodeEligibleForTraversal(edge.source) || !nodeEligibleForTraversal(edge.target)) return undefined;
        return edge;
      }
    };
    // T5 P0 (owner-authorized): eligibility gates expansion itself, not only the
    // final paths — an ineligible node is never a path target or a bridge, so a
    // supported hidden route cannot win a tie over an eligible alternative.
    const graphState: GraphQueryState = {
      nodes: state.nodes, edges: state.edges, resolver: eligibleResolver,
      nodeEligible: nodeEligibleForTraversal
    };

    const seeds = selectedDirect
      .map((candidate, index) => ({ candidate, rank: index + 1, nodeId: `${candidate.kind === "note" ? "memory" : "diary"}:${candidate.id}` }))
      .filter(seed => nodeById.has(seed.nodeId))
      .slice(0, MAX_SEEDS);
    seedsUsed = seeds.length;

    for (const seed of seeds) {
      const parsed: ParsedGraphQuery = {
        root: seed.nodeId, asOfMs: q.asOfMs, depth: q.graphDepth,
        direction: q.graphDirection, relations: q.graphRelations,
        maxNodes: BUDGET_MAXIMA.maxNodes, maxEdges: BUDGET_MAXIMA.maxEdges
      };
      const traversal = traverseGraphPaths(graphState, parsed);
      if (!traversal.ok) continue;
      graphNodesExcludedIneligible += traversal.value.nodesExcludedIneligible;
      graphCandidatesEvaluated += traversal.value.candidatesEvaluated;
      graphCandidatesExhausted = graphCandidatesExhausted || traversal.value.candidatesExhausted;
      for (const diagnostic of traversal.value.diagnostics) {
        if (!seenDiagnosticEdges.has(diagnostic.edgeId)) {
          seenDiagnosticEdges.set(diagnostic.edgeId, diagnostic.classification);
        }
      }
      for (const path of traversal.value.paths) {
        // Defensive post-check (T5 P0): expansion is already eligibility-gated,
        // so this never fires in practice; kept as a fail-closed net.
        // Every memory:/diary: node on the path must be eligible.
        const pathNodes: string[] = [path.root];
        let current = path.root;
        for (const edge of path.edges) {
          const next = edge.source === current ? edge.target : edge.source;
          pathNodes.push(next);
          current = next;
        }
        if (!pathNodes.every(nodeEligibleForTraversal)) { excludedPathsIneligible++; continue; }
        const targetNode = path.target;
        let targetKind: "note" | "diary" | undefined;
        let targetProjection: NoteProjection | DiaryProjection | undefined;
        let targetIdentity: string | undefined;
        if (targetNode.startsWith("memory:")) {
          const id = targetNode.slice(7);
          const projection = noteProjections.get(id);
          if (projection) {
            targetKind = "note"; targetProjection = projection;
            targetIdentity = identityOf("note", id, projection.revisionId);
          }
        } else if (targetNode.startsWith("diary:")) {
          const id = targetNode.slice(6);
          const projection = diaryProjections.get(id);
          if (projection) {
            targetKind = "diary"; targetProjection = projection;
            targetIdentity = identityOf("diary", id, undefined);
          }
        }
        contributions.push({
          seedRank: seed.rank, seedIdentity: seed.candidate.identity, path,
          targetIdentity, targetKind, targetProjection,
          linkKind: "verified_temporal", anchorIdentity: undefined
        });
      }
    }
    for (const classification of seenDiagnosticEdges.values()) {
      if (classification === "disputed") graphClassificationCounts.disputed++;
      else if (classification === "unavailable") graphClassificationCounts.unavailable++;
      else if (classification === "inactive") graphClassificationCounts.inactive++;
      else if (classification === "unknown") graphClassificationCounts.unknown++;
      else if (classification === "unverified") graphClassificationCounts.unverified++;
    }
  }

  // Provenance-only contributions: direct parents of selected items, once each.
  // Current mode only — historical mode is bounded revision-time retrieval and
  // never reconstructs historical relationships. Pairs are recorded whenever
  // BOTH endpoints can be emitted (linked evidence stays inspectable); a
  // contribution that recalls a not-otherwise-selected parent is additionally
  // created within the bounded cap.
  const provenancePairs: { a: string; b: string }[] = [];
  if (!historyMode) {
    let provenanceUsed = 0;
    for (const candidate of selectedDirect) {
      if (candidate.kind !== "note") continue;
      const note = (candidate.projection as NoteProjection).note;
      const parents: { kind: "note" | "diary"; id: string }[] = [];
      if (note.provenance.parentDiaryId !== undefined) parents.push({ kind: "diary", id: note.provenance.parentDiaryId });
      if (note.provenance.parentNoteId !== undefined && note.provenance.parentNoteId !== note.id) {
        parents.push({ kind: "note", id: note.provenance.parentNoteId });
      }
      for (const parent of parents) {
        const projection = parent.kind === "diary"
          ? diaryProjections.get(parent.id)
          : noteProjections.get(parent.id);
        if (!projection) continue; // missing/ineligible parents are not evidence
        const parentIdentity = parent.kind === "diary"
          ? identityOf("diary", parent.id, undefined)
          : identityOf("note", parent.id, (projection as NoteProjection).revisionId);
        provenancePairs.push({ a: candidate.identity, b: parentIdentity });
        if (provenanceUsed >= PROVENANCE_LINK_CAP) continue;
        if (candidates.has(parentIdentity) || selected.has(parentIdentity)) continue;
        contributions.push({
          seedRank: candidate.classRank, seedIdentity: candidate.identity, path: undefined,
          targetIdentity: parentIdentity,
          targetKind: parent.kind, targetProjection: projection,
          linkKind: "provenance", anchorIdentity: candidate.identity
        });
        provenanceUsed++;
      }
    }
  }

  // Deterministic contribution order: anchor/seed rank, shortest depth,
  // edge-ID sequence, then target identity. Provenance contributions carry no
  // path (depth 0, empty edge sequence).
  contributions.sort((a, b) =>
    a.seedRank - b.seedRank ||
    (a.path?.edges.length ?? 0) - (b.path?.edges.length ?? 0) ||
    (a.path && b.path ? compareGraphPathIds(a.path.edges, b.path.edges) : 0) ||
    codeUnitCompare(a.targetIdentity ?? "", b.targetIdentity ?? ""));

  // Path-closed atomic admission across node/edge/evidence/item budgets.
  const admittedNodes = new Set<string>();
  const admittedEdges = new Map<string, MindGraphEdge>();
  const emittedDescriptors = new Map<string, MemoryContextV2EvidenceRef>();
  const admittedRelationships: { a: string; b: string; kind: "provenance" | "verified_temporal" }[] = [];
  let omittedPathsBudgetLimited = 0;

  for (const contribution of contributions) {
    const path = contribution.path;
    const missing = path ? pathMissingResources(path, admittedNodes, admittedEdges) : { nodes: [], edges: [] };
    if (!missing) { omittedPathsBudgetLimited++; continue; }

    // Item admission for a new graph/provenance-only target.
    let itemBlocked = false;
    const targetIsNew = contribution.targetIdentity !== undefined
      && contribution.targetKind !== undefined
      && contribution.targetProjection !== undefined
      && !candidates.has(contribution.targetIdentity)
      && !selected.has(contribution.targetIdentity);
    if (targetIsNew) {
      if (selected.size >= budget.maxItems) itemBlocked = true;
      else if (contribution.targetKind === "note" && noteCount >= budget.maxNotes) itemBlocked = true;
      else if (contribution.targetKind === "diary" && diaryCount >= budget.maxDiary) itemBlocked = true;
    }

    // Evidence descriptors brought by the newly admitted edges (active interval only).
    const newDescriptorKeys: string[] = [];
    for (const edge of missing.edges) {
      const interval = activeIntervalOf(edge, q.asOfMs);
      if (!interval) continue;
      for (const ref of interval.evidence) {
        const key = descriptorKeyOf(ref.kind, ref.sourceId, ref.revisionId, ref.stance);
        if (!emittedDescriptors.has(key) && !newDescriptorKeys.includes(key)) newDescriptorKeys.push(key);
      }
    }

    const nodesFit = admittedNodes.size + missing.nodes.length <= budget.maxNodes;
    const edgesFit = admittedEdges.size + missing.edges.length <= budget.maxEdges;
    const evidenceFit = emittedDescriptors.size + newDescriptorKeys.length <= budget.maxEvidenceRefs;
    if (!nodesFit || !edgesFit || !evidenceFit || itemBlocked) {
      omittedPathsBudgetLimited++;
      continue;
    }

    for (const id of missing.nodes) admittedNodes.add(id);
    for (const edge of missing.edges) admittedEdges.set(edge.id, edge);
    for (const edge of missing.edges) {
      const interval = activeIntervalOf(edge, q.asOfMs);
      if (!interval) continue;
      for (const ref of interval.evidence) {
        const key = descriptorKeyOf(ref.kind, ref.sourceId, ref.revisionId, ref.stance);
        if (!emittedDescriptors.has(key)) {
          emittedDescriptors.set(key, {
            kind: ref.kind, sourceId: ref.sourceId,
            ...(ref.revisionId !== undefined ? { revisionId: ref.revisionId } : {}),
            stance: ref.stance,
            cite: descriptorCiteOf(ref.kind, ref.sourceId, ref.revisionId, ref.stance)
          });
        }
      }
    }

    if (targetIsNew && contribution.targetKind && contribution.targetProjection && contribution.targetIdentity) {
      const projection = contribution.targetProjection;
      const isNote = contribution.targetKind === "note";
      const note = isNote ? (projection as NoteProjection).note : undefined;
      const entry = isNote ? undefined : (projection as DiaryProjection).entry;
      const candidate: Candidate = {
        kind: contribution.targetKind,
        id: isNote ? note!.id : entry!.id,
        revisionId: isNote ? (projection as NoteProjection).revisionId : undefined,
        identity: contribution.targetIdentity,
        projection,
        matchClass: "graph_only",
        score: 0,
        matchedCount: 0,
        timestampMs: isNote ? note!.updatedAt.getTime() : entry!.updatedAt.getTime(),
        classRank: 0,
        viaGraph: contribution.linkKind === "verified_temporal",
        viaProvenance: contribution.linkKind === "provenance"
      };
      registerCandidate(candidate);
      selected.set(candidate.identity, candidate);
      if (isNote) noteCount++; else diaryCount++;
    }
    // Record the admitted relationship for link finalization (emitted-only later).
    if (contribution.linkKind === "provenance" && contribution.anchorIdentity && contribution.targetIdentity) {
      admittedRelationships.push({ a: contribution.anchorIdentity, b: contribution.targetIdentity, kind: "provenance" });
    } else if (contribution.linkKind === "verified_temporal" && contribution.targetIdentity) {
      admittedRelationships.push({ a: contribution.seedIdentity, b: contribution.targetIdentity, kind: "verified_temporal" });
    }
  }

  // Provenance pairs between selected items and their eligible direct parents
  // are admitted relationships too; Phase 6 keeps only pairs whose BOTH
  // endpoints were actually emitted (never dangling references).
  for (const pair of provenancePairs) {
    admittedRelationships.push({ a: pair.a, b: pair.b, kind: "provenance" });
  }

  // Graph omission counts over the actually evaluated (post-filter) path set.
  const evaluatedNodes = new Set<string>();
  const evaluatedEdges = new Set<string>();
  const evaluatedDescriptorKeys = new Set<string>();
  for (const contribution of contributions) {
    if (!contribution.path) continue;
    evaluatedNodes.add(contribution.path.root);
    let current = contribution.path.root;
    for (const edge of contribution.path.edges) {
      evaluatedEdges.add(edge.id);
      const interval = activeIntervalOf(edge, q.asOfMs);
      if (interval) {
        for (const ref of interval.evidence) {
          evaluatedDescriptorKeys.add(descriptorKeyOf(ref.kind, ref.sourceId, ref.revisionId, ref.stance));
        }
      }
      const next = edge.source === current ? edge.target : edge.source;
      evaluatedNodes.add(next);
      current = next;
    }
  }
  let nodesOmitted = 0;
  for (const id of evaluatedNodes) if (!admittedNodes.has(id)) nodesOmitted++;
  let edgesOmitted = 0;
  for (const id of evaluatedEdges) if (!admittedEdges.has(id)) edgesOmitted++;
  let evidenceRefsOmitted = 0;
  for (const key of evaluatedDescriptorKeys) if (!emittedDescriptors.has(key)) evidenceRefsOmitted++;

  // Supported-edge count over evaluated paths (distinct edges on accepted paths).
  let supportedEdges = 0;
  const supportedEdgeIds = new Set<string>();
  for (const contribution of contributions) {
    if (!contribution.path) continue;
    for (const edge of contribution.path.edges) supportedEdgeIds.add(edge.id);
  }
  supportedEdges = supportedEdgeIds.size;

  // ---- Phase 5: final global order + character budget + emission ----
  const selectedOrdered = [...selected.values()].sort((a, b) => {
    // Direct candidates keep their global order; graph/provenance-only follow
    // in contribution admission order (class graph_only is always last).
    const classDelta = CLASS_ORDER[a.matchClass] - CLASS_ORDER[b.matchClass];
    if (classDelta !== 0) return classDelta;
    if (a.matchClass !== "graph_only") return globalCompare(a, b);
    return 0; // stable: admission order preserved for graph_only
  });
  // Re-assign class ranks for graph_only candidates within their pillar in emission order.
  {
    const graphOnlyByPillar = new Map<string, Candidate[]>();
    for (const candidate of selectedOrdered) {
      if (candidate.matchClass !== "graph_only") continue;
      const arr = graphOnlyByPillar.get(candidate.kind) ?? [];
      arr.push(candidate);
      graphOnlyByPillar.set(candidate.kind, arr);
    }
    for (const arr of graphOnlyByPillar.values()) arr.forEach((c, i) => { c.classRank = i + 1; });
  }

  const emittedItems: MemoryContextV2Item[] = [];
  const emittedIdentities = new Set<string>();
  let usedChars = 0;
  let charsOmitted = 0;
  for (const candidate of selectedOrdered) {
    const isNote = candidate.kind === "note";
    const content = isNote
      ? (candidate.projection as NoteProjection).content
      : (candidate.projection as DiaryProjection).entry.content;
    let excerpt: string;
    const remaining = budget.maxChars - usedChars;
    if (content.length <= remaining) {
      excerpt = content;
    } else if (remaining >= 4) {
      const head = safeSlice(content, remaining - 3);
      if (!head) continue; // no phantom record once the char budget is exhausted
      excerpt = head + "...";
    } else if (remaining >= 1) {
      const head = safeSlice(content, remaining);
      if (!head) continue;
      excerpt = head;
    } else {
      continue; // omitted completely by the char budget (counted below)
    }
    usedChars += excerpt.length;
    if (excerpt.length < content.length) charsOmitted += content.length - excerpt.length;

    const note = isNote ? (candidate.projection as NoteProjection).note : undefined;
    const entry = isNote ? undefined : (candidate.projection as DiaryProjection).entry;
    const item: MemoryContextV2Item = {
      kind: candidate.kind,
      id: candidate.id,
      ...(candidate.revisionId !== undefined ? { revisionId: candidate.revisionId } : {}),
      history: candidate.revisionId !== undefined ? "historical_revision" : "current",
      excerpt,
      retrievalClass: candidate.matchClass,
      classRank: candidate.classRank,
      score: candidate.score,
      ...(note ? {
        provenance: {
          kind: note.provenance.kind,
          ...(note.provenance.parentNoteId !== undefined ? { parentNoteId: note.provenance.parentNoteId } : {}),
          ...(note.provenance.parentDiaryId !== undefined ? { parentDiaryId: note.provenance.parentDiaryId } : {}),
          ...(note.provenance.lastEditKind !== undefined ? { lastEditKind: note.provenance.lastEditKind } : {})
        },
        pinned: note.pinned
      } : {}),
      ...(!isNote && q.includeEventClaims && entry?.eventAt !== undefined ? {
        eventTimeClaim: {
          eventAt: entry.eventAt.toISOString(),
          provenance: "caller_claimed" as const
        }
      } : {}),
      links: [],
      cite: citeOf(candidate.kind, candidate.id, candidate.revisionId)
    };
    emittedItems.push(item);
    emittedIdentities.add(candidate.identity);
  }

  // ---- Phase 6: links (emitted endpoints only), conflicts, assembly ----
  const citeByIdentity = new Map<string, string>();
  for (const item of emittedItems) {
    const identity = item.revisionId !== undefined ? `${item.kind}:${item.id}@${item.revisionId}` : `${item.kind}:${item.id}`;
    citeByIdentity.set(identity, item.cite);
  }
  let linksOmitted = 0;
  const linksByIdentity = new Map<string, { kind: "provenance" | "verified_temporal"; target: string }[]>();
  for (const relationship of admittedRelationships) {
    const aEmitted = emittedIdentities.has(relationship.a);
    const bEmitted = emittedIdentities.has(relationship.b);
    if (!aEmitted || !bEmitted) continue; // never emit dangling link references
    const aTarget = citeByIdentity.get(relationship.b)!;
    const bTarget = citeByIdentity.get(relationship.a)!;
    const push = (from: string, link: { kind: "provenance" | "verified_temporal"; target: string }) => {
      const arr = linksByIdentity.get(from) ?? [];
      if (arr.some(existing => existing.kind === link.kind && existing.target === link.target)) return;
      if (arr.length >= MAX_LINKS_PER_ITEM) { linksOmitted++; return; }
      arr.push(link);
      linksByIdentity.set(from, arr);
    };
    push(relationship.a, { kind: relationship.kind, target: aTarget });
    push(relationship.b, { kind: relationship.kind, target: bTarget });
  }
  for (const item of emittedItems) {
    const identity = item.revisionId !== undefined ? `${item.kind}:${item.id}@${item.revisionId}` : `${item.kind}:${item.id}`;
    const links = linksByIdentity.get(identity);
    if (links && links.length > 0) {
      links.sort((a, b) => codeUnitCompare(a.kind, b.kind) || codeUnitCompare(a.target, b.target));
      (item as { links: unknown }).links = links;
    }
  }

  // Conflicts over EMITTED note items via existing claimKey conventions.
  const claimGroups = new Map<string, MemoryContextV2Item[]>();
  for (const item of emittedItems) {
    if (item.kind !== "note") continue;
    const note = (selected.get(item.revisionId !== undefined ? `note:${item.id}@${item.revisionId}` : `note:${item.id}`)?.projection as NoteProjection | undefined)?.note;
    const claimKey = note && typeof note.metadata.claimKey === "string" && note.metadata.claimKey.length > 0
      ? note.metadata.claimKey : undefined;
    if (!claimKey) continue;
    const arr = claimGroups.get(claimKey) ?? [];
    arr.push(item);
    claimGroups.set(claimKey, arr);
  }
  const conflicts: MemoryContextV2Conflict[] = [];
  for (const [claimKey, members] of [...claimGroups.entries()].sort((a, b) => codeUnitCompare(a[0], b[0]))) {
    if (members.length < 2) continue;
    const memberIdentities = new Set(members.map(m => m.revisionId !== undefined ? `note:${m.id}@${m.revisionId}` : `note:${m.id}`));
    let omittedAlternatives = 0;
    for (const [id, projection] of noteProjections) {
      if (typeof projection.note.metadata.claimKey !== "string" || projection.note.metadata.claimKey !== claimKey) continue;
      const identity = identityOf("note", id, projection.revisionId);
      if (!memberIdentities.has(identity) && !emittedIdentities.has(identity)) omittedAlternatives++;
    }
    conflicts.push({
      claimKey,
      memberCites: members.map(m => m.cite),
      pinnedShieldCites: members.filter(m => m.pinned === true).map(m => m.cite),
      omittedAlternatives
    });
  }

  // Omission accounting over the full candidate registry (no double counting:
  // itemsOmitted is exactly notesOmitted + diaryOmitted).
  let notesOmittedCount = 0;
  let diaryOmittedCount = 0;
  for (const candidate of candidates.values()) {
    if (emittedIdentities.has(candidate.identity)) continue;
    if (candidate.kind === "note") notesOmittedCount++; else diaryOmittedCount++;
  }

  const emittedClassCounts = {
    explicitId: 0, exactPhrase: 0, fullTokenMatch: 0,
    partialTokenMatch: 0, tagMetadataMatch: 0, graphOnly: 0
  };
  for (const item of emittedItems) {
    switch (item.retrievalClass) {
      case "explicit_id": emittedClassCounts.explicitId++; break;
      case "exact_phrase": emittedClassCounts.exactPhrase++; break;
      case "full_token_match": emittedClassCounts.fullTokenMatch++; break;
      case "partial_token_match": emittedClassCounts.partialTokenMatch++; break;
      case "tag_metadata_match": emittedClassCounts.tagMetadataMatch++; break;
      case "graph_only": emittedClassCounts.graphOnly++; break;
    }
  }

  const graphNodesOut = [...admittedNodes].sort(codeUnitCompare).map(id => ({
    id, type: nodeById.get(id)?.type ?? "unknown"
  }));
  const graphEdgesOut = [...admittedEdges.values()]
    .sort((a, b) => codeUnitCompare(a.id, b.id))
    .map(edge => ({ id: edge.id, source: edge.source, target: edge.target, relationship: edge.relationship }));
  const evidenceRefsOut = [...emittedDescriptors.values()]
    .sort((a, b) => codeUnitCompare(a.cite, b.cite));

  const citations: string[] = [
    ...emittedItems.map(item => item.cite),
    ...graphNodesOut.map(node => `node:${node.id}`),
    ...graphEdgesOut.map(edge => `edge:${edge.id}`),
    ...evidenceRefsOut.map(ref => ref.cite)
  ];

  const hasIds = q.noteIds.length > 0 || q.diaryIds.length > 0;
  const hasText = q.queryTokens.length > 0;
  const mode = historyMode ? "history" : hasIds && hasText ? "hybrid" : hasIds ? "ids" : hasText ? "query" : "empty";

  const hitBudget = notesOmittedCount > 0 || diaryOmittedCount > 0 || nodesOmitted > 0 || edgesOmitted > 0
    || evidenceRefsOmitted > 0 || charsOmitted > 0 || omittedPathsBudgetLimited > 0
    || noteShortlist.exhausted || diaryShortlist.exhausted || graphCandidatesExhausted;

  const result: MemoryContextV2 = {
    schemaVersion: V2_SCHEMA,
    asOf: q.asOf,
    ...(q.historyAt !== undefined ? { historyAt: q.historyAt } : {}),
    items: emittedItems,
    graph: {
      nodes: graphNodesOut,
      edges: graphEdgesOut,
      policy: q.graphEnabled && !historyMode && seedsUsed > 0 ? "supported_paths" : "none"
    },
    evidenceRefs: evidenceRefsOut,
    citations,
    trace: {
      mode,
      ranking: "deterministic_v2",
      emittedClassCounts,
      evaluated: { notes: noteProjections.size, diary: diaryProjections.size },
      shortlistExhausted: { notes: noteShortlist.exhausted, diary: diaryShortlist.exhausted },
      graph: {
        enabled: q.graphEnabled,
        seeds: seedsUsed,
        candidatesEvaluated: graphCandidatesEvaluated,
        candidatesExhausted: graphCandidatesExhausted,
        supportedEdges,
        disputedEdges: graphClassificationCounts.disputed,
        unavailableEdges: graphClassificationCounts.unavailable,
        inactiveEdges: graphClassificationCounts.inactive,
        unknownEdges: graphClassificationCounts.unknown,
        unverifiedEdges: graphClassificationCounts.unverified,
        excludedPathsIneligible,
        excludedNodesIneligible: graphNodesExcludedIneligible,
        omittedPathsBudgetLimited,
        historyExpansionRefused
      },
      historyUnavailable,
      conflicts,
      linksOmitted
    },
    truncation: {
      notesOmitted: notesOmittedCount,
      diaryOmitted: diaryOmittedCount,
      itemsOmitted: notesOmittedCount + diaryOmittedCount,
      nodesOmitted,
      edgesOmitted,
      evidenceRefsOmitted,
      charsOmitted,
      hitBudget
    }
  };
  return ok(result);
}
