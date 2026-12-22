using ArchitectLuna.Core.Generation;

namespace ArchitectLuna.Cli.Adapters;

public static class AdapterRegistry
{
    public static readonly string[] KnownAdapters = { "mediator", "wolverine" };

    /// <summary>
    /// Adapter names that used to exist, with what to do instead. `mediatr` is not silently mapped
    /// to `mediator`: an existing project still references the MediatR package, so generating
    /// Mediator code into it would break its build without saying why.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> RetiredAdapters = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["mediatr"] =
            "The 'mediatr' adapter was replaced by 'mediator' (the MIT-licensed Mediator library), because MediatR 13 and later " +
            "needs a paid licence for commercial use that every generated project would inherit. Use 'mediator' instead. " +
            "For an existing project: set 'adapter: mediator' in .architect/model.yaml (and in your spec file), replace the " +
            "MediatR package reference with Mediator.Abstractions and Mediator.SourceGenerator, change AddMediatR(...) in " +
            "ApplicationDependencyInjection.cs to AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped), " +
            "then run 'architect-luna generate'.",
    };

    /// <summary>The replacement guidance for a retired adapter name, or null.</summary>
    public static string? RetiredMessage(string adapterName) =>
        RetiredAdapters.TryGetValue(adapterName, out var message) ? message : null;

    public static IFrameworkAdapter Resolve(string adapterName, IPersistenceGenerator? persistence = null, ArchitectLuna.Templates.ITemplateProvider? templates = null) => adapterName switch
    {
        "mediator" => new ArchitectLuna.Adapters.Mediator.MediatorAdapter(persistence, templates),
        "wolverine" => new ArchitectLuna.Adapters.Wolverine.WolverineAdapter(persistence, templates),
        _ => throw new InvalidOperationException(
            RetiredMessage(adapterName) ?? $"Unknown adapter '{adapterName}'. Valid values: {string.Join(", ", KnownAdapters)}."),
    };
}
