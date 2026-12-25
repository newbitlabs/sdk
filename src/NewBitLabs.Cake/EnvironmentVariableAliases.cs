using Cake.Common;
using Cake.Core;
using Cake.Core.Annotations;

namespace NewBitLabs.Cake;

/// <summary>
/// Aliases reading environment variables.
/// </summary>
[CakeAliasCategory("Environment")]
public static class EnvironmentVariableAliases
{
    /// <summary>
    /// The value of the environment variable <paramref name="variable"/>; throws when it is not set or empty.
    /// </summary>
    /// <param name="context">The Cake context.</param>
    /// <param name="variable">The environment variable.</param>
    /// <param name="hint">Appended to the error message, e.g. an alternative to setting the variable.</param>
    /// <remarks>Example: <c>var keystore = RequireEnvironmentVariable("ANDROID_KEYSTORE", "`--debug` signs with the debug key");</c></remarks>
    [CakeMethodAlias]
    public static string RequireEnvironmentVariable(this ICakeContext context, string variable, string? hint = null) =>
        context.EnvironmentVariable(variable) is { Length: > 0 } value
            ? value
            : throw new CakeException($"Environment variable `{variable}` was not provided{(hint is null ? "" : $"; {hint}")}");
}
