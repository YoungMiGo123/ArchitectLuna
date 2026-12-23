using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ArchitectLuna.Core.ProtectedRegions;

/// <summary>
/// Preserves hand-edited content inside "// &lt;architect:region name="..."&gt; ... // &lt;/architect:region&gt;"
/// markers across regeneration. Everything outside a marker is always fully owned by the
/// generator and is overwritten on every run.
/// </summary>
public static partial class ProtectedRegionMerger
{
    public static string Merge(string generatedContent, string? existingContent)
    {
        if (existingContent is null)
        {
            return generatedContent;
        }

        var existingRegions = ExtractRegions(existingContent);
        if (existingRegions.Count == 0)
        {
            return generatedContent;
        }

        return RegionPattern().Replace(generatedContent, match =>
        {
            var name = match.Groups["name"].Value;
            if (!existingRegions.TryGetValue(name, out var existingBody))
            {
                return match.Value;
            }

            return $"// <architect:region name=\"{name}\">{existingBody}// </architect:region>";
        });
    }

    /// <summary>
    /// Result of <see cref="MergeTracked"/>: the merged file content, plus the region-name→hash
    /// map to persist (in <c>.architect/manifest.json</c>) for next time.
    /// </summary>
    public readonly record struct TrackedMergeResult(string Content, IReadOnlyDictionary<string, string> RegionHashes)
    {
        /// <summary>
        /// Regions whose hand-edited content was kept even though the generator's own output for
        /// them changed since the edit (e.g. a field was added to the entity, but the handler body
        /// was customised so the new field isn't mapped). The caller should warn about these:
        /// preserving the edit is correct, doing it silently is not.
        /// </summary>
        public IReadOnlyList<string> StaleRegions { get; init; } = Array.Empty<string>();
    }

    /// <summary>
    /// Like <see cref="Merge"/>, but only preserves a region's existing content when it has
    /// actually been hand-edited. <paramref name="knownRegionHashes"/> holds, per region, the hash
    /// of the generator's last output for it (from the manifest). A region whose disk content
    /// still matches that hash is pristine and is refreshed with the new render; anything else is
    /// a hand edit and is kept. Hashes ignore whitespace, so running `dotnet format` over generated
    /// code doesn't make every region look hand-edited. Exact (pre-whitespace-insensitive) hashes
    /// from older manifests are still recognised.
    /// </summary>
    public static TrackedMergeResult MergeTracked(string generatedContent, string? existingContent, IReadOnlyDictionary<string, string> knownRegionHashes)
    {
        if (existingContent is null)
        {
            return new TrackedMergeResult(generatedContent, PristineHashesOf(generatedContent));
        }

        var existingRegions = ExtractRegions(existingContent);
        if (existingRegions.Count == 0)
        {
            return new TrackedMergeResult(generatedContent, PristineHashesOf(generatedContent));
        }

        var updatedHashes = new Dictionary<string, string>(StringComparer.Ordinal);
        var stale = new List<string>();
        var merged = RegionPattern().Replace(generatedContent, match =>
        {
            var name = match.Groups["name"].Value;
            var freshBody = match.Groups["body"].Value;

            if (!existingRegions.TryGetValue(name, out var existingBody))
            {
                // No prior region under this name (e.g. it's new) — the fresh render is pristine.
                updatedHashes[name] = Hash(freshBody);
                return match.Value;
            }

            if (!knownRegionHashes.TryGetValue(name, out var knownHash))
            {
                // Unknown provenance (written before hash tracking): preserve once, then track
                // the preserved content so an untouched region refreshes on the next run.
                updatedHashes[name] = Hash(existingBody);
                return $"// <architect:region name=\"{name}\">{existingBody}// </architect:region>";
            }

            if (Matches(knownHash, existingBody))
            {
                updatedHashes[name] = Hash(freshBody);
                return match.Value;
            }

            // Hand-edited: keep it. If the generator's own output moved on since the edit, flag
            // it once, then remember the new output so the warning isn't repeated every run.
            if (!Matches(knownHash, freshBody))
            {
                stale.Add(name);
            }

            updatedHashes[name] = Hash(freshBody);
            return $"// <architect:region name=\"{name}\">{existingBody}// </architect:region>";
        });

        return new TrackedMergeResult(merged, updatedHashes) { StaleRegions = stale };
    }

    /// <summary>
    /// The regions in <paramref name="content"/> a human has edited: those whose body no longer
    /// matches the hash the tool recorded when it last wrote them, plus any region the tool has no
    /// hash for (unknown provenance is treated as an edit, the safe side). Used before deleting a
    /// generated file that is no longer produced, so hand-written code is backed up first.
    /// </summary>
    public static IReadOnlyList<string> EditedRegions(string content, IReadOnlyDictionary<string, string> knownRegionHashes) =>
        ExtractRegions(content)
            .Where(r => !knownRegionHashes.TryGetValue(r.Key, out var known) || !Matches(known, r.Value))
            .Select(r => r.Key)
            .ToList();

    public static IReadOnlyCollection<string> RegionNames(string content) => ExtractRegions(content).Keys;

    /// <summary>
    /// <paramref name="content"/> with <paramref name="transform"/> applied to every region's body, and the
    /// region hashes to record for the result: a hand-edited region keeps its known hash (or none), so it
    /// still counts as edited (and as stale when the generator's output differs); an untouched one gets the
    /// hash of its new body, so the next render refreshes it. Used to carry a file's hand-written code to
    /// the file that replaces it when an entity is renamed.
    /// </summary>
    public static TrackedMergeResult TransformRegions(string content, IReadOnlyDictionary<string, string> knownRegionHashes, Func<string, string> transform)
    {
        var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        var result = RegionPattern().Replace(content, match =>
        {
            var name = match.Groups["name"].Value;
            var body = match.Groups["body"].Value;
            var newBody = transform(body);
            if (knownRegionHashes.TryGetValue(name, out var known))
            {
                hashes[name] = Matches(known, body) ? Hash(newBody) : known;
            }

            return $"// <architect:region name=\"{name}\">{newBody}// </architect:region>";
        });

        return new TrackedMergeResult(result, hashes);
    }

    /// <summary>The file with its markers but without what is between them.</summary>
    public static string WithoutRegionBodies(string content) =>
        RegionPattern().Replace(content, match => $"// <architect:region name=\"{match.Groups["name"].Value}\">// </architect:region>");

    private static Dictionary<string, string> PristineHashesOf(string content) =>
        ExtractRegions(content).ToDictionary(r => r.Key, r => Hash(r.Value), StringComparer.Ordinal);

    private static Dictionary<string, string> ExtractRegions(string content)
    {
        var regions = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match match in RegionPattern().Matches(content))
        {
            regions[match.Groups["name"].Value] = match.Groups["body"].Value;
        }

        return regions;
    }

    /// <summary>Whitespace-insensitive region hash, prefixed so it can't be confused with an older exact hash.</summary>
    private static string Hash(string content) =>
        WhitespaceInsensitivePrefix + ExactHash(WhitespacePattern().Replace(content, string.Empty));

    private static string ExactHash(string content) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private static bool Matches(string knownHash, string body) =>
        knownHash == Hash(body) || knownHash == ExactHash(body);

    private const string WhitespaceInsensitivePrefix = "ws1:";

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();

    [GeneratedRegex(@"// <architect:region name=""(?<name>[^""]+)"">(?<body>.*?)// </architect:region>", RegexOptions.Singleline)]
    private static partial Regex RegionPattern();
}
