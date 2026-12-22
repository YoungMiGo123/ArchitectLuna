using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>One project's file root and C# root namespace.</summary>
public sealed record ProjectTarget(string ProjectRoot, string RootNamespace)
{
    /// <summary>
    /// Where a feature's slices go in this project: <c>Features/{Feature}</c>, or
    /// <c>Features/{Module}/{Feature}</c> when the feature belongs to a module, with the matching
    /// namespace. A feature named like its module isn't nested twice (<c>Features/Shows</c>).
    /// </summary>
    public ProjectTarget ForFeature(FeatureModel feature)
    {
        var target = new ProjectTarget($"{ProjectRoot}/Features", $"{RootNamespace}.Features");
        return feature.Module is null || feature.Module == feature.Name
            ? target.Child(feature.Name)
            : target.Child(feature.Module).Child(feature.Name);
    }

    private ProjectTarget Child(string name) => new($"{ProjectRoot}/{name}", $"{RootNamespace}.{name}");
}
