using System;

// Compiled into the fixed, ordinary child used by the offline smoke test.
internal static class PhaseAProcessTestMain {
    static int Main() {
        PhaseAFixedWorkerInput.RunControlledWait(Console.OpenStandardInput(), Console.OpenStandardOutput(), Console.OpenStandardError());
        return 0;
    }
}
