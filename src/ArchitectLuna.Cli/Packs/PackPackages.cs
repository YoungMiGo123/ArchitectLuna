using System.Text;
using System.Text.RegularExpressions;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Templates;

namespace ArchitectLuna.Cli.Packs;

/// <summary>
/// The NuGet packages packs ask for (<c>packages:</c> in pack.yaml, docs/plans/024-pattern-packs.md),
/// kept in one labelled ItemGroup per project file: rewritten on every apply, removed when no pack asks
/// for anything there any more. The rest of the project file is the team's and is left as it is. A
/// package the project already references outside that group is left out of it.
/// </summary>
public static partial class PackPackages
{
    public const string Label = "architect-luna packs";

    /// <summary>Brings each project file's pack group up to date. Returns the project files it changed.</summary>
    public static IReadOnlyList<string> Apply(string root, GenerationContext context, TemplateCatalog catalog)
    {
        var wanted = catalog.HasPacks ? catalog.Packages(context) : Array.Empty<(string ProjectRoot, string Id, string Version, string Pack)>();
        var changed = new List<string>();
        foreach (var project in new[] { context.Api, context.Application, context.Domain, context.Infrastructure }.Select(t => t.ProjectRoot).Distinct(StringComparer.Ordinal))
        {
            var folder = Path.Combine(root, project.Replace('/', Path.DirectorySeparatorChar));
            var csproj = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.csproj").FirstOrDefault() : null;
            if (csproj is null)
            {
                continue;
            }

            var text = File.ReadAllText(csproj);
            var updated = WithPackGroup(text, wanted.Where(p => p.ProjectRoot == project).Select(p => (p.Id, p.Version)));
            if (updated != text)
            {
                File.WriteAllText(csproj, updated);
                changed.Add(Path.GetRelativePath(root, csproj).Replace('\\', '/'));
            }
        }

        return changed;
    }

    /// <summary><paramref name="csproj"/> with its pack group holding exactly <paramref name="packages"/> (none: no group).</summary>
    public static string WithPackGroup(string csproj, IEnumerable<(string Id, string Version)> packages)
    {
        var withoutGroup = GroupPattern().Replace(csproj, string.Empty);
        var outside = ReferencePattern().Matches(withoutGroup).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var list = packages
            .Where(p => !outside.Contains(p.Id))
            .GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(p => p.Version, StringComparer.Ordinal).First())
            .OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (list.Count == 0)
        {
            return withoutGroup;
        }

        var newline = csproj.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var group = new StringBuilder();
        group.Append($"  <ItemGroup Label=\"{Label}\">{newline}");
        foreach (var (id, version) in list)
        {
            group.Append($"    <PackageReference Include=\"{id}\" Version=\"{version}\" />{newline}");
        }

        group.Append($"  </ItemGroup>{newline}{newline}");
        var closing = withoutGroup.LastIndexOf("</Project>", StringComparison.Ordinal);
        return closing < 0 ? withoutGroup : withoutGroup[..closing] + group + withoutGroup[closing..];
    }

    [GeneratedRegex("  <ItemGroup Label=\"architect-luna packs\">.*?</ItemGroup>\\r?\\n\\r?\\n", RegexOptions.Singleline)]
    private static partial Regex GroupPattern();

    [GeneratedRegex("<PackageReference\\s+Include=\"([^\"]+)\"")]
    private static partial Regex ReferencePattern();
}
