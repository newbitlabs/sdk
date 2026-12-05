using System.IO.Compression;
using System.Xml.Linq;

public static partial class Program
{
    /// <summary>
    /// Registers a task failing unless every package matching <paramref name="packages"/> has the version a publish should push.
    /// GitHub Actions tag run (<c>GITHUB_REF_TYPE=tag</c>): the tag name without <paramref name="tagPrefix"/>; a tag without that prefix fails.
    /// Any other run: a pre-release version.
    /// Use before the push when a repo tags several packages with their own prefixes (e.g. <c>sdk-v</c>, <c>cake-v</c>):
    /// a project whose <c>MinVerTagPrefix</c> does not match its tag packs <c>0.0.0-dev.N</c> instead of the tagged version.
    /// </summary>
    /// <remarks>Example: <c>dotnet cake.cs --target=check-version</c></remarks>
    public static CakeTaskBuilder AddCheckVersionTask(string name = "Check-Version", string packages = "packages/*.nupkg", string tagPrefix = "v")
    {
        var tag = EnvironmentVariable("GITHUB_REF_TYPE") == "tag" ? EnvironmentVariable("GITHUB_REF_NAME") : null;

        return Task(name)
            .Does(() =>
            {
                var found = GetFiles(packages).Select(ReadNuspec).ToList();

                if (tag is not null)
                {
                    if (!tag.StartsWith(tagPrefix, StringComparison.Ordinal))
                        throw new CakeException($"Tag {tag} does not start with {tagPrefix}");

                    var expected = tag[tagPrefix.Length..];
                    var wrong = found.Where(package => package.Version != expected).ToList();
                    if (wrong.Count != 0)
                        throw new CakeException($"Tag {tag} expects version {expected}, packed: {Format(wrong)}");
                }
                else
                {
                    var releases = found.Where(package => !package.Version.Contains('-')).ToList();
                    if (releases.Count != 0)
                        throw new CakeException($"Release versions need a {tagPrefix}X.Y.Z tag run, packed: {Format(releases)}");
                }

                Information("Versions: {0}", Format(found));
            });

        static (string Id, string Version) ReadNuspec(FilePath package)
        {
            using var archive = ZipFile.OpenRead(package.FullPath);
            using var stream = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal) && !entry.FullName.Contains('/')).Open();
            var metadata = XDocument.Load(stream).Root!.Elements().Single(element => element.Name.LocalName == "metadata");
            string Value(string element) => metadata.Elements().Single(child => child.Name.LocalName == element).Value;
            return (Value("id"), Value("version"));
        }

        static string Format(IEnumerable<(string Id, string Version)> found) =>
            string.Join(", ", found.Select(package => $"{package.Id} {package.Version}"));
    }
}
