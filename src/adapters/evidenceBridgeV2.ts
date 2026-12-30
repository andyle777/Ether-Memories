/**
 * T5 (v0.9.0) Evidence-Assisted Bridge v2 — internal shared implementation.
 *
 * ONE runtime-bound read-only bridge per Core/durable runtime, created only
 * through the additive createEvidenceBridgeV2() method. This module is NOT
 * part of the public package-root API: the factory is reachable only through
 * the bound runtime method, and no writable facade, resolver, path/secret
 * accessor, dispatcher or process runner is ever passed to a host.
 *
 * Trust boundary: an opaque plan is an ordinary process-local identity (WeakMap
 * keyed by object identity) — not cryptographic authority and not a
 * hostile-code sandbox. Models are untrusted data sources; model text never
 * grants authority, triggers writes or leaks other evidence. Trusted callback
 * code can do arbitrary things outside this library's control.
 *
 * Resource bounds per bridge runtime: at most 8 prepared plans and 4
 * unresolved host dispatches. Timeout default 3000 ms (100–30000). No child
 * process or network resource is ever launched by the bridge.
 */

import { createHash } from "node:crypto";
import { types as utilTypes } from "node:util";
import type {
  DiaryEntry, EvidenceBridgeV2Alias, EvidenceBridgeV2Capability, EvidenceBridgeV2HostPayload,
  EvidenceBridgeV2Operation, EvidenceBridgeV2Plan, EvidenceBridgeV2PlanPreview, EvidenceBridgeV2Profile,
  EvidenceBridgeV2Reason, EvidenceBridgeV2Result, EvidenceBridgeV2Status, EvidenceBridgeV2StructuredProposal,
  MemoryNote, MindGraphEdge, MindGraphNode, MemoryContextV2
} from "../types/index.js";
import { err, ok, type Result } from "../utils/result.js";
import { canonicalJson, type JsonValue } from "../persistence/walJson.js";
import { buildMemoryContextV2 as runFusionV2 } from "../core/contextFusionV2.js";

/** T5: one runtime-bound read-only evidence bridge (Core or durable facade). */
export interface EvidenceBridgeV2 {
  prepare(input: unknown): Result<EvidenceBridgeV2Plan>;
  execute(plan: unknown, authorization: unknown, capability?: unknown): Promise<Result<EvidenceBridgeV2Result>>;
  discard(plan: unknown): Result<{ readonly discarded: boolean }>;
  status(): EvidenceBridgeV2Status;
}

/** Per-runtime resource bounds (scoped to one bound bridge, never global). */
const MAX_PREPARED_PLANS = 8;
const MAX_ACTIVE_DISPATCHES = 4;
const MAX_SELECTED_ITEMS = 16;
const MAX_SELECTED_CHARS = 12000;
const MAX_QUERY_TEXT = 1024;
const MAX_OUTPUT_CHARS = 12000;
const DEFAULT_OUTPUT_CHARS = 2000;
const DEFAULT_TIMEOUT_MS = 3000;
const MIN_TIMEOUT_MS = 100;
const MAX_TIMEOUT_MS = 30000;
const MAX_STRUCTURED_BYTES = 48 * 1024;
const MAX_LINK_PROPOSALS = 8;
const MAX_SUMMARY_ALIASES = 16;
const MAX_RATIONALE_CHARS = 500;
const MAX_CORRECTION_CHARS = 12000;
const PROPOSAL_NAME = "ether_evidence_proposal";
const RELATION_ALLOWLIST = new Set(["supports", "contradicts", "relates_to", "derived_from", "references"]);
const OPERATIONS = new Set<EvidenceBridgeV2Operation>([
  "local_excerpt", "semantic_summary", "query_reformulation", "suggest_evidence_link", "suggest_note_correction"
]);
const PROFILES = new Set<EvidenceBridgeV2Profile>(["manual", "text", "structured", "tool_proposal", "local_inference"]);

/** Fingerprint bounds tied to the existing canonical store limit (8 MiB). */
const FINGERPRINT_BOUNDS = Object.freeze({ bytes: 8 * 1024 * 1024, depth: 32, nodes: 65536 });

const invalid = (message: string) => err("INVALID_INPUT", message);

/* ------------------------------------------------------------------ */
/* Defensive own-data readers (never invoke getters; detect proxies)   */
/* ------------------------------------------------------------------ */

const ownData = (obj: object, key: PropertyKey): { readonly ok: boolean; readonly value?: unknown } => {
  try {
    const descriptor = Object.getOwnPropertyDescriptor(obj, key);
    if (!descriptor || !("value" in descriptor)) return { ok: false };
    return { ok: true, value: descriptor.value };
  } catch {
    return { ok: false };
  }
};

/** Plain own-data object check: no proxy, no class prototype, exact key set. */
const plainExact = (value: unknown, allowedKeys: readonly string[], requiredKeys: readonly string[] = []): value is Record<string, unknown> => {
  try {
    if (typeof value !== "object" || value === null || Array.isArray(value)) return false;
    if (utilTypes.isProxy(value)) return false;
    const proto = Object.getPrototypeOf(value) as unknown;
    if (proto !== Object.prototype && proto !== null) return false;
    const keys = Object.keys(value);
    if (keys.some(k => !allowedKeys.includes(k))) return false;
    if (requiredKeys.some(k => !keys.includes(k))) return false;
    // Every present key must be a plain data property (no accessors).
    for (const k of keys) if (!ownData(value, k).ok) return false;
    return true;
  } catch {
    return false;
  }
};

/* ------------------------------------------------------------------ */
/* Unicode-safe helpers                                                */
/* ------------------------------------------------------------------ */

/** True when slicing at `index` would split a surrogate pair. */
const splitsSurrogate = (text: string, index: number): boolean => {
  if (index <= 0 || index >= text.length) return false;
  const before = text.charCodeAt(index - 1);
  const at = text.charCodeAt(index);
  return before >= 0xd800 && before <= 0xdbff && at >= 0xdc00 && at <= 0xdfff;
};

/** Truncate at a safe scalar boundary; never emits a lone surrogate. */
const truncateSafe = (text: string, max: number): string => {
  if (text.length <= max) return text;
  let cut = max;
  if (cut > 0) {
    const unit = text.charCodeAt(cut - 1);
    if (unit >= 0xd800 && unit <= 0xdbff) cut -= 1;
  }
  return text.slice(0, cut);
};

/* ------------------------------------------------------------------ */
/* Core state fingerprint (existing canonical encoding)                */
/* ------------------------------------------------------------------ */

/** Normalize a hydrated snapshot into plain canonical JSON data. */
const normalizeForFingerprint = (value: unknown, ancestors: Set<object>): JsonValue => {
  if (value === null || value === undefined) return null;
  if (value instanceof Date) return Number.isNaN(value.getTime()) ? null : value.toISOString();
  if (typeof value === "string" || typeof value === "boolean") return value;
  if (typeof value === "number") return Number.isFinite(value) ? value : null;
  if (typeof value !== "object") return null;
  if (ancestors.has(value)) return null;
  ancestors.add(value);
  try {
    if (Array.isArray(value)) return value.map(v => normalizeForFingerprint(v, ancestors));
    const out: Record<string, JsonValue> = {};
    for (const key of Object.keys(value).sort()) {
      const descriptor = Object.getOwnPropertyDescriptor(value, key);
      if (!descriptor || !("value" in descriptor) || descriptor.value === undefined) continue;
      out[key] = normalizeForFingerprint(descriptor.value, ancestors);
    }
    return out;
  } finally {
    ancestors.delete(value);
  }
};

/**
 * Deterministic canonical fingerprint of one Core snapshot (existing
 * canonicalJson encoding). Used ONLY as the Core bridge's staleness marker;
 * A->B->A with identical state is not a historical reconstruction promise.
 */
export function fingerprintSnapshot(snapshot: unknown): string {
  const normalized = normalizeForFingerprint(snapshot, new Set());
  const canonical = canonicalJson(normalized, FINGERPRINT_BOUNDS);
  if (!canonical.ok) return "unfingerprintable";
  return createHash("sha256").update(canonical.value).digest("hex");
}

/* ------------------------------------------------------------------ */
/* Source binding                                                      */
/* ------------------------------------------------------------------ */

/** One consistent read-only view plus an opaque staleness marker. */
export interface EvidenceBridgeV2SourceView {
  readonly notes: readonly MemoryNote[];
  readonly diary: readonly DiaryEntry[];
  readonly nodes: readonly MindGraphNode[];
  readonly edges: readonly MindGraphEdge[];
  readonly marker: unknown;
}

/** Runtime-supplied read path; the bridge never receives write authority. */
export interface EvidenceBridgeV2Source {
  read(): Result<EvidenceBridgeV2SourceView>;
  /** True when the current state still exactly matches the captured marker. */
  isCurrent(marker: unknown): boolean;
}

/* ------------------------------------------------------------------ */
/* Plan record                                                         */
/* ------------------------------------------------------------------ */

interface SelectedEntry {
  readonly alias: string;
  readonly cite: string;
  readonly kind: "note" | "diary";
  readonly id: string;
  readonly revisionId?: string;
  readonly history: "current" | "historical_revision";
  readonly headRevisionId?: string;
  readonly text: string;
}

interface PlanRecord {
  readonly operation: EvidenceBridgeV2Operation;
  readonly profile: EvidenceBridgeV2Profile;
  readonly respondWith: "text" | "structured" | "none";
  readonly capability: EvidenceBridgeV2Capability | undefined;
  readonly payload: EvidenceBridgeV2HostPayload;
  readonly entries: readonly SelectedEntry[];
  readonly selectedCites: readonly string[];
  readonly marker: unknown;
  readonly maxOutputChars: number;
  readonly timeoutMs: number;
  readonly queryText: string | undefined;
  consumed: boolean;
  discarded: boolean;
}

/* ------------------------------------------------------------------ */
/* Validation helpers                                                  */
/* ------------------------------------------------------------------ */

const parseCapability = (value: unknown): Result<EvidenceBridgeV2Capability> => {
  if (!plainExact(value, ["profile", "respondWith", "callback"], ["profile"])) {
    return invalid("Capability must be a plain object with profile, optional respondWith and callback.");
  }
  const profile = ownData(value, "profile").value;
  if (typeof profile !== "string" || !PROFILES.has(profile as EvidenceBridgeV2Profile)) {
    return invalid("Invalid capability profile.");
  }
  const respondWithRaw = ownData(value, "respondWith");
  const callbackRaw = ownData(value, "callback");
  const respondWith = respondWithRaw.ok ? respondWithRaw.value : undefined;
  const callback = callbackRaw.ok ? callbackRaw.value : undefined;
  if (profile === "manual") {
    if (respondWith !== undefined || callback !== undefined) {
      return invalid("The manual profile carries no respondWith and no callback.");
    }
    return ok({ profile: profile as EvidenceBridgeV2Profile });
  }
  if (respondWith !== "text" && respondWith !== "structured") {
    return invalid("A capable profile requires respondWith text or structured.");
  }
  if (profile === "tool_proposal" && respondWith !== "structured") {
    return invalid("The tool-proposal profile requires a structured response.");
  }
  if (typeof callback !== "function") return invalid("A capable profile requires an explicit callback function.");
  return ok({ profile: profile as EvidenceBridgeV2Profile, respondWith, callback: callback as (payload: unknown) => unknown });
};

/** RespondWith derived from profile + capability declaration. */
const respondWithOf = (capability: EvidenceBridgeV2Capability | undefined): "text" | "structured" | "none" => {
  if (!capability || capability.profile === "manual") return "none";
  return capability.respondWith ?? "none";
};

/** The one documented operation/capability matrix (enforced at prepare). */
const matrixAllows = (operation: EvidenceBridgeV2Operation, respondWith: "text" | "structured" | "none"): boolean => {
  if (operation === "local_excerpt") return true; // never invokes a host
  if (operation === "semantic_summary" || operation === "query_reformulation") return true;
  // Link and correction proposals require a structured response contract.
  return respondWith === "structured";
};

/** Actual-current-state eligibility gate for external assistance. */
const gateEligible = (view: EvidenceBridgeV2SourceView, entries: readonly SelectedEntry[], nowMs: number): boolean => {
  for (const entry of entries) {
    if (entry.kind === "note") {
      const note = view.notes.find(n => n.id === entry.id);
      if (!note) return false;
      if (note.status !== "active") return false;
      if (note.expiresAt !== undefined && note.expiresAt.getTime() <= nowMs) return false;
      if (entry.history === "historical_revision") {
        if (!note.revisions?.some(r => r.revisionId === entry.revisionId)) return false;
      }
    } else {
      if (!view.diary.some(d => d.id === entry.id)) return false;
    }
  }
  return true;
};

/** Parse one item cite (note:<id>[@rev] | diary:<id>) into typed identity. */
const parseCite = (cite: string): { kind: "note" | "diary"; id: string; revisionId?: string } | undefined => {
  const match = /^(note|diary):([^@]+)(?:@([a-f0-9]{64}))?$/.exec(cite);
  if (!match) return undefined;
  return { kind: match[1] as "note" | "diary", id: match[2]!, revisionId: match[3] };
};

/* ------------------------------------------------------------------ */
/* Structured output validation                                        */
/* ------------------------------------------------------------------ */

interface ValidatedStructured { readonly proposal: EvidenceBridgeV2StructuredProposal; readonly referencedAliases: readonly string[] }

const validateStructured = (
  value: unknown,
  operation: EvidenceBridgeV2Operation,
  toolEnvelope: boolean,
  aliasKind: ReadonlyMap<string, SelectedEntry>,
  maxOutputChars: number
): Result<ValidatedStructured> => {
  const fail = () => err("INVALID_INPUT", "Host structured output failed validation.");
  let body = value;
  if (toolEnvelope) {
    if (!plainExact(value, ["name", "arguments"], ["name", "arguments"])) return fail();
    if (ownData(value, "name").value !== PROPOSAL_NAME) return fail();
    body = ownData(value, "arguments").value;
  }
  if (typeof body !== "object" || body === null || Array.isArray(body)) return fail();
  if (utilTypes.isProxy(body)) return fail();
  const proto = Object.getPrototypeOf(body) as unknown;
  if (proto !== Object.prototype && proto !== null) return fail();

  const readString = (obj: object, key: string, min: number, max: number): string | undefined => {
    const field = ownData(obj, key);
    if (!field.ok || typeof field.value !== "string") return undefined;
    const text = field.value;
    if (text.length < min || text.length > max) return undefined;
    return text;
  };
  const readAliasArray = (obj: object, key: string, max: number): string[] | undefined => {
    const field = ownData(obj, key);
    if (!field.ok || !Array.isArray(field.value)) return undefined;
    const arr = field.value;
    if (arr.length < 1 || arr.length > max) return undefined;
    const out: string[] = [];
    const seen = new Set<string>();
    for (let i = 0; i < arr.length; i++) {
      const item = ownData(arr, String(i));
      if (!item.ok || typeof item.value !== "string") return undefined;
      if (!aliasKind.has(item.value) || seen.has(item.value)) return undefined;
      seen.add(item.value);
      out.push(item.value);
    }
    return out;
  };

  let proposal: EvidenceBridgeV2StructuredProposal;
  let referenced: string[] = [];
  switch (operation) {
    case "semantic_summary": {
      if (!plainExact(body, ["summary", "aliases"], ["summary", "aliases"])) return fail();
      const summary = readString(body, "summary", 1, maxOutputChars);
      const aliases = readAliasArray(body, "aliases", MAX_SUMMARY_ALIASES);
      if (summary === undefined || aliases === undefined) return fail();
      proposal = { kind: "summary", summary, aliases };
      referenced = aliases;
      break;
    }
    case "query_reformulation": {
      if (!plainExact(body, ["candidate"], ["candidate"])) return fail();
      const candidate = readString(body, "candidate", 1, MAX_QUERY_TEXT);
      if (candidate === undefined) return fail();
      proposal = { kind: "reformulation", candidate };
      break;
    }
    case "suggest_evidence_link": {
      if (!plainExact(body, ["links"], ["links"])) return fail();
      const linksRaw = ownData(body, "links");
      if (!linksRaw.ok || !Array.isArray(linksRaw.value)) return fail();
      const arr = linksRaw.value;
      if (arr.length < 1 || arr.length > MAX_LINK_PROPOSALS) return fail();
      const links: { from: string; to: string; relation: string; rationale?: string }[] = [];
      for (let i = 0; i < arr.length; i++) {
        const item = ownData(arr, String(i));
        if (!item.ok || typeof item.value !== "object" || item.value === null) return fail();
        const link = item.value;
        if (!plainExact(link, ["from", "to", "relation", "rationale"], ["from", "to", "relation"])) return fail();
        const from = ownData(link, "from").value;
        const to = ownData(link, "to").value;
        const relation = ownData(link, "relation").value;
        if (typeof from !== "string" || typeof to !== "string" || typeof relation !== "string") return fail();
        if (!aliasKind.has(from) || !aliasKind.has(to) || from === to) return fail();
        if (!RELATION_ALLOWLIST.has(relation)) return fail();
        const rationaleRaw = ownData(link, "rationale");
        let rationale: string | undefined;
        if (rationaleRaw.ok && rationaleRaw.value !== undefined) {
          if (typeof rationaleRaw.value !== "string" || rationaleRaw.value.length > MAX_RATIONALE_CHARS) return fail();
          rationale = rationaleRaw.value;
        }
        links.push(rationale === undefined ? { from, to, relation } : { from, to, relation, rationale });
        referenced.push(from, to);
      }
      proposal = { kind: "evidence_links", links };
      break;
    }
    case "suggest_note_correction": {
      if (!plainExact(body, ["note", "content"], ["note", "content"])) return fail();
      const note = ownData(body, "note").value;
      const content = readString(body, "content", 1, MAX_CORRECTION_CHARS);
      if (typeof note !== "string" || content === undefined) return fail();
      const entry = aliasKind.get(note);
      // Single selected CURRENT active note alias with a captured head revision;
      // historical note correction is rejected.
      if (!entry || entry.kind !== "note" || entry.history !== "current" || entry.headRevisionId === undefined) return fail();
      proposal = {
        kind: "note_correction",
        correction: { note, content, expectedRevisionId: entry.headRevisionId, cite: entry.cite }
      };
      referenced = [note];
      break;
    }
    default:
      return fail();
  }
  // Bounded serialized structured output (validated plain data only).
  let serialized: string;
  try { serialized = JSON.stringify(proposal); } catch { return fail(); }
  if (Buffer.byteLength(serialized, "utf8") > MAX_STRUCTURED_BYTES) return fail();
  return ok({ proposal, referencedAliases: [...new Set(referenced)] });
};

/* ------------------------------------------------------------------ */
/* Bridge factory                                                      */
/* ------------------------------------------------------------------ */

export function createEvidenceBridgeV2(source: EvidenceBridgeV2Source): EvidenceBridgeV2 {
  const plans = new WeakMap<object, PlanRecord>();
  let preparedPlans = 0;
  let activeDispatches = 0;

  const status = (): EvidenceBridgeV2Status => ({
    preparedPlans, activeDispatches, maxPlans: MAX_PREPARED_PLANS, maxDispatches: MAX_ACTIVE_DISPATCHES
  });

  const prepare = (input: unknown): Result<EvidenceBridgeV2Plan> => {
    // ---- Validate before capture; denial is rejected before evidence/host work.
    if (!plainExact(input,
      ["operation", "allowOperation", "query", "selectedCitations", "excerpts", "queryText", "maxChars", "maxOutputChars", "timeoutMs", "capability"],
      ["operation", "allowOperation", "query", "selectedCitations"])) {
      return invalid("Prepare input must be a plain object with operation, allowOperation, query and selectedCitations.");
    }
    const operation = ownData(input, "operation").value;
    if (typeof operation !== "string" || !OPERATIONS.has(operation as EvidenceBridgeV2Operation)) {
      return invalid("Invalid bridge operation.");
    }
    const allowOperation = ownData(input, "allowOperation").value;
    if (allowOperation !== true) return invalid("Prepare requires explicit allowOperation: true (own data).");

    const query = ownData(input, "query").value;
    const selectedRaw = ownData(input, "selectedCitations").value;
    if (!Array.isArray(selectedRaw) || selectedRaw.length < 1 || selectedRaw.length > MAX_SELECTED_ITEMS) {
      return invalid(`selectedCitations must contain 1 to ${MAX_SELECTED_ITEMS} item citations.`);
    }
    const selectedCitations: string[] = [];
    const seenCites = new Set<string>();
    for (let i = 0; i < selectedRaw.length; i++) {
      const item = ownData(selectedRaw, String(i));
      if (!item.ok || typeof item.value !== "string" || !parseCite(item.value) || seenCites.has(item.value)) {
        return invalid("selectedCitations must be unique valid item citations.");
      }
      seenCites.add(item.value);
      selectedCitations.push(item.value);
    }

    let maxChars = MAX_SELECTED_CHARS;
    const maxCharsRaw = ownData(input, "maxChars");
    if (maxCharsRaw.ok && maxCharsRaw.value !== undefined) {
      if (typeof maxCharsRaw.value !== "number" || !Number.isInteger(maxCharsRaw.value)
        || maxCharsRaw.value < 1 || maxCharsRaw.value > MAX_SELECTED_CHARS) {
        return invalid(`maxChars must be an integer between 1 and ${MAX_SELECTED_CHARS}.`);
      }
      maxChars = maxCharsRaw.value;
    }
    let maxOutputChars = DEFAULT_OUTPUT_CHARS;
    const maxOutputRaw = ownData(input, "maxOutputChars");
    if (maxOutputRaw.ok && maxOutputRaw.value !== undefined) {
      if (typeof maxOutputRaw.value !== "number" || !Number.isInteger(maxOutputRaw.value)
        || maxOutputRaw.value < 1 || maxOutputRaw.value > MAX_OUTPUT_CHARS) {
        return invalid(`maxOutputChars must be an integer between 1 and ${MAX_OUTPUT_CHARS}.`);
      }
      maxOutputChars = maxOutputRaw.value;
    }
    let timeoutMs = DEFAULT_TIMEOUT_MS;
    const timeoutRaw = ownData(input, "timeoutMs");
    if (timeoutRaw.ok && timeoutRaw.value !== undefined) {
      if (typeof timeoutRaw.value !== "number" || !Number.isInteger(timeoutRaw.value)
        || timeoutRaw.value < MIN_TIMEOUT_MS || timeoutRaw.value > MAX_TIMEOUT_MS) {
        return invalid(`timeoutMs must be an integer between ${MIN_TIMEOUT_MS} and ${MAX_TIMEOUT_MS}.`);
      }
      timeoutMs = timeoutRaw.value;
    }

    let queryText: string | undefined;
    const queryTextRaw = ownData(input, "queryText");
    if (queryTextRaw.ok && queryTextRaw.value !== undefined) {
      if (operation !== "query_reformulation") return invalid("queryText is only accepted for query_reformulation.");
      if (typeof queryTextRaw.value !== "string" || queryTextRaw.value.length > MAX_QUERY_TEXT) {
        return invalid(`queryText must be a string of at most ${MAX_QUERY_TEXT} UTF-16 units.`);
      }
      queryText = queryTextRaw.value;
    }

    let capability: EvidenceBridgeV2Capability | undefined;
    const capabilityRaw = ownData(input, "capability");
    if (capabilityRaw.ok && capabilityRaw.value !== undefined) {
      const parsed = parseCapability(capabilityRaw.value);
      if (!parsed.ok) return parsed;
      capability = parsed.value;
    }
    const respondWith = respondWithOf(capability);
    if (!matrixAllows(operation as EvidenceBridgeV2Operation, respondWith)) {
      return invalid("The requested capability profile cannot serve this operation (see the operation capability matrix).");
    }

    // Optional per-item excerpt portions.
    const portions = new Map<string, { start: number; end: number }>();
    const excerptsRaw = ownData(input, "excerpts");
    if (excerptsRaw.ok && excerptsRaw.value !== undefined) {
      if (!Array.isArray(excerptsRaw.value) || excerptsRaw.value.length > selectedCitations.length) {
        return invalid("excerpts must be an array bounded by the selected citations.");
      }
      for (let i = 0; i < excerptsRaw.value.length; i++) {
        const item = ownData(excerptsRaw.value, String(i));
        if (!item.ok || !plainExact(item.value, ["cite", "start", "end"], ["cite", "start", "end"])) {
          return invalid("Each excerpt portion must be a plain object with cite, start and end.");
        }
        const cite = ownData(item.value, "cite").value;
        const start = ownData(item.value, "start").value;
        const end = ownData(item.value, "end").value;
        if (typeof cite !== "string" || !seenCites.has(cite) || portions.has(cite)) return invalid("Invalid excerpt portion cite.");
        if (typeof start !== "number" || typeof end !== "number" || !Number.isInteger(start) || !Number.isInteger(end)
          || start < 0 || end <= start) {
          return invalid("Excerpt portion bounds must be integers with 0 <= start < end.");
        }
        portions.set(cite, { start, end });
      }
    }

    if (preparedPlans >= MAX_PREPARED_PLANS) return err("CONFLICT", "Bridge preparation capacity reached; discard a plan first.");

    // ---- Capture ONE consistent read-only view and run the T4 query on it.
    const view = source.read();
    if (!view.ok) return view;
    const fusion = runFusionV2(
      { notes: view.value.notes, diary: view.value.diary, nodes: view.value.nodes, edges: view.value.edges },
      query
    );
    if (!fusion.ok) return fusion;
    const context = fusion.value;

    // ---- Resolve each selected citation to an actual EMITTED item.
    const actualNow = Date.now();
    const entries: SelectedEntry[] = [];
    const aliasKind = new Map<string, SelectedEntry>();
    let totalChars = 0;
    for (let i = 0; i < selectedCitations.length; i++) {
      const cite = selectedCitations[i]!;
      const item = context.items.find(it => it.cite === cite);
      if (!item) return err("NOT_FOUND", "A selected citation does not resolve to an emitted item.");
      const parsed = parseCite(cite)!;
      // Graph evidence descriptors are not text items; only emitted items resolve.
      const portion = portions.get(cite);
      let text = item.excerpt;
      if (portion) {
        if (portion.end > text.length || splitsSurrogate(text, portion.start) || splitsSurrogate(text, portion.end)) {
          return invalid("Excerpt portion bounds exceed the emitted excerpt or split a surrogate pair.");
        }
        text = text.slice(portion.start, portion.end);
      }
      const alias = `e${i + 1}`;
      let headRevisionId: string | undefined;
      if (item.kind === "note" && item.history === "current") {
        const note = view.value.notes.find(n => n.id === parsed.id);
        const revisions = note?.revisions;
        headRevisionId = revisions && revisions.length > 0 ? revisions[revisions.length - 1]!.revisionId : undefined;
      }
      const entry: SelectedEntry = {
        alias, cite, kind: item.kind, id: parsed.id,
        revisionId: parsed.revisionId, history: item.history, headRevisionId, text
      };
      entries.push(entry);
      aliasKind.set(alias, entry);
      totalChars += text.length + (i > 0 ? 1 : 0); // one separator unit between segments
    }
    if (totalChars > maxChars) {
      return invalid("The selection exceeds the approved text budget; request a smaller plan.");
    }

    // ---- Actual-current-state gate (independent of the caller-supplied asOf).
    if (!gateEligible(view.value, entries, actualNow)) {
      return err("NOT_FOUND", "Selected evidence is not currently eligible for external assistance.");
    }

    // ---- Build the exact bounded host payload (aliases only; no raw IDs).
    const profile = capability?.profile ?? "manual";
    const evidence = entries.map(e => Object.freeze({
      alias: e.alias, kind: e.kind, history: e.history, text: e.text
    }));
    const frozenPayload: EvidenceBridgeV2HostPayload = Object.freeze({
      operation: operation as EvidenceBridgeV2Operation,
      profile,
      ...(profile === "tool_proposal" ? { proposalName: PROPOSAL_NAME } : {}),
      evidence: Object.freeze(evidence),
      maxChars: maxOutputChars,
      ...(queryText !== undefined ? { queryText } : {})
    });

    const aliases: EvidenceBridgeV2Alias[] = entries.map(e => Object.freeze({
      alias: e.alias, kind: e.kind, history: e.history, cite: e.cite
    }));
    const preview: EvidenceBridgeV2PlanPreview = Object.freeze({
      operation: operation as EvidenceBridgeV2Operation,
      profile,
      respondWith,
      aliases: Object.freeze(aliases),
      payload: frozenPayload,
      totalChars,
      maxOutputChars,
      timeoutMs
    });
    const plan: EvidenceBridgeV2Plan = Object.freeze({ preview });
    const record: PlanRecord = {
      operation: operation as EvidenceBridgeV2Operation,
      profile, respondWith, capability,
      payload: frozenPayload,
      entries: Object.freeze(entries),
      selectedCites: Object.freeze([...selectedCitations]),
      marker: view.value.marker,
      maxOutputChars, timeoutMs, queryText,
      consumed: false, discarded: false
    };
    plans.set(plan, record);
    preparedPlans++;
    return ok(plan);
  };

  const lookup = (plan: unknown): Result<PlanRecord> => {
    if (typeof plan !== "object" || plan === null) return invalid("A plan must be the exact original plan object.");
    const record = plans.get(plan);
    if (!record || record.consumed || record.discarded) {
      return invalid("Plan is foreign, consumed, discarded or forged; prepare and approve a new plan.");
    }
    return ok(record);
  };

  const discard = (plan: unknown): Result<{ readonly discarded: boolean }> => {
    const found = lookup(plan);
    if (!found.ok) return found;
    found.value.discarded = true;
    plans.delete(plan as object);
    preparedPlans--;
    return ok({ discarded: true });
  };

  /** Local deterministic excerpt over the approved segments (approved order). */
  const localExcerpt = (record: PlanRecord): string => record.entries.map(e => e.text).join("\n");

  /** Approved local fallback per operation; link/correction have no local form. */
  const localFallback = (record: PlanRecord, reason: EvidenceBridgeV2Reason): EvidenceBridgeV2Result => {
    const base = {
      operation: record.operation, degraded: true, reason,
      citations: record.selectedCites, providedToHost: [] as string[], hostMayStillBeProcessing: false
    };
    if (record.operation === "semantic_summary" || record.operation === "local_excerpt") {
      return { ...base, status: "local_fallback", text: localExcerpt(record) };
    }
    if (record.operation === "query_reformulation") {
      if (record.queryText === undefined) return { ...base, status: "unavailable" };
      const normalized = truncateSafe(record.queryText.trim().replace(/\s+/g, " "), MAX_QUERY_TEXT);
      if (!normalized) return { ...base, status: "unavailable" };
      return { ...base, status: "local_fallback", text: normalized };
    }
    // suggest_evidence_link / suggest_note_correction: no local form; never fabricate.
    return { ...base, status: "unavailable", reason: "unsupported_operation" };
  };

  const execute = async (plan: unknown, authorization: unknown, capabilityParam?: unknown): Promise<Result<EvidenceBridgeV2Result>> => {
    // ---- Authorization: own-data booleans; missing = false; malformed = INVALID_INPUT.
    if (!plainExact(authorization, ["allowOperation", "allowHostDisclosure", "allowDegradedFallback"])) {
      return invalid("Authorization must be a plain object of explicit boolean permissions.");
    }
    for (const key of ["allowOperation", "allowHostDisclosure", "allowDegradedFallback"] as const) {
      const raw = ownData(authorization, key);
      if (raw.ok && raw.value !== undefined && typeof raw.value !== "boolean") {
        return invalid("Authorization permissions must be booleans.");
      }
    }
    const auth = {
      allowOperation: ownData(authorization, "allowOperation").value === true,
      allowHostDisclosure: ownData(authorization, "allowHostDisclosure").value === true,
      allowDegradedFallback: ownData(authorization, "allowDegradedFallback").value === true
    };

    const found = lookup(plan);
    if (!found.ok) return found;
    const record = found.value;
    const hasCapabilityParam = capabilityParam !== undefined;

    const consume = () => { record.consumed = true; preparedPlans--; };
    const unavailable = (reason: EvidenceBridgeV2Reason, extra: Partial<EvidenceBridgeV2Result> = {}): Result<EvidenceBridgeV2Result> => {
      consume();
      return ok({
        operation: record.operation, status: "unavailable", reason, degraded: false,
        citations: [], providedToHost: [], hostMayStillBeProcessing: false, ...extra
      });
    };
    const fallbackOrUnavailable = (reason: EvidenceBridgeV2Reason): Result<EvidenceBridgeV2Result> => {
      if (auth.allowDegradedFallback) {
        consume();
        return ok(localFallback(record, reason));
      }
      return unavailable(reason);
    };

    // ---- Operation denial is terminal: no capability access, no fallback.
    if (!auth.allowOperation) return unavailable("operation_denied");

    // ---- Execute-time capability must match the contracted profile.
    let capability = record.capability;
    if (hasCapabilityParam) {
      const parsed = parseCapability(capabilityParam);
      if (!parsed.ok) return parsed;
      if (parsed.value.profile !== record.profile || respondWithOf(parsed.value) !== record.respondWith) {
        return invalid("Capability does not match the plan's contracted profile.");
      }
      capability = parsed.value;
    }

    // ---- Staleness + actual-current eligibility recheck BEFORE any host access.
    const fresh = source.read();
    if (!fresh.ok || !source.isCurrent(record.marker)) return unavailable("stale_evidence");
    if (!gateEligible(fresh.value, record.entries, Date.now())) return unavailable("stale_evidence");

    // ---- local_excerpt never consults any host capability.
    if (record.operation === "local_excerpt") {
      consume();
      return ok({
        operation: record.operation, status: "local_excerpt", degraded: false,
        text: localExcerpt(record), citations: record.selectedCites,
        providedToHost: [], hostMayStillBeProcessing: false
      });
    }

    // ---- Disclosure gate.
    if (!auth.allowHostDisclosure) return fallbackOrUnavailable("disclosure_denied");

    // ---- Capability resolution (captured once, after all gates).
    if (!capability || capability.profile === "manual" || typeof capability.callback !== "function") {
      return fallbackOrUnavailable("capability_absent");
    }
    if (record.respondWith === "none") return fallbackOrUnavailable("capability_absent");
    if (!matrixAllows(record.operation, record.respondWith)) return fallbackOrUnavailable("capability_mismatch");

    if (activeDispatches >= MAX_ACTIVE_DISPATCHES) {
      // Busy rejects new work without consuming the plan; no transmission occurs.
      return ok({
        operation: record.operation, status: "unavailable", reason: "busy", degraded: false,
        citations: [], providedToHost: [], hostMayStillBeProcessing: false
      });
    }

    const callback = capability.callback;
    const toolEnvelope = record.profile === "tool_proposal";
    const aliasesSent = record.entries.map(e => e.alias);
    activeDispatches++;
    let slotReleased = false;
    const releaseSlot = () => { if (!slotReleased) { slotReleased = true; activeDispatches--; } };

    type Outcome = { kind: "value"; value: unknown } | { kind: "failed" } | { kind: "timeout" };
    const outcome = await new Promise<Outcome>(resolve => {
      let done = false;
      const finish = (value: Outcome) => {
        if (done) return;
        done = true;
        clearTimeout(timer);
        resolve(value);
      };
      const timer = setTimeout(() => finish({ kind: "timeout" }), record.timeoutMs);
      let returned: unknown;
      try {
        returned = Reflect.apply(callback, undefined, [record.payload]);
      } catch {
        releaseSlot();
        finish({ kind: "failed" });
        return;
      }
      if (utilTypes.isPromise(returned)) {
        // Genuine native promise only; no arbitrary thenable assimilation.
        // The settlement handler releases the slot exactly once, even when the
        // public wait already timed out (late results are discarded).
        returned.then(
          value => { releaseSlot(); finish({ kind: "value", value }); },
          () => { releaseSlot(); finish({ kind: "failed" }); }
        );
      } else {
        releaseSlot();
        finish({ kind: "value", value: returned });
      }
    });

    if (outcome.kind === "timeout") {
      // The slot is retained until the original host promise actually settles;
      // the late result is discarded and cleanup decrements exactly once.
      consume();
      return ok({
        operation: record.operation, status: "unavailable", reason: "timeout", degraded: false,
        citations: [], providedToHost: aliasesSent, hostMayStillBeProcessing: true
      });
    }
    if (outcome.kind === "failed") return fallbackOrUnavailable("host_failed");

    // ---- Recheck generation + eligibility AFTER the async return.
    const after = source.read();
    if (!after.ok || !source.isCurrent(record.marker)) return unavailable("stale_evidence");
    if (!gateEligible(after.value, record.entries, Date.now())) return unavailable("stale_evidence");

    // ---- Validate the host output per profile and operation.
    const aliasKind = new Map<string, SelectedEntry>(record.entries.map(e => [e.alias, e]));
    if (record.respondWith === "text") {
      const value = outcome.value;
      const max = record.operation === "query_reformulation" ? MAX_QUERY_TEXT : record.maxOutputChars;
      if (typeof value !== "string" || value.length < 1 || value.length > max) {
        return fallbackOrUnavailable("host_output_invalid");
      }
      consume();
      return ok({
        operation: record.operation, status: "host_text", degraded: false, text: value,
        citations: [], providedToHost: aliasesSent, hostMayStillBeProcessing: false
      });
    }
    const validated = validateStructured(outcome.value, record.operation, toolEnvelope, aliasKind, record.maxOutputChars);
    if (!validated.ok) return fallbackOrUnavailable("host_output_invalid");
    const citeOf = (alias: string) => aliasKind.get(alias)?.cite;
    const citations = validated.value.referencedAliases.map(citeOf).filter((c): c is string => c !== undefined);
    consume();
    return ok({
      operation: record.operation, status: "host_structured", degraded: false,
      structured: validated.value.proposal, citations,
      providedToHost: aliasesSent, hostMayStillBeProcessing: false
    });
  };

  return {
    prepare,
    execute,
    discard,
    status
  };
}
