using System.Text.RegularExpressions;
using ArchitectLuna.Core.Naming;
using ArchitectLuna.Core.ProtectedRegions;

namespace ArchitectLuna.Core.Manifest;

/// <summary>A generated file whose hand-written code went to the file that replaces it; <see cref="BackupPath"/> holds the old file.</summary>
public sealed record MovedFile(string From, string To, string BackupPath);

/// <summary>
/// When an entity is renamed with <c>renamedFrom</c>, every file generated for it gets a new name
/// (<c>CreateCustomerHandler.cs</c> becomes <c>CreateClientHandler.cs</c>). Without help, an old file with
/// hand-written code would stay behind, still compiled and naming types that no longer exist. This pairs each
/// such old file with its new one and carries the hand-written regions across, with the entity's name changed
/// in them, before the new files are rendered over them (docs/plans/017, gap 13). The old file is copied to
/// <c>.architect/removed/</c> first, so nothing written outside a region is lost either.
/// </summary>
public static class RenamedFiles
{
    /// <summary>
    /// Old file -> new file, for each file the manifest lists that this run no longer produces, whose path names a
    /// renamed entity, and that one file this run produces for the first time matches once the entity's old name
    /// (singular or plural) is read as the new one in both paths. A feature folder named after the entity matches
    /// either way, because both sides are read the same way.
    /// </summary>
    public static IReadOnlyList<(string From, string To)> Pairs(GenerationManifest manifest, IReadOnlySet<string> producedThisRun, IEnumerable<(string From, string To)> renames)
    {
        var known = manifest.GeneratedFiles.ToHashSet(StringComparer.Ordinal);
        var stale = known.Where(p => !producedThisRun.Contains(p)).OrderBy(p => p, StringComparer.Ordinal).ToList();
        var fresh = producedThisRun.Where(p => !known.Contains(p)).OrderBy(p => p, StringComparer.Ordinal).ToList();
        var pairs = new List<(string From, string To)>();
        foreach (var (from, to) in renames)
        {
            var targets = fresh.GroupBy(p => RenameTokens(p, from, to), StringComparer.Ordinal)
                .Where(g => g.Count() == 1)
                .ToDictionary(g => g.Key, g => g.Single(), StringComparer.Ordinal);
            var sources = stale.Where(p => RenameTokens(p, from, to) != p)
                .GroupBy(p => RenameTokens(p, from, to), StringComparer.Ordinal)
                .Where(g => g.Count() == 1);
            foreach (var source in sources)
            {
                if (targets.TryGetValue(source.Key, out var target) && pairs.All(p => p.From != source.Single() && p.To != target))
                {
                    pairs.Add((source.Single(), target));
                }
            }
        }

        return pairs;
    }

    /// <summary>
    /// Carries the hand-written code of each paired old file that has some to its new path, renaming the entity in
    /// its regions, and moves its manifest entries with it. The old file is backed up and deleted. Old files
    /// without hand edits are left alone: the run prunes them like any file it no longer produces. A new path
    /// that already exists on disk is somebody's own file and is never written.
    /// </summary>
    public static IReadOnlyList<MovedFile> Move(string rootDirectory, GenerationManifest manifest, IReadOnlySet<string> producedThisRun, IEnumerable<(string From, string To)> renames)
    {
        var renameList = renames.ToList();
        var moved = new List<MovedFile>();
        if (renameList.Count == 0)
        {
            return moved;
        }

        foreach (var (from, to) in Pairs(manifest, producedThisRun, renameList))
        {
            var source = FullPath(rootDirectory, from);
            var target = FullPath(rootDirectory, to);
            if (!File.Exists(source) || File.Exists(target))
            {
                continue;
            }

            var content = File.ReadAllText(source);
            if (!HandEdits.In(content, manifest, from))
            {
                continue;
            }

            var (oldName, newName) = renameList.First(r => RenameTokens(from, r.From, r.To) != from);
            var carried = ProtectedRegionMerger.TransformRegions(content, HandEdits.RegionHashes(manifest, from), body => RenameTokens(body, oldName, newName));
            var backup = HandEdits.BackUp(rootDirectory, ManifestPruner.BackupFolder, from);

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, carried.Content);
            File.Delete(source);
            ManifestPruner.DeleteEmptyParents(rootDirectory, Path.GetDirectoryName(source));

            Forget(manifest, from);
            manifest.GeneratedFiles.Add(to);
            manifest.FileHashes[to] = FileFingerprint.Of(carried.Content);
            foreach (var (region, hash) in carried.RegionHashes)
            {
                manifest.RegionHashes[to + RegionKeySeparator + region] = hash;
            }

            moved.Add(new MovedFile(from, to, backup));
        }

        return moved;
    }

    /// <summary>
    /// <paramref name="text"/> with the entity's old name, as a word of a PascalCase name, read as the new one:
    /// <c>CreateCustomerHandler</c>, <c>GetAllCustomers</c> and <c>CustomerResult</c> become <c>CreateClientHandler</c>,
    /// <c>GetAllClients</c> and <c>ClientResult</c>; <c>Customary</c> and lower-case <c>customer</c> stay.
    /// </summary>
    public static string RenameTokens(string text, string from, string to)
    {
        var plural = NamingConventions.Pluralize(from);
        var pattern = $"(?<![A-Z])(?:(?<plural>{Regex.Escape(plural)})|{Regex.Escape(from)})(?![a-z])";
        return Regex.Replace(text, pattern, m => m.Groups["plural"].Success ? NamingConventions.Pluralize(to) : to);
    }

    private const string RegionKeySeparator = "::";

    private static void Forget(GenerationManifest manifest, string relativePath)
    {
        manifest.GeneratedFiles.Remove(relativePath);
        manifest.FileHashes.Remove(relativePath);
        foreach (var key in manifest.RegionHashes.Keys.Where(k => k.StartsWith(relativePath + RegionKeySeparator, StringComparison.Ordinal)).ToList())
        {
            manifest.RegionHashes.Remove(key);
        }
    }

    private static string FullPath(string rootDirectory, string relativePath) =>
        Path.Combine(rootDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
}
