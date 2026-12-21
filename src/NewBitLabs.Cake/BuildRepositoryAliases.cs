using Cake.Common.Build;
using Cake.Common.Build.GitHubActions.Data;
using Cake.Core;
using Cake.Core.Annotations;

namespace NewBitLabs.Cake;

/// <summary>
/// What the build server is building.
/// </summary>
/// <param name="Provider">The build server, <see cref="BuildProvider.Local"/> outside one.</param>
/// <param name="Tag">The tag of a tag build, e.g. <c>sdk-v1.2.3</c>; otherwise <see langword="null"/>.</param>
/// <param name="Branch">The branch of a branch build, or the source branch of a pull request, e.g. <c>main</c>; otherwise <see langword="null"/>.</param>
/// <param name="IsPullRequest"><see langword="true"/> for a pull (merge) request build.</param>
public sealed record BuildRepository(BuildProvider Provider, string? Tag, string? Branch, bool IsPullRequest);

/// <summary>
/// Aliases reading the build server, independent of which one.
/// </summary>
[CakeAliasCategory("Build")]
public static class BuildRepositoryAliases
{
    /// <summary>
    /// The tag or branch the build server is building, from its variables. GitHub Actions, Azure Pipelines and GitLab CI;
    /// any other server, or a local build, has neither tag nor branch.
    /// </summary>
    /// <remarks>Example: <c>var tag = GetBuildRepository().Tag;</c></remarks>
    [CakeMethodAlias]
    public static BuildRepository GetBuildRepository(this ICakeContext context)
    {
        var build = context.BuildSystem();

        if (build.GitHubActions.IsRunningOnGitHubActions)
        {
            var workflow = build.GitHubActions.Environment.Workflow;
            var pullRequest = build.GitHubActions.Environment.PullRequest.IsPullRequest;
            return new(
                BuildProvider.GitHubActions,
                Tag: workflow.RefType == GitHubActionsRefType.Tag ? NullIfEmpty(workflow.RefName) : null,
                Branch: pullRequest ? NullIfEmpty(workflow.HeadRef) : workflow.RefType == GitHubActionsRefType.Branch ? NullIfEmpty(workflow.RefName) : null,
                pullRequest);
        }

        if (build.AzurePipelines.IsRunningOnAzurePipelines)
        {
            var environment = build.AzurePipelines.Environment;
            var pullRequest = environment.PullRequest.IsPullRequest;
            var source = pullRequest ? environment.PullRequest.SourceBranch : environment.Repository.SourceBranch;
            return new(
                BuildProvider.AzurePipelines,
                Tag: pullRequest ? null : WithoutPrefix(source, "refs/tags/"),
                Branch: WithoutPrefix(source, "refs/heads/"),
                pullRequest);
        }

        if (build.GitLabCI.IsRunningOnGitLabCI)
        {
            var environment = build.GitLabCI.Environment;
            var pullRequest = environment.PullRequest.IsPullRequest;
            var tag = NullIfEmpty(environment.Build.Tag);
            return new(
                BuildProvider.GitLabCI,
                tag,
                Branch: pullRequest ? NullIfEmpty(environment.PullRequest.SourceBranch) : tag is null ? NullIfEmpty(environment.Build.RefName) : null,
                pullRequest);
        }

        return new(build.Provider, Tag: null, Branch: null, build.IsPullRequest);
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static string? WithoutPrefix(string? reference, string prefix) =>
        reference is not null && reference.StartsWith(prefix, StringComparison.Ordinal) && reference.Length > prefix.Length
            ? reference[prefix.Length..]
            : null;
}
