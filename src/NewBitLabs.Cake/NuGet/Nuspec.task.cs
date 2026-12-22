using System.IO.Compression;
using System.Xml.Linq;

public static partial class Program
{
    /// <summary>
    /// The id and version in the <c>.nuspec</c> of <paramref name="package"/>.
    /// </summary>
    private static (string Id, string Version) ReadNuspec(FilePath package)
    {
        using var archive = ZipFile.OpenRead(package.FullPath);
        using var stream = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal) && !entry.FullName.Contains('/')).Open();
        var metadata = XDocument.Load(stream).Root!.Elements().Single(element => element.Name.LocalName == "metadata");
        string Value(string element) => metadata.Elements().Single(child => child.Name.LocalName == element).Value;
        return (Value("id"), Value("version"));
    }
}
