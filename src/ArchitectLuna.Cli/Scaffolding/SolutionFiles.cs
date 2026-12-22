namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>Which solution file format `new api` creates.</summary>
public enum SolutionFormat
{
    /// <summary>The XML <c>.slnx</c> format — the `dotnet new sln` default since .NET 10.</summary>
    Slnx,

    /// <summary>The classic <c>.sln</c> format, for tooling that doesn't read <c>.slnx</c> yet.</summary>
    Sln,
}

/// <summary>
/// Finds a generated solution's solution file whichever format it uses. Everything that names the
/// solution file (`dotnet format`, the Dockerfile's restore step) goes through here instead of
/// assuming <c>{name}.sln</c>, which is what silently broke auto-formatting once .NET 10 started
/// creating <c>.slnx</c> files.
/// </summary>
public static class SolutionFiles
{
    public static IReadOnlyList<string> KnownFormats { get; } = new[] { "slnx", "sln" };

    public static SolutionFormat Parse(string value) => value.ToLowerInvariant() switch
    {
        "slnx" => SolutionFormat.Slnx,
        "sln" => SolutionFormat.Sln,
        _ => throw new InvalidOperationException($"Unknown solution format '{value}'. Valid values: {string.Join(", ", KnownFormats)}."),
    };

    public static string Extension(SolutionFormat format) => format == SolutionFormat.Sln ? ".sln" : ".slnx";

    public static string FileName(string solutionName, SolutionFormat format) => solutionName + Extension(format);

    /// <summary>
    /// The solution file in <paramref name="root"/>: <c>{solutionName}.slnx</c> or
    /// <c>{solutionName}.sln</c> (slnx wins if both exist), else the only *.slnx / *.sln file there.
    /// Returns the file name relative to <paramref name="root"/>, or null if none is found.
    /// </summary>
    public static string? Find(string root, string solutionName)
    {
        foreach (var format in new[] { SolutionFormat.Slnx, SolutionFormat.Sln })
        {
            var candidate = FileName(solutionName, format);
            if (File.Exists(Path.Combine(root, candidate)))
            {
                return candidate;
            }
        }

        foreach (var pattern in new[] { "*.slnx", "*.sln" })
        {
            var matches = Directory.Exists(root) ? Directory.GetFiles(root, pattern) : Array.Empty<string>();
            if (matches.Length == 1)
            {
                return Path.GetFileName(matches[0]);
            }
        }

        return null;
    }
}
