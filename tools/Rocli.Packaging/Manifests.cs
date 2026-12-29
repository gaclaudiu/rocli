using System.Security;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Rocli.Packaging;

public sealed record Release(string Version, string Repository, string Publisher, string Sha64, string ShaArm64)
{
    public string Url(string rid) => $"https://github.com/{Repository}/releases/download/v{Version}/rocli-{Version}-{rid}.zip";
}

/// <summary>Builds the winget, Scoop and Chocolatey files for one release.</summary>
public static partial class Manifests
{
    private const string Description = "Unofficial command-line tools for Romanian public services";

    public static IReadOnlyDictionary<string, string> Create(Release release)
    {
        ArgumentNullException.ThrowIfNull(release);

        // The values end up inside YAML, JSON, XML and PowerShell, so accept only safe shapes.
        Require(VersionPattern().IsMatch(release.Version), "version must look like 1.2.3");
        Require(RepositoryPattern().IsMatch(release.Repository), "repository must look like owner/name");
        Require(PublisherPattern().IsMatch(release.Publisher), "publisher may use letters, digits, spaces, '.' and '-'");
        Require(HashPattern().IsMatch(release.Sha64) && HashPattern().IsMatch(release.ShaArm64), "hashes must be 64 hex characters");

        var owner = release.Repository.Split('/')[0];
        var id = release.Publisher.Replace(" ", string.Empty, StringComparison.Ordinal).Trim('.') + ".rocli";
        var home = $"https://github.com/{release.Repository}";
        var head = $"PackageIdentifier: {id}\nPackageVersion: {release.Version}\n";

        return new Dictionary<string, string>
        {
            [$"winget/{id}.yaml"] = head + "DefaultLocale: en-US\nManifestType: version\nManifestVersion: 1.10.0\n",
            [$"winget/{id}.locale.en-US.yaml"] = head
                + $"PackageLocale: en-US\nPublisher: {release.Publisher}\nPackageName: rocli\nLicense: MIT\nPackageUrl: {home}\n"
                + $"ShortDescription: {Description}\nManifestType: defaultLocale\nManifestVersion: 1.10.0\n",
            [$"winget/{id}.installer.yaml"] = head
                + "InstallerType: zip\nNestedInstallerType: portable\nNestedInstallerFiles:\n"
                + "- RelativeFilePath: rocli.exe\n  PortableCommandAlias: rocli\nInstallers:\n"
                + $"- Architecture: x64\n  InstallerUrl: {release.Url("win-x64")}\n  InstallerSha256: {release.Sha64.ToUpperInvariant()}\n"
                + $"- Architecture: arm64\n  InstallerUrl: {release.Url("win-arm64")}\n  InstallerSha256: {release.ShaArm64.ToUpperInvariant()}\n"
                + "ManifestType: installer\nManifestVersion: 1.10.0\n",
            ["scoop/rocli.json"] = JsonSerializer.Serialize(
                new Dictionary<string, object>
                {
                    ["version"] = release.Version,
                    ["description"] = Description,
                    ["homepage"] = home,
                    ["license"] = "MIT",
                    ["architecture"] = new Dictionary<string, object>
                    {
                        ["64bit"] = new { url = release.Url("win-x64"), hash = release.Sha64.ToLowerInvariant() },
                        ["arm64"] = new { url = release.Url("win-arm64"), hash = release.ShaArm64.ToLowerInvariant() },
                    },
                    ["bin"] = "rocli.exe",
                },
                Indented),
            ["chocolatey/rocli.nuspec"] = $"""
                <?xml version="1.0" encoding="utf-8"?>
                <package xmlns="http://schemas.microsoft.com/packaging/2015/06/nuspec.xsd">
                  <metadata>
                    <id>rocli</id>
                    <version>{release.Version}</version>
                    <title>rocli</title>
                    <authors>{SecurityElement.Escape(release.Publisher)}</authors>
                    <owners>{owner}</owners>
                    <projectUrl>{home}</projectUrl>
                    <licenseUrl>{home}/blob/main/LICENSE</licenseUrl>
                    <packageSourceUrl>{home}</packageSourceUrl>
                    <requireLicenseAcceptance>false</requireLicenseAcceptance>
                    <tags>rocli romania anaf cli</tags>
                    <summary>{Description}</summary>
                    <description>{Description}. Not affiliated with ANAF.</description>
                  </metadata>
                  <files>
                    <file src="tools\**" target="tools" />
                  </files>
                </package>

                """,
            // Chocolatey has no separate arm64 slot; the x64 build runs on Windows 11 arm64 through emulation.
            ["chocolatey/tools/chocolateyInstall.ps1"] = $"""
                $ErrorActionPreference = 'Stop'
                Install-ChocolateyZipPackage -PackageName 'rocli' `
                  -Url64bit '{release.Url("win-x64")}' `
                  -Checksum64 '{release.Sha64.ToLowerInvariant()}' `
                  -ChecksumType64 'sha256' `
                  -UnzipLocation (Split-Path -Parent $MyInvocation.MyCommand.Definition)

                """,
        };
    }

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new ArgumentException(message);
        }
    }

    [GeneratedRegex(@"\A\d+\.\d+\.\d+\z")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"\A[A-Za-z0-9-]+/[A-Za-z0-9._-]+\z")]
    private static partial Regex RepositoryPattern();

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9 .-]{0,30}\z")]
    private static partial Regex PublisherPattern();

    [GeneratedRegex(@"\A[0-9A-Fa-f]{64}\z")]
    private static partial Regex HashPattern();
}
