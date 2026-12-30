/**
 * T5 (v0.9.0) opt-in cross-platform local store planner.
 *
 * ONE small pure function over caller-supplied strings. It performs NO
 * filesystem writes or probes, NO process/env secret lookups, NO home-directory
 * scan and NO default path creation. The returned plan states lexical intent
 * for an EXPLICIT subsequent openDurableEtherMemories call; the actual durable
 * factory owns real directory identity and authority. The platform is never a
 * grant of memory authority, and a recommendation is a labeled candidate, not
 * a measured capability claim.
 *
 * This module exposes exactly one runtime function through the package root
 * (planLocalMemoryStore); everything else here is internal.
 */

import { types as utilTypes } from "node:util";
import { isAbsolute, join } from "node:path";
import { err, ok, type Result } from "../utils/result.js";
import { assertWindowsRecoverablePath } from "../persistence/directoryIO.js";
import type { LocalMemoryStorePlan } from "../types/index.js";

const STORE_NAME = /^[A-Za-z0-9_-]{1,64}$/;
const RESERVED_DEVICE = /^(con|prn|aux|nul|com[1-9]|lpt[1-9])$/i;
const LONE_SURROGATE = /[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(^|[^\uD800-\uDBFF])[\uDC00-\uDFFF]/;
const SUPPORTED_PLATFORMS = new Set(["win32", "linux", "darwin"]);
const MAX_BASE_LENGTH = 4096;

const invalid = (message: string) => err("INVALID_INPUT", message);

/** Own data-property read that never invokes getters or proxy traps beyond detection. */
const ownData = (obj: object, key: PropertyKey): { readonly ok: boolean; readonly value?: unknown } => {
  try {
    const descriptor = Object.getOwnPropertyDescriptor(obj, key);
    if (!descriptor || !("value" in descriptor)) return { ok: false };
    return { ok: true, value: descriptor.value };
  } catch {
    return { ok: false };
  }
};

/**
 * Plan one explicit local durable store location. Invalid input returns typed
 * INVALID_INPUT; an unsupported platform or guarantee returns an honest
 * unsupported plan (supported: false) — never a silent fallback or downgrade.
 */
export function planLocalMemoryStore(input: unknown): Result<LocalMemoryStorePlan> {
  let baseDirectory: string;
  let storeName: string;
  let requested: "strict" | "recoverable";
  try {
    if (typeof input !== "object" || input === null || Array.isArray(input)) {
      return invalid("Platform planner input must be a plain object.");
    }
    if (utilTypes.isProxy(input)) return invalid("Platform planner input must not be a proxy.");
    const proto = Object.getPrototypeOf(input) as unknown;
    if (proto !== Object.prototype && proto !== null) return invalid("Platform planner input must be a plain object.");
    const keys = Object.keys(input).sort().join(",");
    if (keys !== "baseDirectory,storeName" && keys !== "baseDirectory,durabilityGuarantee,storeName") {
      return invalid("Platform planner input accepts only baseDirectory, storeName and optional durabilityGuarantee.");
    }
    const base = ownData(input, "baseDirectory");
    const name = ownData(input, "storeName");
    const guarantee = ownData(input, "durabilityGuarantee");
    if (!base.ok || !name.ok || (keys.includes("durabilityGuarantee") && !guarantee.ok)) {
      return invalid("Platform planner fields must be plain data properties.");
    }
    if (typeof base.value !== "string" || typeof name.value !== "string") {
      return invalid("baseDirectory and storeName must be strings.");
    }
    baseDirectory = base.value;
    storeName = name.value;
    if (guarantee.ok && guarantee.value !== undefined) {
      if (guarantee.value !== "strict" && guarantee.value !== "recoverable") {
        return invalid("durabilityGuarantee must be strict or recoverable.");
      }
      requested = guarantee.value;
    } else {
      requested = "strict"; // the durable factory default
    }
  } catch {
    return invalid("Platform planner input could not be read safely.");
  }

  if (!baseDirectory || baseDirectory.length > MAX_BASE_LENGTH
    || baseDirectory.includes(String.fromCharCode(0)) || LONE_SURROGATE.test(baseDirectory)) {
    return invalid("baseDirectory must be a non-empty bounded string without NUL or lone surrogates.");
  }
  if (!STORE_NAME.test(storeName) || RESERVED_DEVICE.test(storeName)) {
    return invalid("storeName must be 1-64 ASCII letters, digits, underscore or hyphen, with no dot segments, separators, devices or reserved names.");
  }
  if (!isAbsolute(baseDirectory)) return invalid("baseDirectory must be an absolute path.");
  if (baseDirectory.includes("/") && baseDirectory.includes("\\")) {
    return invalid("baseDirectory must not mix path separators.");
  }

  const platform = process.platform;
  const directory = join(baseDirectory, storeName);
  const base = { platform, baseDirectory, storeName, directory, requestedGuarantee: requested } as const;

  if (!SUPPORTED_PLATFORMS.has(platform)) {
    return ok({
      ...base, supported: false,
      recommendation: "Unsupported runtime platform; no plan is offered and no fallback from the platform label is implied.",
      unavailableReason: "unsupported_platform"
    });
  }

  if (platform === "win32") {
    if (requested === "strict") {
      // Existing behavior: strict fails closed on Windows (DURABILITY_UNAVAILABLE).
      // The planner reports that honestly and never downgrades silently.
      return ok({
        ...base, supported: false,
        recommendation: "Strict durability fails closed on Windows; no silent downgrade is performed. Explicitly request recoverable for an ordinary local path.",
        unavailableReason: "strict_unavailable_on_windows"
      });
    }
    try {
      // Reuse the existing Windows validation rather than inventing a divergent one.
      assertWindowsRecoverablePath(directory);
    } catch {
      return ok({
        ...base, supported: false,
        recommendation: "The joined path is not a supported Windows recoverable path (namespace, device, UNC, ADS, reserved name or trailing dot/space).",
        unavailableReason: "unsupported_windows_path"
      });
    }
    return ok({
      ...base, supported: true, recommendedGuarantee: "recoverable",
      recommendation: "Candidate: explicit recoverable guarantee on Windows for an ordinary local path; the actual openDurableEtherMemories call decides and validates the real directory."
    });
  }

  // linux / darwin: the strict-capable backend is the candidate; per existing
  // rules a recoverable request on POSIX uses the stronger strict backend.
  return ok({
    ...base, supported: true, recommendedGuarantee: "strict",
    recommendation: platform === "darwin"
      ? "Candidate: strict-capable Darwin directory sync/rename backend; advertised as a candidate only until an actual open succeeds. No F_FULLFSYNC or power-loss claim beyond the existing Node contract."
      : "Candidate: strict-capable Linux backend; the actual openDurableEtherMemories call decides. A recoverable request uses the stronger strict backend per existing rules."
  });
}
