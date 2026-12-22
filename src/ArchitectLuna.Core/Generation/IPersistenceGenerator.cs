using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// Plugs real persistence into entity-backed CRUD handlers. Orthogonal to
/// <see cref="IFrameworkAdapter"/>: a messaging adapter renders the message/handler/validator/
/// endpoint file shapes and asks its configured <see cref="IPersistenceGenerator"/> for the
/// handler binding (body + injected dependency) and any generated persistence files — it never
/// needs to know which concrete provider is in play.
/// </summary>
public interface IPersistenceGenerator
{
    /// <summary>Provider key as used in the --persistence CLI flag ("none", "in-memory", "efcore-postgres", "efcore-sqlserver", "marten").</summary>
    string Name { get; }

    /// <summary>NuGet package IDs the project owning the concrete implementation (Infrastructure, or the Api project itself for vertical slice) must reference for this provider to compile.</summary>
    IReadOnlyList<string> RequiredPackages { get; }

    /// <summary>
    /// NuGet package IDs the Application project must reference. Handler bodies (Store/Load/
    /// SaveChanges-style calls) always live in Application, so it needs at least the persistence
    /// library's own types even when it doesn't own the concrete implementation — e.g. EF Core's
    /// bare `Microsoft.EntityFrameworkCore` for the `DbSet&lt;T&gt;`-shaped interface it owns under
    /// Clean Architecture (never the database-specific provider package, which is an Infrastructure
    /// concern only). For vertical slice, Application and Infrastructure are the same project, so
    /// this is a strict subset of <see cref="RequiredPackages"/> already covered there — the caller
    /// only needs to add it separately when <see cref="GenerationContext.HasSeparateInfrastructure"/>.
    /// </summary>
    IReadOnlyList<string> ApplicationRequiredPackages { get; }

    /// <summary>
    /// Files generated once per entity (e.g. an EF Core `IEntityTypeConfiguration&lt;T&gt;`
    /// class). Called once per entity during `generate`.
    /// </summary>
    IReadOnlyList<GeneratedFile> GenerateEntityPersistence(GenerationContext context, FeatureModel feature, EntityModel entity);

    /// <summary>
    /// Solution-level file(s) needing visibility across every entity at once — a DbContext with
    /// one DbSet per entity, for example. Called once per `generate` run with every known entity.
    /// Returns an empty list for providers with nothing solution-level to emit.
    ///
    /// Provider registration is not spliced into AddInfrastructure line-by-line. Instead each
    /// provider emits a full `AddPersistence(this IServiceCollection, IConfiguration)` extension
    /// in its own file from here (so it is regenerated per `generate` with full entity knowledge —
    /// which Marten needs to RegisterDocumentType per document, and which lets a provider emit a
    /// startup schema initializer + DB health check). FoundationFiles' AddInfrastructure just
    /// calls services.AddPersistence(configuration). See each provider's RenderAddPersistence.
    ///
    /// <paramref name="applyMode"/> (docs/requirements/003-improvements.md §9, §11) governs
    /// whether that schema initializer actually runs automatically at process startup
    /// (<see cref="Model.DatabaseApplyMode.OnStartup"/>) or is generated but left unregistered so
    /// schema changes are applied only manually or via `generate`'s own `on-generate` step
    /// (<see cref="Model.DatabaseApplyMode.Manual"/>/<see cref="Model.DatabaseApplyMode.OnGenerate"/>).
    /// Providers with no schema to apply (in-memory, none) ignore it.
    /// </summary>
    IReadOnlyList<GeneratedFile> GenerateSolutionPersistence(GenerationContext context, IReadOnlyList<EntityReference> entities, Model.DatabaseApplyMode applyMode);

    /// <summary>
    /// The handler binding for a command targeting the given entity. Only ever called for a
    /// command with a non-null <see cref="CommandModel.EntityName"/>.
    /// </summary>
    HandlerBinding BindCommandHandler(GenerationContext context, FeatureModel feature, EntityModel entity, CommandModel command);

    /// <summary>Same as <see cref="BindCommandHandler"/> but for a query handler.</summary>
    HandlerBinding BindQueryHandler(GenerationContext context, FeatureModel feature, EntityModel entity, QueryModel query);

    /// <summary>
    /// The binding for a bespoke command or query, which has no entity: the same storage a CRUD
    /// handler gets, with a stub for a body.
    /// </summary>
    HandlerBinding BindBespokeHandler(GenerationContext context, FeatureModel feature);
}
