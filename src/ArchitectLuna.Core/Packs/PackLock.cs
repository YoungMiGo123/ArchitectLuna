using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArchitectLuna.Core.Packs;

/// <summary>
/// <c>.architect/packs.lock</c> (story 14.4): the exact packs a solution was generated with, the
/// built-in one included. Committed with the solution, so the same spec, lock and tool version give
/// the same files; <c>apply --locked</c> stops when a pack no longer matches it.
/// </summary>
public sealed class PackLock
{
    public const int CurrentVersion = 1;

    public int LockVersion { get; init; } = CurrentVersion;

    public string Engine { get; init; } = PackEngine.Version.ToString();

    public List<PackLockEntry> Packs { get; init; } = new();

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,

        // Sources keep their own characters (git+https://...), the file is never embedded in a page.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string PathIn(string solutionRoot) => Path.Combine(solutionRoot, ".architect", PackEngine.LockFileName);

    /// <summary>The lock in a solution, or null when it has none (or it can't be read).</summary>
    public static PackLock? Load(string solutionRoot)
    {
        var path = PathIn(solutionRoot);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PackLock>(File.ReadAllText(path), Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public string Serialize() => JsonSerializer.Serialize(this, Json).ReplaceLineEndings("\n") + "\n";

    public void Save(string solutionRoot)
    {
        var path = PathIn(solutionRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, Serialize());
    }

    public PackLockEntry? Find(string id) => Packs.FirstOrDefault(p => p.Id == id);
}

/// <summary>
/// One pack in the lock. <see cref="Source"/> with <see cref="Ref"/>, <see cref="PackageVersion"/>,
/// <see cref="Feed"/> and <see cref="Path"/> is what the spec asked for; <see cref="Resolved"/> is the
/// exact thing it got (a git commit, a NuGet package version) and <see cref="ArchiveSha256"/> the
/// SHA-256 of a downloaded file. Later runs use exactly these, so builds repeat (plan 023).
/// </summary>
public sealed record PackLockEntry(string Id, string Version, string Source, string ContentHash)
{
    /// <summary>Git: the tag, branch or commit the spec names.</summary>
    public string? Ref { get; init; }

    /// <summary>NuGet: the version or range the spec names.</summary>
    public string? PackageVersion { get; init; }

    /// <summary>NuGet: the feed the spec names.</summary>
    public string? Feed { get; init; }

    /// <summary>The pack's folder inside what was fetched.</summary>
    public string? Path { get; init; }

    /// <summary>The exact thing fetched: a git commit, a NuGet package version.</summary>
    public string? Resolved { get; init; }

    public string? ArchiveSha256 { get; init; }

    /// <summary>True when this entry records the same request (source and the settings that pick what is fetched).</summary>
    public bool SameRequest(PackLockEntry other) =>
        Source == other.Source && Ref == other.Ref && PackageVersion == other.PackageVersion && Feed == other.Feed && Path == other.Path;

    /// <summary>Where it comes from, for people: the source and what picks the exact pack.</summary>
    public string Describe()
    {
        var parts = new[]
        {
            Ref is null ? null : $"ref {Ref}",
            PackageVersion is null ? null : $"version {PackageVersion}",
            Feed is null ? null : $"feed {Feed}",
            Path is null ? null : $"path {Path}",
            Resolved is null || Resolved == Ref || Resolved == PackageVersion ? null : $"got {(Resolved.Length == 40 ? Resolved[..12] : Resolved)}",
        }.OfType<string>().ToList();
        return parts.Count == 0 ? Source : $"{Source} ({string.Join(", ", parts)})";
    }
}

/// <summary>How a pack compares with the lock: added, changed or removed since the lock was written.</summary>
public sealed record PackChange(string Id, string Kind, string? Before, string? After)
{
    public const string Added = "added";
    public const string Changed = "changed";
    public const string Removed = "removed";

    /// <summary>The files this pack shapes (overrides, hooks and files it adds), filled in by whoever rendered them.</summary>
    public IReadOnlyList<string> Files { get; init; } = Array.Empty<string>();

    public string Describe() => Kind switch
    {
        Added => $"{Id} is new ({After}).",
        Removed => $"{Id} was removed (was {Before}).",
        _ => $"{Id} changed ({Before} -> {After}).",
    };

    /// <summary>Differences between the lock and the packs in use now. Empty when they match (or when neither has packs).</summary>
    public static IReadOnlyList<PackChange> Compare(PackLock? locked, IReadOnlyList<PackLockEntry> current)
    {
        var changes = new List<PackChange>();
        var before = locked?.Packs ?? new List<PackLockEntry>();
        foreach (var entry in current)
        {
            var old = before.FirstOrDefault(p => p.Id == entry.Id);
            if (old is null)
            {
                changes.Add(new PackChange(entry.Id, Added, null, Label(entry)));
            }
            else if (old.ContentHash != entry.ContentHash || old.Version != entry.Version || !old.SameRequest(entry) || old.Resolved != entry.Resolved)
            {
                var moved = !old.SameRequest(entry) || old.Resolved != entry.Resolved;
                changes.Add(new PackChange(entry.Id, Changed, Label(old, moved), Label(entry, moved)));
            }
        }

        foreach (var old in before.Where(o => current.All(c => c.Id != o.Id)))
        {
            changes.Add(new PackChange(old.Id, Removed, Label(old), null));
        }

        return changes;
    }

    private static string Label(PackLockEntry entry, bool withSource = false) =>
        withSource ? $"{entry.Version}, {PackHash.Short(entry.ContentHash)}, from {entry.Describe()}" : $"{entry.Version}, {PackHash.Short(entry.ContentHash)}";
}
