import type { EtherSnapshot } from "../types/index.js";
import { createId } from "../utils/ids.js";
import { parseTransactionSequenceId } from "../utils/durablePersistence.js";
import { STORE_SCHEMA_VERSION } from "../version.js";
import { encodeSnapshotPayload } from "./snapshotPayload.js";
import { DIGEST_ALGORITHM, HEAD_FORMAT, HEAD_VERSION, encodeCheckpoint, type PersistedStoreHead } from "./codecs.js";
import { FsDurableStore } from "./FsDurableStore.js";
import type { DirectoryIO } from "./directoryIO.js";

/** Shared initial-checkpoint path for empty creation and explicit snapshot migration.
 * The anchor is the existing bootstrap sentinel, not an imported transaction.
 * No WAL transaction, receipt or historical store identity is manufactured. */
export async function initializeSnapshot(directory: string, snapshot: EtherSnapshot, io: DirectoryIO) {
  const payload = encodeSnapshotPayload(snapshot);
  if (!payload.ok) return payload;
  const anchorTx = parseTransactionSequenceId("9007199254740993");
  if (!anchorTx.ok) return anchorTx;
  const storeId = createId("store");
  const anchor = { epochId: createId("epoch"), txId: anchorTx.value, digest: "0".repeat(64) };
  const checkpoint = encodeCheckpoint({ storeId, checkpointId: "checkpoint-initial", tip: anchor }, payload.value);
  if (!checkpoint.ok) return checkpoint;
  const head: PersistedStoreHead = {
    format: HEAD_FORMAT, version: HEAD_VERSION, storeId, epochId: anchor.epochId,
    schemaVersion: STORE_SCHEMA_VERSION, digestAlgorithm: DIGEST_ALGORITHM,
    checkpoint: checkpoint.value.identity, walFormat: { format: "ether.wal", version: "1" }
  };
  return new FsDurableStore({ directory }, io).initialize({ head, checkpointBytes: checkpoint.value.bytes });
}
