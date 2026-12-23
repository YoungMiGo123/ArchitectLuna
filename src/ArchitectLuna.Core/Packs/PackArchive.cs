using System.Formats.Tar;
using System.IO.Compression;

namespace ArchitectLuna.Core.Packs;

/// <summary>
/// Zipped packs (story 14.17): <see cref="Create"/> writes a reproducible zip of a pack folder (same
/// folder, same bytes, same SHA-256); <see cref="Extract"/> unpacks a <c>.zip</c> or <c>.tar.gz</c>
/// (or plain <c>.tar</c>) after checking every entry: no paths outside the folder, no links, nothing that would run.
/// </summary>
public static class PackArchive
{
    private static readonly DateTimeOffset FixedTime = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Writes the pack's files (as the loader reads them) to a zip, in path order with fixed times.</summary>
    public static byte[] Create(LoadedPack pack)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (path, text) in pack.Files.OrderBy(f => f.Key, StringComparer.Ordinal))
            {
                var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
                entry.LastWriteTime = FixedTime;
                entry.ExternalAttributes = 0;
                using var stream = entry.Open();
                var bytes = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);
                stream.Write(bytes);
            }
        }

        return buffer.ToArray();
    }

    /// <summary>The archive's own file name: <c>acme-house-rules-1.0.0.zip</c>.</summary>
    public static string FileName(PackManifest manifest) => $"{manifest.Id.Replace('/', '-')}-{manifest.Version}.zip";

    /// <summary>
    /// Unpacks <paramref name="archive"/> into <paramref name="destination"/> (which must not exist) and
    /// returns the folder holding <c>pack.yaml</c>: the destination, or its one top folder. With
    /// <paramref name="subfolder"/>, only that folder of the archive is unpacked (and checked): a pack
    /// inside a bigger repository or a NuGet package. Errors say what was refused; nothing is left
    /// behind when there are any.
    /// </summary>
    public static (string? Folder, IReadOnlyList<string> Errors) Extract(byte[] archive, string destination, string? subfolder = null)
    {
        var errors = new List<string>();
        var prefix = NormalizeSubfolder(subfolder);
        if (prefix is { Length: 0 })
        {
            return (null, new[] { $"the path '{subfolder}' must be a folder inside the archive, written with '/' and without '..'." });
        }

        List<(string, byte[])>? entries;
        try
        {
            entries = IsZip(archive) ? ReadZip(archive, errors, prefix)
                : IsGzip(archive) ? ReadTar(new GZipStream(new MemoryStream(archive), CompressionMode.Decompress), errors, prefix)
                : IsTar(archive) ? ReadTar(new MemoryStream(archive), errors, prefix)
                : null;
        }
        catch (InvalidDataException ex)
        {
            return (null, new[] { $"the download is not a readable .zip, .tar or .tar.gz file ({ex.Message.TrimEnd('.')})." });
        }

        if (entries is null)
        {
            return (null, new[] { "the download is not a .zip, .tar or .tar.gz file." });
        }

        if (prefix is not null && entries.Count == 0 && errors.Count == 0)
        {
            return (null, new[] { $"the archive has no folder '{subfolder}'." });
        }

        if (errors.Count > 0)
        {
            return (null, errors);
        }

        var root = Path.GetFullPath(destination);
        Directory.CreateDirectory(root);
        try
        {
            foreach (var (path, bytes) in entries)
            {
                var full = Path.GetFullPath(Path.Combine(root, path));
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllBytes(full, bytes);
            }
        }
        catch
        {
            Directory.Delete(root, recursive: true);
            throw;
        }

        if (File.Exists(Path.Combine(root, PackEngine.ManifestFileName)))
        {
            return (root, Array.Empty<string>());
        }

        var top = Directory.GetDirectories(root);
        if (top.Length == 1 && Directory.GetFiles(root).Length == 0 && File.Exists(Path.Combine(top[0], PackEngine.ManifestFileName)))
        {
            return (top[0], Array.Empty<string>());
        }

        Directory.Delete(root, recursive: true);
        return (null, new[] { prefix is null
            ? $"the archive has no {PackEngine.ManifestFileName} at its root (or in its one top folder)."
            : $"the archive's folder '{subfolder}' has no {PackEngine.ManifestFileName}." });
    }

    /// <summary>The folder as an entry prefix (<c>packs/saga/</c>); null for none, empty when it is not a safe relative folder.</summary>
    private static string? NormalizeSubfolder(string? subfolder)
    {
        if (string.IsNullOrWhiteSpace(subfolder))
        {
            return null;
        }

        var path = subfolder.Trim().Replace('\\', '/').Trim('/');
        if (path.StartsWith("./", StringComparison.Ordinal))
        {
            path = path[2..];
        }

        return path.Length == 0 || path == "." ? null
            : path.Contains(':') || path.Split('/').Any(part => part is ".." or "." or "") ? string.Empty
            : path + "/";
    }

    /// <summary>The entry's path inside <paramref name="prefix"/>, or null when it is outside it (or is the folder itself).</summary>
    private static string? Within(string name, string? prefix)
    {
        if (prefix is null)
        {
            return name;
        }

        var path = name.Replace('\\', '/');
        if (path.StartsWith("./", StringComparison.Ordinal))
        {
            path = path[2..];
        }

        return path.StartsWith(prefix, StringComparison.Ordinal) && path.Length > prefix.Length ? path[prefix.Length..] : null;
    }

    private static bool IsZip(byte[] bytes) => bytes.Length > 4 && bytes[0] == 'P' && bytes[1] == 'K';

    private static bool IsGzip(byte[] bytes) => bytes.Length > 2 && bytes[0] == 0x1f && bytes[1] == 0x8b;

    /// <summary>A plain tar (what <c>git archive</c> writes): "ustar" at offset 257.</summary>
    private static bool IsTar(byte[] bytes) =>
        bytes.Length > 262 && bytes[257] == 'u' && bytes[258] == 's' && bytes[259] == 't' && bytes[260] == 'a' && bytes[261] == 'r';

    private static List<(string, byte[])> ReadZip(byte[] archive, List<string> errors, string? prefix)
    {
        var entries = new List<(string, byte[])>();
        using var zip = new ZipArchive(new MemoryStream(archive), ZipArchiveMode.Read);
        long total = 0;
        foreach (var entry in zip.Entries)
        {
            if (entry.FullName.EndsWith('/') || Within(entry.FullName, prefix) is not { } name)
            {
                continue;
            }

            // Unix mode lives in the high 16 bits: a link, or any execute bit, is refused.
            var mode = (entry.ExternalAttributes >> 16) & 0xFFFF;
            var isLink = (mode & 0xF000) == 0xA000;
            var isExecutable = (mode & 0x49) != 0 && (mode & 0xF000) != 0x4000;
            if (Check(name, isLink, isExecutable, errors) is not { } path)
            {
                continue;
            }

            total += entry.Length;
            if (total > PackLoader.MaxBytes || entries.Count >= PackLoader.MaxFiles)
            {
                errors.Add($"the archive is too big for a pack (at most {PackLoader.MaxFiles} files and {PackLoader.MaxBytes / 1024 / 1024} MB).");
                break;
            }

            using var stream = entry.Open();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            entries.Add((path, copy.ToArray()));
        }

        return entries;
    }

    private static List<(string, byte[])> ReadTar(Stream input, List<string> errors, string? prefix)
    {
        var entries = new List<(string, byte[])>();
        using var stream = input;
        using var tar = new TarReader(stream);
        long total = 0;
        while (tar.GetNextEntry() is { } entry)
        {
            if (entry.EntryType is TarEntryType.Directory or TarEntryType.GlobalExtendedAttributes or TarEntryType.ExtendedAttributes
                || Within(entry.Name, prefix) is not { } name)
            {
                continue;
            }

            var isLink = entry.EntryType is TarEntryType.SymbolicLink or TarEntryType.HardLink;
            var isRegular = entry.EntryType is TarEntryType.RegularFile or TarEntryType.V7RegularFile;
            var isExecutable = (entry.Mode & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0;
            if (!isRegular && !isLink)
            {
                errors.Add($"{name}: only plain files are allowed in a pack archive.");
                continue;
            }

            if (Check(name, isLink, isExecutable, errors) is not { } path)
            {
                continue;
            }

            total += entry.Length;
            if (total > PackLoader.MaxBytes || entries.Count >= PackLoader.MaxFiles)
            {
                errors.Add($"the archive is too big for a pack (at most {PackLoader.MaxFiles} files and {PackLoader.MaxBytes / 1024 / 1024} MB).");
                break;
            }

            using var copy = new MemoryStream();
            entry.DataStream?.CopyTo(copy);
            entries.Add((path, copy.ToArray()));
        }

        return entries;
    }

    /// <summary>The entry's safe relative path, or null (and an error) when it is refused.</summary>
    private static string? Check(string name, bool isLink, bool isExecutable, List<string> errors)
    {
        var path = name.Replace('\\', '/');
        if (path.StartsWith("./", StringComparison.Ordinal))
        {
            path = path[2..];
        }

        if (path.Length == 0 || Path.IsPathRooted(path) || path.Contains(':') || path.Split('/').Any(part => part == ".."))
        {
            errors.Add($"{name}: paths in a pack archive must stay inside it.");
            return null;
        }

        if (isLink)
        {
            errors.Add($"{name}: links are not allowed in a pack archive.");
            return null;
        }

        if (isExecutable || PackFiles.IsExecutable(path))
        {
            errors.Add($"{name}: a pack holds templates and settings only, and this file could run.");
            return null;
        }

        return path;
    }
}
