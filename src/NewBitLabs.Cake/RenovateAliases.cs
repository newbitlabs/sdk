using Cake.Common;
using Cake.Common.Diagnostics;
using Cake.Core;
using Cake.Core.Annotations;
using Cake.Core.IO;

namespace NewBitLabs.Cake;

/// <summary>
/// Aliases running Renovate.
/// </summary>
[CakeAliasCategory("Renovate")]
public static class RenovateAliases
{
    /// <summary>
    /// Runs Renovate against <paramref name="repository"/> on <paramref name="platform"/> (github, gitlab, ...) via <c>npx renovate@&lt;version&gt;</c>, a pinned version.
    /// Auth: <c>RENOVATE_TOKEN</c> environment variable (read by Renovate itself).
    /// <paramref name="dryRun"/>: <c>--platform=local</c>, no PRs, no token, works without a Renovate config
    /// (<c>--onboarding=false --require-config=optional</c>, avoids the onboarding flow). Sets <c>LOG_LEVEL=debug</c> unless already set,
    /// since proposed updates are only logged at debug level.
    /// Killed if the Cake process exits (.NET 11 <c>KillOnParentExit</c>).
    /// Throws on non-zero exit code.
    /// </summary>
    [CakeMethodAlias]
    public static void Renovate(this ICakeContext context, string repository, string platform, bool dryRun)
    {
        var args = new ProcessArgumentBuilder().Append("--yes").Append("renovate@45.15.5");
        if (dryRun)
        {
            args.Append("--platform=local").Append("--onboarding=false").Append("--require-config=optional");
        }
        else
        {
            args.Append($"--platform={platform}").Append(repository);
        }

        var npxName = context.Environment.Platform.Family == PlatformFamily.Windows ? "npx.cmd" : "npx";
        var npx = context.Tools.Resolve(npxName) ?? throw new CakeException($"`{npxName}` was not found on PATH");
        context.Information("{0} {1}", npx.GetFilename(), args.RenderSafe());
        var settings = new ProcessSettings { Arguments = args, KillOnParentExit = true };
        if (dryRun && string.IsNullOrEmpty(context.EnvironmentVariable("LOG_LEVEL", string.Empty)))
        {
            settings.EnvironmentVariables = new Dictionary<string, string> { ["LOG_LEVEL"] = "debug" };
        }

        var exitCode = context.StartProcess(npx, settings);
        if (exitCode != 0)
        {
            throw new CakeException($"Renovate failed with exit code {exitCode}");
        }
    }
}
