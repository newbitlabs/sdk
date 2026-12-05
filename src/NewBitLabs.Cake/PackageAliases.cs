using Cake.Common;
using Cake.Common.IO;
using Cake.Common.Tools.DotNet.MSBuild;
using Cake.Core;
using Cake.Core.Annotations;

namespace NewBitLabs.Cake;

/// <summary>Aliases for repos building several packages.</summary>
[CakeAliasCategory("Package")]
public static class PackageAliases
{
    /// <summary>
    /// The <c>--package</c> argument, e.g. <c>Sdk</c>, or <see langword="null"/> when not given.
    /// Throws unless a folder <c>src/*.&lt;package&gt;</c> exists.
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
        if (package is null)
        {
            return null;
        }

        if (context.GetDirectories($"src/*.{package}").Count == 0)
        {
            throw new CakeException($"Unknown package `{package}`: expected a folder src/*.{package}");
        }

        settings.WithProperty("Package", package);
        return package;
    }
}
