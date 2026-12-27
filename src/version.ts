export const LIBRARY_VERSION = "0.8.0" as const;
export const STORE_SCHEMA_VERSION = "ether.memory_store.v0.3" as const;

/** T1 (v0.9.0): new canonical schema carrying revision semantics. Reached only via
 * explicit owner-authorized fresh creation or non-destructive migration; v0.8 readers
 * fail closed on it because they accept exactly v0.3. */
export const STORE_SCHEMA_VERSION_V04 = "ether.memory_store.v0.4" as const;

export type StoreSchemaVersion = typeof STORE_SCHEMA_VERSION | typeof STORE_SCHEMA_VERSION_V04;

export const SUPPORTED_STORE_SCHEMAS: readonly StoreSchemaVersion[] = Object.freeze([
  STORE_SCHEMA_VERSION, STORE_SCHEMA_VERSION_V04
]);

export const isSupportedStoreSchema = (value: unknown): value is StoreSchemaVersion =>
  value === STORE_SCHEMA_VERSION || value === STORE_SCHEMA_VERSION_V04;
export const MEMORY_CONTEXT_SCHEMA_VERSION = "ether.memory_context.v1" as const;
export const PORTABLE_RECORD_SCHEMA_VERSION = "ether.portable_record.v1" as const;
