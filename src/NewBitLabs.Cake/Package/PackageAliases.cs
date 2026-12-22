using Cake.Common;
using Cake.Common.IO;
using Cake.Common.Tools.DotNet.MSBuild;
using Cake.Core;
using Cake.Core.Annotations;

namespace NewBitLabs.Cake;

/// <summary>
/// Aliases for repos building several packages.
/// </summary>
[CakeAliasCategory("Package")]
public static class PackageAliases
{
    /// <summary>
    /// The <c>--package</c> argument in the spelling of its folder <c>src/*.&lt;package&gt;</c>, matched ignoring case
    /// (e.g. <c>Sdk</c> for <c>--package=sdk</c>), or <see langword="null"/> when not given.
    /// Throws unless such a folder exists.
    /// When given, sets it as the MSBuild property <c>Package</c> on <paramref name="settings"/>.
    /// </summary>
    /// <remarks>
    /// Example: the repo's traversal projects select from the <c>Package</c> property:
    /// <code>
    /// var settings = new DotNetMSBuildSettings();
    /// var package = ApplyPackageArgument(settings);
    /// </code>
    /// <c>src/dirs.proj</c>:
    /// <code>
    /// &lt;ProjectReference Include="*/*.csproj" Condition="'$(Package)' == ''" /&gt;
    /// &lt;ProjectReference Include="NewBitLabs.$(Package)/NewBitLabs.$(Package).csproj" Condition="'$(Package)' != ''" /&gt;
    /// </code>
    /// </remarks>
    [CakeMethodAlias]
    public static string? ApplyPackageArgument(this ICakeContext context, DotNetMSBuildSettings settings)
    {
        var package = context.Argument<string?>("package", null);
        return package is null ? null : Apply(context, settings, package);
    }

    /// <summary>
    /// The <c>--package</c> argument as <see cref="ApplyPackageArgument"/> reads and sets it; throws when it is not given.
    /// </summary>
    [CakeMethodAlias]
    public static string RequirePackageArgument(this ICakeContext context, DotNetMSBuildSettings settings)
    {
        return Apply(context, settings, context.Argument<string>("package"));
    }

    private static string Apply(ICakeContext context, DotNetMSBuildSettings settings, string package)
    {
        var folder = context.GetDirectories("src/*")
            .Select(directory => directory.GetDirectoryName())
            .FirstOrDefault(name => name.EndsWith($".{package}", StringComparison.OrdinalIgnoreCase))
            ?? throw new CakeException($"Unknown package `{package}`: expected a folder src/*.{package}");

        package = folder[^package.Length..];
        settings.WithProperty("Package", package);
        return package;
    }
}
