using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// Everything an adapter/persistence generator needs to place and namespace generated files,
/// independent of the on-disk layout decisions made by the CLI's scaffolder. Four independent
/// project targets so vertical-slice (one physical project, everything collapses together) and
/// Clean Architecture (four real projects) are both expressible without either adapters or
/// persistence generators needing to know which layout is in play — they always ask for "the
/// Application target" or "the Domain target" and get the right answer.
///
/// There is no separate Contracts target: per docs/requirements/003-improvements.md §2.2-2.3,
/// Request/Response DTOs live inside the owning operation's own slice, under a `Contracts/`
/// subfolder of <see cref="Application"/> — e.g.
/// `Application/Features/{Feature}/{Op}/Contracts/{Op}Request.cs` — in both layouts. Adapters
/// derive that path themselves (see each adapter's `SlicePaths` helper); it never needed to be a
/// distinct project target, only a subfolder convention.
/// </summary>
public sealed record GenerationContext(
    string RootNamespace,
    ProjectTarget Api,
    ProjectTarget Application,
    ProjectTarget Domain,
    ProjectTarget Infrastructure)
{
    /// <summary>
    /// One project, one namespace — today's shape. Domain/Infrastructure both resolve to a
    /// "Persistence" sub-namespace/folder under the Api project, matching the paths and
    /// namespaces persistence generators have always used, so this is a byte-for-byte-compatible
    /// factory, not just a behaviorally-similar one.
    /// </summary>
    public static GenerationContext ForVerticalSlice(string rootNamespace, string apiProjectRoot)
    {
        var apiTarget = new ProjectTarget(apiProjectRoot, rootNamespace);
        var persistenceTarget = new ProjectTarget($"{apiProjectRoot}/Persistence", $"{rootNamespace}.Persistence");
        return new GenerationContext(rootNamespace, apiTarget, apiTarget, persistenceTarget, persistenceTarget);
    }

    /// <summary>Four real projects, dependency rule pointing inward: Api/Infrastructure → Application → Domain.</summary>
    public static GenerationContext ForCleanArchitecture(
        string rootNamespace,
        string apiProjectRoot,
        string applicationProjectRoot,
        string domainProjectRoot,
        string infrastructureProjectRoot) =>
        new(
            rootNamespace,
            new ProjectTarget(apiProjectRoot, $"{rootNamespace}.Api"),
            new ProjectTarget(applicationProjectRoot, $"{rootNamespace}.Application"),
            new ProjectTarget(domainProjectRoot, $"{rootNamespace}.Domain"),
            new ProjectTarget(infrastructureProjectRoot, $"{rootNamespace}.Infrastructure"));

    /// <summary>
    /// True when Domain and Infrastructure are genuinely separate projects (Clean Architecture) —
    /// the signal persistence generators use to depend on an abstraction they own (an interface)
    /// rather than a concrete type from another project, so Application never needs a project
    /// reference to Infrastructure. False for vertical slice, where there's only one project
    /// anyway and the extra indirection would be pure ceremony.
    /// </summary>
    public bool HasSeparateInfrastructure => Domain.ProjectRoot != Infrastructure.ProjectRoot;

    /// <summary>
    /// True when the messaging framework integrates with the persistence provider at the database
    /// level — durable inbox/outbox in the same database
    /// (docs/plans/012-modules-split-specs-wolverine-db.md). The CLI sets it
    /// (it alone knows both names: Wolverine with a real database); a provider whose registration
    /// has to opt in (Marten's IntegrateWithWolverine) reads it. Core stays name-free.
    /// </summary>
    public bool MessagingIntegration { get; init; }

    /// <summary>Where the solution's enums are generated (<see cref="EnumTypes"/>).</summary>
    public string EnumNamespace => $"{Domain.RootNamespace}.Enums";

    /// <summary>The usings a handler needs for the solution's enums: none until it has one. The CLI sets it.</summary>
    public IReadOnlyList<string> EnumUsings { get; init; } = Array.Empty<string>();

    /// <summary>The version in every route (<see cref="Model.ArchitectModel.ApiVersion"/>); 0 for none. The CLI sets it.</summary>
    public int ApiVersion { get; init; }

    /// <summary>The project that alone changes the schema (<see cref="Model.DatabaseSettings.MigrationsProject"/>); null without one. The CLI sets it.</summary>
    public string? MigrationsProjectRoot { get; init; }

    /// <summary>
    /// Every entity in the solution. A feature on its own doesn't show whether the entity namespace
    /// exists, or how an entity in another feature behaves. The CLI sets it.
    /// </summary>
    public IReadOnlyList<EntityReference> Entities { get; init; } = Array.Empty<EntityReference>();

    /// <summary>
    /// The namespace of the generated entity classes (Entities, or Documents with Marten); null when the
    /// solution has none (persistence none). A result that returns an entity is built from one there
    /// (<see cref="ResultFactory"/>). The CLI sets it.
    /// </summary>
    public string? EntityTypeNamespace { get; init; }

    /// <summary>Every feature in the solution: each is a namespace an entity's name can clash with (<see cref="EntityAliases"/>). The CLI sets it.</summary>
    public IReadOnlyList<FeatureModel> Features { get; init; } = Array.Empty<FeatureModel>();
}
