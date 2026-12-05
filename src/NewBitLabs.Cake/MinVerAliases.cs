using Cake.Common.Tools.DotNet;
using Cake.Core;
using Cake.Core.Annotations;
using Cake.Core.IO;

namespace NewBitLabs.Cake;

/// <summary>Aliases running <c>minver-cli</c>.</summary>
[CakeAliasCategory("MinVer")]
public static class MinVerAliases
{
    /// <summary>
    /// Current version: runs <c>minver-cli</c> via <c>dotnet tool exec</c> (<c>dnx</c>), e.g. <c>1.2.4-dev.3</c>.
    /// <paramref name="autoIncrement"/>: <c>major</c>, <c>minor</c> or <c>patch</c>, applied when HEAD is past the latest tag.
    /// <paramref name="defaultPreReleaseIdentifiers"/>: <c>dev</c>, as NewBitLabs.Sdk builds.
    /// Throws on non-zero exit code or no output.
    /// </summary>
    [CakeMethodAlias]
    public static string MinVer(this ICakeContext context, string tagPrefix = "v", string autoIncrement = "patch", string defaultPreReleaseIdentifiers = "dev")
    {
        var args = new ProcessArgumentBuilder()
            .Append("--tag-prefix").Append(tagPrefix)
            .Append("--auto-increment").Append(autoIncrement)
            .Append("--default-pre-release-identifiers").Append(defaultPreReleaseIdentifiers)
            .Append("--verbosity").Append("error");

        var output = Enumerable.Empty<string>();
        context.DotNetToolExecute("minver-cli@8.0.0", args, new()
        {
            SetupProcessSettings = settings => settings.RedirectStandardOutput = true,
            PostAction = process => output = process.GetStandardOutput().ToList(),
        });

        return output.LastOrDefault()?.Trim()
            ?? throw new CakeException("minver-cli printed no version");
    }
}
