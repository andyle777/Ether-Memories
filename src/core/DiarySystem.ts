import type { DiaryEntry } from "../types/index.js";
import { createId } from "../utils/ids.js";
import { err, ok, type Result } from "../utils/result.js";
import { cloneValue } from "../utils/clone.js";
import { cloneDiaryEntry, parseEventTimeDate } from "./diaryEventTime.js";

export interface AddDiaryInput {
  content: string;
  tags?: string[];
  metadata?: Record<string, unknown>;
  /**
   * T2 (v0.4 stores only): caller-claimed event instant as a strict RFC3339
   * string with an explicit timezone (Z or numeric offset). Validated strictly
   * and normalized to UTC ISO milliseconds for canonical storage. A claim, never
   * evidence of occurrence; no inference from text or record times. Omit for an
   * undated entry (absence stays unknown). Rejected on v0.3 stores before write.
   */
  eventAt?: string;
}

/**
 * T2: diary update patch. Input/wire type is deliberately distinct from the
 * hydrated DiaryEntry output so a string eventAt input cannot conflict with
 * the Date eventAt output. Omitted eventAt preserves the existing claim;
 * explicit null clears the claim and its provenance (both omitted from the
 * persisted projection). Invalid instant strings are rejected before mutation.
 */
export interface DiaryEntryPatch {
  content?: string;
  tags?: string[];
  metadata?: Record<string, unknown>;
  eventAt?: string | null;
}

export class DiarySystem {
  private readonly entries = new Map<string, DiaryEntry>();
  private mutationRevision = 0;

  get revision(): number { return this.mutationRevision; }

  add(input: AddDiaryInput): Result<DiaryEntry> {
    if (!input.content?.trim()) return err("INVALID_INPUT", "Diary content cannot be empty.");
    // Validate the event claim BEFORE any mutation: rejection is atomic.
    let eventAt: Date | undefined;
    if (input.eventAt !== undefined) {
      const parsed = parseEventTimeDate(input.eventAt);
      if (!parsed.ok) return parsed;
      eventAt = parsed.value;
    }
    const now = new Date();
    const entry: DiaryEntry = {
      id: createId("diary"),
      content: input.content.trim(),
      createdAt: now,
      updatedAt: now,
      tags: [...(input.tags ?? [])],
      metadata: cloneValue(input.metadata ?? {}),
      ...(eventAt !== undefined
        ? { eventAt, eventTimeProvenance: { kind: "caller_claimed" as const } }
        : {})
    };
    this.entries.set(entry.id, entry);
    this.mutationRevision++;
    return ok(cloneDiaryEntry(entry));
  }

  get(id: string): Result<DiaryEntry> {
    const e = this.entries.get(id);
    return e ? ok(cloneDiaryEntry(e)) : err("NOT_FOUND", `Diary entry not found: ${id}`);
  }

  getAll(): DiaryEntry[] {
    return [...this.entries.values()].sort((a, b) => a.createdAt.getTime() - b.createdAt.getTime()).map(cloneDiaryEntry);
  }

  update(id: string, patch: DiaryEntryPatch): Result<DiaryEntry> {
    const e = this.entries.get(id);
    if (!e) return err("NOT_FOUND", `Diary entry not found: ${id}`);
    if (patch.content !== undefined && !patch.content.trim()) return err("INVALID_INPUT", "Diary content cannot be empty.");
    // Validate the event claim BEFORE any mutation: rejection is atomic and
    // leaves the entry, its record times and the mutation revision untouched.
    let nextEventAt: Date | undefined;
    let clearEvent = false;
    if (patch.eventAt !== undefined) {
      if (patch.eventAt === null) {
        clearEvent = true;
      } else {
        const parsed = parseEventTimeDate(patch.eventAt);
        if (!parsed.ok) return parsed;
        nextEventAt = parsed.value;
      }
    }
    if (patch.content !== undefined) e.content = patch.content.trim();
    if (patch.tags !== undefined) e.tags = [...patch.tags];
    if (patch.metadata !== undefined) e.metadata = cloneValue(patch.metadata);
    if (clearEvent) {
      // Explicit clear: the claim and its provenance are both omitted from the
      // persisted projection; the entry and its record times remain.
      delete e.eventAt;
      delete e.eventTimeProvenance;
    } else if (nextEventAt !== undefined) {
      e.eventAt = nextEventAt;
      e.eventTimeProvenance = { kind: "caller_claimed" };
    }
    e.updatedAt = new Date();
    this.mutationRevision++;
    return ok(cloneDiaryEntry(e));
  }

  delete(id: string): Result<void> {
    if (!this.entries.delete(id)) return err("NOT_FOUND", `Diary entry not found: ${id}`);
    this.mutationRevision++;
    return ok(undefined);
  }

  replaceAll(entries: DiaryEntry[]): void {
    this.entries.clear();
    for (const e of entries) this.entries.set(e.id, cloneDiaryEntry(e));
    this.mutationRevision++;
  }

  valuesUnsafe(): DiaryEntry[] {
    return [...this.entries.values()].map(cloneDiaryEntry);
  }
}
