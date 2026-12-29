export * from "./types/index.js";
export { LIBRARY_VERSION, STORE_SCHEMA_VERSION, STORE_SCHEMA_VERSION_V04,
  MEMORY_CONTEXT_SCHEMA_VERSION, PORTABLE_RECORD_SCHEMA_VERSION, type StoreSchemaVersion } from "./version.js";
export * from "./utils/result.js";
export * from "./utils/persistence.js";
export * from "./utils/durablePersistence.js";
export * from "./core/EtherMemories.js";
export { openDurableEtherMemories, createMutationId, type DurableEtherMemoriesOptions,
  type DurableRuntimeState, type DurableEtherMemories, type DurableRecoveryReceipt,
  type DurableRotationSummary, type DurableGcSummary, type DurableMaintenanceReceipt } from "./core/DurableEtherMemories.js";
export { migrateStandaloneSnapshot, type SnapshotMigrationOptions, type SnapshotMigrationReceipt } from "./core/snapshotMigration.js";
export * from "./core/MemoryNotes.js";
export * from "./core/DiarySystem.js";
export * from "./core/MindGraph.js";
export * from "./core/MemoryRetriever.js";
export * from "./core/MemoryContext.js";
export * from "./core/FoundationLinker.js";
export * from "./core/CondensationEngine.js";
export * from "./adapters/json.js";
export * from "./adapters/agentTool.js";
export * from "./adapters/hostCapabilities.js";
export * from "./adapters/adaptiveRouting.js";
export * from "./adapters/rlmEnv.js";
export * from "./adapters/portable.js";
export * from "./adapters/portableImport.js";
/** T5: the one additive root platform helper (runtime root exports 36 -> 37). */
export { planLocalMemoryStore } from "./adapters/platformStore.js";
/** T5: bridge contract type only — the factory stays internal (no runtime export). */
export type { EvidenceBridgeV2 } from "./adapters/evidenceBridgeV2.js";
