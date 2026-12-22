using System;
// Compatibility marker and compile-time references, not an evidence authority.
public static class PhaseACanonicalBinding {
    public const string Version = "phase-a-canonical-v3";
    public static Type LauncherType { get { return typeof(EtherPhaseAAtomic); } }
    public static Type ControllerType { get { return typeof(PhaseAIndependentControl); } }
    public static Type RequestWriterType { get { return typeof(PhaseARequestWriter); } }
    public static Type FixedTransportType { get { return typeof(PhaseAFixedTransportAdapter); } }
}
