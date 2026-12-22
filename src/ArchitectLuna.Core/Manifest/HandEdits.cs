using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.ProtectedRegions;

namespace ArchitectLuna.Core.Manifest;

/// <summary>A file copied aside because its hand edits were about to be overwritten.</summary>
public sealed record BackedUpFile(string RelativePath, string BackupPath);

/// <summary>Finds hand edits a generation run would destroy, and copies those files aside first.</summary>
public static class HandEdits
{
    public const string OverwrittenFolder = ".architect/overwritten";

    private const string RegionKeySeparator = "::";

    /// <summary>
    /// The paths in <paramref name="files"/> whose version on disk has edits that writing the new one
    /// would lose. A file the manifest has no hash for (written by an older version) isn't reported,
    /// because nobody can tell; one the manifest doesn't know at all is somebody's own.
    /// </summary>
    public static IReadOnlyList<string> FindOverwritten(string rootDirectory, IEnumerable<GeneratedFile> files, GenerationManifest manifest)
    {
        var generated = manifest.GeneratedFiles.ToHashSet(StringComparer.Ordinal);
        var found = new List<string>();
        foreach (var file in files.GroupBy(f => f.RelativePath, StringComparer.Ordinal).Select(g => g.Last()))
        {
            var fullPath = FullPath(rootDirectory, file.RelativePath);
            if (!File.Exists(fullPath))
            {
                continue;
            }

            var existing = File.ReadAllText(fullPath);
            if (FileFingerprint.Matches(FileFingerprint.Of(file.Content), existing))
            {
                continue;
            }

            var isEdited = manifest.FileHashes.TryGetValue(file.RelativePath, out var known)
                ? !FileFingerprint.Matches(known, existing)
                : generated.Count > 0 && !generated.Contains(file.RelativePath);

            // A region the new version no longer has can't be merged into it.
            if (isEdited || ProtectedRegionMerger.EditedRegions(existing, RegionHashes(manifest, file.RelativePath))
                .Except(ProtectedRegionMerger.RegionNames(file.Content)).Any())
            {
                found.Add(file.RelativePath);
            }
        }

        return found.Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>True when a generated file about to be deleted has edits, in a region or outside one.</summary>
    public static bool In(string content, GenerationManifest manifest, string relativePath) =>
        ProtectedRegionMerger.EditedRegions(content, RegionHashes(manifest, relativePath)).Count > 0
        || (manifest.FileHashes.TryGetValue(relativePath, out var known) && !FileFingerprint.Matches(known, content));

    /// <summary>
    /// Copies a file to <c>{folder}/{path}</c> and returns that path. An earlier, different backup stays:
    /// the new one then gets <c>.2</c>, <c>.3</c>, ... after its name.
    /// </summary>
    public static string BackUp(string rootDirectory, string folder, string relativePath)
    {
        var source = FullPath(rootDirectory, relativePath);
        var content = File.ReadAllBytes(source);
        for (var number = 1; ; number++)
        {
            var backup = $"{folder}/{relativePath}{(number == 1 ? string.Empty : $".{number}")}";
            var target = FullPath(rootDirectory, backup);
            if (File.Exists(target))
            {
                if (!File.ReadAllBytes(target).AsSpan().SequenceEqual(content))
                {
                    continue;
                }
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(source, target);
            }

            return backup;
        }
    }

    /// <summary>Remembers the files as they are on disk now. Call it again after `dotnet format`.</summary>
    public static void RecordFiles(string rootDirectory, IEnumerable<string> relativePaths, GenerationManifest manifest)
    {
        foreach (var path in relativePaths)
        {
            manifest.FileHashes[path] = FileFingerprint.Of(File.ReadAllText(FullPath(rootDirectory, path)));
        }
    }

    /// <summary>The manifest's region hashes for one file, by region name.</summary>
    public static Dictionary<string, string> RegionHashes(GenerationManifest manifest, string relativePath)
    {
        var prefix = relativePath + RegionKeySeparator;
        return manifest.RegionHashes
            .Where(kv => kv.Key.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(kv => kv.Key[prefix.Length..], kv => kv.Value, StringComparer.Ordinal);
    }

    private static string FullPath(string rootDirectory, string relativePath) =>
        Path.Combine(rootDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
}
