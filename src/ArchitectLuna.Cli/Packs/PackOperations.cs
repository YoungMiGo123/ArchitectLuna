using System.Text.Json.Nodes;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Templates;

namespace ArchitectLuna.Cli.Packs;

/// <summary>
/// What `packs list`, `packs update` and `packs pack` do (story 14.4, 14.17), as results the CLI
/// prints and the MCP server returns. Nothing here regenerates the solution; `apply` does.
/// </summary>
public static class PackOperations
{
    /// <summary>One pack in a solution: its lock entry, whether it matches the lock, and what it changes.</summary>
    public sealed record PackInfo(PackLockEntry Entry, string LockStatus, IReadOnlyList<string> Overrides, IReadOnlyList<string> Fills, IReadOnlyList<string> Adds);

    public sealed record ListResult(int ExitCode, IReadOnlyList<PackInfo> Packs, IReadOnlyList<string> Errors);

    /// <summary>The packs a solution uses (from its model), the built-in one first, compared with the lock.</summary>
    public static ListResult List(string root)
    {
        var model = ModelSerializer.Load(Path.Combine(root, ".architect", "model.yaml"));
        var (packs, errors) = PackSet.ForModel(model, root);
        if (packs is null)
        {
            return new ListResult(ExitCodes.InvalidSpec, Array.Empty<PackInfo>(), errors);
        }

        var locked = PackLock.Load(root);
        var infos = new List<PackInfo>();
        foreach (var entry in packs.Entries)
        {
            var old = locked?.Find(entry.Id);
            var status = locked is null ? "not locked" : old is null ? "not in the lock" : old.ContentHash == entry.ContentHash && old.Version == entry.Version ? "locked" : "changed since the lock";
            var manifest = packs.Catalog.Layers.FirstOrDefault(l => l.Pack.Id == entry.Id)?.Pack.Manifest;
            infos.Add(manifest is null
                ? new PackInfo(entry, status, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())
                : new PackInfo(
                    entry,
                    status,
                    manifest.Templates.Where(t => t.Kind == PackTemplateKind.Override).Select(t => t.Target).ToList(),
                    manifest.Templates.Where(t => t.Kind == PackTemplateKind.Fill).Select(t => t.Target).Distinct().ToList(),
                    manifest.Templates.Where(t => t.Kind == PackTemplateKind.Add).Select(t => $"{t.Target} (for each {t.Scope.ToString().ToLowerInvariant()})").ToList()));
        }

        foreach (var removed in locked?.Packs.Where(p => packs.Entries.All(e => e.Id != p.Id)) ?? Enumerable.Empty<PackLockEntry>())
        {
            infos.Add(new PackInfo(removed, "in the lock, no longer used", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()));
        }

        return new ListResult(ExitCodes.Ok, infos, Array.Empty<string>());
    }

    public static JsonObject ListJson(ListResult result)
    {
        var json = CliOutput.Envelope("packs list", result.ExitCode);
        json["packs"] = new JsonArray(result.Packs.Select(p => (JsonNode)new JsonObject
        {
            ["id"] = p.Entry.Id,
            ["version"] = p.Entry.Version,
            ["source"] = p.Entry.Source,
            ["ref"] = p.Entry.Ref,
            ["packageVersion"] = p.Entry.PackageVersion,
            ["feed"] = p.Entry.Feed,
            ["path"] = p.Entry.Path,
            ["resolved"] = p.Entry.Resolved,
            ["contentHash"] = p.Entry.ContentHash,
            ["archiveSha256"] = p.Entry.ArchiveSha256,
            ["lock"] = p.LockStatus,
            ["overrides"] = CliOutput.Strings(p.Overrides),
            ["fills"] = CliOutput.Strings(p.Fills),
            ["adds"] = CliOutput.Strings(p.Adds),
        }).ToArray());
        json["errors"] = CliOutput.Strings(result.Errors);
        return json;
    }

    public sealed record UpdateResult(int ExitCode, IReadOnlyList<PackChange> Changes, IReadOnlyList<string> Errors);

    /// <summary>
    /// Re-reads every pack (or only <paramref name="ids"/>) and rewrites the lock to match, so a changed
    /// local pack or a new download is accepted on purpose. A URL pack named here is downloaded again.
    /// </summary>
    public static UpdateResult Update(string root, IReadOnlyCollection<string> ids)
    {
        var model = ModelSerializer.Load(Path.Combine(root, ".architect", "model.yaml"));
        var locked = PackLock.Load(root);
        var keep = locked is null ? null : new PackLock { Packs = locked.Packs.Where(p => ids.Count > 0 && !ids.Contains(p.Id)).ToList() };
        var references = (model.Packs ?? new()).Select(PackSet.FromModel).ToList();
        var (packs, errors) = PackSet.Resolve(references, root, root, keep);
        if (packs is null)
        {
            return new UpdateResult(ExitCodes.InvalidSpec, Array.Empty<PackChange>(), errors);
        }

        var unknown = ids.Where(id => packs.Entries.All(e => e.Id != id)).ToList();
        if (unknown.Count > 0)
        {
            return new UpdateResult(ExitCodes.InvalidSpec, Array.Empty<PackChange>(), unknown.Select(id => $"'{id}' isn't a pack this solution uses. Its packs: {string.Join(", ", packs.Entries.Select(e => e.Id))}.").ToList());
        }

        // Packs not named keep their locked entry (a URL pack isn't downloaded again).
        var entries = packs.Entries.Select(e => ids.Count == 0 || ids.Contains(e.Id) ? e : locked?.Find(e.Id) ?? e).ToList();
        var changes = PackChange.Compare(locked, entries);
        new PackLock { Packs = entries }.Save(root);
        return new UpdateResult(ExitCodes.Ok, changes, Array.Empty<string>());
    }

    public sealed record PackResult(int ExitCode, string? ArchivePath, string? Sha256, string? Id, string? Version, IReadOnlyList<string> Errors)
    {
        /// <summary>For a NuGet package: its id, the spec's <c>nuget:&lt;id&gt;</c>.</summary>
        public string? PackageId { get; init; }
    }

    /// <summary>What `packs pack` writes: a zip (any web server, S3, Azure Blob) or a NuGet package (any feed).</summary>
    public enum Format
    {
        Zip,
        Nupkg,
    }

    /// <summary>
    /// Writes a pack folder into <paramref name="outputDirectory"/> as a reproducible zip, or as a NuGet
    /// package with the pack in <c>architect-pack/</c>, with a <c>.sha256</c> file beside it.
    /// </summary>
    public static PackResult Pack(string folder, string? outputDirectory, Format format = Format.Zip, string? packageId = null)
    {
        var loaded = PackLoader.LoadFolder(folder);
        if (!loaded.Success)
        {
            return new PackResult(ExitCodes.InvalidSpec, null, null, null, null, loaded.Errors);
        }

        var pack = loaded.Pack!;
        // A pack on top of the built-in pack is checked against it here; one that extends another pack is checked when used.
        var (_, errors) = pack.Manifest.Extends.Id == PackEngine.BuiltInPackId
            ? TemplateCatalog.Compose(new[] { new PackLayer(pack, new Dictionary<string, string>()) })
            : (null, Array.Empty<string>());
        if (errors.Count > 0)
        {
            return new PackResult(ExitCodes.InvalidSpec, null, null, pack.Id, pack.Manifest.Version.ToString(), errors);
        }

        var nugetId = packageId ?? PackSources.PackNupkg.DefaultPackageId(pack.Id);
        if (format == Format.Nupkg && !PackSources.PackNupkg.IsValidPackageId(nugetId))
        {
            return new PackResult(ExitCodes.InvalidSpec, null, null, pack.Id, pack.Manifest.Version.ToString(), new[] { $"'{nugetId}' isn't a NuGet package id: letters, digits, '.', '-' and '_' only. Pass one with --package-id." });
        }

        var (bytes, name) = format == Format.Nupkg
            ? (PackSources.PackNupkg.Create(pack, nugetId), PackSources.PackNupkg.FileName(nugetId, pack.Manifest))
            : (PackArchive.Create(pack), PackArchive.FileName(pack.Manifest));
        var sha256 = PackHash.OfBytes(bytes);
        var directory = Path.GetFullPath(outputDirectory ?? Directory.GetCurrentDirectory());
        Directory.CreateDirectory(directory);
        var archive = Path.Combine(directory, name);
        File.WriteAllBytes(archive, bytes);
        File.WriteAllText(archive + ".sha256", $"{sha256}  {Path.GetFileName(archive)}\n");
        return new PackResult(ExitCodes.Ok, archive, sha256, pack.Id, pack.Manifest.Version.ToString(), Array.Empty<string>())
        {
            PackageId = format == Format.Nupkg ? nugetId : null,
        };
    }
}
