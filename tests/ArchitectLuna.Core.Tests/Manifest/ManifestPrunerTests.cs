using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Manifest;
using Xunit;

namespace ArchitectLuna.Core.Tests.Manifest;

/// <summary>Story 1.4: removing generated files that are no longer produced, without losing hand edits.</summary>
public sealed class ManifestPrunerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "pruner-" + Guid.NewGuid().ToString("N"));

    private const string Handler = """
        public class Handler
        {
            // <architect:region name="handler-body">
            return 1;
            // </architect:region>
        }
        """;

    public ManifestPrunerTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private GenerationManifest WriteAll(params string[] paths)
    {
        var manifest = new GenerationManifest();
        foreach (var path in paths)
        {
            FileWriter.Write(_root, new GeneratedFile(path, Handler), manifest);
        }

        return manifest;
    }

    private string Full(string relative) => Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public void Prune_DeletesOnlyStaleGeneratedFiles_AndCleansManifest()
    {
        var manifest = WriteAll("src/A/Keep.cs", "src/B/Gone.cs");
        File.WriteAllText(Full("src/Hand.cs"), "hand-authored");

        var pruned = ManifestPruner.Prune(_root, manifest, new HashSet<string> { "src/A/Keep.cs" });

        var file = Assert.Single(pruned);
        Assert.Equal("src/B/Gone.cs", file.RelativePath);
        Assert.Null(file.BackupPath);
        Assert.False(File.Exists(Full("src/B/Gone.cs")));
        Assert.False(Directory.Exists(Full("src/B")));
        Assert.True(File.Exists(Full("src/A/Keep.cs")));
        Assert.True(File.Exists(Full("src/Hand.cs")));
        Assert.Equal(new[] { "src/A/Keep.cs" }, manifest.GeneratedFiles);
        Assert.DoesNotContain(manifest.RegionHashes.Keys, k => k.StartsWith("src/B/Gone.cs"));
    }

    [Fact]
    public void Prune_BacksUpHandEditedFilesFirst()
    {
        var manifest = WriteAll("src/B/Gone.cs");
        File.WriteAllText(Full("src/B/Gone.cs"), Handler.Replace("return 1;", "return 42; // mine"));

        var pruned = ManifestPruner.Prune(_root, manifest, new HashSet<string>());

        var file = Assert.Single(pruned);
        Assert.Equal(".architect/removed/src/B/Gone.cs", file.BackupPath);
        Assert.Contains("return 42; // mine", File.ReadAllText(Full(".architect/removed/src/B/Gone.cs")));
        Assert.False(File.Exists(Full("src/B/Gone.cs")));
    }

    [Fact]
    public void Prune_ReformattedButUneditedFile_IsNotBackedUp()
    {
        var manifest = WriteAll("src/B/Gone.cs");
        File.WriteAllText(Full("src/B/Gone.cs"), Handler.Replace("    return 1;", "        return 1;   "));

        var pruned = ManifestPruner.Prune(_root, manifest, new HashSet<string>());

        Assert.Null(Assert.Single(pruned).BackupPath);
    }
}
