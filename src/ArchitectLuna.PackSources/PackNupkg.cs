using System.Text;
using System.Text.RegularExpressions;
using ArchitectLuna.Core.Packs;
using NuGet.Packaging;
using NuGet.Versioning;

namespace ArchitectLuna.PackSources;

/// <summary>
/// Writes a pack as a NuGet package (<c>architect-luna packs pack --format nupkg</c>): the pack's files
/// in <c>architect-pack/</c>, nothing else, so it can go on any feed (nuget.org, Azure Artifacts,
/// GitHub Packages, a folder) and be used as <c>source: nuget:&lt;id&gt;</c>.
/// </summary>
public static partial class PackNupkg
{
    /// <summary>The package id a pack gets by default: <c>acme/house-rules</c> becomes <c>acme.house-rules</c>.</summary>
    public static string DefaultPackageId(string packId) => packId.Replace('/', '.');

    public static bool IsValidPackageId(string id) => PackageIdPattern().IsMatch(id) && id.Length <= 100;

    public static byte[] Create(LoadedPack pack, string packageId)
    {
        var builder = new PackageBuilder(deterministic: true)
        {
            Id = packageId,
            Version = NuGetVersion.Parse(pack.Manifest.Version.ToString()),
            Description = pack.Manifest.Description ?? $"ArchitectLuna pack {pack.Id}.",
            PackageTypes = { new NuGet.Packaging.Core.PackageType("ArchitectLunaPack", new Version(1, 0)) },
        };
        builder.Authors.Add(pack.Id.Split('/')[0]);
        builder.Tags.Add("architect-luna-pack");

        foreach (var (path, text) in pack.Files.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);
            builder.Files.Add(new InMemoryFile($"{Sources.NuGetPackSource.PackFolder}/{path}", bytes));
        }

        using var output = new MemoryStream();
        builder.Save(output);
        return output.ToArray();
    }

    public static string FileName(string packageId, PackManifest manifest) => $"{packageId}.{NuGetVersion.Parse(manifest.Version.ToString()).ToNormalizedString()}.nupkg";

    private sealed class InMemoryFile(string path, byte[] bytes) : IPackageFile
    {
        public string Path { get; } = path;

        public string EffectivePath => Path;

        public System.Runtime.Versioning.FrameworkName? TargetFramework => null;

        public NuGet.Frameworks.NuGetFramework? NuGetFramework => null;

        public DateTimeOffset LastWriteTime { get; } = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public Stream GetStream() => new MemoryStream(bytes, writable: false);
    }

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.-]*$")]
    private static partial Regex PackageIdPattern();
}
