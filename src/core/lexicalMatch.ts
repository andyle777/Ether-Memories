/**
 * Shared internal lexical matching helpers (T4 extraction).
 *
 * These functions are moved VERBATIM from MemoryRetriever.ts and
 * LexicalIndex.ts so the T4 retrieval-fusion v2 consumer reuses the EXACT
 * v1 tokenizer/classification/document semantics instead of introducing a
 * second search engine. The v1 modules import them back; no v1 behavior
 * changes. This module is NOT part of the public package-root API.
 */

import type { MemoryNote, DiaryEntry, RetrievalMatch, RetrievalMatchClass } from "../types/index.js";
import { tokenize } from "./Tokenizer.js";

/** v1 class weights (moved verbatim from MemoryRetriever.ts; re-exported there). */
export const RETRIEVAL_CLASS_WEIGHTS: Readonly<Record<RetrievalMatchClass, number>> = {
  explicit_id: 1,
  exact_phrase: 0.9,
  full_token_match: 0.7,
  partial_token_match: 0.5,
  tag_metadata_match: 0.3,
  graph_only: 0.2
};

export interface LexicalDocument {
  id: string;
  tokens: string[];
  tokenSet: Set<string>;
  phraseText: string;
  tagTokens: Set<string>;
  metadataTokens: Set<string>;
}

export const containsPhrase = (tokens: string[], phraseTokens: string[]): boolean => {
  if (!phraseTokens.length || phraseTokens.length > tokens.length) return false;
  for (let i = 0; i <= tokens.length - phraseTokens.length; i++) {
    if (phraseTokens.every((token, offset) => tokens[i + offset] === token)) return true;
  }
  return false;
};

export const classifyLexical = (
  tokens: string[],
  tokenSet: Set<string>,
  tagTokens: Set<string>,
  metadataTokens: Set<string>,
  queryTokens: string[]
): {
  matchClass: RetrievalMatchClass;
  score: number;
  matchedBy: RetrievalMatch["matchedBy"];
  exactPhrase?: string;
  matchedTokens: string[];
  tags: string[];
  metadataFields: string[];
} | undefined => {
  const hits = queryTokens.filter(token => tokenSet.has(token)).length;
  const matchedTokens = queryTokens.filter(token => tokenSet.has(token));
  const tagHits = queryTokens.filter(token => tagTokens.has(token)).length;
  const metadataHits = queryTokens.filter(token => metadataTokens.has(token)).length;
  if (containsPhrase(tokens, queryTokens)) {
    return { matchClass: "exact_phrase", score: RETRIEVAL_CLASS_WEIGHTS.exact_phrase + hits * 0.02, exactPhrase: queryTokens.join(" "), matchedTokens, tags: queryTokens.filter(token => tagTokens.has(token)), metadataFields: queryTokens.filter(token => metadataTokens.has(token)), matchedBy: ["exact_phrase", "token"] };
  }
  if (hits === queryTokens.length) {
    return { matchClass: "full_token_match", score: RETRIEVAL_CLASS_WEIGHTS.full_token_match + hits * 0.02, matchedTokens, tags: queryTokens.filter(token => tagTokens.has(token)), metadataFields: queryTokens.filter(token => metadataTokens.has(token)), matchedBy: ["full_token_match", "token"] };
  }
  if (hits > 0) {
    return { matchClass: "partial_token_match", score: RETRIEVAL_CLASS_WEIGHTS.partial_token_match + hits * 0.02, matchedTokens, tags: queryTokens.filter(token => tagTokens.has(token)), metadataFields: queryTokens.filter(token => metadataTokens.has(token)), matchedBy: ["partial_token_match", "token"] };
  }
  if (tagHits || metadataHits) {
    const matchedBy: RetrievalMatch["matchedBy"] = [];
    if (tagHits) matchedBy.push("tag");
    if (metadataHits) matchedBy.push("metadata");
    return { matchClass: "tag_metadata_match", score: RETRIEVAL_CLASS_WEIGHTS.tag_metadata_match + (tagHits + metadataHits) * 0.02, matchedTokens, tags: queryTokens.filter(token => tagTokens.has(token)), metadataFields: queryTokens.filter(token => metadataTokens.has(token)), matchedBy };
  }
  return undefined;
};

const stringifyMetadata = (value: Record<string, unknown>): string =>
  Object.entries(value)
    .map(([key, item]) => `${key} ${typeof item === "string" ? item : JSON.stringify(item)}`)
    .join(" ");

export const documentForNote = (note: MemoryNote): LexicalDocument => {
  const primary = tokenize(`${note.content} ${note.summary ?? ""}`);
  const tagTokens = new Set(tokenize(`${note.tags.join(" ")} ${note.category ?? ""}`));
  const metadataTokens = new Set(tokenize(stringifyMetadata(note.metadata)));
  return {
    id: note.id,
    tokens: primary,
    tokenSet: new Set(primary),
    phraseText: primary.join(" "),
    tagTokens,
    metadataTokens
  };
};

export const documentForDiary = (entry: DiaryEntry): LexicalDocument => {
  const primary = tokenize(`${entry.content} ${entry.tags.join(" ")}`);
  return {
    id: entry.id,
    tokens: primary,
    tokenSet: new Set(primary),
    phraseText: primary.join(" "),
    tagTokens: new Set(tokenize(entry.tags.join(" "))),
    metadataTokens: new Set(tokenize(stringifyMetadata(entry.metadata)))
  };
}
