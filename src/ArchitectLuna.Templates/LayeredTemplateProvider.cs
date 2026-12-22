using ArchitectLuna.Core.Packs;

namespace ArchitectLuna.Templates;

/// <summary>
/// SPIKE (plan 008): resolves a template from the last pack that ships it, falling back to the
/// built-in template. With no packs it returns exactly what <see cref="EmbeddedTemplateProvider"/>
/// returns, so output is unchanged. Pack templates render in strict mode.
/// </summary>
public sealed class LayeredTemplateProvider : ITemplateProvider
{
    private readonly ITemplateProvider _builtIn;
    private readonly IReadOnlyList<TemplatePack> _packs;

    public LayeredTemplateProvider(ITemplateProvider builtIn, IReadOnlyList<TemplatePack> packs)
    {
        _builtIn = builtIn;
        _packs = packs;
    }

    public IReadOnlyList<TemplatePack> Packs => _packs;

    public string GetTemplate(string group, string templateFileName) =>
        Owner(group, templateFileName) is { } pack
            ? pack.Templates[Key(group, templateFileName)]
            : _builtIn.GetTemplate(group, templateFileName);

    public bool IsStrict(string group, string templateFileName) => Owner(group, templateFileName) is not null;

    /// <summary>The pack whose template wins for this key, or null for the built-in one.</summary>
    public TemplatePack? Owner(string group, string templateFileName)
    {
        var key = Key(group, templateFileName);
        for (var i = _packs.Count - 1; i >= 0; i--)
        {
            if (_packs[i].Templates.ContainsKey(key))
            {
                return _packs[i];
            }
        }

        return null;
    }

    private static string Key(string group, string templateFileName) => $"{group}/{templateFileName}";
}
