using System.Reflection;
using Cake.Core;
using Cake.Core.Annotations;

namespace NewBitLabs.Cake;

/// <summary>
/// Aliases reading the build script's own assembly.
/// </summary>
[CakeAliasCategory("Assembly")]
public static class AssemblyAliases
{
    /// <summary>
    /// <c>AssemblyInformationalVersionAttribute</c> of the build script (the entry assembly), e.g. <c>1.2.4-dev.3+&lt;commit&gt;</c> when built with MinVer.
    /// Throws if the attribute is missing.
    /// </summary>
    [CakeMethodAlias]
    public static string GetInformationalVersion(this ICakeContext context) =>
        Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? throw new CakeException("The build script assembly has no AssemblyInformationalVersionAttribute");
}
