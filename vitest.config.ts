import { defineConfig } from "vitest/config";
import { configDefaults } from "vitest/config";
export default defineConfig({
  test: { globalSetup: ["./scripts/prepare-b24-fixtures.mjs"],
    // Source-build archives are evidence inputs, not another candidate suite.
    exclude: [...configDefaults.exclude, "**/.local-checkpoint-evidence/**"] }
});
