using NewBitLabs.Cake;

public static partial class Program
{
    /// <summary>
    /// Registers a task running <see cref="RenovateAliases.Renovate"/>.
    /// Arguments: <c>--repository=owner/repo</c>, <c>--platform=github|gitlab|...</c> (else <c>RENOVATE_PLATFORM</c>), <c>--dry-run</c> (flag).
    /// Platform, repository and <c>RENOVATE_TOKEN</c> are required unless <c>--dry-run</c>.
    /// </summary>
    /// <remarks>Example: <c>dotnet cake.cs --target=renovate --platform=github --repository=owner/repo --dry-run</c></remarks>
    public static CakeTaskBuilder AddRenovateTask(string name = "Renovate")
    {
        var repository = Argument<string>("repository", string.Empty);
        var platform = Argument<string>("platform", EnvironmentVariable("RENOVATE_PLATFORM", string.Empty));
        var dryRun = HasArgument("dry-run");
        var token = EnvironmentVariable("RENOVATE_TOKEN", string.Empty);

        return Task(name)
            .WithCriteria(() => dryRun || !string.IsNullOrEmpty(platform), "Argument `--platform` or environment variable `RENOVATE_PLATFORM` was not provided")
            .WithCriteria(() => dryRun || !string.IsNullOrEmpty(token), "Environment variable `RENOVATE_TOKEN` was not provided")
            .WithCriteria(() => dryRun || !string.IsNullOrEmpty(repository), "Argument `--repository` was not provided")
            .Does(context => context.Renovate(repository, platform, dryRun));
    }
}
