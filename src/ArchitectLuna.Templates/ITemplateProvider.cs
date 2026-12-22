namespace ArchitectLuna.Templates;

/// <summary>
/// Where adapters get template text from. <see cref="EmbeddedTemplateProvider"/> serves the built-in
/// templates; <see cref="LayeredTemplateProvider"/> (spike, plan 008) lets template packs override them.
/// </summary>
public interface ITemplateProvider
{
    /// <summary>The text of <c>{group}/{templateFileName}</c>, e.g. <c>Shared/Validator.cs.sbn</c>.</summary>
    string GetTemplate(string group, string templateFileName);

    /// <summary>
    /// True when the template came from outside the tool (a pack) and must render in strict mode, so a
    /// misspelt variable fails loudly instead of rendering as empty text. Built-in templates stay lenient.
    /// </summary>
    bool IsStrict(string group, string templateFileName) => false;
}
