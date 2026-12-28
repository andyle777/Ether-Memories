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
 * - Budgets are applied deterministically at the end and truncation is
 *   reported truthfully. The query never mutates any state.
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
 * Bounded deterministic as-of traversal. Invalid inputs return typed
 * INVALID_INPUT (never widened or clamped); an absent root returns NOT_FOUND.
 * Returned nodes/edges/citations/diagnostics are fully detached.
 */
export function queryGraphAtTime(state: GraphQueryState, input: unknown): Result<GraphAtTimeResult> {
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

  const nodeById = new Map(state.nodes.map(n => [n.id, n]));
  if (!nodeById.has(root)) return err("NOT_FOUND", `Root graph node not found: ${root}`);

  const asOfMs = asOf.value;
  const edgeList = [...state.edges].sort((a, b) => codeUnitCompare(a.id, b.id));
  const visited = new Set<string>([root]);
  const paths = new Map<string, MindGraphEdge[]>();
  const diagnostics = new Map<string, { classification: TemporalClassification; reasons: readonly string[] }>();
  let frontier: string[] = [root];
  let candidatesEvaluated = 0;
  let candidatesExhausted = false;

  for (let level = 0; level < depth && frontier.length > 0 && !candidatesExhausted; level++) {
    const next: string[] = [];
    for (const current of [...frontier].sort(codeUnitCompare)) {
      const candidates = edgeList.filter(edge => {
        if (relations && !relations.includes(edge.relationship)) return false;
        if ((direction === "out" || direction === "both") && edge.source === current) return true;
        if ((direction === "in" || direction === "both") && edge.target === current) return true;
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
        if (neighbor === root) continue; // root revisitation is prevented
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
        visited.add(neighbor);
        next.push(neighbor);
        paths.set(neighbor, candidatePath);
      }
      if (candidatesExhausted) break;
    }
    frontier = next;
  }

  // Accepted edges are DERIVED from the final shortest paths (never accumulated
  // incrementally), so a superseded path's edges cannot linger and the result
  // is independent of frontier processing order.
  const acceptedEdges = new Map<string, MindGraphEdge>();
  for (const path of paths.values()) {
    for (const edge of path) acceptedEdges.set(edge.id, edge);
  }

  // Deterministic budget application at the end, with truthful truncation.
  const acceptedNodeIds = [...visited].filter(id => id !== root).sort(codeUnitCompare);
  const returnedNodeIds = acceptedNodeIds.slice(0, maxNodes);
  const nodesOmitted = acceptedNodeIds.length - returnedNodeIds.length;
  const returnedSet = new Set<string>([root, ...returnedNodeIds]);
  const eligibleEdges = [...acceptedEdges.values()]
    .filter(edge => returnedSet.has(edge.source) && returnedSet.has(edge.target))
    .sort((a, b) => codeUnitCompare(a.id, b.id));
  const returnedEdges = eligibleEdges.slice(0, maxEdges);
  const edgesOmitted = eligibleEdges.length - returnedEdges.length;

  const nodes = returnedNodeIds.map(id => cloneNode(nodeById.get(id)!));
  const edges = returnedEdges.map(cloneEdge);
  const citations: string[] = [
    `node:${root}`,
    ...returnedNodeIds.map(id => `node:${id}`),
    ...returnedEdges.map(edge => `edge:${edge.id}`)
  ];
  const diagnosticList: GraphAtTimeDiagnostic[] = [...diagnostics.entries()]
    .sort((a, b) => codeUnitCompare(a[0], b[0]))
    .map(([edgeId, entry]) => ({ edgeId, classification: entry.classification, reasons: [...entry.reasons] }));

  return ok({
    asOf: new Date(asOfMs).toISOString(),
    root,
    nodes,
    edges,
    citations,
    diagnostics: diagnosticList,
    truncation: { nodesOmitted, edgesOmitted, candidatesExhausted }
  });
}
