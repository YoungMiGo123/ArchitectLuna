namespace ArchitectLuna.Core.Manifest;

/// <summary>One file <see cref="ManifestPruner.Prune"/> removed; <see cref="BackupPath"/> is set when it held hand edits.</summary>
public sealed record PrunedFile(string RelativePath, string? BackupPath);

/// <summary>
/// Removes generated files that a generation run no longer produces (an entity, feature or
/// command was removed from the model). Only paths the manifest says the tool generated are
/// candidates, so hand-authored files are never touched. A candidate with hand edits is copied to <c>.architect/removed/&lt;path&gt;</c> before it is deleted, so
/// custom code is never lost. The file's manifest entry and region hashes are dropped.
/// </summary>
public static class ManifestPruner
{
    public const string BackupFolder = ".architect/removed";

    private const string RegionKeySeparator = "::";

    /// <summary>Paths the manifest lists that are not in <paramref name="producedThisRun"/>.</summary>
    public static IReadOnlyList<string> FindStale(GenerationManifest manifest, IReadOnlySet<string> producedThisRun) =>
        manifest.GeneratedFiles.Where(p => !producedThisRun.Contains(p)).OrderBy(p => p, StringComparer.Ordinal).ToList();

    /// <summary>
    /// True when a file no longer produced is exactly as it was generated (or already gone), so deleting it
    /// loses nothing. False too when an older version wrote it and nobody can tell.
    /// </summary>
    public static bool IsUnedited(string rootDirectory, GenerationManifest manifest, string relativePath)
    {
        var fullPath = Path.Combine(rootDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
        return !File.Exists(fullPath)
            || (manifest.FileHashes.ContainsKey(relativePath) && !HandEdits.In(File.ReadAllText(fullPath), manifest, relativePath));
    }

    /// <param name="onlyUnedited">Leave files that aren't <see cref="IsUnedited"/> where they are.</param>
    public static IReadOnlyList<PrunedFile> Prune(string rootDirectory, GenerationManifest manifest, IReadOnlySet<string> producedThisRun, bool onlyUnedited = false)
    {
        var pruned = new List<PrunedFile>();
        foreach (var relativePath in FindStale(manifest, producedThisRun).Where(p => !onlyUnedited || IsUnedited(rootDirectory, manifest, p)))
        {
            var keyPrefix = relativePath + RegionKeySeparator;
            var fullPath = Path.Combine(rootDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
            string? backup = null;
            if (File.Exists(fullPath))
            {
                if (HandEdits.In(File.ReadAllText(fullPath), manifest, relativePath))
                {
                    backup = HandEdits.BackUp(rootDirectory, BackupFolder, relativePath);
                }

                File.Delete(fullPath);
                DeleteEmptyParents(rootDirectory, Path.GetDirectoryName(fullPath));
            }

            manifest.GeneratedFiles.Remove(relativePath);
            manifest.FileHashes.Remove(relativePath);
            foreach (var key in manifest.RegionHashes.Keys.Where(k => k.StartsWith(keyPrefix, StringComparison.Ordinal)).ToList())
            {
                manifest.RegionHashes.Remove(key);
            }

            pruned.Add(new PrunedFile(relativePath, backup));
        }

        return pruned;
    }

    internal static void DeleteEmptyParents(string rootDirectory, string? directory)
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
