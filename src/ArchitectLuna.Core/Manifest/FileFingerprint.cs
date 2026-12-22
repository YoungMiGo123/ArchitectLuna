using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ArchitectLuna.Core.ProtectedRegions;

namespace ArchitectLuna.Core.Manifest;

/// <summary>
/// What the manifest remembers of a generated file, to tell later whether somebody edited it outside
/// its protected regions. Region contents don't count, because they are kept. Neither does what
/// `dotnet format` does: whitespace is ignored, and usings are remembered one by one (as a set), so
/// sorted or removed usings are fine and an added one is an edit.
/// </summary>
public static partial class FileFingerprint
{
    public static string Of(string content)
    {
        var (code, usings) = Split(content);
        return $"{code}:{string.Join(',', usings)}";
    }

    /// <summary>True when <paramref name="content"/> is the file <paramref name="fingerprint"/> was taken of, give or take formatting.</summary>
    public static bool Matches(string fingerprint, string content)
    {
        var parts = fingerprint.Split(':', 2);
        var known = parts.Length == 2 ? parts[1].Split(',') : Array.Empty<string>();
        var (code, usings) = Split(content);
        return parts[0] == code && usings.All(known.Contains);
    }

    private static (string Code, IReadOnlyList<string> Usings) Split(string content)
    {
        var usings = new SortedSet<string>(StringComparer.Ordinal);
        var code = UsingPattern().Replace(ProtectedRegionMerger.WithoutRegionBodies(content), match =>
        {
            usings.Add(Hash(match.Value)[..8]);
            return string.Empty;
        });
        return (Hash(code)[..32], usings.ToList());
    }

    private static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(WhitespacePattern().Replace(text, string.Empty))));

    [GeneratedRegex(@"^[ \t]*(global )?using [^(\r\n]*;", RegexOptions.Multiline)]
    private static partial Regex UsingPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
