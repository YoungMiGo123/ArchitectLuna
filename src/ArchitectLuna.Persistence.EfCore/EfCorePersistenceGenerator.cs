using System.Text;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;

namespace ArchitectLuna.Persistence.EfCore;

/// <summary>
/// EF Core persistence for entity-backed CRUD handlers. Postgres and SQL Server share this one
/// implementation — they differ only in package name and the `UseNpgsql`/`UseSqlServer` call —
/// so <see cref="EfCoreProviderKind"/> parameterizes rather than duplicating the class.
///
/// Generates, per entity, a domain class (inheriting the scaffolded <c>BaseEntity</c>) under
/// <see cref="GenerationContext.Domain"/>/Entities and an IEntityTypeConfiguration under
/// <see cref="GenerationContext.Infrastructure"/>/Configurations; once per solution, a DbContext
/// in Infrastructure with one DbSet per entity. For vertical slice, Domain and Infrastructure are
/// the same project (a "Persistence" subfolder of the API project), so this produces exactly the
/// same files/namespaces as before this context became multi-root. For Clean Architecture, Domain
/// and Infrastructure are genuinely separate projects — Application must not reference
/// Infrastructure directly, so an <c>I{Solution}DbContext</c> interface is generated in
/// Application (see <see cref="GenerationContext.HasSeparateInfrastructure"/>) and the concrete
/// DbContext in Infrastructure implements it; handlers depend on the interface instead of the
/// concrete type.
///
/// Handler bodies get the DbContext (or its interface) constructor/method-injected (Mediator via
/// constructor, Wolverine via an extra static-method parameter), do straightforward
/// Add/Find/Remove/SaveChanges calls — no repository layer, matching the tool's "simplistic"
/// generated-code philosophy — and return <c>Result&lt;T&gt;</c> outcomes (NotFound as an
/// explicit failure, never an exception for a normal business outcome).
/// </summary>
public sealed class EfCorePersistenceGenerator : IPersistenceGenerator
{
    private readonly EfCoreProviderKind _kind;

    public EfCorePersistenceGenerator(EfCoreProviderKind kind)
    {
        _kind = kind;
    }

    public string Name => _kind == EfCoreProviderKind.Postgres ? "efcore-postgres" : "efcore-sqlserver";

    // Microsoft.EntityFrameworkCore.Design goes on the same project as the concrete DbContext
    // (Infrastructure, or the Api project itself for vertical slice) — that's the project
    // `dotnet ef migrations add --project ...` targets, and EF's tooling refuses to run without
    // this package referenced there (docs/requirements/003-improvements.md §10.1). Added via the
    // same `dotnet add package` flow as every other scaffolded dependency (no explicit pin), so it
    // resolves to a version compatible with the Relational/provider packages added alongside it.
    // The Hosting/HealthChecks abstractions are needed because — under Clean Architecture — the
    // generated DatabaseInitializer (IHostedService) and DatabaseHealthCheck (IHealthCheck) live in
    // the Infrastructure *class library*, which doesn't get them from the web framework the way the
    // single-project vertical-slice layout does.
    //
    // Microsoft.EntityFrameworkCore.Relational is referenced explicitly so its version matches
    // EF Core's: Design (PrivateAssets=all) lifts it in this project only, so without the explicit
    // reference a Clean Architecture Api project ends up with the provider's older Relational and
    // fails at startup with FileNotFoundException as soon as Infrastructure code uses it (the
    // on-startup DatabaseInitializer does).
    public IReadOnlyList<string> RequiredPackages => _kind == EfCoreProviderKind.Postgres
        ? new[] { "Microsoft.EntityFrameworkCore", "Microsoft.EntityFrameworkCore.Relational", "Npgsql.EntityFrameworkCore.PostgreSQL", "Microsoft.EntityFrameworkCore.Design", "Microsoft.Extensions.Hosting.Abstractions", "Microsoft.Extensions.Diagnostics.HealthChecks" }
        : new[] { "Microsoft.EntityFrameworkCore", "Microsoft.EntityFrameworkCore.Relational", "Microsoft.EntityFrameworkCore.SqlServer", "Microsoft.EntityFrameworkCore.Design", "Microsoft.Extensions.Hosting.Abstractions", "Microsoft.Extensions.Diagnostics.HealthChecks" };

    // Handler bodies (dbContext.Add/Find/Remove/SaveChangesAsync) and, under Clean Architecture,
    // the I{Solution}DbContext interface's DbSet<T> properties both live in Application — neither
    // needs the database-specific provider package, only EF Core's own abstractions.
    public IReadOnlyList<string> ApplicationRequiredPackages { get; } = new[] { "Microsoft.EntityFrameworkCore" };

    public IReadOnlyList<GeneratedFile> GenerateEntityPersistence(GenerationContext context, FeatureModel feature, EntityModel entity)
    {
        var entityPath = $"{context.Domain.ForModule(feature.Module).ProjectRoot}/Entities/{entity.Name}.cs";
        var configPath = $"{context.Infrastructure.ForModule(feature.Module).ProjectRoot}/Configurations/{entity.Name}Configuration.cs";

        return new[]
        {
            new GeneratedFile(entityPath, RenderEntityClass(context, feature, entity)),
            new GeneratedFile(configPath, RenderEntityConfiguration(context, feature, entity)),
        };
    }

    public IReadOnlyList<GeneratedFile> GenerateSolutionPersistence(GenerationContext context, IReadOnlyList<EntityReference> entities, DatabaseApplyMode applyMode)
    {
        // Always emits the DbContext (even with zero DbSets) rather than only once an entity
        // exists: the generated AddInfrastructure references this type unconditionally as soon as
        // EF Core persistence is configured, so the freshly scaffolded solution (before the first
        // `generate`) needs it to already exist and compile.
        var files = new List<GeneratedFile>
        {
            new($"{context.Infrastructure.ProjectRoot}/{DbContextName(context)}.cs", RenderDbContext(context, entities)),
            new($"{context.Infrastructure.ProjectRoot}/Persistence/{DbContextName(context)}Factory.cs", RenderDbContextFactory(context)),
            new($"{context.Infrastructure.ProjectRoot}/DatabaseInitializer.cs", RenderDatabaseInitializer(context)),
            new($"{context.Infrastructure.ProjectRoot}/DatabaseHealthCheck.cs", RenderDatabaseHealthCheck(context)),
            new($"{context.Infrastructure.ProjectRoot}/PersistenceRegistration.cs", RenderAddPersistence(context, applyMode)),
        };

        if (context.HasSeparateInfrastructure)
        {
            files.Add(new GeneratedFile(
                $"{context.Application.ProjectRoot}/Persistence/{DbContextInterfaceName(context)}.cs",
                RenderDbContextInterface(context, entities)));
        }

        return files;
    }

    public HandlerBinding BindCommandHandler(GenerationContext context, FeatureModel feature, EntityModel entity, CommandModel command)
    {
        var resultName = $"{command.Name}Result";
        var dbSetName = NamingConventions.Pluralize(entity.Name);

        var body = command.Kind switch
        {
            CommandKind.Create => RenderCreateBody(entity, resultName, dbSetName),
            CommandKind.Update => RenderUpdateBody(entity, resultName, dbSetName),
            CommandKind.Delete => RenderDeleteBody(entity, resultName, dbSetName),
            _ => "throw new NotImplementedException();",
        };

        return new HandlerBinding(body, DependencyTypeName(context), "dbContext", HandlerUsings(context, feature));
    }

    public HandlerBinding BindQueryHandler(GenerationContext context, FeatureModel feature, EntityModel entity, QueryModel query)
    {
        var resultName = $"{query.Name}Result";
        var dbSetName = NamingConventions.Pluralize(entity.Name);

        var body = query.IsPaged
            ? RenderGetAllPagedBody(entity, resultName, dbSetName)
            : query.IsCollection
                ? RenderGetAllBody(entity, resultName, dbSetName)
                : RenderGetByIdBody(entity, resultName, dbSetName);

        return new HandlerBinding(body, DependencyTypeName(context), "dbContext", HandlerUsings(context, feature));
    }

    private string RenderAddPersistence(GenerationContext context, DatabaseApplyMode applyMode)
    {
        var dbContextName = DbContextName(context);
        // EnableRetryOnFailure: standard production resilience against transient DB faults.
        var useCall = _kind == EfCoreProviderKind.Postgres
            ? "options.UseNpgsql(configuration.GetConnectionString(\"Default\"), npgsql => npgsql.EnableRetryOnFailure())"
            : "options.UseSqlServer(configuration.GetConnectionString(\"Default\"), sql => sql.EnableRetryOnFailure())";

        var usings = new List<string>
        {
            "Microsoft.EntityFrameworkCore",
            "Microsoft.Extensions.Configuration",
            "Microsoft.Extensions.DependencyInjection",
        };
        if (context.HasSeparateInfrastructure)
        {
            usings.Add($"{context.Application.RootNamespace}.Persistence");
        }

        var lines = new List<string>
        {
            $"        services.AddDbContext<{dbContextName}>(options => {useCall});",
        };
        if (context.HasSeparateInfrastructure)
        {
            lines.Add($"        services.AddScoped<{DbContextInterfaceName(context)}>(sp => sp.GetRequiredService<{dbContextName}>());");
        }

        // Only "on-startup" registers the hosted service that migrates/EnsureCreates automatically
        // at process start (docs/requirements/003-improvements.md §9, §11) — "manual" and
        // "on-generate" apply schema changes explicitly instead (a developer running migrations by
        // hand, or `generate` itself shelling out to `dotnet ef database update`), so a stray
        // deploy never mutates a shared database without the operator asking for it.
        if (applyMode == DatabaseApplyMode.OnStartup)
        {
            lines.Add("        services.AddHostedService<DatabaseInitializer>();");
        }

        // Readiness reporting is independent of apply mode — always useful to know the database is reachable.
        lines.Add("        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(\"database\", tags: new[] { \"ready\" });");

        var usingBlock = string.Join("\n", usings.Distinct().Select(u => $"using {u};"));
        var body = string.Join("\n", lines);

        return $$"""
        {{usingBlock}}

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>
        /// Everything EF Core persistence registers: the DbContext (with connection resilience),
        /// the Application-owned DbContext interface mapping (Clean Architecture), a startup schema
        /// initializer (only when database.applyMode is "on-startup"), and a database readiness
        /// health check. Regenerated on every `generate`.
        /// </summary>
        public static class PersistenceRegistration
        {
            public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
            {
        {{body}}
                return services;
            }
        }
        """;
    }

    private static string RenderDatabaseInitializer(GenerationContext context) =>
        $$"""
        using System.Data.Common;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Infrastructure;
        using Microsoft.EntityFrameworkCore.Storage;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>
        /// Ensures the database schema exists at startup. Applies EF Core migrations when the
        /// project has any (the production path — add them with `dotnet ef migrations add`), and
        /// otherwise creates the database and this context's tables so a freshly generated
        /// solution runs against a real database immediately. (Not EnsureCreated: it skips a
        /// database that already has any table, e.g. Wolverine's message tables.)
        /// </summary>
        public sealed class DatabaseInitializer : IHostedService
        {
            private readonly IServiceProvider _services;

            public DatabaseInitializer(IServiceProvider services)
            {
                _services = services;
            }

            public async Task StartAsync(CancellationToken cancellationToken)
            {
                using var scope = _services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<{{DbContextName(context)}}>();

                if (dbContext.Database.GetMigrations().Any())
                {
                    await dbContext.Database.MigrateAsync(cancellationToken);
                }
                else
                {
                    var creator = dbContext.GetService<IRelationalDatabaseCreator>();
                    if (!await creator.ExistsAsync(cancellationToken))
                    {
                        await creator.CreateAsync(cancellationToken);
                    }

                    try
                    {
                        await creator.CreateTablesAsync(cancellationToken);
                    }
                    catch (DbException)
                    {
                        // The tables exist from an earlier start. To evolve the schema, add migrations.
                    }
                }
            }

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
        """;

    private static string RenderDatabaseHealthCheck(GenerationContext context) =>
        $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.Diagnostics.HealthChecks;

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>Readiness check: reports Unhealthy until the database is reachable.</summary>
        public sealed class DatabaseHealthCheck : IHealthCheck
        {
            private readonly {{DbContextName(context)}} _dbContext;

            public DatabaseHealthCheck({{DbContextName(context)}} dbContext)
            {
                _dbContext = dbContext;
            }

            public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
            {
                return await _dbContext.Database.CanConnectAsync(cancellationToken)
                    ? HealthCheckResult.Healthy()
                    : HealthCheckResult.Unhealthy("The database is not reachable.");
            }
        }
        """;

    private static string DbContextName(GenerationContext context) => $"{context.RootNamespace}DbContext";

    private static string DbContextInterfaceName(GenerationContext context) => $"I{context.RootNamespace}DbContext";

    private static string DependencyTypeName(GenerationContext context) =>
        context.HasSeparateInfrastructure ? DbContextInterfaceName(context) : DbContextName(context);

    private static List<string> HandlerUsings(GenerationContext context, FeatureModel feature) => new()
    {
        context.HasSeparateInfrastructure ? $"{context.Application.RootNamespace}.Persistence" : context.Infrastructure.RootNamespace,
        $"{context.Application.RootNamespace}.Common.Results",
        EntityNamespace(context, feature),
        "Microsoft.EntityFrameworkCore",
    };

    /// <summary>Where a feature's entity classes live: Entities under the feature's module, if any.</summary>
    private static string EntityNamespace(GenerationContext context, FeatureModel feature) =>
        $"{context.Domain.ForModule(feature.Module).RootNamespace}.Entities";

    /// <summary>One using per distinct entity namespace (modules each have their own).</summary>
    private static IEnumerable<string> EntityNamespaces(GenerationContext context, IReadOnlyList<EntityReference> entities) =>
        entities.Select(e => EntityNamespace(context, e.Feature)).Distinct().OrderBy(n => n, StringComparer.Ordinal);

    private static string RenderEntityClass(GenerationContext context, FeatureModel feature, EntityModel entity)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"using {context.Domain.RootNamespace}.Common;");
        sb.AppendLine();
        sb.AppendLine($"namespace {EntityNamespace(context, feature)};");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {entity.Name} : BaseEntity");
        sb.AppendLine("{");
        var first = true;
        foreach (var field in entity.Fields)
        {
            if (!first)
            {
                sb.AppendLine();
            }

            first = false;
            sb.AppendLine($"    public {field.Type} {field.Name} {{ get; set; }}{DefaultInitializer(field.Type)}");
        }

        sb.Append('}');
        return sb.ToString();
    }

    private static string DefaultInitializer(string type) => type == "string" ? " = string.Empty;" : string.Empty;

    /// <summary>
    /// A module's entities get their own database schema (<c>billing.Invoices</c>), so modules are
    /// separated in the database too while sharing one DbContext (plan 012: one DbContext per
    /// module would break EnsureCreated, which skips a database that already has any table).
    /// </summary>
    private static string RenderEntityConfiguration(GenerationContext context, FeatureModel feature, EntityModel entity)
    {
        var table = feature.Module is null
            ? string.Empty
            : $"\n        builder.ToTable(\"{NamingConventions.Pluralize(entity.Name)}\", \"{SchemaName(feature.Module)}\");";
        return $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Metadata.Builders;
        using {{EntityNamespace(context, feature)}};

        namespace {{context.Infrastructure.ForModule(feature.Module).RootNamespace}}.Configurations;

        public sealed class {{entity.Name}}Configuration : IEntityTypeConfiguration<{{entity.Name}}>
        {
            public void Configure(EntityTypeBuilder<{{entity.Name}}> builder)
            {
                builder.HasKey(x => x.Id);{{table}}
            }
        }
        """;
    }

    private static string SchemaName(string module) => NamingConventions.ToKebabCase(module).Replace('-', '_');

    private static string RenderDbContextInterface(GenerationContext context, IReadOnlyList<EntityReference> entities)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using Microsoft.EntityFrameworkCore;");
        // Only namespaces some entity declares: a `using` for a namespace nothing has declared
        // yet (e.g. a fresh `new api` scaffold, before any entity exists) is a compile error
        // (CS0234), not a harmless no-op.
        foreach (var entityNamespace in EntityNamespaces(context, entities))
        {
            sb.AppendLine($"using {entityNamespace};");
        }

        sb.AppendLine();
        sb.AppendLine($"namespace {context.Application.RootNamespace}.Persistence;");
        sb.AppendLine();
        sb.AppendLine($"public interface {DbContextInterfaceName(context)}");
        sb.AppendLine("{");

        foreach (var reference in entities.DistinctBy(e => e.Entity.Name))
        {
            var dbSetName = NamingConventions.Pluralize(reference.Entity.Name);
            sb.AppendLine($"    DbSet<{reference.Entity.Name}> {dbSetName} {{ get; }}");
        }

        sb.AppendLine();
        sb.AppendLine("    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);");
        sb.Append('}');
        return sb.ToString();
    }

    private static string RenderDbContext(GenerationContext context, IReadOnlyList<EntityReference> entities)
    {
        var dbContextName = DbContextName(context);
        var sb = new StringBuilder();
        sb.AppendLine("using Microsoft.EntityFrameworkCore;");
        foreach (var entityNamespace in EntityNamespaces(context, entities))
        {
            sb.AppendLine($"using {entityNamespace};");
        }

        if (context.HasSeparateInfrastructure)
        {
            sb.AppendLine($"using {context.Application.RootNamespace}.Persistence;");
        }

        sb.AppendLine();
        sb.AppendLine($"namespace {context.Infrastructure.RootNamespace};");
        sb.AppendLine();
        var baseList = context.HasSeparateInfrastructure ? $"DbContext, {DbContextInterfaceName(context)}" : "DbContext";
        sb.AppendLine($"public sealed class {dbContextName} : {baseList}");
        sb.AppendLine("{");
        sb.AppendLine($"    public {dbContextName}(DbContextOptions<{dbContextName}> options) : base(options)");
        sb.AppendLine("    {");
        sb.AppendLine("    }");
        sb.AppendLine();

        foreach (var reference in entities.DistinctBy(e => e.Entity.Name))
        {
            var dbSetName = NamingConventions.Pluralize(reference.Entity.Name);
            sb.AppendLine($"    public DbSet<{reference.Entity.Name}> {dbSetName} => Set<{reference.Entity.Name}>();");
        }

        sb.AppendLine();
        sb.AppendLine("    protected override void OnModelCreating(ModelBuilder modelBuilder)");
        sb.AppendLine("    {");
        sb.AppendLine($"        modelBuilder.ApplyConfigurationsFromAssembly(typeof({dbContextName}).Assembly);");
        sb.AppendLine("    }");
        sb.Append('}');
        return sb.ToString();
    }

    /// <summary>
    /// Lets EF Core tooling create a <c>DbContext</c> without going through the app's runtime DI
    /// container (docs/requirements/003-improvements.md §10.2) — without this, `dotnet ef
    /// migrations add`/`database update` fail trying to resolve `DbContextOptions&lt;T&gt;` from a
    /// container that only exists once `WebApplication.CreateBuilder` runs. Uses the same local
    /// development connection string shape as the scaffolded appsettings.Development.json; pass
    /// `--connection` to `dotnet ef` to target a different database.
    /// </summary>
    private string RenderDbContextFactory(GenerationContext context)
    {
        var dbContextName = DbContextName(context);
        var localConnectionString = _kind == EfCoreProviderKind.Postgres
            ? $"Host=localhost;Database={context.RootNamespace.ToLowerInvariant()};Username=postgres;Password=postgres"
            : $"Server=localhost,1433;Database={context.RootNamespace};User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True";
        var useCall = _kind == EfCoreProviderKind.Postgres
            ? $"optionsBuilder.UseNpgsql(\"{localConnectionString}\")"
            : $"optionsBuilder.UseSqlServer(\"{localConnectionString}\")";

        return $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Design;
        using {{context.Infrastructure.RootNamespace}};

        namespace {{context.Infrastructure.RootNamespace}}.Persistence;

        /// <summary>
        /// Design-time factory so `dotnet ef migrations add`/`database update` can create a
        /// {{dbContextName}} without the app's runtime DI container. Uses the local development
        /// connection string; pass --connection to target a different database.
        /// </summary>
        public sealed class {{dbContextName}}Factory : IDesignTimeDbContextFactory<{{dbContextName}}>
        {
            public {{dbContextName}} CreateDbContext(string[] args)
            {
                var optionsBuilder = new DbContextOptionsBuilder<{{dbContextName}}>();
                {{useCall}};
                return new {{dbContextName}}(optionsBuilder.Options);
            }
        }
        """;
    }

    private static string RenderCreateBody(EntityModel entity, string resultName, string dbSetName)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = new {entity.Name}");
        sb.AppendLine("{");
        sb.AppendLine("    Id = Guid.NewGuid(),");
        foreach (var field in entity.Fields)
        {
            sb.AppendLine($"    {field.Name} = message.{field.Name},");
        }

        sb.AppendLine("};");
        sb.AppendLine($"dbContext.{dbSetName}.Add(entity);");
        sb.AppendLine("await dbContext.SaveChangesAsync(cancellationToken);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(entity.Id));");
        return sb.ToString();
    }

    private static string RenderUpdateBody(EntityModel entity, string resultName, string dbSetName)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = await dbContext.{dbSetName}.FindAsync(new object[] {{ message.Id }}, cancellationToken);");
        sb.AppendLine("if (entity is null)");
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        foreach (var field in entity.Fields)
        {
            sb.AppendLine($"entity.{field.Name} = message.{field.Name};");
        }

        sb.AppendLine("await dbContext.SaveChangesAsync(cancellationToken);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(entity.Id));");
        return sb.ToString();
    }

    private static string RenderDeleteBody(EntityModel entity, string resultName, string dbSetName)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = await dbContext.{dbSetName}.FindAsync(new object[] {{ message.Id }}, cancellationToken);");
        sb.AppendLine("if (entity is null)");
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine($"dbContext.{dbSetName}.Remove(entity);");
        sb.AppendLine("await dbContext.SaveChangesAsync(cancellationToken);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(message.Id));");
        return sb.ToString();
    }

    private static string RenderGetByIdBody(EntityModel entity, string resultName, string dbSetName)
    {
        var args = string.Join(", ", new[] { "entity.Id" }.Concat(entity.Fields.Select(f => $"entity.{f.Name}")));
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = await dbContext.{dbSetName}.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);");
        sb.AppendLine("if (entity is null)");
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.Append($"return Result<{resultName}>.Success(new {resultName}({args}));");
        return sb.ToString();
    }

    private static string RenderGetAllBody(EntityModel entity, string resultName, string dbSetName)
    {
        var args = string.Join(", ", new[] { "entity.Id" }.Concat(entity.Fields.Select(f => $"entity.{f.Name}")));
        var sb = new StringBuilder();
        sb.AppendLine($"var entities = await dbContext.{dbSetName}.AsNoTracking().ToListAsync(cancellationToken);");
        sb.Append($"return Result<IReadOnlyList<{resultName}>>.Success(entities.Select(entity => new {resultName}({args})).ToList());");
        return sb.ToString();
    }

    private static string RenderGetAllPagedBody(EntityModel entity, string resultName, string dbSetName)
    {
        var args = string.Join(", ", new[] { "entity.Id" }.Concat(entity.Fields.Select(f => $"entity.{f.Name}")));
        var sb = new StringBuilder();
        sb.AppendLine("var page = message.Page <= 0 ? 1 : message.Page;");
        // Capped, not just defaulted: an unbounded ?pageSize= is a resource-exhaustion vector.
        sb.AppendLine("var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);");
        sb.AppendLine($"var totalCount = await dbContext.{dbSetName}.LongCountAsync(cancellationToken);");
        sb.AppendLine($"var entities = await dbContext.{dbSetName}.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);");
        sb.AppendLine($"var items = entities.Select(entity => new {resultName}({args})).ToList();");
        sb.Append($"return Result<PagedResult<{resultName}>>.Success(new PagedResult<{resultName}>(items, page, pageSize, totalCount));");
        return sb.ToString();
    }
}
