using System.Text;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// Builds .csproj and Directory.Build.props content. TargetFramework/ImplicitUsings/Nullable live
/// once in Directory.Build.props so every generated .csproj stays a couple of lines — matching the
/// "compiles immediately, no ceremony" requirement — instead of repeating the same PropertyGroup in
/// every project file.
/// </summary>
public static class ProjectFiles
{
    public static string DirectoryBuildProps(string targetFramework = TargetFrameworks.Default) =>
        $$"""
        <Project>

          <PropertyGroup>
            <TargetFramework>{{targetFramework}}</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
          </PropertyGroup>

        </Project>
        """;

    public static string WebProject(IEnumerable<string>? projectReferences = null) =>
        Build("Microsoft.NET.Sdk.Web", projectReferences: projectReferences);

    public static string ClassLibrary(IEnumerable<string>? projectReferences = null) =>
        Build("Microsoft.NET.Sdk", projectReferences: projectReferences);

    public static string TestProject(IEnumerable<string>? projectReferences = null) =>
        Build("Microsoft.NET.Sdk", extraProperties: new[] { "<IsPackable>false</IsPackable>" }, projectReferences: projectReferences);

    private static string Build(string sdk, IReadOnlyList<string>? extraProperties = null, IEnumerable<string>? projectReferences = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"<Project Sdk=\"{sdk}\">");

        if (extraProperties is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("  <PropertyGroup>");
            foreach (var property in extraProperties)
            {
                sb.AppendLine($"    {property}");
            }

            sb.AppendLine("  </PropertyGroup>");
        }

        var refs = projectReferences?.ToList() ?? new List<string>();
        if (refs.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("  <ItemGroup>");
            foreach (var reference in refs)
            {
                sb.AppendLine($"    <ProjectReference Include=\"{reference}\" />");
            }

            sb.AppendLine("  </ItemGroup>");
        }

        sb.AppendLine();
        sb.Append("</Project>");
        return sb.ToString();
    }

    /// <summary>
    /// <paramref name="csprojContent"/> with one new ItemGroup of pinned PackageReferences for
    /// <paramref name="packages"/>, laid out exactly as `dotnet add package --version` lays it
    /// out: appended before &lt;/Project&gt; after a blank line, sorted by package id, and with
    /// IncludeAssets/PrivateAssets on development-dependency packages.
    /// </summary>
    public static string WithPackageReferences(string csprojContent, IEnumerable<string> packages, string targetFramework)
    {
        var ids = packages.Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(p => !TargetFrameworks.IsInBox(targetFramework, p))
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (ids.Count == 0)
        {
            return csprojContent;
        }

        const string closing = "</Project>";
        if (!csprojContent.TrimEnd().EndsWith(closing, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Expected a project file ending in </Project>.");
        }

        var head = csprojContent.TrimEnd()[..^closing.Length];

        // MSBuild (and so `dotnet add package`) keeps the blank-line spacing of a project that
        // already has children, but writes a project whose only child is the new ItemGroup
        // without blank lines. Match both shapes exactly.
        var isEmptyProject = head.TrimEnd().LastIndexOf('<') == 0;
        var sb = new StringBuilder(isEmptyProject ? head.TrimEnd() + Environment.NewLine : head);
        sb.AppendLine("  <ItemGroup>");
        foreach (var id in ids)
        {
            var version = TargetFrameworks.PackageVersion(targetFramework, id);
            if (TargetFrameworks.IsDevelopmentDependency(id))
            {
                sb.AppendLine($"    <PackageReference Include=\"{id}\" Version=\"{version}\">");
                sb.AppendLine("      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>");
                sb.AppendLine("      <PrivateAssets>all</PrivateAssets>");
                sb.AppendLine("    </PackageReference>");
            }
            else
            {
                sb.AppendLine($"    <PackageReference Include=\"{id}\" Version=\"{version}\" />");
            }
        }

        sb.AppendLine("  </ItemGroup>");
        if (!isEmptyProject)
        {
            sb.AppendLine();
        }

        sb.Append(closing);
        return sb.ToString();
    }
}
