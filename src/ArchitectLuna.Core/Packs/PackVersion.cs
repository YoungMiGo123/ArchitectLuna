using System.Globalization;

namespace ArchitectLuna.Core.Packs;

/// <summary>A semantic version (<c>1.4.0</c>, <c>2.0.0-beta.1</c>); a missing minor or patch reads as 0.</summary>
public sealed record PackVersion(int Major, int Minor, int Patch, string? Prerelease = null) : IComparable<PackVersion>
{
    public static bool TryParse(string? text, out PackVersion version)
    {
        version = new PackVersion(0, 0, 0);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        text = text.Trim().TrimStart('v');
        string? prerelease = null;
        var dash = text.IndexOf('-');
        if (dash >= 0)
        {
            prerelease = text[(dash + 1)..];
            text = text[..dash];
            if (prerelease.Length == 0)
            {
                return false;
            }
        }

        var parts = text.Split('.');
        if (parts.Length is < 1 or > 3)
        {
            return false;
        }

        var numbers = new int[3];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return false;
            }
        }

        version = new PackVersion(numbers[0], numbers[1], numbers[2], prerelease);
        return true;
    }

    public static PackVersion Parse(string text) =>
        TryParse(text, out var version) ? version : throw new FormatException($"'{text}' is not a version such as 1.0.0.");

    public int CompareTo(PackVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        var result = Major.CompareTo(other.Major);
        if (result == 0)
        {
            result = Minor.CompareTo(other.Minor);
        }

        if (result == 0)
        {
            result = Patch.CompareTo(other.Patch);
        }

        if (result != 0)
        {
            return result;
        }

        // A pre-release comes before its release.
        return (Prerelease, other.Prerelease) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            _ => string.CompareOrdinal(Prerelease, other.Prerelease),
        };
    }

    public override string ToString() => Prerelease is null ? $"{Major}.{Minor}.{Patch}" : $"{Major}.{Minor}.{Patch}-{Prerelease}";
}

/// <summary>
/// A version range as npm and NuGet users write it: comparators separated by spaces, all of which
/// must hold (<c>&gt;=1.0 &lt;2.0</c>), a caret (<c>^1.2</c>: same major), a tilde (<c>~1.2</c>: same
/// minor), an exact version (<c>1.2.3</c>), <c>1.x</c>, or <c>*</c> for any.
/// </summary>
public sealed class PackVersionRange
{
    private readonly List<Func<PackVersion, bool>> _checks;

    private PackVersionRange(string text, List<Func<PackVersion, bool>> checks)
    {
        Text = text;
        _checks = checks;
    }

    public string Text { get; }

    public static PackVersionRange Any { get; } = new("*", new List<Func<PackVersion, bool>>());

    public bool Includes(PackVersion version) => _checks.All(check => check(version));

    public override string ToString() => Text;

    public static bool TryParse(string? text, out PackVersionRange range)
    {
        range = Any;
        if (string.IsNullOrWhiteSpace(text) || text.Trim() == "*")
        {
            return true;
        }

        var checks = new List<Func<PackVersion, bool>>();
        foreach (var token in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!TryComparator(token, checks))
            {
                return false;
            }
        }

        range = new PackVersionRange(text.Trim(), checks);
        return true;
    }

    private static bool TryComparator(string token, List<Func<PackVersion, bool>> checks)
    {
        string[] operators = { ">=", "<=", ">", "<", "=", "^", "~" };
        var op = operators.FirstOrDefault(o => token.StartsWith(o, StringComparison.Ordinal)) ?? string.Empty;
        var versionText = token[op.Length..];

        if (op.Length == 0 && (versionText.EndsWith(".x", StringComparison.OrdinalIgnoreCase) || versionText.EndsWith(".*", StringComparison.Ordinal)))
        {
            var prefix = versionText[..^2];
            if (!PackVersion.TryParse(prefix, out var floor))
            {
                return false;
            }

            var exactMinor = prefix.Count(c => c == '.') >= 1;
            checks.Add(v => v.Major == floor.Major && (!exactMinor || v.Minor == floor.Minor));
            return true;
        }

        if (!PackVersion.TryParse(versionText, out var version))
        {
            return false;
        }

        switch (op)
        {
            case ">=": checks.Add(v => v.CompareTo(version) >= 0); break;
            case "<=": checks.Add(v => v.CompareTo(version) <= 0); break;
            case ">": checks.Add(v => v.CompareTo(version) > 0); break;
            case "<": checks.Add(v => v.CompareTo(version) < 0); break;
            case "^":
                checks.Add(v => v.CompareTo(version) >= 0 && (version.Major > 0 ? v.Major == version.Major : v.Major == 0 && v.Minor == version.Minor));
                break;
            case "~":
                checks.Add(v => v.CompareTo(version) >= 0 && v.Major == version.Major && v.Minor == version.Minor);
                break;
            default:
                checks.Add(v => v.CompareTo(version) == 0);
                break;
        }

        return true;
    }
}
