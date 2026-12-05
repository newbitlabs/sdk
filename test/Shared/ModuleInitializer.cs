using System.Runtime.CompilerServices;

namespace NewBitLabs.Testing;

static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize() => Verifier.UseProjectRelativeDirectory("Snapshots");
}
