namespace NewBitLabs.Sdk.Test;

public sealed class SdkTests
{
    static readonly Dictionary<string, string> NoCi = [];

    /// <summary>
    /// The SDK package: <c>Sdk/Sdk.props</c>, <c>Sdk/Sdk.targets</c>, <c>Sdk/NewBitLabs.Sdk.Before.targets</c>, <c>Sdk/NewBitLabs.Sdk.Aot.globalconfig</c>, <c>Sdk/NewBitLabs.Sdk.globalconfig</c>, <c>Sdk/NewBitLabs.Sdk.Traversal.props</c> and <c>Sdk/NewBitLabs.Sdk.targets</c>, its README, no assembly, no dependencies.
    /// </summary>
    [Test]
    public async Task Package() => await Verify(Fixture.FeedPackage("NewBitLabs.Sdk"));

    /// <summary>
    /// Build then pack <c>src/dirs.proj</c>: packable projects produce a <c>.nupkg</c> with the XML documentation and a <c>.snupkg</c> with the <c>.pdb</c> (NU5017 regression),
    /// <c>IsPackable=false</c> builds without a package, readme and icon follow <c>PackageReadmeFile</c> / <c>PackageIcon</c>,
    /// and the consumer's <c>PackageVersion</c> applies next to the SDK's <c>GlobalPackageReference</c>.
    /// A <c>TargetFrameworks</c> project gets the same package values from its outer build.
    /// </summary>
    [Test]
    public async Task Pack()
    {
        using var repo = Fixture.Create("Repo");
        repo.Dotnet("build", "src/dirs.proj", "-c", "Release");
        repo.Dotnet("pack", "src/dirs.proj", "-c", "Release", "--no-build");

        await Verify(new
        {
            Packages = repo.Files("packages"),
            Bin = repo.Files("artifacts").Where(file => file.Contains("/bin/")),
            Lib = repo.Package("Lib"),
            Own = repo.Package("Own"),
            Manual = repo.Package("Manual"),
            Docs = repo.Package("Docs"),
            Multi = repo.Package("Multi"),
        });
    }

    /// <summary>
    /// Defaults from <c>Sdk.props</c> and values from <c>NewBitLabs.Sdk.Before.targets</c> and <c>NewBitLabs.Sdk.targets</c>, for a packable, a non-packable and a deployable project.
    /// </summary>
    [Test]
    [Arguments("Lib")]
    [Arguments("Internal")]
    [Arguments("App")]
    public async Task Properties(string project)
    {
        using var repo = Fixture.Create("Repo");
        await Verify(repo.Properties($"src/{project}", NoCi,
            "LangVersion", "Nullable", "ImplicitUsings", "IsPackable", "IsDeployable", "Description", "ManagePackageVersionsCentrally",
            "UseArtifactsOutput", "ArtifactsPath", "PackageOutputPath", "NblRepositoryRoot",
            "MinVerTagPrefix", "MinVerDefaultPreReleaseIdentifiers",
            "DebugType", "IncludeSymbols", "SymbolPackageFormat", "EmbedUntrackedSources", "PublishRepositoryUrl", "GenerateDocumentationFile",
            "Authors", "RepositoryType", "RepositoryUrl", "PackageProjectUrl", "Copyright", "PackageLicenseExpression",
            "PackageDescription", "PackageTags", "PackageReleaseNotes", "PackageReadmeFile", "PackageIcon"));
    }

    /// <summary>
    /// The <c>Directory.Build.props</c> forms give the same values: <c>&lt;Project Sdk="NewBitLabs.Sdk"&gt;</c> (the fixture),
    /// an <c>&lt;Sdk Name="NewBitLabs.Sdk" /&gt;</c> element, and an <c>Sdk.props</c> import after the repo values.
    /// </summary>
    [Test]
    public async Task ImportForms()
    {
        string[] names = ["RepositoryUrl", "PackageProjectUrl", "Copyright", "PackageLicenseExpression", "PackageDescription", "PackageTags", "PackageReleaseNotes"];

        using var projectSdk = Fixture.Create("Repo");
        var projectSdkValues = projectSdk.Properties("src/Lib", NoCi, names);

        var elementValues = PropertiesWith(names, props => props
            .Replace("<Project Sdk=\"NewBitLabs.Sdk\">", "<Project>\n  <Sdk Name=\"NewBitLabs.Sdk\" />"));
        var importValues = PropertiesWith(names, props => props
            .Replace("<Project Sdk=\"NewBitLabs.Sdk\">", "<Project>")
            .Replace("</Project>", "  <Import Project=\"Sdk.props\" Sdk=\"NewBitLabs.Sdk\" />\n</Project>"));

        await Assert.That(elementValues).IsEquivalentTo(projectSdkValues);
        await Assert.That(importValues).IsEquivalentTo(projectSdkValues);
        await Verify(projectSdkValues);
    }

    /// <summary>
    /// Properties of <c>src/Lib</c> in a <c>Repo</c> fixture with its <c>Directory.Build.props</c> rewritten by <paramref name="rewrite"/>.
    /// </summary>
    static SortedDictionary<string, string> PropertiesWith(string[] names, Func<string, string> rewrite)
    {
        using var repo = Fixture.Create("Repo");
        var props = repo.Resolve("Directory.Build.props");
        var original = File.ReadAllText(props);
        var rewritten = rewrite(original);
        if (rewritten == original)
        {
            throw new InvalidOperationException("The rewrite left Directory.Build.props unchanged");
        }

        File.WriteAllText(props, rewritten);
        return repo.Properties("src/Lib", NoCi, names);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContinuousIntegrationBuild(bool githubActions)
    {
        using var repo = Fixture.Create("Repo");
        var environment = githubActions ? new Dictionary<string, string> { ["GITHUB_ACTIONS"] = "true" } : NoCi;
        await Verify(repo.Properties("src/Lib", environment, "ContinuousIntegrationBuild", "PublishRepositoryUrl"));
    }

    /// <summary>
    /// <c>ContinuousIntegrationBuild</c> on build servers detected by variables other than <c>CI</c>, and not on a lone <c>BUILD_ID</c>.
    /// </summary>
    [Test]
    public async Task ContinuousIntegrationBuildOnOtherServers()
    {
        using var repo = Fixture.Create("Repo");
        (Dictionary<string, string> Environment, string Expected)[] cases =
        [
            (new() { ["TF_BUILD"] = "True" }, "true"),
            (new() { ["TEAMCITY_VERSION"] = "2025.1" }, "true"),
            (new() { ["BUILD_ID"] = "17", ["BUILD_URL"] = "https://jenkins/job/17" }, "true"),
            (new() { ["CODEBUILD_BUILD_ID"] = "17", ["AWS_REGION"] = "eu-west-1" }, "true"),
            (new() { ["BUILD_ID"] = "17" }, ""),
        ];

        foreach (var (environment, expected) in cases)
        {
            await Assert.That(repo.Properties("src/Lib", environment, "ContinuousIntegrationBuild")["ContinuousIntegrationBuild"]).IsEqualTo(expected);
        }
    }

    /// <summary>
    /// <c>RepositoryBranch</c> from each build server's variables, a pull request as <c>pr&lt;number&gt;</c>; the environment variable <c>RepositoryBranch</c> wins.
    /// </summary>
    [Test]
    public async Task RepositoryBranch()
    {
        using var repo = Fixture.Create("Repo");
        (Dictionary<string, string> Environment, string Expected)[] cases =
        [
            ([], ""),
            (new() { ["GITHUB_REF"] = "refs/heads/main" }, "refs/heads/main"),
            (new() { ["BUILD_SOURCEBRANCH"] = "refs/tags/v1.2.3" }, "refs/tags/v1.2.3"),
            (new() { ["CI_COMMIT_TAG"] = "v1.2.3" }, "v1.2.3"),
            (new() { ["CI_MERGE_REQUEST_IID"] = "5" }, "pr5"),
            (new() { ["APPVEYOR_PULL_REQUEST_NUMBER"] = "7", ["APPVEYOR_REPO_BRANCH"] = "main" }, "pr7"),
            (new() { ["RepositoryBranch"] = "release", ["GITHUB_REF"] = "refs/heads/main" }, "release"),
        ];

        foreach (var (environment, expected) in cases)
        {
            await Assert.That(repo.Properties("src/Lib", environment, "RepositoryBranch")["RepositoryBranch"]).IsEqualTo(expected);
        }
    }

    /// <summary>
    /// Errors: a switch expression missing a named enum value (CS8509), a nullable warning (CS8603), a task not awaited (CS4014),
    /// a class not sealed, static, abstract or marked unsealed (SEAL0001).
    /// Allowed: a discard arm, a discarded task, and a switch handling every named enum value without a discard arm, which warns (CS8524).
    /// </summary>
    [Test]
    public async Task Errors()
    {
        using var repo = Fixture.Create("Repo");
        File.WriteAllText(repo.Resolve("src/Lib/Allowed.cs"), """
            namespace Lib;

            public enum Color { Red, Green }

            public static class Allowed
            {
                public static int Named(Color color) => color switch { Color.Red => 1, Color.Green => 2 };
                public static int Discard(Color color) => color switch { Color.Red => 1, _ => 0 };
                public static async Task Discarded() { _ = Work(); await Task.Yield(); }
                static async Task Work() => await Task.Yield();
            }
            """);
        var allowed = repo.Dotnet("build", "src/Lib");
        await Assert.That(allowed).Contains("warning CS8524");

        File.WriteAllText(repo.Resolve("src/Lib/Errors.cs"), """
            namespace Lib;

            public static class Errors
            {
                public static int Missing(Color color) => color switch { Color.Red => 1 };
                public static string Nullable(string? value) => value;
                public static async Task NotAwaited() { Work(); await Task.Yield(); }
                static async Task Work() => await Task.Yield();
            }

            public class Open;
            """);
        string output;
        try
        {
            output = repo.Dotnet("build", "src/Lib");
        }
        catch (InvalidOperationException exception)
        {
            output = exception.Message;
        }

        await Assert.That(output).Contains("error CS8509");
        await Assert.That(output).Contains("error CS8603");
        await Assert.That(output).Contains("error CS4014");
        await Assert.That(output).Contains("error SEAL0001");
    }

    /// <summary>
    /// <c>NblUseSealant=false</c> in the project body removes Sealant: an open class builds without SEAL0001.
    /// </summary>
    [Test]
    public async Task SealantOff()
    {
        using var repo = Fixture.Create("Repo");
        var project = repo.Resolve("src/Lib/Lib.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace("<IsPackable>true</IsPackable>", "<IsPackable>true</IsPackable>\n    <NblUseSealant>false</NblUseSealant>"));
        File.WriteAllText(repo.Resolve("src/Lib/Open.cs"), "namespace Lib;\n\npublic class Open;\n");

        var output = repo.Dotnet("build", "src/Lib");
        await Assert.That(output).DoesNotContain("SEAL0001");
    }

    /// <summary>
    /// Trim (IL2026), AOT (IL3050) and single-file (IL3000) analyzer warnings are errors in an <c>IsAotCompatible</c> project; a suppressed one still builds.
    /// ILLink and ILC treat their warnings as errors when publishing.
    /// </summary>
    [Test]
    public async Task AotErrors()
    {
        using var repo = Fixture.Create("Repo");
        var project = repo.Resolve("src/Lib/Lib.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace("<IsPackable>true</IsPackable>", "<IsPackable>true</IsPackable>\n    <IsAotCompatible>true</IsAotCompatible>"));
        File.WriteAllText(repo.Resolve("src/Lib/Suppressed.cs"), """
            using System.Diagnostics.CodeAnalysis;

            namespace Lib;

            public static class Suppressed
            {
                [UnconditionalSuppressMessage("SingleFile", "IL3000", Justification = "Test")]
                public static string Location() => typeof(Suppressed).Assembly.Location;
            }
            """);
        repo.Dotnet("build", "src/Lib");

        File.WriteAllText(repo.Resolve("src/Lib/Unsafe.cs"), """
            using System.Diagnostics.CodeAnalysis;

            namespace Lib;

            public static class Unsafe
            {
                public static void Trimming() => Reflect();
                public static Type Aot(Type type) => typeof(List<>).MakeGenericType(type);
                public static string SingleFile() => typeof(Unsafe).Assembly.Location;

                [RequiresUnreferencedCode("Test")]
                static void Reflect() { }
            }
            """);
        string output;
        try
        {
            output = repo.Dotnet("build", "src/Lib");
        }
        catch (InvalidOperationException exception)
        {
            output = exception.Message;
        }

        await Assert.That(output).Contains("error IL2026");
        await Assert.That(output).Contains("error IL3050");
        await Assert.That(output).Contains("error IL3000");
        await Assert.That(repo.Properties("src/Lib", NoCi, "ILLinkTreatWarningsAsErrors", "IlcTreatWarningsAsErrors"))
            .IsEquivalentTo(new SortedDictionary<string, string> { ["ILLinkTreatWarningsAsErrors"] = "true", ["IlcTreatWarningsAsErrors"] = "true" });
    }

    /// <summary>
    /// <c>NblAotWarningsAsErrors=false</c> in the project body: an AOT warning (IL3050) stays a warning, and ILLink and ILC keep their defaults.
    /// </summary>
    [Test]
    public async Task AotErrorsOff()
    {
        using var repo = Fixture.Create("Repo");
        var project = repo.Resolve("src/Lib/Lib.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace("<IsPackable>true</IsPackable>", "<IsPackable>true</IsPackable>\n    <IsAotCompatible>true</IsAotCompatible>\n    <NblAotWarningsAsErrors>false</NblAotWarningsAsErrors>"));
        File.WriteAllText(repo.Resolve("src/Lib/Unsafe.cs"), """
            namespace Lib;

            public static class Unsafe
            {
                public static Type Aot(Type type) => typeof(List<>).MakeGenericType(type);
            }
            """);

        var output = repo.Dotnet("build", "src/Lib");
        await Assert.That(output).Contains("warning IL3050");
        await Assert.That(repo.Properties("src/Lib", NoCi, "ILLinkTreatWarningsAsErrors", "IlcTreatWarningsAsErrors"))
            .IsEquivalentTo(new SortedDictionary<string, string> { ["ILLinkTreatWarningsAsErrors"] = "", ["IlcTreatWarningsAsErrors"] = "" });
    }

    /// <summary>
    /// Traversal projects target <c>net$(NETCoreAppMaximumVersion)</c> instead of the Traversal SDK's <c>net45</c>.
    /// A <c>TargetFrameworks</c> project is left alone.
    /// </summary>
    [Test]
    public async Task TraversalTargetFramework()
    {
        using var repo = Fixture.Create("Repo");
        await Verify(new
        {
            Traversal = repo.Properties("src/dirs.proj", NoCi, "TargetFramework", "TargetFrameworks"),
            Multi = repo.Properties("src/Multi", NoCi, "TargetFramework", "TargetFrameworks"),
        });
    }

    /// <summary>
    /// Traversal projects drop the <c>PackageReference</c> items inherited from <c>test/Directory.Build.props</c> (TUnit) and keep
    /// their own (Newtonsoft.Json in <c>test/dirs.proj</c>) and the SDK's <c>GlobalPackageReference</c> items; the test project keeps TUnit.
    /// </summary>
    [Test]
    public async Task TraversalPackageReferences()
    {
        using var repo = Fixture.Create("Repo");
        var traversal = repo.Items("test/dirs.proj", "PackageReference", "GlobalPackageReference");
        await Assert.That(traversal["PackageReference"]).IsEquivalentTo(traversal["GlobalPackageReference"].Append("Newtonsoft.Json").Order().ToArray());
        await Assert.That(repo.Items("test/Lib.Test", "PackageReference")["PackageReference"]).Contains("TUnit");
    }

    /// <summary>
    /// <c>test/dirs.proj</c> runs the tests through the MSBuild <c>Test</c> target
    /// (<c>dotnet test --project test/</c> finds no test projects under Microsoft.Testing.Platform).
    /// </summary>
    [Test]
    public async Task TraversalRunsTests()
    {
        using var repo = Fixture.Create("Repo");
        var output = repo.Dotnet("build", "test/dirs.proj", "-t:Test");
        await Assert.That(output).Matches(@"Tests succeeded: '[^']*Lib\.Test\.dll'");
    }
}
