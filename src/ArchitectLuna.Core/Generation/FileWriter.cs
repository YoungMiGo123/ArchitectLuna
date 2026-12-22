using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.ProtectedRegions;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// Writes a generated file to disk, preserving any protected-region content already present,
/// and records the path in the manifest.
/// </summary>
public static class FileWriter
{
    private const string RegionKeySeparator = "::";

    /// <returns>
    /// The names of protected regions in this file whose hand edits were kept although the
    /// generator's output for them has changed since (see
    /// <see cref="ProtectedRegionMerger.TrackedMergeResult.StaleRegions"/>). Empty in the common case.
    /// </returns>
    /// <summary>
    /// Writes every file in <paramref name="files"/>, with the same result as calling
    /// <see cref="Write"/> on each in order, but merging and writing files concurrently
    /// (at most <paramref name="maxDegreeOfParallelism"/> at once). Each file's protected-region
    /// merge only reads its own manifest entries, so the expensive part (read, merge, write)
    /// runs in parallel; manifest updates are then applied in input order, so
    /// <c>manifest.json</c> is identical to a sequential run. A path that appears more than once
    /// (the later render merges over the earlier one) is written sequentially, in order.
    /// </summary>
    /// <returns>Stale region names per file, in input order (see <see cref="Write"/>).</returns>
    public static IReadOnlyList<(GeneratedFile File, IReadOnlyList<string> StaleRegions)> WriteAll(
        string rootDirectory, IReadOnlyList<GeneratedFile> files, GenerationManifest manifest, int maxDegreeOfParallelism = 8)
    {
        var repeated = files.GroupBy(f => f.RelativePath, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToHashSet(StringComparer.Ordinal);

        var prepared = new ProtectedRegionMerger.TrackedMergeResult?[files.Count];
        Parallel.For(0, files.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, maxDegreeOfParallelism) }, i =>
        {
            var file = files[i];
            if (!repeated.Contains(file.RelativePath))
            {
                prepared[i] = MergeAndWrite(rootDirectory, file, KnownHashesFor(manifest, file.RelativePath));
            }
        });

        var results = new List<(GeneratedFile, IReadOnlyList<string>)>(files.Count);
        for (var i = 0; i < files.Count; i++)
        {
            var file = files[i];
            if (prepared[i] is { } result)
            {
                Record(manifest, file.RelativePath, result);
                results.Add((file, result.StaleRegions));
            }
            else
            {
                results.Add((file, Write(rootDirectory, file, manifest)));
            }
        }

        return results;
    }

    public static IReadOnlyList<string> Write(string rootDirectory, GeneratedFile file, GenerationManifest manifest)
    {
        var result = MergeAndWrite(rootDirectory, file, KnownHashesFor(manifest, file.RelativePath));
        Record(manifest, file.RelativePath, result);
        return result.StaleRegions;
    }

    private static ProtectedRegionMerger.TrackedMergeResult MergeAndWrite(string rootDirectory, GeneratedFile file, IReadOnlyDictionary<string, string> knownHashes)
    {
        var fullPath = Path.Combine(rootDirectory, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var existingContent = File.Exists(fullPath) ? File.ReadAllText(fullPath) : null;

        var result = ProtectedRegionMerger.MergeTracked(file.Content, existingContent, knownHashes);
        File.WriteAllText(fullPath, result.Content);
        return result;
    }

    // Scope the known-hash lookup to this file's own regions (keys are
    // "{relativePath}::{regionName}" — see ProtectedRegionMerger.MergeTracked's doc comment).
    // Read-only, so safe to call concurrently while nothing mutates the manifest.
    private static Dictionary<string, string> KnownHashesFor(GenerationManifest manifest, string relativePath)
    {
        var keyPrefix = relativePath + RegionKeySeparator;
        return manifest.RegionHashes
            .Where(kv => kv.Key.StartsWith(keyPrefix, StringComparison.Ordinal))
            .ToDictionary(kv => kv.Key[keyPrefix.Length..], kv => kv.Value, StringComparer.Ordinal);
    }

    private static void Record(GenerationManifest manifest, string relativePath, ProtectedRegionMerger.TrackedMergeResult result)
    {
        var keyPrefix = relativePath + RegionKeySeparator;
        foreach (var (regionName, hash) in result.RegionHashes)
        {
            manifest.RegionHashes[keyPrefix + regionName] = hash;
        }

        if (!manifest.GeneratedFiles.Contains(relativePath, StringComparer.Ordinal))
        {
            manifest.GeneratedFiles.Add(relativePath);
        }
    }
}
