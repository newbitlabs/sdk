using Cake.Common;
using Cake.Common.Diagnostics;
using Cake.Common.Tools.DotNet;
using Cake.Common.Tools.DotNet.MSBuild;
using Cake.Core;
using Cake.Core.Annotations;
using Cake.Core.IO;

namespace NewBitLabs.Cake;

/// <summary>
/// Aliases running <c>minver-cli</c>.
/// </summary>
[CakeAliasCategory("MinVer")]
public static class MinVerAliases
{
    /// <summary>
    /// Current version: runs <c>minver-cli</c> via <c>dotnet tool exec</c> (<c>dnx</c>), e.g. <c>1.2.4-dev.3</c>.
    /// <paramref name="autoIncrement"/>: <c>major</c> or <c>break</c>, <c>minor</c> or <c>feat</c>, <c>patch</c> or <c>fix</c>, case ignored; applied when HEAD is past the latest tag.
    /// <paramref name="defaultPreReleaseIdentifiers"/>: <c>dev</c>, as NewBitLabs.Sdk builds.
    /// Throws on non-zero exit code or no output.
    /// </summary>
    [CakeMethodAlias]
    public static string MinVer(this ICakeContext context, string tagPrefix = "v", string autoIncrement = "patch", string defaultPreReleaseIdentifiers = "dev")
    {
        var increment = autoIncrement.ToLowerInvariant() switch
        {
            "break" => "major",
            "feat" => "minor",
            "fix" => "patch",
            _ => autoIncrement,
        };

        var args = new ProcessArgumentBuilder()
            .Append("--tag-prefix")
            .Append(tagPrefix)
            .Append("--auto-increment")
            .Append(increment)
            .Append("--default-pre-release-identifiers")
            .Append(defaultPreReleaseIdentifiers)
            .Append("--verbosity")
            .Append("error");

        var output = Enumerable.Empty<string>();
        context.DotNetToolExecute("minver-cli@8.0.0", args, new()
        {
            SetupProcessSettings = settings => settings.RedirectStandardOutput = true,
            PostAction = process => output = process.GetStandardOutput().ToList(),
        });

        return output.LastOrDefault()?.Trim()
            ?? throw new CakeException("minver-cli printed no version");
    }

    /// <summary>
    /// When <paramref name="target"/> is <c>vnext</c>, case ignored, logs the <see cref="MinVer"/> version with its tag prefix:
    /// <c>{package}/v</c>, <paramref name="package"/> lowercased, or <c>v</c> without one;
    /// e.g. <c>VNext: sdk/v1.2.4-dev.3</c> for <paramref name="package"/> <c>Sdk</c>,
    /// and returns <see langword="true"/>; otherwise returns <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// Example: the script ends before <c>RunTarget</c>, so the line is all it prints:
    /// <code>
    /// if (VNext(target, package, Argument("increment", "patch")))
    /// {
    ///     return;
    /// }
    /// </code>
    /// </remarks>
    [CakeMethodAlias]
    public static bool VNext(this ICakeContext context, string target, string? package = null, string autoIncrement = "patch")
    {
        if (!string.Equals(target, "vnext", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var tagPrefix = package is null ? "v" : $"{package.ToLowerInvariant()}/v";
        context.Information("VNext: {0}{1}", tagPrefix, context.MinVer(tagPrefix, autoIncrement));
        return true;
    }

    /// <summary>
    /// Pre-release identifiers from <c>--prerelease</c>, else the environment variable <c>PRERELEASE</c>, else the environment variable
    /// <c>MinVerDefaultPreReleaseIdentifiers</c> (the same setting, as MSBuild reads it); lowercased; <see langword="null"/> when none is given.
    /// Environment variable names match ignoring case on every OS, as MSBuild property names do.
    /// Throws unless the value is SemVer 2.0 pre-release identifiers (e.g. <c>preview</c>, <c>rc.1</c>),
    /// when <c>MinVerDefaultPreReleaseIdentifiers</c> differs from the value given,
    /// or when variables whose names differ only in case have different values.
    /// When given, sets it as the MSBuild property <c>MinVerDefaultPreReleaseIdentifiers</c> on <paramref name="settings"/>;
    /// MinVer appends the commit height, e.g. <c>1.2.4-preview.5</c>.
    /// </summary>
    /// <remarks>
    /// Example: a publish workflow passes <c>PRERELEASE=preview.17</c> (17: the run number) for <c>1.2.4-preview.17.5</c>:
    /// <code>
    /// var settings = new DotNetMSBuildSettings();
    /// var preRelease = ApplyPreReleaseArgument(settings);
    /// </code>
    /// </remarks>
    [CakeMethodAlias]
    public static string? ApplyPreReleaseArgument(this ICakeContext context, DotNetMSBuildSettings settings)
    {
        var (value, source) = context.Argument<string?>("prerelease", null) is { Length: > 0 } argument
            ? (argument, "--prerelease")
            : (Variable("PRERELEASE"), "PRERELEASE");
        var preRelease = Normalize(value, source);
        var minVer = Normalize(Variable("MinVerDefaultPreReleaseIdentifiers"), "MinVerDefaultPreReleaseIdentifiers");

        if (preRelease is not null && minVer is not null && preRelease != minVer)
        {
            throw new CakeException($"Pre-release `{preRelease}` from {source} differs from `{minVer}` in MinVerDefaultPreReleaseIdentifiers");
        }

        preRelease ??= minVer;
        if (preRelease is not null)
        {
            settings.WithProperty("MinVerDefaultPreReleaseIdentifiers", preRelease);
        }

        return preRelease;

        string? Variable(string name) =>
            context.EnvironmentVariables()
                .Where(variable => string.Equals(variable.Key, name, StringComparison.OrdinalIgnoreCase))
                .Select(variable => variable.Value)
                .Distinct()
                .ToList() switch
            {
                [] => null,
                [var single] => single,
                var values => throw new CakeException($"Environment variables named {name} ignoring case have different values: {string.Join(", ", values)}"),
            };

        static string? Normalize(string? value, string source) =>
            string.IsNullOrEmpty(value)
                ? null
                : PreRelease.Normalize(value)
                    ?? throw new CakeException($"Invalid pre-release `{value}` from {source}: expected SemVer pre-release identifiers, e.g. preview or rc.1");
    }
}
