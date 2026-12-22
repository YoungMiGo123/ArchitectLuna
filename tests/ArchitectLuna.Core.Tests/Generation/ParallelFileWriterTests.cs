using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Manifest;
using Xunit;

namespace ArchitectLuna.Core.Tests;

/// <summary>
/// FileWriter.WriteAll writes files concurrently but must leave exactly what writing them one by
/// one with FileWriter.Write would: the same file contents (hand edits in protected regions kept,
/// a path rendered twice merged in order) and a byte-identical manifest.
/// </summary>
[Trait("Category", "Manifest")]
public sealed class ParallelFileWriterTests
{
    private static string Region(string body) => $"// <architect:region name=\"handler-body\">\n{body}\n// </architect:region>\n";

    private static List<GeneratedFile> Render(int generation)
    {
        var files = Enumerable.Range(0, 60)
            .Select(i => new GeneratedFile($"src/Features/F{i % 7}/File{i}.cs", $"// file {i} v{generation}\n" + Region($"var x = {i + generation};")))
            .ToList();

        // A path rendered twice in one run: the second render merges over the first.
        files.Add(new GeneratedFile("src/Shared/Twice.cs", "first\n" + Region("var a = 1;")));
        files.Add(new GeneratedFile("src/Shared/Twice.cs", $"second v{generation}\n" + Region($"var b = {generation};")));
        return files;
    }

    private static (Dictionary<string, string> Files, string Manifest) Snapshot(string root, GenerationManifest manifest)
    {
        var manifestPath = Path.Combine(root, "manifest.json");
        ManifestStore.Save(manifestPath, manifest);
        var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith("manifest.json", StringComparison.Ordinal))
            .ToDictionary(f => Path.GetRelativePath(root, f), File.ReadAllText);
        return (files, File.ReadAllText(manifestPath));
    }

    [Fact]
    public void WriteAll_MatchesSequentialWrites_IncludingHandEditsAndRepeatedPaths()
    {
        var sequentialRoot = Directory.CreateTempSubdirectory("luna-seq-").FullName;
        var parallelRoot = Directory.CreateTempSubdirectory("luna-par-").FullName;
        try
        {
            var sequentialManifest = new GenerationManifest();
            var parallelManifest = new GenerationManifest();

            // First run.
            foreach (var file in Render(1))
            {
                FileWriter.Write(sequentialRoot, file, sequentialManifest);
            }

            FileWriter.WriteAll(parallelRoot, Render(1), parallelManifest, maxDegreeOfParallelism: 8);

            // Same hand edit in both trees, then a model change re-renders everything.
            foreach (var root in new[] { sequentialRoot, parallelRoot })
            {
                var edited = Path.Combine(root, "src", "Features", "F3", "File3.cs");
                File.WriteAllText(edited, File.ReadAllText(edited).Replace("var x = 4;", "var x = 4; // mine"));
            }

            var sequentialStale = Render(2).SelectMany(f => FileWriter.Write(sequentialRoot, f, sequentialManifest)).ToList();
            var parallelStale = FileWriter.WriteAll(parallelRoot, Render(2), parallelManifest, maxDegreeOfParallelism: 8)
                .SelectMany(r => r.StaleRegions).ToList();

            var sequential = Snapshot(sequentialRoot, sequentialManifest);
            var parallel = Snapshot(parallelRoot, parallelManifest);

            Assert.Equal(sequential.Manifest, parallel.Manifest);
            Assert.Equal(sequential.Files.Keys.OrderBy(k => k), parallel.Files.Keys.OrderBy(k => k));
            foreach (var (path, content) in sequential.Files)
            {
                Assert.Equal(content, parallel.Files[path]);
            }

            Assert.Contains("// mine", parallel.Files[Path.Combine("src", "Features", "F3", "File3.cs")]);
            Assert.Equal(sequentialStale, parallelStale);
            Assert.Single(parallelStale);
        }
        finally
        {
            Directory.Delete(sequentialRoot, recursive: true);
            Directory.Delete(parallelRoot, recursive: true);
        }
    }
}
