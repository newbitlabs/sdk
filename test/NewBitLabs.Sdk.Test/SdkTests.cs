namespace NewBitLabs.Sdk.Test;

public class SdkTests
{
    static readonly Dictionary<string, string> NoCi = [];

    /// <summary>The SDK package: <c>Sdk/Sdk.props</c>, <c>Sdk/Sdk.targets</c> and <c>Sdk/NewBitLabs.Sdk.targets</c>, its README, no assembly, no dependencies.</summary>
    [Test]
    public async Task Package() => await Verify(Fixture.FeedPackage("NewBitLabs.Sdk"));

    /// <summary>
    /// Build then pack <c>src/dirs.proj</c>: packable projects produce a <c>.nupkg</c> and a <c>.snupkg</c> with the <c>.pdb</c> (NU5017 regression),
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

    /// <summary>Defaults from <c>Sdk.props</c> and values from <c>NewBitLabs.Sdk.targets</c>, for a packable and a non-packable project.</summary>
    [Test]
    [Arguments("Lib")]
    [Arguments("Internal")]
    public async Task Properties(string project)
    {
        using var repo = Fixture.Create("Repo");
        await Verify(repo.Properties($"src/{project}", NoCi,
            "LangVersion", "Nullable", "ImplicitUsings", "IsPackable", "ManagePackageVersionsCentrally",
            "UseArtifactsOutput", "ArtifactsPath", "PackageOutputPath", "NblRepositoryRoot",
            "MinVerTagPrefix", "MinVerDefaultPreReleaseIdentifiers",
            "DebugType", "IncludeSymbols", "SymbolPackageFormat", "EmbedUntrackedSources", "PublishRepositoryUrl",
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

    /// <summary>Properties of <c>src/Lib</c> in a <c>Repo</c> fixture with its <c>Directory.Build.props</c> rewritten by <paramref name="rewrite"/>.</summary>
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

    /// <summary>Traversal projects get no package references: TUnit on a <c>dirs.proj</c> fails restore with NU1202 (net45).</summary>
    [Test]
    public async Task TraversalHasNoPackages()
    {
        using var repo = Fixture.Create("Repo");
        repo.Dotnet("restore", "test/dirs.proj");
        await Verify(new
        {
            Src = repo.Items("src/dirs.proj", "PackageReference", "GlobalPackageReference"),
            Test = repo.Items("test/dirs.proj", "PackageReference", "GlobalPackageReference"),
            Lib = repo.Items("src/Lib", "PackageReference", "GlobalPackageReference"),
        });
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
