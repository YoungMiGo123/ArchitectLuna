using ArchitectLuna.Core.ProtectedRegions;

namespace ArchitectLuna.Core.Manifest;

/// <summary>One file <see cref="ManifestPruner.Prune"/> removed; <see cref="BackupPath"/> is set when it held hand edits.</summary>
public sealed record PrunedFile(string RelativePath, string? BackupPath);

/// <summary>
/// Removes generated files that a generation run no longer produces (an entity, feature or
/// command was removed from the model). Only paths the manifest says the tool generated are
/// candidates, so hand-authored files are never touched. A candidate containing a hand-edited
/// protected region is copied to <c>.architect/removed/&lt;path&gt;</c> before it is deleted, so
/// custom code is never lost. The file's manifest entry and region hashes are dropped.
/// </summary>
public static class ManifestPruner
{
    public const string BackupFolder = ".architect/removed";

    private const string RegionKeySeparator = "::";

    /// <summary>Paths the manifest lists that are not in <paramref name="producedThisRun"/>.</summary>
    public static IReadOnlyList<string> FindStale(GenerationManifest manifest, IReadOnlySet<string> producedThisRun) =>
        manifest.GeneratedFiles.Where(p => !producedThisRun.Contains(p)).OrderBy(p => p, StringComparer.Ordinal).ToList();

    public static IReadOnlyList<PrunedFile> Prune(string rootDirectory, GenerationManifest manifest, IReadOnlySet<string> producedThisRun)
    {
        var pruned = new List<PrunedFile>();
        foreach (var relativePath in FindStale(manifest, producedThisRun))
        {
            var keyPrefix = relativePath + RegionKeySeparator;
            var knownHashes = manifest.RegionHashes
                .Where(kv => kv.Key.StartsWith(keyPrefix, StringComparison.Ordinal))
                .ToDictionary(kv => kv.Key[keyPrefix.Length..], kv => kv.Value, StringComparer.Ordinal);

            var fullPath = Path.Combine(rootDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
            string? backup = null;
            if (File.Exists(fullPath))
            {
                var content = File.ReadAllText(fullPath);
                if (ProtectedRegionMerger.EditedRegions(content, knownHashes).Count > 0)
                {
                    backup = $"{BackupFolder}/{relativePath}";
                    var backupFull = Path.Combine(rootDirectory, backup.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(backupFull)!);
                    File.Copy(fullPath, backupFull, overwrite: true);
                }

                File.Delete(fullPath);
                DeleteEmptyParents(rootDirectory, Path.GetDirectoryName(fullPath));
            }

            manifest.GeneratedFiles.Remove(relativePath);
            foreach (var key in manifest.RegionHashes.Keys.Where(k => k.StartsWith(keyPrefix, StringComparison.Ordinal)).ToList())
            {
                manifest.RegionHashes.Remove(key);
            }

            pruned.Add(new PrunedFile(relativePath, backup));
        }

        return pruned;
    }

    private static void DeleteEmptyParents(string rootDirectory, string? directory)
    {
        var root = Path.GetFullPath(rootDirectory).TrimEnd(Path.DirectorySeparatorChar);
        while (directory is not null
            && Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) is var full
            && full.Length > root.Length
            && full.StartsWith(root, StringComparison.Ordinal)
            && Directory.Exists(directory)
            && !Directory.EnumerateFileSystemEntries(directory).Any())
        {
            Directory.Delete(directory);
            directory = Path.GetDirectoryName(directory);
        }
    }
}
