using System.Text;
using System.Text.Json;
using Cake.Common.Build.GitHubActions.Data;

public static partial class Program
{
    /// <summary>
    /// Registers a task pushing each file matching <paramref name="packages"/> with <c>dotnet nuget push</c>.
    /// Source: <c>--nuget-source</c> argument, else <c>NUGET_SOURCE</c> environment variable.
    /// API key: <c>NUGET_API_KEY</c> environment variable only (never an argument, would leak into logs and shell history).
    /// Skipped if source or key is missing, or <paramref name="packages"/> matches no files.
    /// Dependencies (build, test, pack) are added by the caller via <c>IsDependentOn</c>.
    /// On GitHub Actions, adds a step summary: each package with its version, linked to its page when the source's service index
    /// has a <c>PackageDetailsUriTemplate</c> (nuget.org does), and the ref and commit.
    /// </summary>
    /// <remarks>Example, with <c>NUGET_API_KEY</c> set in the environment: <c>dotnet cake.cs --target=nuget-push --nuget-source=https://api.nuget.org/v3/index.json</c></remarks>
    public static CakeTaskBuilder AddNugetPushTask(string name = "Nuget-Push", string packages = "packages/*.nupkg")
    {
        var source = Argument<string>("nuget-source", EnvironmentVariable("NUGET_SOURCE", string.Empty));
        var apiKey = EnvironmentVariable("NUGET_API_KEY", string.Empty);

        return Task(name)
            .WithCriteria(() => !string.IsNullOrEmpty(source), "Argument `--nuget-source` or environment variable `NUGET_SOURCE` was not provided")
            .WithCriteria(() => !string.IsNullOrEmpty(apiKey), "Environment variable `NUGET_API_KEY` was not provided")
            .WithCriteria(() => GetFiles(packages).Count != 0, "No packages were produced")
            .Does(async () =>
            {
                var files = GetFiles(packages);
                foreach (var file in files)
                {
                    DotNetNuGetPush(file, new() { Source = source, ApiKey = apiKey });
                }

                if (!GitHubActions.IsRunningOnGitHubActions)
                {
                    return;
                }

                var details = await PackageDetailsUriTemplate(source);
                var summary = NugetPushSummary([.. files.Select(ReadNuspec)], source, details, GitHubActions.Environment.Workflow);
                GitHubActions.Commands.SetStepSummary(summary);
            });

        static async Task<string?> PackageDetailsUriTemplate(string source)
        {
            if (!Uri.TryCreate(source, UriKind.Absolute, out var index) || index.Scheme is not ("http" or "https"))
            {
                return null;
            }

            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
                using var json = JsonDocument.Parse(await http.GetStringAsync(index));
                return json.RootElement.GetProperty("resources").EnumerateArray()
                    .Where(resource => resource.GetProperty("@type").GetString() == "PackageDetailsUriTemplate/5.1.0")
                    .Select(resource => resource.GetProperty("@id").GetString())
                    .FirstOrDefault();
            }
            catch (Exception exception)
            {
                Warning("No package links: {0}", exception.Message);
                return null;
            }
        }

        static string NugetPushSummary(ReadOnlySpan<(string Id, string Version)> pushed, string source, string? details, GitHubActionsWorkflowInfo workflow)
        {
            var feed = Uri.TryCreate(source, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" ? uri.Host : source;
            var summary = new StringBuilder($"""
                ### 📦 NuGet packages: {pushed.Length} pushed

                | Package | Version | Feed |
                |---|---|---|

                """
            );

            foreach (var (id, version) in pushed)
            {
                var package = details is null ? id : $"[{id}]({details.Replace("{id}", id).Replace("{version}", version)})";
                summary.AppendLine($"| {package} | `{version}` | `{feed}` |");
            }

            var repository = $"{workflow.ServerUrl}/{workflow.Repository}";
            var reference = workflow.RefType == GitHubActionsRefType.Tag ? "Tag" : "Branch";
            return summary
                .AppendLine()
                .Append($"{reference} [{workflow.RefName}]({repository}/tree/{workflow.RefName}) · commit [{workflow.Sha[..7]}]({repository}/commit/{workflow.Sha})")
                .ToString();
        }
    }
}
