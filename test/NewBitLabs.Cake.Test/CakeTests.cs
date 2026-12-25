using System.IO.Compression;
using System.Text.RegularExpressions;

namespace NewBitLabs.Cake.Test;

public sealed partial class CakeTests
{
    /// <summary>
    /// Compiled aliases in <c>lib/</c>, task helper sources in <c>build/</c> with the targets that compile them under Cake.Sdk, no Cake dependencies.
    /// </summary>
    [Test]
    public async Task Package() => await Verify(Fixture.FeedPackage("NewBitLabs.Cake"));

    /// <summary>
    /// The <c>MinVer</c> task from the source helpers, on a tagged HEAD and one commit past it, per increment.
    /// </summary>
    [Test]
    public async Task MinVerTask()
    {
        using var repo = Fixture.Create("Repo");
        repo.Git("tag", "v1.2.3");
        var onTag = Cake(repo, "--target=minver", "--increment=major");

        repo.Git("commit", "-q", "--allow-empty", "-m", "next");
        var patch = Cake(repo, "--target=minver");
        var minor = Cake(repo, "--target=minver", "--increment=minor");
        var major = Cake(repo, "--target=minver", "--increment=major");
        var fix = Cake(repo, "--target=minver", "--increment=fix");
        var feat = Cake(repo, "--target=minver", "--increment=Feat");
        var breaking = Cake(repo, "--target=minver", "--increment=BREAK");

        await Assert.That(onTag).Contains("Version: 1.2.3");
        await Assert.That(patch).Contains("Version: 1.2.4-dev.1");
        await Assert.That(minor).Contains("Version: 1.3.0-dev.1");
        await Assert.That(major).Contains("Version: 2.0.0-dev.1");
        await Assert.That(fix).Contains("Version: 1.2.4-dev.1");
        await Assert.That(feat).Contains("Version: 1.3.0-dev.1");
        await Assert.That(breaking).Contains("Version: 2.0.0-dev.1");
    }

    /// <summary>
    /// <c>VNext</c> on the <c>vnext</c> target, case ignored: the MinVer version with the default tag prefix, or a package's in lowercase with its increment.
    /// </summary>
    [Test]
    public async Task VNext()
    {
        using var repo = Fixture.Create("Repo");
        repo.Git("tag", "v1.2.3");
        repo.Git("tag", "sdk/v2.0.0");
        repo.Git("commit", "-q", "--allow-empty", "-m", "next");

        var plain = Cake(repo, "--target=vnext");
        var sdk = Cake(repo, "--target=VNext", "--package=Sdk", "--increment=minor");

        await Assert.That(plain).Contains("VNext: v1.2.4-dev.1");
        await Assert.That(sdk).Contains("VNext: sdk/v2.1.0-dev.1");
    }

    /// <summary>
    /// <c>Check-Version</c> with default tag prefix <c>v</c>, on GitHub Actions and Azure Pipelines tag runs and other runs.
    /// </summary>
    [Test]
    public async Task CheckVersionTask()
    {
        using var repo = Fixture.Create("Repo");

        await Assert.That(CheckVersion(repo, "1.2.3", "v1.2.3")).Contains("Versions: Lib 1.2.3");
        await Assert.That(CheckVersion(repo, "0.0.0-dev.1", "v1.2.3")).Contains("Tag v1.2.3 expects version 1.2.3, packed: Lib 0.0.0-dev.1");
        await Assert.That(CheckVersion(repo, "1.2.3", "sdk/v1.2.3")).Contains("Tag sdk/v1.2.3 does not start with v");
        await Assert.That(CheckVersion(repo, "1.2.4-dev.1", null)).Contains("Versions: Lib 1.2.4-dev.1");
        await Assert.That(CheckVersion(repo, "1.2.3", null, new() { ["TF_BUILD"] = "True", ["BUILD_SOURCEBRANCH"] = "refs/tags/v1.2.3" })).Contains("Versions: Lib 1.2.3");
        await Assert.That(CheckVersion(repo, "1.2.3", null)).Contains("Only pre-releases are published outside a tag run, packed release versions: Lib 1.2.3. MinVer packs X.Y.Z on a commit with the package's X.Y.Z tag");
    }

    /// <summary>
    /// A project without Cake.Sdk (e.g. Cake Frosting) builds with the aliases only: the task helper sources are not compiled.
    /// </summary>
    [Test]
    public async Task WithoutCakeSdk()
    {
        using var repo = Fixture.Create("Plain");
        var output = repo.Dotnet("run", "--project", "Plain.csproj");
        await Assert.That(output).Contains("Alias: NewBitLabs.Cake.MinVerAliases");
    }

    /// <summary>
    /// The compiled aliases, called through the proxies Cake.Sdk generates, with their defaults.
    /// </summary>
    [Test]
    public async Task Alias()
    {
        using var repo = Fixture.Create("Repo");
        repo.Git("tag", "v1.2.3");
        repo.Git("commit", "-q", "--allow-empty", "-m", "next");

        var output = Cake(repo, "--target=alias");

        await Assert.That(output).Contains("MinVer: 1.2.4-dev.1");
        await Assert.That(output).Contains("InformationalVersion: 1.0.0+");
    }

    /// <summary>
    /// <c>GetBuildRepository</c>: tag, branch and pull request builds of each supported build server, from its variables; a local build.
    /// </summary>
    [Test]
    public async Task GetBuildRepository()
    {
        using var repo = Fixture.Create("Repo");
        Dictionary<string, string> gitHub = new() { ["GITHUB_ACTIONS"] = "true" };
        Dictionary<string, string> azure = new() { ["TF_BUILD"] = "True" };
        Dictionary<string, string> gitLab = new() { ["CI_SERVER"] = "yes", ["CI_SERVER_NAME"] = "GitLab", ["CI_SERVER_VERSION"] = "17.0.0" };

        (Dictionary<string, string> Environment, string Expected)[] cases =
        [
            ([], "Provider = Local, Tag = , Branch = , IsPullRequest = False"),
            (new(gitHub) { ["GITHUB_REF_TYPE"] = "tag", ["GITHUB_REF_NAME"] = "sdk/v1.2.3" }, "Provider = GitHubActions, Tag = sdk/v1.2.3, Branch = , IsPullRequest = False"),
            (new(gitHub) { ["GITHUB_REF_TYPE"] = "branch", ["GITHUB_REF_NAME"] = "main" }, "Provider = GitHubActions, Tag = , Branch = main, IsPullRequest = False"),
            (new(gitHub) { ["GITHUB_REF_TYPE"] = "branch", ["GITHUB_REF_NAME"] = "12/merge", ["GITHUB_HEAD_REF"] = "feature", ["GITHUB_EVENT_NAME"] = "pull_request" },
                "Provider = GitHubActions, Tag = , Branch = feature, IsPullRequest = True"),
            (new(azure) { ["BUILD_SOURCEBRANCH"] = "refs/tags/sdk/v1.2.3" }, "Provider = AzurePipelines, Tag = sdk/v1.2.3, Branch = , IsPullRequest = False"),
            (new(azure) { ["BUILD_SOURCEBRANCH"] = "refs/heads/main" }, "Provider = AzurePipelines, Tag = , Branch = main, IsPullRequest = False"),
            (new(azure) { ["BUILD_SOURCEBRANCH"] = "refs/pull/12/merge", ["SYSTEM_PULLREQUEST_PULLREQUESTID"] = "12", ["SYSTEM_PULLREQUEST_SOURCEBRANCH"] = "refs/heads/feature" },
                "Provider = AzurePipelines, Tag = , Branch = feature, IsPullRequest = True"),
            (new(gitLab) { ["CI_COMMIT_TAG"] = "sdk/v1.2.3", ["CI_COMMIT_REF_NAME"] = "sdk/v1.2.3" }, "Provider = GitLabCI, Tag = sdk/v1.2.3, Branch = , IsPullRequest = False"),
            (new(gitLab) { ["CI_COMMIT_REF_NAME"] = "main" }, "Provider = GitLabCI, Tag = , Branch = main, IsPullRequest = False"),
            (new(gitLab) { ["CI_COMMIT_REF_NAME"] = "feature", ["CI_MERGE_REQUEST_ID"] = "5", ["CI_MERGE_REQUEST_SOURCE_BRANCH_NAME"] = "feature" },
                "Provider = GitLabCI, Tag = , Branch = feature, IsPullRequest = True"),
        ];

        foreach (var (environment, expected) in cases)
        {
            await Assert.That(Cake(repo, environment, "--target=repository")).Contains($"Repository: BuildRepository {{ {expected} }}");
        }
    }

    /// <summary>
    /// <c>SetStepSummary</c>: on GitHub Actions the interpolated string, with format and alignment, in the summary file, an empty one adds nothing; elsewhere nothing, its expressions not evaluated.
    /// </summary>
    [Test]
    public async Task SetStepSummary()
    {
        using var repo = Fixture.Create("Repo");
        var summary = repo.Resolve("summary.md");

        var local = Cake(repo, new Dictionary<string, string> { ["GITHUB_STEP_SUMMARY"] = summary }, "--target=summary");
        await Assert.That(local).DoesNotContain("Evaluated");
        await Assert.That(File.Exists(summary)).IsFalse();

        var gitHub = Cake(repo, new Dictionary<string, string> { ["GITHUB_ACTIONS"] = "true", ["GITHUB_STEP_SUMMARY"] = summary }, "--target=summary");
        await Assert.That(gitHub).Contains("Evaluated");
        await Assert.That(File.ReadAllText(summary).TrimEnd()).IsEqualTo("### Lib `007` `  7`");
    }

    /// <summary>
    /// <c>RequireEnvironmentVariable</c>: the value; fails when not set or empty, with the hint when given.
    /// </summary>
    [Test]
    public async Task RequireEnvironmentVariable()
    {
        using var repo = Fixture.Create("Repo");
        var none = new Dictionary<string, string>();
        var empty = new Dictionary<string, string> { ["LIB_KEY"] = "" };
        var set = new Dictionary<string, string> { ["LIB_KEY"] = "key" };

        await Assert.That(Cake(repo, set, "--target=requirevariable")).Contains("Variable: key");
        await Assert.That(CakeOrFailure(repo, none, "--target=requirevariable")).Contains("Environment variable `LIB_KEY` was not provided");
        await Assert.That(CakeOrFailure(repo, empty, "--target=requirevariable")).Contains("Environment variable `LIB_KEY` was not provided");
        await Assert.That(CakeOrFailure(repo, none, "--target=requirevariablehint")).Contains("Environment variable `LIB_KEY` was not provided; `--debug` needs none");
    }

    /// <summary>
    /// <c>ApplyPackageArgument</c> and the <c>Package</c> property it sets: none, a package with a <c>src/*.&lt;package&gt;</c> folder, an unknown package.
    /// </summary>
    [Test]
    public async Task ApplyPackageArgument()
    {
        using var repo = Fixture.Create("Repo");
        Directory.CreateDirectory(repo.Resolve("src/Repo.Sdk"));
        var none = new Dictionary<string, string>();

        var all = Cake(repo, "--target=package");
        var sdk = Cake(repo, "--target=package", "--package=Sdk");
        var lowercase = Cake(repo, "--target=package", "--package=sdk");

        await Assert.That(all).Contains("Package: all");
        await Assert.That(all).Contains("Property: none");
        await Assert.That(sdk).Contains("Package: Sdk");
        await Assert.That(sdk).Contains("Property: Sdk");
        await Assert.That(lowercase).Contains("Package: Sdk");
        await Assert.That(lowercase).Contains("Property: Sdk");
        await Assert.That(CakeOrFailure(repo, none, "--target=package", "--package=Cake"))
            .Contains("Unknown package `Cake`: expected a folder src/*.Cake");
    }

    /// <summary>
    /// <c>RequirePackageArgument</c>: the package and its <c>Package</c> property as <c>ApplyPackageArgument</c> sets them; fails without <c>--package</c>.
    /// </summary>
    [Test]
    public async Task RequirePackageArgument()
    {
        using var repo = Fixture.Create("Repo");
        Directory.CreateDirectory(repo.Resolve("src/Repo.Sdk"));
        var none = new Dictionary<string, string>();

        var sdk = Cake(repo, "--target=requirepackage", "--package=sdk");

        await Assert.That(sdk).Contains("Package: Sdk");
        await Assert.That(sdk).Contains("Property: Sdk");
        await Assert.That(CakeOrFailure(repo, none, "--target=requirepackage")).Contains("Argument 'package' was not set");
    }

    /// <summary>
    /// <c>ApplyPreReleaseArgument</c> and the <c>MinVerDefaultPreReleaseIdentifiers</c> property it sets: none, the argument,
    /// <c>PRERELEASE</c>, <c>MinVerDefaultPreReleaseIdentifiers</c> alone, both agreeing or not, an invalid value.
    /// Environment variable names in other casings: they match ignoring case on every OS, as MSBuild property names do.
    /// </summary>
    [Test]
    public async Task ApplyPreReleaseArgument()
    {
        using var repo = Fixture.Create("Repo");
        var none = new Dictionary<string, string>();
        var environment = new Dictionary<string, string> { ["PreRelease"] = "rc.1" };
        var minVer = new Dictionary<string, string> { ["minverdefaultprereleaseidentifiers"] = "Dev.17" };

        var unset = Cake(repo, "--target=prerelease");
        var argument = Cake(repo, "--target=prerelease", "--prerelease=Preview.1");
        var fromEnvironment = Cake(repo, environment, "--target=prerelease");
        var fromMinVer = Cake(repo, minVer, "--target=prerelease");
        var agreeing = Cake(repo, minVer, "--target=prerelease", "--prerelease=dev.17");

        await Assert.That(unset).Contains("PreRelease: none");
        await Assert.That(unset).Contains("Property: none");
        await Assert.That(argument).Contains("PreRelease: preview.1");
        await Assert.That(argument).Contains("Property: preview.1");
        await Assert.That(fromEnvironment).Contains("Property: rc.1");
        await Assert.That(fromMinVer).Contains("Property: dev.17");
        await Assert.That(agreeing).Contains("Property: dev.17");
        await Assert.That(CakeOrFailure(repo, minVer, "--target=prerelease", "--prerelease=preview.17"))
            .Contains("Pre-release `preview.17` from --prerelease differs from `dev.17` in MinVerDefaultPreReleaseIdentifiers");
        await Assert.That(CakeOrFailure(repo, none, "--target=prerelease", "--prerelease=dev_1"))
            .Contains("Invalid pre-release `dev_1` from --prerelease: expected SemVer pre-release identifiers");
    }

    /// <summary>
    /// <c>Nuget-Push</c> skips, failing the run, without source, API key or packages.
    /// </summary>
    [Test]
    public async Task NugetPushTaskSkips()
    {
        using var repo = Fixture.Create("Repo");
        var none = new Dictionary<string, string>();
        var source = new Dictionary<string, string> { ["NUGET_SOURCE"] = repo.Resolve("feed") };
        var sourceAndKey = new Dictionary<string, string>(source) { ["NUGET_API_KEY"] = "key" };

        await Assert.That(CakeOrFailure(repo, none, "--target=nuget-push"))
            .Contains("skipped due to a criteria: Argument `--nuget-source` or environment variable `NUGET_SOURCE` was not provided");
        await Assert.That(CakeOrFailure(repo, none, "--target=nuget-push", $"--nuget-source={repo.Resolve("feed")}"))
            .Contains("skipped due to a criteria: Environment variable `NUGET_API_KEY` was not provided");
        await Assert.That(CakeOrFailure(repo, source, "--target=nuget-push"))
            .Contains("skipped due to a criteria: Environment variable `NUGET_API_KEY` was not provided");
        await Assert.That(CakeOrFailure(repo, sourceAndKey, "--target=nuget-push"))
            .Contains("skipped due to a criteria: No packages were produced");
    }

    /// <summary>
    /// <c>Nuget-Push</c> to a folder feed on a GitHub Actions tag run: the package pushed and a step summary with its version, the tag and the commit.
    /// </summary>
    [Test]
    public async Task NugetPushTaskSummary()
    {
        using var repo = Fixture.Create("Repo");
        Directory.CreateDirectory(repo.Resolve("packages"));
        using (var archive = ZipFile.Open(repo.Resolve("packages/Lib.1.2.3.nupkg"), ZipArchiveMode.Create))
        using (var nuspec = new StreamWriter(archive.CreateEntry("Lib.nuspec").Open()))
        {
            nuspec.Write("""<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata><id>Lib</id><version>1.2.3</version><authors>New Bit Labs</authors><description>Lib</description></metadata></package>""");
        }

        var feed = Directory.CreateDirectory(repo.Resolve("feed")).FullName;
        var summary = repo.Resolve("summary.md");
        var sha = new string('a', 40);
        var gitHub = new Dictionary<string, string>
        {
            ["GITHUB_ACTIONS"] = "true",
            ["GITHUB_STEP_SUMMARY"] = summary,
            ["GITHUB_SERVER_URL"] = "https://github.com",
            ["GITHUB_REPOSITORY"] = "newbitlabs/lib",
            ["GITHUB_REF_TYPE"] = "tag",
            ["GITHUB_REF_NAME"] = "v1.2.3",
            ["GITHUB_SHA"] = sha,
            ["NUGET_SOURCE"] = feed,
            ["NUGET_API_KEY"] = "key",
        };

        Cake(repo, gitHub, "--target=nuget-push");

        await Assert.That(Directory.EnumerateFiles(feed, "*.nupkg", SearchOption.AllDirectories)).IsNotEmpty();
        await Assert.That(File.ReadAllText(summary).ReplaceLineEndings("\n")).IsEqualTo($"""
            ### 📦 NuGet packages: 1 pushed

            | Package | Version | Feed |
            |---|---|---|
            | Lib | `1.2.3` | `{feed}` |

            Tag [v1.2.3](https://github.com/newbitlabs/lib/tree/v1.2.3) · commit [aaaaaaa](https://github.com/newbitlabs/lib/commit/{sha})

            """.ReplaceLineEndings("\n"));
    }

    /// <summary>
    /// Runs the fixture's <c>cake.cs</c>; output without ANSI colors.
    /// </summary>
    static string Cake(Fixture repo, params string[] arguments) => Cake(repo, new Dictionary<string, string>(), arguments);

    static string Cake(Fixture repo, IReadOnlyDictionary<string, string> environment, params string[] arguments) =>
        AnsiRegex().Replace(repo.Dotnet(environment, ["run", "cake.cs", "--", .. arguments]), "");

    /// <summary>
    /// Output, or the failure of a non-zero exit code; without ANSI colors and line breaks.
    /// </summary>
    static string CakeOrFailure(Fixture repo, IReadOnlyDictionary<string, string> environment, params string[] arguments)
    {
        string output;
        try
        {
            output = Cake(repo, environment, arguments);
        }
        catch (InvalidOperationException exception)
        {
            output = AnsiRegex().Replace(exception.Message, "");
        }

        return output.ReplaceLineEndings("");
    }

    /// <summary>
    /// Runs <c>Check-Version</c> with only <c>packages/Lib.&lt;version&gt;.nupkg</c>, as a GitHub Actions tag run of <paramref name="tag"/>,
    /// a run without tag, or a run in <paramref name="environment"/>.
    /// </summary>
    static string CheckVersion(Fixture repo, string version, string? tag, Dictionary<string, string>? environment = null)
    {
        var packages = repo.Resolve("packages");
        if (Directory.Exists(packages))
        {
            Directory.Delete(packages, recursive: true);
        }

        Directory.CreateDirectory(packages);
        using (var archive = ZipFile.Open(Path.Combine(packages, $"Lib.{version}.nupkg"), ZipArchiveMode.Create))
        using (var writer = new StreamWriter(archive.CreateEntry("Lib.nuspec").Open()))
        {
            writer.Write($"""<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata><id>Lib</id><version>{version}</version></metadata></package>""");
        }

        environment ??= tag is null ? [] : new() { ["GITHUB_ACTIONS"] = "true", ["GITHUB_REF_TYPE"] = "tag", ["GITHUB_REF_NAME"] = tag };
        return CakeOrFailure(repo, environment, "--target=check-version");
    }

    [GeneratedRegex(@"\e\[[0-9;]*m")]
    private static partial Regex AnsiRegex();
}
