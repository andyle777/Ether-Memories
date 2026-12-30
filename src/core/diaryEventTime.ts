/**
 * T2 (v0.9.0, store schema v0.4): Diary event-time claims.
 *
 * One shared temporal policy for the whole library: strict RFC3339 instant
 * parsing with an explicit timezone, canonical UTC ISO-millisecond storage
 * form, honest caller-claimed provenance shape, and the bounded half-open
 * event-time range query. This module is INTERNAL: it is deliberately not
 * re-exported from the package root (the frozen 36 runtime exports are
 * unchanged); the public surface reaches it through DiarySystem,
 * EtherMemoriesCore and the durable facade method queryDiaryByEventTime.
 *
 * An eventAt value is a CLAIM supplied by the caller, never evidence that the
 * event occurred. Absence is unknown: no epoch, current-time, creation-time
 * or infinity fallback is ever manufactured. Date-only, timezone-less,
 * unknown-offset (-00:00), impossible-calendar, leap-second and interval-shaped
 * inputs are rejected; this parser validates calendar components itself and
 * never relies on Date.parse's permissive normalization.
 */

import type { DiaryEntry, DiaryEventTimeProvenance } from "../types/index.js";
import { err, ok, type Result } from "../utils/result.js";
import { cloneValue } from "../utils/clone.js";

/** Bounded query policy (dossier §3): default limit 20, maximum 100. */
export const DEFAULT_EVENT_QUERY_LIMIT = 20;
export const MAX_EVENT_QUERY_LIMIT = 100;

const INSTANT_PATTERN = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2}):(\d{2})(?:\.(\d+))?(Z|([+-])(\d{2}):(\d{2}))$/;

const isLeapYear = (year: number): boolean => (year % 4 === 0 && year % 100 !== 0) || year % 400 === 0;

const DAYS_IN_MONTH = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

const daysInMonth = (year: number, month: number): number =>
  month === 2 && isLeapYear(year) ? 29 : DAYS_IN_MONTH[month - 1]!;

const invalidInstant = (message: string) => err("INVALID_INPUT", message);

/**
 * Strict parse of one caller-supplied instant to epoch milliseconds.
 * Accepts only RFC3339 shape with an explicit offset (Z or ±hh:mm).
 * Fractional seconds are truncated (never rounded) to milliseconds.
 */
export function parseEventTimeInstant(value: unknown): Result<number> {
  if (typeof value !== "string") return invalidInstant("Diary event time must be an RFC3339 instant string with an explicit timezone.");
  const match = INSTANT_PATTERN.exec(value);
  if (!match) return invalidInstant("Diary event time must be a strict RFC3339 instant with an explicit timezone (Z or numeric offset).");
  const year = Number(match[1]), month = Number(match[2]), day = Number(match[3]);
  const hour = Number(match[4]), minute = Number(match[5]), second = Number(match[6]);
  if (month < 1 || month > 12) return invalidInstant("Diary event time has an invalid month.");
  if (day < 1 || day > daysInMonth(year, month)) return invalidInstant("Diary event time has an impossible calendar day.");
  if (hour > 23) return invalidInstant("Diary event time has an invalid hour.");
  if (minute > 59) return invalidInstant("Diary event time has an invalid minute.");
  // Leap seconds (:60) are not representable as a precise deterministic instant here.
  if (second > 59) return invalidInstant("Diary event time has an invalid second.");
  const fraction = match[7] ?? "";
  const millis = Number((fraction + "000").slice(0, 3));
  let offsetMs = 0;
  if (match[8] !== "Z") {
    const sign = match[9] === "-" ? -1 : 1;
    const offsetHour = Number(match[10]), offsetMinute = Number(match[11]);
    if (offsetHour > 23 || offsetMinute > 59) return invalidInstant("Diary event time has an invalid timezone offset.");
    if (sign === -1 && offsetHour === 0 && offsetMinute === 0) {
      // RFC3339 \"-00:00\" means unknown local offset, not UTC: never coerce it.
      return invalidInstant("Diary event time uses the unknown-local-offset convention (-00:00), which is not a known instant.");
    }
    offsetMs = sign * (offsetHour * 60 + offsetMinute) * 60_000;
  }
  // Component-validated construction: no reliance on Date normalization.
  const wall = new Date(0);
  wall.setUTCFullYear(year, month - 1, day);
  wall.setUTCHours(hour, minute, second, millis);
  const epochMs = wall.getTime() - offsetMs;
  if (!Number.isFinite(epochMs) || Number.isNaN(new Date(epochMs).getTime())) {
    return invalidInstant("Diary event time is outside the representable instant range.");
  }
  return ok(epochMs);
}

/** Strict parse to a detached Date (hydrated runtime projection). */
export function parseEventTimeDate(value: unknown): Result<Date> {
  const parsed = parseEventTimeInstant(value);
  return parsed.ok ? ok(new Date(parsed.value)) : parsed;
}

/** Canonical storage form: UTC ISO with millisecond precision (Date#toISOString). */
export function canonicalEventTime(value: unknown): Result<string> {
  const parsed = parseEventTimeInstant(value);
  return parsed.ok ? ok(new Date(parsed.value).toISOString()) : parsed;
}

const isRecord = (v: unknown): v is Record<string, unknown> => !!v && typeof v === "object" && !Array.isArray(v);

/**
 * Honest claim provenance shape: exactly { kind: "caller_claimed", detail?: string }.
 * No fake identity, authenticated source, confidence score or proof of occurrence.
 */
export function isEventTimeProvenance(v: unknown): v is DiaryEventTimeProvenance {
  if (!isRecord(v)) return false;
  const keys = Object.keys(v).sort().join(",");
  if (keys !== "kind" && keys !== "detail,kind") return false;
  if (v.kind !== "caller_claimed") return false;
  return v.detail === undefined || typeof v.detail === "string";
}

/**
 * Structural validation of the optional event fields on a diary postimage.
 * eventAt and eventTimeProvenance travel together: both present or both absent.
 * The persisted form requires the canonical UTC ISO-millisecond string; an
 * in-memory Date instance is accepted only where allowDateInstance is set
 * (snapshot preparation over live hydrated state).
 */
export function validateDiaryEventFields(body: Record<string, unknown>, options?: { readonly allowDateInstance?: boolean }): Result<void> {
  const hasEvent = body.eventAt !== undefined;
  const hasProvenance = body.eventTimeProvenance !== undefined;
  if (!hasEvent && !hasProvenance) return ok(undefined);
  if (hasEvent !== hasProvenance) {
    return err("INVALID_INPUT", "Diary eventAt and eventTimeProvenance must either both be present or both be absent.");
  }
  if (!isEventTimeProvenance(body.eventTimeProvenance)) {
    return err("INVALID_INPUT", "Invalid diary event-time provenance.");
  }
  const eventAt = body.eventAt;
  if (options?.allowDateInstance === true && eventAt instanceof Date) {
    return Number.isNaN(eventAt.getTime()) ? err("INVALID_INPUT", "Invalid diary event time.") : ok(undefined);
  }
  if (typeof eventAt !== "string") return err("INVALID_INPUT", "Invalid diary event time.");
  const parsed = parseEventTimeInstant(eventAt);
  if (!parsed.ok) return parsed;
  if (new Date(parsed.value).toISOString() !== eventAt) {
    return err("INVALID_INPUT", "Diary event time is not in canonical UTC ISO-millisecond form.");
  }
  return ok(undefined);
}

/**
 * Detached clone of one diary entry. Absent event fields stay absent (the key
 * is never created with an undefined value), so unknown remains unknown in
 * every projection and canonical encoding.
 */
export function cloneDiaryEntry(entry: DiaryEntry): DiaryEntry {
  const { eventAt, eventTimeProvenance, ...rest } = entry;
  const cloned: DiaryEntry = {
    ...rest,
    tags: [...entry.tags],
    metadata: cloneValue(entry.metadata),
    createdAt: new Date(entry.createdAt),
    updatedAt: new Date(entry.updatedAt)
  };
  if (eventAt !== undefined) cloned.eventAt = new Date(eventAt);
  if (eventTimeProvenance !== undefined) cloned.eventTimeProvenance = { ...eventTimeProvenance };
  return cloned;
}

/**
 * The single bounded event-time range query shared by Core and the durable
 * facade. Half-open [from, to); known claims only; ordered by instant ascending
 * then stable diary id by code-unit comparison; limit applied after
 * filter/order. Invalid bounds or limits return typed INVALID_INPUT — never
 * widened, clamped or silently coerced. Returned entries are detached.
 */
export function queryDiaryEntriesByEventTime(entries: readonly DiaryEntry[], query: unknown): Result<DiaryEntry[]> {
  if (!isRecord(query)) return err("INVALID_INPUT", "Diary event-time query must be an object with from/to bounds.");
  const keys = Object.keys(query);
  if (keys.some(k => k !== "from" && k !== "to" && k !== "limit")) {
    return err("INVALID_INPUT", "Diary event-time query accepts only from, to and limit.");
  }
  const from = parseEventTimeInstant(query.from);
  if (!from.ok) return err("INVALID_INPUT", "Invalid diary event-time query from bound.");
  const to = parseEventTimeInstant(query.to);
  if (!to.ok) return err("INVALID_INPUT", "Invalid diary event-time query to bound.");
  if (from.value >= to.value) return err("INVALID_INPUT", "Diary event-time query requires from < to.");
  let limit = DEFAULT_EVENT_QUERY_LIMIT;
  if (query.limit !== undefined) {
    if (typeof query.limit !== "number" || !Number.isInteger(query.limit)
      || query.limit < 1 || query.limit > MAX_EVENT_QUERY_LIMIT) {
      return err("INVALID_INPUT", `Diary event-time query limit must be an integer between 1 and ${MAX_EVENT_QUERY_LIMIT}.`);
    }
    limit = query.limit;
  }
  const matched = entries.filter(entry => {
    const eventAt = entry.eventAt;
    if (!(eventAt instanceof Date)) return false;
    const ms = eventAt.getTime();
    return !Number.isNaN(ms) && ms >= from.value && ms < to.value;
  });
  matched.sort((a, b) => {
    const delta = a.eventAt!.getTime() - b.eventAt!.getTime();
    if (delta !== 0) return delta;
    return a.id < b.id ? -1 : a.id > b.id ? 1 : 0;
  });
  return ok(matched.slice(0, limit).map(cloneDiaryEntry));
}
