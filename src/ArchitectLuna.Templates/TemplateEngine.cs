using Scriban;
using Scriban.Runtime;

namespace ArchitectLuna.Templates;

/// <summary>
/// Thin wrapper over Scriban that renders a .NET view model against a template using snake_case
/// member names (e.g. a "CommandName" property is referenced as "{{ command_name }}").
/// </summary>
public sealed class TemplateEngine
{
    /// <param name="strict">
    /// Fail on a variable the model does not have instead of rendering it as empty text. Used for
    /// templates from packs (plan 008 spike), where a typo would otherwise go unnoticed.
    /// </param>
    public string Render(string templateText, string templateName, object model, bool strict = false)
    {
        var template = Template.Parse(templateText, templateName);
        if (template.HasErrors)
        {
            throw new InvalidOperationException(
                $"Template '{templateName}' failed to parse: {string.Join("; ", template.Messages)}");
        }

        var context = new TemplateContext
        {
            MemberRenamer = StandardMemberRenamer.Rename,
            LoopLimit = 100_000,
            StrictVariables = strict,
        };

        var scriptObject = new ScriptObject();
        scriptObject.Import(model, renamer: StandardMemberRenamer.Rename);
        context.PushGlobal(scriptObject);

        try
        {
            return template.Render(context);
        }
        catch (Scriban.Syntax.ScriptRuntimeException ex) when (strict)
        {
            throw new InvalidOperationException($"Template '{templateName}' failed to render: {ex.Message}", ex);
        }
    }
}
