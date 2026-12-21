using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace NewBitLabs.Testing;

/// <summary>
/// Copy of a fixture repo from the test project's <c>Fixtures/</c> in a temp folder, as a git repo with one commit.
/// Child processes get their own temp folder next to it; <see cref="Dispose"/> deletes both.
/// <c>{Version:&lt;id&gt;}</c> in its files becomes the <see cref="FeedVersion"/> of that package.
/// Its <c>nuget.config</c> maps <c>NewBitLabs.*</c> to the feed: this repo's <c>packages/</c>.
/// Runs commands with CI, MSBuild, MinVer and NuGet push variables cleared and an isolated NuGet packages folder.
/// </summary>
public sealed partial class Fixture : IDisposable
{
    /// <summary>
    /// Version MinVer gives a package packed in a fixture: no tags, default pre-release identifier <c>dev</c>.
    /// </summary>
    public const string PackageVersion = "0.0.0-dev";

    static readonly string FixturesPath = Metadata("Fixtures");
    static readonly string FeedPath = Metadata("Feed");
    static readonly string NuGetPackagesPath = Metadata("NuGetPackages");

    public string Root { get; }

    readonly string directory;
    readonly string temp;

    Fixture(string directory)
    {
        this.directory = directory;
        Root = Path.Combine(directory, "repo");
        temp = Path.Combine(directory, "temp");
    }

    /// <summary>
    /// Removes <c>NewBitLabs.*</c> from the fixture packages folder, so each test session restores the packages in the feed.
    /// </summary>
    [Before(TestSession)]
    public static void ClearLocalPackages()
    {
        if (Directory.Exists(NuGetPackagesPath))
        {
            foreach (var directory in Directory.GetDirectories(NuGetPackagesPath, "newbitlabs.*"))
            {
                DeleteDirectory(directory);
            }
        }
    }

    public static Fixture Create(string name)
    {
        var fixture = new Fixture(Path.Combine(Path.GetTempPath(), "NewBitLabs.Fixtures", Guid.NewGuid().ToString("N")[..8]));
        try
        {
            fixture.Initialize(name);
            return fixture;
        }
        catch
        {
            fixture.Dispose();
            throw;
        }
    }

    void Initialize(string name)
    {
        var root = Root;
        Directory.CreateDirectory(temp);
        CopyDirectory(Path.Combine(FixturesPath, name), root);
        foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            if (VersionPlaceholderRegex().IsMatch(text))
            {
                File.WriteAllText(file, VersionPlaceholderRegex().Replace(text, match => FeedVersion(match.Groups[1].Value)));
            }
        }

        File.WriteAllText(Path.Combine(root, "nuget.config"), $"""
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="{FeedPath}" />
                <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
              </packageSources>
              <packageSourceMapping>
                <clear />
                <packageSource key="local"><package pattern="NewBitLabs.*" /></packageSource>
                <packageSource key="nuget.org"><package pattern="*" /></packageSource>
              </packageSourceMapping>
            </configuration>
            """);

        Git("init", "-q", "-b", "main");
        Git("add", "-A");
        Git("commit", "-q", "-m", "init");
    }

    /// <summary>
    /// Version of <paramref name="id"/> in the feed; throws if the feed has none.
    /// </summary>
    public static string FeedVersion(string id) =>
        (Directory.Exists(FeedPath) ? Directory.GetFiles(FeedPath, "*.nupkg") : [])
            .Select(ReadNuspec)
            .Where(package => package.Id == id)
            .Select(package => package.Version)
            .SingleOrDefault()
        ?? throw new InvalidOperationException($"No {id} package in {FeedPath}: run `dotnet cake.cs --target=pack` first");

    /// <summary>
    /// The <c>.nupkg</c> and <c>.snupkg</c> of <paramref name="id"/> in the feed; its version scrubbed to <c>{Version}</c>
    /// and its nuspec schema to <c>{Schema}</c> (NuGet picks the schema from the version: a pre-release needs a newer one).
    /// </summary>
    public static Package FeedPackage(string id)
    {
        var version = FeedVersion(id);
        return Inspect(Path.Combine(FeedPath, $"{id}.{version}"), value => NuspecSchemaRegex()
            .Replace(ScrubCommon(value), "http://schemas.microsoft.com/packaging/{Schema}/nuspec.xsd")
            .Replace($"<version>{version}</version>", "<version>{Version}</version>"));
    }

    public string Resolve(string relative) => Path.Combine(Root, relative);

    /// <summary>
    /// Runs <c>git</c> in <see cref="Root"/> with a fixed identity.
    /// </summary>
    public string Git(params string[] arguments) =>
        Run("git", ["-c", "user.name=Test", "-c", "user.email=test@localhost", "-c", "commit.gpgsign=false", .. arguments]);

    /// <summary>
    /// Runs <c>dotnet</c> in <see cref="Root"/>; throws with the output on a non-zero exit code.
    /// </summary>
    public string Dotnet(params string[] arguments) => Run("dotnet", arguments);

    public string Dotnet(IReadOnlyDictionary<string, string> environment, params string[] arguments) => Run("dotnet", arguments, environment);

    /// <summary>
    /// Evaluated properties of <paramref name="project"/>, scrubbed.
    /// </summary>
    public SortedDictionary<string, string> Properties(string project, IReadOnlyDictionary<string, string>? environment, params string[] names)
    {
        // A single -getProperty prints the bare value; two or more print JSON.
        var arguments = new[] { "msbuild", project, "-getProperty:MSBuildProjectName" }.Concat(names.Select(name => $"-getProperty:{name}")).ToArray();
        var json = JsonNode.Parse(Run("dotnet", arguments, environment))!["Properties"]!.AsObject();
        return new(names.ToDictionary(name => name, name => Scrub(json[name]!.GetValue<string>())));
    }

    /// <summary>
    /// Identities of the given item types of <paramref name="project"/>.
    /// </summary>
    public SortedDictionary<string, string[]> Items(string project, params string[] itemTypes)
    {
        var arguments = new[] { "msbuild", project }.Concat(itemTypes.Select(type => $"-getItem:{type}")).ToArray();
        var json = JsonNode.Parse(Dotnet(arguments))!["Items"]!.AsObject();
        return new(itemTypes.ToDictionary(
            type => type,
            type => json[type]?.AsArray().Select(item => item!["Identity"]!.GetValue<string>()).Order().ToArray() ?? []));
    }

    /// <summary>
    /// File names in <paramref name="relative"/> and below, relative to it with <c>/</c> separators, sorted.
    /// </summary>
    public string[] Files(string relative)
    {
        var directory = Resolve(relative);
        return Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(directory, file).Replace('\\', '/'))
                .Order(StringComparer.Ordinal)
                .ToArray()
            : [];
    }

    /// <summary>
    /// The <c>.nupkg</c> and <c>.snupkg</c> of <paramref name="id"/> packed in the fixture's <c>packages/</c>.
    /// </summary>
    public Package Package(string id) => Inspect(Resolve($"packages/{id}.{PackageVersion}"), Scrub);

    /// <summary>
    /// Replaces <see cref="Root"/>, commit and branch with placeholders; <c>/</c> separators, <c>\n</c> line endings.
    /// </summary>
    public string Scrub(string value) => ScrubCommon(value.Replace(Root, "{Root}").Replace(Root.Replace('\\', '/'), "{Root}"));

    public void Dispose() => DeleteDirectory(directory);

    static string ScrubCommon(string value) =>
        BranchRegex().Replace(CommitRegex().Replace(value, "commit=\"{Commit}\""), "branch=\"{Branch}\"")
            .Replace('\\', '/')
            .Replace("\r", "");

    /// <param name="path">Package path without the <c>.nupkg</c> / <c>.snupkg</c> extension.</param>
    static Package Inspect(string path, Func<string, string> scrub)
    {
        var nupkg = $"{path}.nupkg";
        var snupkg = $"{path}.snupkg";
        using var archive = ZipFile.OpenRead(nupkg);
        var nuspec = scrub(Read(archive, archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).FullName));
        var readme = ReadmeRegex().Match(nuspec) is { Success: true } match ? Read(archive, match.Groups[1].Value).Split('\n')[0].TrimEnd() : null;
        return new(Entries(nupkg), File.Exists(snupkg) ? Entries(snupkg) : null, readme, nuspec.Split('\n'));
    }

    string Run(string fileName, string[] arguments, IReadOnlyDictionary<string, string>? environment = null)
    {
        var start = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        // Child builds must not see the outer build (MSBuild*, MinVer*, PreRelease such as the publish workflow's pre-release identifiers), a CI host or push credentials.
        foreach (var key in start.Environment.Keys.ToArray())
        {
            if (key.StartsWith("MSBuild", StringComparison.OrdinalIgnoreCase) || key.StartsWith("MinVer", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "PreRelease", StringComparison.OrdinalIgnoreCase)
                || key.StartsWith("GITHUB_", StringComparison.Ordinal) || key is "CI" or "TF_BUILD" or "NUGET_SOURCE" or "NUGET_API_KEY")
            {
                start.Environment.Remove(key);
            }
        }

        start.Environment["NUGET_PACKAGES"] = NuGetPackagesPath;
        // Own temp folder, so dotnet run's file-based app cache goes with the fixture; shared NuGet scratch keeps the cross-process locks on NUGET_PACKAGES.
        start.Environment["NUGET_SCRATCH"] = Path.Combine(Path.GetTempPath(), "NuGetScratch");
        start.Environment["TEMP"] = temp;
        start.Environment["TMP"] = temp;
        start.Environment["TMPDIR"] = temp;
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
        {
            start.Environment[key] = value;
        }

        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"{fileName} {string.Join(' ', arguments)} exited with {process.ExitCode}{Environment.NewLine}{output}{error.Result}");
        }

        return output;
    }

    static (string Id, string Version) ReadNuspec(string nupkg)
    {
        using var archive = ZipFile.OpenRead(nupkg);
        var nuspec = Read(archive, archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).FullName);
        return (NuspecIdRegex().Match(nuspec).Groups[1].Value, NuspecVersionRegex().Match(nuspec).Groups[1].Value);
    }

    static string Read(ZipArchive archive, string entry)
    {
        using var reader = new StreamReader(archive.GetEntry(entry)!.Open());
        return reader.ReadToEnd();
    }

    static string[] Entries(string package)
    {
        using var archive = ZipFile.OpenRead(package);
        return archive.Entries.Select(entry => entry.FullName).Order(StringComparer.Ordinal).ToArray();
    }

    static string Metadata(string key) =>
        typeof(Fixture).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(attribute => attribute.Key == key).Value!;

    /// <summary>
    /// Copies <paramref name="source"/> without <c>bin/</c> and <c>obj/</c> (an IDE may restore the fixture projects in place).
    /// </summary>
    static void CopyDirectory(string source, string target)
    {
        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            if (relative.Split(Path.DirectorySeparatorChar).SkipLast(1).Any(directory => directory is "bin" or "obj"))
            {
                continue;
            }

            var destination = Path.Combine(target, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }
    }

    // git marks its object files read-only, which Directory.Delete refuses on Windows.
    static void DeleteDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(path, recursive: true);
    }

    [GeneratedRegex("commit=\"[0-9a-f]{40}\"")]
    private static partial Regex CommitRegex();

    [GeneratedRegex("branch=\"[^\"]*\"")]
    private static partial Regex BranchRegex();

    [GeneratedRegex("<readme>(.+)</readme>")]
    private static partial Regex ReadmeRegex();

    [GeneratedRegex("<id>(.+)</id>")]
    private static partial Regex NuspecIdRegex();

    [GeneratedRegex("<version>(.+)</version>")]
    private static partial Regex NuspecVersionRegex();

    [GeneratedRegex(@"\{Version:([\w.]+)\}")]
    private static partial Regex VersionPlaceholderRegex();

    [GeneratedRegex(@"http://schemas\.microsoft\.com/packaging/\d{4}/\d{2}/nuspec\.xsd")]
    private static partial Regex NuspecSchemaRegex();
}

/// <param name="Nupkg">Entries of the <c>.nupkg</c>.</param>
/// <param name="Snupkg">Entries of the <c>.snupkg</c>, or <c>null</c> if none was produced.</param>
/// <param name="Readme">First line of the readme named in the nuspec, or <c>null</c> if none.</param>
/// <param name="Nuspec">Lines of the scrubbed nuspec.</param>
public sealed record Package(string[] Nupkg, string[]? Snupkg, string? Readme, string[] Nuspec);
