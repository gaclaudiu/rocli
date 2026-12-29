using System.Text.Json;
using System.Xml.Linq;
using Rocli.Packaging;

namespace Rocli.Tests;

public class PackagingTests
{
    private static readonly Release Sample = new("1.2.3", "someone/rocli", "Some One", new string('a', 64), new string('b', 64));

    [Test]
    public void CreatesFilesForAllThreeManagers()
    {
        var files = Manifests.Create(Sample);
        Check.Equal(6, files.Count);
        Check.Contains("releases/download/v1.2.3/rocli-1.2.3-win-arm64.zip", files["winget/SomeOne.rocli.installer.yaml"]);
        Check.Contains(new string('A', 64), files["winget/SomeOne.rocli.installer.yaml"]);
        Check.Equal("1.2.3", JsonDocument.Parse(files["scoop/rocli.json"]).RootElement.GetProperty("version").GetString());
        Check.Equal("package", XDocument.Parse(files["chocolatey/rocli.nuspec"]).Root!.Name.LocalName);
        Check.Contains("-Checksum64 '" + new string('a', 64), files["chocolatey/tools/chocolateyInstall.ps1"]);
    }

    [Test]
    public async Task RejectsValuesThatCouldInjectText()
    {
        Release[] bad =
        [
            Sample with { Version = "1.2.3'; rm" }, Sample with { Version = "1.2.3\n" }, Sample with { Repository = "a/b' x" },
            Sample with { Publisher = "x: y" }, Sample with { Sha64 = "zz" },
        ];
        foreach (var release in bad)
        {
            await Check.ThrowsAsync<ArgumentException>(() => Task.FromResult(Manifests.Create(release)));
        }
    }
}
