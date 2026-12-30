import type { DiaryEntry, MemoryNote } from "../types/index.js";
import { documentForDiary, documentForNote, type LexicalDocument } from "./lexicalMatch.js";

export type { LexicalDocument } from "./lexicalMatch.js";

export class LexicalIndex {
  private notes = new Map<string, LexicalDocument>();
  private diary = new Map<string, LexicalDocument>();
  private notesRevision = -1;
  private diaryRevision = -1;

  constructor(
    private readonly getNotes: () => MemoryNote[],
    private readonly getDiaryEntries: () => DiaryEntry[],
    private readonly getNotesRevision: () => number,
    private readonly getDiaryRevision: () => number
  ) {}

  ensureFresh(): void {
    if (this.notesRevision !== this.getNotesRevision()) this.rebuildNotes();
    if (this.diaryRevision !== this.getDiaryRevision()) this.rebuildDiary();
  }

  rebuild(): void {
    this.rebuildNotes();
    this.rebuildDiary();
  }

  getNote(id: string): LexicalDocument | undefined {
    this.ensureFresh();
    return this.notes.get(id);
  }

  getDiary(id: string): LexicalDocument | undefined {
    this.ensureFresh();
    return this.diary.get(id);
  }

  allNotes(): LexicalDocument[] {
    this.ensureFresh();
    return [...this.notes.values()];
  }

  allDiary(): LexicalDocument[] {
    this.ensureFresh();
    return [...this.diary.values()];
  }

  private rebuildNotes(): void {
    this.notes = new Map(this.getNotes().map(note => [note.id, documentForNote(note)]));
    this.notesRevision = this.getNotesRevision();
  }

  private rebuildDiary(): void {
    this.diary = new Map(this.getDiaryEntries().map(entry => [entry.id, documentForDiary(entry)]));
    this.diaryRevision = this.getDiaryRevision();
  }
}
