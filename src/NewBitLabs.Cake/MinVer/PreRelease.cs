using System.Text.RegularExpressions;

namespace NewBitLabs.Cake;

/// <summary>
/// SemVer 2.0 pre-release identifiers, such as MinVer's default pre-release identifiers. No Cake dependency: unit tested on its own.
/// </summary>
static partial class PreRelease
{
    /// <summary>
    /// <paramref name="value"/> lowercased when it is SemVer 2.0 pre-release identifiers: dot-separated, non-empty,
    /// ASCII letters, digits and <c>-</c>, numeric ones without leading zeros (e.g. <c>preview</c>, <c>rc.1</c>);
    /// otherwise <see langword="null"/>.
    /// Lowercase: NuGet compares versions ignoring case, SemVer orders them by ASCII.
    /// </summary>
    public static string? Normalize(string value) =>
        IdentifiersRegex().IsMatch(value) ? value.ToLowerInvariant() : null;

    // The pre-release part of the SemVer 2.0.0 regex (https://semver.org/#is-there-a-suggested-regular-expression-regex-to-check-a-semver-string),
    // .NET changes: [0-9] instead of \d (matches non-ASCII digits, e.g. 1٣), \A...\z instead of ^...$ ($ also matches before a trailing newline)
    [GeneratedRegex(@"\A(?:0|[1-9][0-9]*|[0-9]*[a-zA-Z-][0-9a-zA-Z-]*)(?:\.(?:0|[1-9][0-9]*|[0-9]*[a-zA-Z-][0-9a-zA-Z-]*))*\z")]
    private static partial Regex IdentifiersRegex();
}
