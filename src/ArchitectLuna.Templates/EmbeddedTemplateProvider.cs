using System.Reflection;

namespace ArchitectLuna.Templates;

/// <summary>
/// Reads .sbn template text from this assembly's embedded resources
/// (Templates/{adapterName}/{templateFileName}).
/// </summary>
public sealed class EmbeddedTemplateProvider : ITemplateProvider
{
    private readonly Assembly _assembly = typeof(EmbeddedTemplateProvider).Assembly;

    private const string ResourcePrefix = "ArchitectLuna.Templates.Templates.";

    /// <summary>
    /// Every built-in template as <c>{Group}/{File}</c> (e.g. <c>Shared/Validator.cs.sbn</c>), the keys a
    /// template pack uses to override one.
    /// </summary>
    public IReadOnlySet<string> Keys => _keys ??= _assembly.GetManifestResourceNames()
        .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal))
        .Select(n => n[ResourcePrefix.Length..])
        .Select(n => n.IndexOf('.') is var dot and > 0 ? $"{n[..dot]}/{n[(dot + 1)..]}" : n)
        .ToHashSet(StringComparer.Ordinal);

    private IReadOnlySet<string>? _keys;

    public string GetTemplate(string adapterName, string templateFileName)
    {
        var suffix = $".{adapterName}.{templateFileName}";
        var resourceName = _assembly.GetManifestResourceNames()
            .SingleOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            var available = string.Join(", ", _assembly.GetManifestResourceNames());
            throw new FileNotFoundException(
                $"No embedded template resource ending with '{suffix}' was found. Available resources: {available}");
        }

        using var stream = _assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
