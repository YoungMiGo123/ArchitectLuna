using ArchitectLuna.Core.Packs;

namespace ArchitectLuna.Templates;

/// <summary>
/// The built-in pack <c>dotnet-api</c> as packs see it (plan 020, decision 2): the ids of its
/// templates and hooks, which other packs may replace or fill, and the hash of its template text,
/// which goes in <c>.architect/packs.lock</c> so a tool upgrade that changes it shows up there.
/// Story 14.5 moves the rest of today's C# output into it.
/// </summary>
public static class BuiltInPack
{
    public static readonly PackVersion Version = new(1, 1, 0);

    /// <summary>Template id → embedded resource (folder and file under Templates/).</summary>
    public static readonly IReadOnlyDictionary<string, (string Folder, string File)> Templates = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
    {
        ["mediator/handler"] = ("Mediator", "Handler.cs.sbn"),
        ["mediator/message"] = ("Mediator", "Message.cs.sbn"),
        ["wolverine/handler"] = ("Wolverine", "Handler.cs.sbn"),
        ["wolverine/message"] = ("Wolverine", "Message.cs.sbn"),
        ["shared/validator"] = ("Shared", "Validator.cs.sbn"),
        ["shared/command-endpoint"] = ("Shared", "CommandEndpoint.cs.sbn"),
        ["shared/query-endpoint"] = ("Shared", "QueryEndpoint.cs.sbn"),
        ["shared/feature-controller"] = ("Shared", "FeatureController.cs.sbn"),
        ["shared/record"] = ("Shared", "Record.cs.sbn"),
        ["shared/mappings"] = ("Shared", "Mappings.cs.sbn"),
        ["shared/pack-registrations"] = ("Shared", "PackRegistrations.cs.sbn"),
    };

    /// <summary>The hooks in the built-in templates, and where each one is. Empty until a pack fills it.</summary>
    public static readonly IReadOnlyDictionary<string, string> Hooks = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["handler.usings"] = "after the usings of every handler (both adapters)",
        ["handler.members"] = "inside every handler class, before Handle (both adapters)",
        ["handler.before-body"] = "inside Handle, before the handler-body region (both adapters)",
        ["handler.services"] = "services the handler gets, one 'Type name' per line: a constructor parameter and _name field (mediator) or a Handle parameter (wolverine); use handler_service \"name\" to refer to one",
        ["validator.rules"] = "inside every validator's constructor, after the generated rules",
        ["endpoint.metadata"] = "in every Minimal API endpoint, before .WithTags(...): e.g. '            .RequireAuthorization()'",
        ["controller.attributes"] = "above every controller class: e.g. '[Authorize]'",
        ["mappings.members"] = "inside every mappings class, after the generated mapping methods",
        ["registrations.usings"] = "usings of PackRegistrations.cs in the Api project (written only when a pack fills a registrations hook)",
        ["registrations.services"] = "inside PackRegistrations: service registrations, with 'services' and 'configuration' in scope (12 spaces of indent)",
        ["registrations.app"] = "inside PackRegistrations' startup filter: request pipeline steps on 'app' before the app's own (12 spaces of indent)",
    };

    /// <summary>The id of a built-in template from its folder and file (<c>Shared</c>, <c>Validator.cs.sbn</c> → <c>shared/validator</c>).</summary>
    public static string IdOf(string folder, string file) =>
        Templates.First(t => string.Equals(t.Value.Folder, folder, StringComparison.OrdinalIgnoreCase) && t.Value.File == file).Key;

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Texts = new(() =>
    {
        var provider = new EmbeddedTemplateProvider();
        return Templates.ToDictionary(t => t.Key, t => PackHash.Normalise(provider.GetTemplate(t.Value.Folder, t.Value.File)), StringComparer.Ordinal);
    });

    /// <summary>Each built-in template's text by id.</summary>
    public static IReadOnlyDictionary<string, string> Text => Texts.Value;

    private static readonly Lazy<string> Hash = new(() => PackHash.Compute(Text));

    /// <summary>The built-in pack's content hash, as recorded in the lock.</summary>
    public static string ContentHash => Hash.Value;

    /// <summary>The lock entry for the built-in pack.</summary>
    public static PackLockEntry LockEntry => new(PackEngine.BuiltInPackId, Version.ToString(), "builtin", ContentHash);
}
