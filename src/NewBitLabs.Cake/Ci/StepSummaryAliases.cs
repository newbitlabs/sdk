using System.Runtime.CompilerServices;
using System.Text;
using Cake.Common.Build;
using Cake.Core;
using Cake.Core.Annotations;

namespace NewBitLabs.Cake;

/// <summary>
/// Aliases writing the build server's step summary.
/// </summary>
[CakeAliasCategory("Ci")]
public static class StepSummaryAliases
{
    /// <summary>
    /// Adds <paramref name="summary"/>, an interpolated Markdown string, to the step summary on GitHub Actions; an empty one adds nothing.
    /// Anywhere else does nothing: the string is not built and its interpolated expressions are not evaluated.
    /// </summary>
    /// <remarks>Example: <c>SetStepSummary($"### Published `{version}`");</c></remarks>
    [CakeMethodAlias]
    public static void SetStepSummary(this ICakeContext context, StepSummaryInterpolatedStringHandler summary)
    {
        if (summary.Text is { Length: > 0 } text)
        {
            context.GitHubActions().Commands.SetStepSummary(text);
        }
    }
}

/// <summary>
/// Builds the interpolated string of <see cref="StepSummaryAliases.SetStepSummary"/> only on a build server with step summaries.
/// </summary>
[InterpolatedStringHandler]
public struct StepSummaryInterpolatedStringHandler
{
    private readonly StringBuilder? builder;
    private StringBuilder.AppendInterpolatedStringHandler handler;

    /// <summary>
    /// Called by the compiler; <paramref name="shouldAppend"/> is <see langword="true"/> on GitHub Actions.
    /// </summary>
    public StepSummaryInterpolatedStringHandler(int literalLength, int formattedCount, out bool shouldAppend)
    {
        // Cake.Sdk's proxies drop InterpolatedStringHandlerArgument, so the Cake context can't be passed here
        shouldAppend = string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase);
        if (shouldAppend)
        {
            builder = new();
            handler = new(literalLength, formattedCount, builder);
        }
    }

    internal readonly string? Text => builder?.ToString();

    /// <summary>
    /// Called by the compiler for each literal part.
    /// </summary>
    public void AppendLiteral(string value) => handler.AppendLiteral(value);

    /// <summary>
    /// Called by the compiler for each interpolated expression.
    /// </summary>
    public void AppendFormatted<T>(T value, int alignment = 0, string? format = null) => handler.AppendFormatted(value, alignment, format);
}
