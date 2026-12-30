/**
 * T3 (v0.9.0) internal bounded as-of temporal graph query. ONE shared pure
 * implementation over one consistent detached generation snapshot, consumed by
 * the standalone Core and the durable facade.
 *
 * This module is NOT part of the public package-root API.
 *
 * Determinism contract:
 * - Candidates are evaluated in code-unit edge-ID order per frontier node
 *   (frontier nodes themselves in code-unit order).
 * - Shortest accepted path wins; equal-length paths break ties by edge-ID
 *   code-unit comparison (same policy as the existing recall traversal).
 * - Cycles, root revisitation and expansion through non-supported edges are
 *   prevented; only "supported" edges participate in accepted paths.
 * - T4 P0 repair (owner-authorized, dossier §3): budgets are applied by
 *   PATH-CLOSED ATOMIC ADMISSION over the accepted paths in deterministic
 *   shortest-depth then edge-ID sequence then destination-ID order. Each path
 *   reserves ALL of its not-yet-admitted nodes/edges atomically; shared
 *   prefixes are reused; orphan nodes and dangling citations are never
 *   emitted. Omitted counts are measured over the actually evaluated
 *   supported path set, never a fabricated full traversal. The query never
 *   mutates any state.
 *
 * The ordered path representation (traverseGraphPaths) is shared with the T4
 * retrieval-fusion consumer; queryGraphAtTime projects it to the frozen T3
 * public result shape.
 */

import type {
  GraphAtTimeDiagnostic, GraphAtTimeResult, MindGraphEdge, MindGraphNode, TemporalClassification
} from "../types/index.js";
import { err, ok, type Result } from "../utils/result.js";
import { cloneValue } from "../utils/clone.js";
import { codeUnitCompare } from "./Tokenizer.js";
import { parseEventTimeInstant } from "./diaryEventTime.js";
import {
  classifyEdgeTemporal, cloneTemporal,
  TEMPORAL_QUERY_DEFAULT_DEPTH, TEMPORAL_QUERY_MAX_DEPTH,
  TEMPORAL_QUERY_DEFAULT_MAX_NODES, TEMPORAL_QUERY_MAX_NODES,
  TEMPORAL_QUERY_DEFAULT_MAX_EDGES, TEMPORAL_QUERY_MAX_EDGES,
  TEMPORAL_QUERY_MAX_CANDIDATES, TEMPORAL_QUERY_MAX_RELATIONS,
  type GraphEvidenceResolver
} from "./graphTemporal.js";

/** One consistent detached generation view for a read-only query. */
export interface GraphQueryState {
  readonly nodes: readonly MindGraphNode[];
  readonly edges: readonly MindGraphEdge[];
  readonly resolver: GraphEvidenceResolver;
  /**
   * T5 P0 (owner-authorized, T5 dossier §3): optional internal node-eligibility
   * predicate evaluated BEFORE expansion. When present, an ineligible neighbor
   * is never admitted as a path target and never enters the frontier, so a
   * supported path through an excluded node cannot win a deterministic tie over
   * an equally short entirely-eligible path and discard it. Absent for the T3
   * public projection, whose behavior is unchanged.
   */
  readonly nodeEligible?: (nodeId: string) => boolean;
}

/** One accepted root->target path over supported edges, in traversal order. */
export interface OrderedGraphPath {
  readonly root: string;
  readonly target: string;
  readonly edges: readonly MindGraphEdge[];
}

/** Internal validated query shape shared by the T3 projection and T4 fusion. */
export interface ParsedGraphQuery {
  readonly root: string;
  readonly asOfMs: number;
  readonly depth: number;
  readonly direction: "in" | "out" | "both";
  readonly relations: readonly string[] | undefined;
  readonly maxNodes: number;
  readonly maxEdges: number;
}

/** Result of the bounded traversal, before any output-budget admission. */
export interface GraphPathTraversal {
  readonly root: string;
  readonly asOfMs: number;
  /** Accepted paths in deterministic admission order (see module contract). */
  readonly paths: readonly OrderedGraphPath[];
  readonly diagnostics: readonly GraphAtTimeDiagnostic[];
  readonly candidatesEvaluated: number;
  readonly candidatesExhausted: boolean;
  /** Neighbors skipped by the optional pre-expansion eligibility predicate (T5 P0). */
  readonly nodesExcludedIneligible: number;
}

/** Outcome of path-closed atomic admission over one traversal. */
export interface PathAdmission {
  /** Admitted node identities (includes any caller pre-seeded roots). */
  readonly admittedNodeIds: ReadonlySet<string>;
  readonly admittedEdges: ReadonlyMap<string, MindGraphEdge>;
  readonly admittedPaths: readonly OrderedGraphPath[];
  /** Evaluated-but-not-admitted counts over the supported path set. */
  readonly nodesOmitted: number;
  readonly edgesOmitted: number;
}

const isRecord = (v: unknown): v is Record<string, unknown> =>
  typeof v === "object" && v !== null && !Array.isArray(v);

const invalid = (message: string) => err("INVALID_INPUT", message);

const comparePathIds = (a: readonly MindGraphEdge[], b: readonly MindGraphEdge[]): number => {
  const length = Math.min(a.length, b.length);
  for (let i = 0; i < length; i++) {
    const comparison = codeUnitCompare(a[i]!.id, b[i]!.id);
    if (comparison !== 0) return comparison;
  }
  return a.length - b.length;
};

/** Code-unit edge-ID sequence comparison shared by T3 projection and T4 fusion. */
export const compareGraphPathIds = comparePathIds;

const cloneNode = (node: MindGraphNode): MindGraphNode => ({
  id: node.id, type: node.type, label: node.label, data: cloneValue(node.data)
});

const cloneEdge = (edge: MindGraphEdge): MindGraphEdge => {
  const cloned: MindGraphEdge = {
    id: edge.id, source: edge.source, target: edge.target,
    relationship: edge.relationship, data: cloneValue(edge.data)
  };
  if (edge.temporal !== undefined) cloned.temporal = cloneTemporal(edge.temporal);
  return cloned;
};

/**
 * Validate one temporal graph query input. Invalid inputs return typed
 * INVALID_INPUT (never widened or clamped). Validation is identical for the
 * T3 public projection and internal consumers.
 */
export function parseGraphQueryInput(input: unknown): Result<ParsedGraphQuery> {
  if (!isRecord(input)) return invalid("Temporal graph query must be an object.");
  const keys = Object.keys(input);
  if (keys.some(k => !["root", "asOf", "depth", "direction", "relations", "maxNodes", "maxEdges"].includes(k))) {
    return invalid("Temporal graph query accepts only root, asOf, depth, direction, relations, maxNodes and maxEdges.");
  }
  if (typeof input.root !== "string" || !input.root) return invalid("Temporal graph query requires a root node identity.");
  const root = input.root;
  const asOf = parseEventTimeInstant(input.asOf);
  if (!asOf.ok) return invalid("Temporal graph query requires an explicit strict RFC3339 asOf instant with timezone.");

  let depth = TEMPORAL_QUERY_DEFAULT_DEPTH;
  if (input.depth !== undefined) {
    if (typeof input.depth !== "number" || !Number.isInteger(input.depth)
      || input.depth < 0 || input.depth > TEMPORAL_QUERY_MAX_DEPTH) {
      return invalid(`Temporal graph query depth must be an integer between 0 and ${TEMPORAL_QUERY_MAX_DEPTH}.`);
    }
    depth = input.depth;
  }
  let direction: "in" | "out" | "both" = "both";
  if (input.direction !== undefined) {
    if (input.direction !== "in" && input.direction !== "out" && input.direction !== "both") {
      return invalid("Temporal graph query direction must be in, out or both.");
    }
    direction = input.direction;
  }
  let relations: readonly string[] | undefined;
  if (input.relations !== undefined) {
    if (!Array.isArray(input.relations) || input.relations.length > TEMPORAL_QUERY_MAX_RELATIONS
      || input.relations.some(r => typeof r !== "string" || !r || r.length > 128)) {
      return invalid(`Temporal graph query relations must be at most ${TEMPORAL_QUERY_MAX_RELATIONS} non-empty strings.`);
    }
    relations = [...new Set(input.relations as string[])].sort(codeUnitCompare);
  }
  let maxNodes = TEMPORAL_QUERY_DEFAULT_MAX_NODES;
  if (input.maxNodes !== undefined) {
    if (typeof input.maxNodes !== "number" || !Number.isInteger(input.maxNodes)
      || input.maxNodes < 1 || input.maxNodes > TEMPORAL_QUERY_MAX_NODES) {
      return invalid(`Temporal graph query maxNodes must be an integer between 1 and ${TEMPORAL_QUERY_MAX_NODES}.`);
    }
    maxNodes = input.maxNodes;
  }
  let maxEdges = TEMPORAL_QUERY_DEFAULT_MAX_EDGES;
  if (input.maxEdges !== undefined) {
    if (typeof input.maxEdges !== "number" || !Number.isInteger(input.maxEdges)
      || input.maxEdges < 1 || input.maxEdges > TEMPORAL_QUERY_MAX_EDGES) {
      return invalid(`Temporal graph query maxEdges must be an integer between 1 and ${TEMPORAL_QUERY_MAX_EDGES}.`);
    }
    maxEdges = input.maxEdges;
  }
  return ok({ root, asOfMs: asOf.value, depth, direction, relations, maxNodes, maxEdges });
}

/**
 * Bounded deterministic as-of traversal over one consistent state view.
 * Returns the accepted supported paths in deterministic admission order plus
 * bounded diagnostics; applies NO output budgets (callers admit paths against
 * their own budgets through admitPathsPathClosed). An absent root returns
 * NOT_FOUND. Read-only: never mutates state.
 */
export function traverseGraphPaths(state: GraphQueryState, query: ParsedGraphQuery): Result<GraphPathTraversal> {
  const nodeById = new Map(state.nodes.map(n => [n.id, n]));
  if (!nodeById.has(query.root)) return err("NOT_FOUND", `Root graph node not found: ${query.root}`);
  // T5 P0 defensive net: an ineligible root yields an empty traversal. The T4
  // consumer only seeds eligible roots, so this never fires in practice.
  if (state.nodeEligible !== undefined && !state.nodeEligible(query.root)) {
    return ok({
      root: query.root, asOfMs: query.asOfMs, paths: [], diagnostics: [],
      candidatesEvaluated: 0, candidatesExhausted: false, nodesExcludedIneligible: 1
    });
  }

  const asOfMs = query.asOfMs;
  const edgeList = [...state.edges].sort((a, b) => codeUnitCompare(a.id, b.id));
  const paths = new Map<string, MindGraphEdge[]>();
  const diagnostics = new Map<string, { classification: TemporalClassification; reasons: readonly string[] }>();
  let frontier: string[] = [query.root];
  let candidatesEvaluated = 0;
  let candidatesExhausted = false;
  let nodesExcludedIneligible = 0;

  for (let level = 0; level < query.depth && frontier.length > 0 && !candidatesExhausted; level++) {
    const next: string[] = [];
    for (const current of [...frontier].sort(codeUnitCompare)) {
      const candidates = edgeList.filter(edge => {
        if (query.relations && !query.relations.includes(edge.relationship)) return false;
        if ((query.direction === "out" || query.direction === "both") && edge.source === current) return true;
        if ((query.direction === "in" || query.direction === "both") && edge.target === current) return true;
        return false;
      });
      for (const edge of candidates) {
        if (candidatesEvaluated >= TEMPORAL_QUERY_MAX_CANDIDATES) { candidatesExhausted = true; break; }
        candidatesEvaluated++;
        const { classification, reasons } = classifyEdgeTemporal(edge, asOfMs, state.resolver);
        if (classification !== "supported") {
          // Bounded diagnostics only; excluded edges never expand traversal.
          if (!diagnostics.has(edge.id)) diagnostics.set(edge.id, { classification, reasons });
          continue;
        }
        const neighbor = edge.source === current ? edge.target : edge.source;
        if (neighbor === query.root) continue; // root revisitation is prevented
        if (state.nodeEligible !== undefined && !state.nodeEligible(neighbor)) {
          // T5 P0: excluded nodes are never path targets and never expand, so
          // no supported path through them can displace an eligible alternative.
          nodesExcludedIneligible++;
          continue;
        }
        const candidatePath = [...(paths.get(current) ?? []), edge];
        const existingPath = paths.get(neighbor);
        if (existingPath) {
          // No re-expansion; keep the shortest path, breaking ties by edge IDs.
          if (candidatePath.length < existingPath.length
            || (candidatePath.length === existingPath.length && comparePathIds(candidatePath, existingPath) < 0)) {
            paths.set(neighbor, candidatePath);
          }
          continue;
        }
        next.push(neighbor);
        paths.set(neighbor, candidatePath);
      }
      if (candidatesExhausted) break;
    }
    frontier = next;
  }

  // Deterministic admission order: shortest depth, then edge-ID sequence,
  // then destination node identity. Never depends on insertion order.
  const orderedPaths: OrderedGraphPath[] = [...paths.entries()]
    .map(([target, edges]) => ({ root: query.root, target, edges }))
    .sort((a, b) =>
      a.edges.length - b.edges.length
      || comparePathIds(a.edges, b.edges)
      || codeUnitCompare(a.target, b.target));

  const diagnosticList: GraphAtTimeDiagnostic[] = [...diagnostics.entries()]
    .sort((a, b) => codeUnitCompare(a[0], b[0]))
    .map(([edgeId, entry]) => ({ edgeId, classification: entry.classification, reasons: [...entry.reasons] }));

  return ok({
    root: query.root,
    asOfMs,
    paths: orderedPaths,
    diagnostics: diagnosticList,
    candidatesEvaluated,
    candidatesExhausted,
    nodesExcludedIneligible
  });
}

/**
 * Walk one accepted path from its root and collect the resources it would
 * newly require: every node on the path (INCLUDING the root when the caller
 * has not already admitted it) not already admitted, in walk order, and every
 * edge not already admitted. Returns undefined for a non-contiguous path
 * (never produced by traverseGraphPaths; treated as non-admissible
 * defensively so no fabricated structure is ever admitted).
 */
export function pathMissingResources(
  path: OrderedGraphPath,
  admittedNodes: ReadonlySet<string>,
  admittedEdges: ReadonlyMap<string, MindGraphEdge>
): { readonly nodes: readonly string[]; readonly edges: readonly MindGraphEdge[] } | undefined {
  const nodes: string[] = [];
  const edges: MindGraphEdge[] = [];
  if (!admittedNodes.has(path.root)) nodes.push(path.root);
  let current = path.root;
  for (const edge of path.edges) {
    if (edge.source !== current && edge.target !== current) return undefined;
    if (!admittedEdges.has(edge.id) && !edges.some(e => e.id === edge.id)) edges.push(edge);
    const next = edge.source === current ? edge.target : edge.source;
    if (!admittedNodes.has(next) && !nodes.includes(next)) nodes.push(next);
    current = next;
  }
  return { nodes, edges };
}

/**
 * T4 P0 path-closed atomic admission. Paths are considered in their
 * deterministic order; each path atomically reserves ALL of its missing
 * nodes/edges before being admitted — shared prefixes are reused, and a path
 * that cannot fit is omitted whole (never leaving orphan nodes or dangling
 * citations). Omitted counts are computed AFTER the pass over the actually
 * evaluated supported path set, so they are truthful regardless of order.
 *
 * countRoot selects the node-budget semantics: false bills only non-root
 * nodes (T3 public semantics — callers pre-seed the root into admittedNodes
 * and maxNodes excludes it); true bills every admitted node including roots
 * (T4 fusion semantics — callers seed an empty set and roots count inside
 * maxNodes). canAdmit optionally vetoes a path atomically (e.g. evidence-ref
 * or item budgets) without reserving anything.
 */
export function admitPathsPathClosed(
  paths: readonly OrderedGraphPath[],
  options: {
    readonly maxNodes: number;
    readonly maxEdges: number;
    readonly countRoot?: boolean;
    readonly admittedNodes?: Set<string>;
    readonly admittedEdges?: Map<string, MindGraphEdge>;
    readonly canAdmit?: (path: OrderedGraphPath, missing: { readonly nodes: readonly string[]; readonly edges: readonly MindGraphEdge[] }) => boolean;
  }
): PathAdmission {
  const countRoot = options.countRoot === true;
  const admittedNodes = options.admittedNodes ?? new Set<string>();
  const admittedEdges = options.admittedEdges ?? new Map<string, MindGraphEdge>();
  const admittedPaths: OrderedGraphPath[] = [];
  // Billable usage is tracked incrementally: every admission adds its
  // billable missing nodes. When countRoot is false the caller pre-seeds any
  // free roots BEFORE calling, so usage starts at zero either way; when
  // countRoot is true pre-seeded nodes are already billable.
  let used = countRoot ? admittedNodes.size : 0;
  for (const path of paths) {
    const missing = pathMissingResources(path, admittedNodes, admittedEdges);
    if (!missing) continue;
    const billable = countRoot ? missing.nodes : missing.nodes.filter(id => id !== path.root);
    if (used + billable.length > options.maxNodes) continue;
    if (admittedEdges.size + missing.edges.length > options.maxEdges) continue;
    if (options.canAdmit && !options.canAdmit(path, missing)) continue;
    for (const id of missing.nodes) admittedNodes.add(id);
    for (const edge of missing.edges) admittedEdges.set(edge.id, edge);
    used += billable.length;
    admittedPaths.push(path);
  }
  // Truthful omission counts over the actually evaluated supported path set.
  const evaluatedNodes = new Set<string>();
  const evaluatedEdges = new Set<string>();
  for (const path of paths) {
    evaluatedNodes.add(path.root);
    let current = path.root;
    for (const edge of path.edges) {
      evaluatedEdges.add(edge.id);
      const next = edge.source === current ? edge.target : edge.source;
      evaluatedNodes.add(next);
      current = next;
    }
  }
  let nodesOmitted = 0;
  for (const id of evaluatedNodes) if (!admittedNodes.has(id)) nodesOmitted++;
  let edgesOmitted = 0;
  for (const id of evaluatedEdges) if (!admittedEdges.has(id)) edgesOmitted++;
  return { admittedNodeIds: admittedNodes, admittedEdges, admittedPaths, nodesOmitted, edgesOmitted };
}

/**
 * Bounded deterministic as-of traversal. Invalid inputs return typed
 * INVALID_INPUT (never widened or clamped); an absent root returns NOT_FOUND.
 * Returned nodes/edges/citations/diagnostics are fully detached. Budgets are
 * applied by path-closed atomic admission (T4 P0 repair): maxNodes excludes
 * the pre-seeded root, maxEdges caps admitted edges, and truncation is
 * reported truthfully over the evaluated supported path set.
 */
export function queryGraphAtTime(state: GraphQueryState, input: unknown): Result<GraphAtTimeResult> {
  const parsed = parseGraphQueryInput(input);
  if (!parsed.ok) return parsed;
  const traversal = traverseGraphPaths(state, parsed.value);
  if (!traversal.ok) return traversal;

  const nodeById = new Map(state.nodes.map(n => [n.id, n]));
  const admission = admitPathsPathClosed(traversal.value.paths, {
    maxNodes: parsed.value.maxNodes,
    maxEdges: parsed.value.maxEdges,
    admittedNodes: new Set<string>([parsed.value.root])
  });

  const returnedNodeIds = [...admission.admittedNodeIds]
    .filter(id => id !== parsed.value.root)
    .sort(codeUnitCompare);
  const returnedEdges = [...admission.admittedEdges.values()]
    .sort((a, b) => codeUnitCompare(a.id, b.id));

  const nodes = returnedNodeIds.map(id => cloneNode(nodeById.get(id)!));
  const edges = returnedEdges.map(cloneEdge);
  const citations: string[] = [
    `node:${parsed.value.root}`,
    ...returnedNodeIds.map(id => `node:${id}`),
    ...returnedEdges.map(edge => `edge:${edge.id}`)
  ];

  return ok({
    asOf: new Date(traversal.value.asOfMs).toISOString(),
    root: parsed.value.root,
    nodes,
    edges,
    citations,
    diagnostics: traversal.value.diagnostics,
    truncation: {
      nodesOmitted: admission.nodesOmitted,
      edgesOmitted: admission.edgesOmitted,
      candidatesExhausted: traversal.value.candidatesExhausted
    }
  });
}
