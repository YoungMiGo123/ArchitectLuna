using ArchitectLuna.Core.Model;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace ArchitectLuna.Core.Yaml;

/// <summary>
/// Reads and writes the Intent Model. <see cref="Serialize"/>/<see cref="Deserialize"/> work on one
/// YAML string (whole model). <see cref="Save"/>/<see cref="Load"/> work on disk and split it so it
/// never grows into one huge file (docs/plans/012-modules-split-specs-wolverine-db.md):
/// <c>.architect/model.yaml</c> holds the settings (with <c>features: []</c>) and every feature is
/// its own file, <c>.architect/features/[{module}/]{Feature}.yaml</c>. Load still accepts a legacy
/// model.yaml with inline features; the next Save moves them out.
/// </summary>
public static class ModelSerializer
{
    public const string FeaturesFolder = "features";

    private static readonly ISerializer Serializer = new SerializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .Build();

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .Build();

    public static string Serialize(ArchitectModel model) => Serializer.Serialize(model);

    public static ArchitectModel Deserialize(string yaml) => Deserializer.Deserialize<ArchitectModel>(yaml);

    public static ArchitectModel Load(string path)
    {
        var model = Deserialize(File.ReadAllText(path));
        var featuresDirectory = FeaturesDirectory(path);
        if (!Directory.Exists(featuresDirectory))
        {
            return model;
        }

        foreach (var file in FeatureFiles(featuresDirectory))
        {
            model.Features.Add(Deserializer.Deserialize<FeatureModel>(File.ReadAllText(file)));
        }

        return model;
    }

    public static void Save(string path, ArchitectModel model)
    {
        // Settings only: a deep copy with the features taken out, so new model properties are
        // never forgotten here.
        var settings = Deserialize(Serialize(model));
        settings.Features.Clear();
        File.WriteAllText(path, Serialize(settings));

        var featuresDirectory = FeaturesDirectory(path);
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (var feature in model.Features)
        {
            var file = Path.Combine(featuresDirectory, FeatureFileName(feature));
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, Serializer.Serialize(feature));
            written.Add(Path.GetFullPath(file));
        }

        if (!Directory.Exists(featuresDirectory))
        {
            return;
        }

        foreach (var stale in FeatureFiles(featuresDirectory).Where(f => !written.Contains(Path.GetFullPath(f))))
        {
            File.Delete(stale);
        }

        foreach (var directory in Directory.GetDirectories(featuresDirectory, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length))
        {
            if (!Directory.EnumerateFileSystemEntries(directory).Any())
            {
                Directory.Delete(directory);
            }
        }
    }

    /// <summary>Where a feature is stored, relative to the features folder.</summary>
    public static string FeatureFileName(FeatureModel feature) =>
        feature.Module is null ? $"{feature.Name}.yaml" : Path.Combine(feature.Module, $"{feature.Name}.yaml");

    private static string FeaturesDirectory(string modelPath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(modelPath))!, FeaturesFolder);

    private static IEnumerable<string> FeatureFiles(string featuresDirectory) =>
        Directory.GetFiles(featuresDirectory, "*.yaml", SearchOption.AllDirectories)
            .OrderBy(f => Path.GetRelativePath(featuresDirectory, f).Replace('\\', '/'), StringComparer.Ordinal);
}
