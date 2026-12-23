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
/// Handlers get a DbContext <b>factory</b> injected (Mediator via constructor, Wolverine via an
/// extra static-method parameter) and open one short-lived context per message. The context always
/// takes the request context (<c>IUserContext</c>), so every save records the user and correlation
/// id (docs/plans/013). Bodies do straightforward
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
        var entityPath = $"{context.Domain.ProjectRoot}/Entities/{entity.Name}.cs";
        var configPath = $"{context.Infrastructure.ProjectRoot}/Configurations/{entity.Name}Configuration.cs";

        return new[]
        {
            new GeneratedFile(entityPath, EntityFiles.RenderClass(context, EntityNamespace(context, feature), entity)),
            new GeneratedFile(configPath, RenderEntityConfiguration(context, feature, entity)),
        };
    }

    public IReadOnlyList<GeneratedFile> GenerateSolutionPersistence(GenerationContext context, IReadOnlyList<EntityReference> entities, DatabaseApplyMode applyMode)
    {
        // Always emits the DbContext (even with zero DbSets) rather than only once an entity
        // exists: the generated AddInfrastructure references this type unconditionally as soon as
        // EF Core persistence is configured, so the freshly scaffolded solution (before the first
        // `generate`) needs it to already exist and compile.
        var files = new List<GeneratedFile>(EntityFiles.Common(context))
        {
            new($"{context.Infrastructure.ProjectRoot}/{DbContextName(context)}.cs", RenderDbContext(context, entities)),
            new($"{context.Infrastructure.ProjectRoot}/DatabaseSchemaCheck.cs", RenderDatabaseSchemaCheck(context)),
            new($"{context.Infrastructure.ProjectRoot}/DatabaseHealthCheck.cs", RenderDatabaseHealthCheck(context)),
            new($"{context.Infrastructure.ProjectRoot}/PersistenceRegistration.cs", RenderAddPersistence(context, applyMode)),
        };

        // With a Migrations project, that project has both.
        if (context.MigrationsProjectRoot is null)
        {
            files.Add(new($"{context.Infrastructure.ProjectRoot}/Persistence/{DbContextName(context)}Factory.cs", RenderDbContextFactory(context)));
            files.Add(new($"{context.Infrastructure.ProjectRoot}/DatabaseInitializer.cs", RenderDatabaseInitializer(context)));
        }

        if (context.HasSeparateInfrastructure)
        {
            files.Add(new GeneratedFile(
                $"{context.Application.ProjectRoot}/Persistence/{DbContextInterfaceName(context)}.cs",
                RenderDbContextInterface(context, entities)));
            files.Add(new GeneratedFile(
                $"{context.Application.ProjectRoot}/Persistence/{FactoryTypeName(context)}.cs",
                RenderFactoryInterface(context)));
            files.Add(new GeneratedFile(
                $"{context.Infrastructure.ProjectRoot}/Persistence/RequestDbContextFactory.cs",
                RenderRequestFactory(context)));
        }

        return files;
    }

    public HandlerBinding BindBespokeHandler(GenerationContext context, FeatureModel feature) =>
        Bind(context, feature, HandlerBinding.Stub);

    private static HandlerBinding Bind(GenerationContext context, FeatureModel feature, string body) =>
        new(body, FactoryTypeName(context), "dbContextFactory", HandlerUsings(context, feature), factory => $"await using var dbContext = await {factory}.CreateDbContextAsync(cancellationToken);")
        {
            EntityAliases = EntityAliases.For(context, feature, EntityNamespace(context, feature), body),
        };

    public HandlerBinding BindCommandHandler(GenerationContext context, FeatureModel feature, EntityModel entity, CommandModel command)
    {
        var resultName = $"{command.Name}Result";
        var dbSetName = NamingConventions.Pluralize(entity.Name);

        var links = EntityLinks.TargetChecks(context, feature, entity, resultName, (target, id) =>
            $"!await dbContext.{NamingConventions.Pluralize(target.Name)}.AnyAsync(x => x.Id == {id}, cancellationToken)")
            + UniqueFields.Checks(entity, command.Kind, resultName, match => $"await dbContext.{dbSetName}.AnyAsync({match}, cancellationToken)")
            + NoOverlap.Checks(entity, command.Kind, resultName, match => $"await dbContext.{dbSetName}.AsNoTracking().Where({match}).FirstOrDefaultAsync(cancellationToken)");
        var usages = EntityLinks.UsageChecks(context, feature, entity, resultName, (user, field) =>
            $"await dbContext.{NamingConventions.Pluralize(user.Name)}{(EntityBehaviours.IsSoftDeleted(user) ? ".IgnoreQueryFilters()" : string.Empty)}.AnyAsync(x => x.{field.Name} == message.Id, cancellationToken)");

        var body = command.Kind switch
        {
            CommandKind.Create => RenderCreateBody(entity, resultName, dbSetName, links),
            CommandKind.Update => RenderUpdateBody(entity, resultName, dbSetName, links),
            CommandKind.Delete => RenderDeleteBody(entity, resultName, dbSetName, usages),
            _ => "throw new NotImplementedException();",
        };

        if (entity.NoOverlap is not null && command.Kind is CommandKind.Create or CommandKind.Update && _kind == EfCoreProviderKind.SqlServer)
        {
            body = LockedForNoOverlap(entity, body);
        }

        return Bind(context, feature, body);
    }

    /// <summary>
    /// SQL Server has no exclusion constraint, so a noOverlap check and its save run inside the DbContext's
    /// <c>RunLockedAsync</c>: one transaction holding an application lock on the group (<c>Booking:&lt;MachineId&gt;</c>),
    /// so a second request for the same group waits, then sees the first one's row (docs/plans/022).
    /// </summary>
    private static string LockedForNoOverlap(EntityModel entity, string body)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// noOverlap: the check and the save hold a lock on the group until they commit.");
        sb.AppendLine($"return await dbContext.RunLockedAsync({NoOverlap.LockKey(entity)}, async () =>");
        sb.AppendLine("{");
        sb.AppendLine(string.Join("\n", body.TrimEnd().Split('\n').Select(line => line.Length == 0 ? line : "    " + line)));
        sb.Append("}, cancellationToken);");
        return sb.ToString();
    }

    /// <summary>The DbContext member <see cref="LockedForNoOverlap"/> calls; only SQL Server with a noOverlap entity has it.</summary>
    private bool NeedsRunLocked(IReadOnlyList<EntityReference> entities) =>
        _kind == EfCoreProviderKind.SqlServer && entities.Any(e => e.Entity.NoOverlap is not null);

    public HandlerBinding BindQueryHandler(GenerationContext context, FeatureModel feature, EntityModel entity, QueryModel query)
    {
        var resultName = $"{query.Name}Result";
        var dbSetName = NamingConventions.Pluralize(entity.Name);

        var body = query.IsPaged
            ? RenderGetAllPagedBody(entity, resultName, dbSetName, ListFilters.For(entity, query))
            : query.IsCollection
                ? RenderGetAllBody(entity, resultName, dbSetName)
                : RenderGetByIdBody(entity, resultName, dbSetName);

        return Bind(context, feature, body);
    }

    private string RenderAddPersistence(GenerationContext context, DatabaseApplyMode applyMode)
    {
        var dbContextName = DbContextName(context);
        // EnableRetryOnFailure: standard production resilience against transient DB faults.
        var useCall = _kind == EfCoreProviderKind.Postgres
            ? "options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure())"
            : "options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())";

        var usings = new List<string>
        {
            "Microsoft.EntityFrameworkCore",
            "Microsoft.Extensions.Configuration",
            "Microsoft.Extensions.DependencyInjection",
        };
        if (context.HasSeparateInfrastructure)
        {
            usings.Add($"{context.Application.RootNamespace}.Persistence");
            usings.Add($"{context.Infrastructure.RootNamespace}.Persistence");
        }

        var lines = new List<string>
        {
            "        var connectionString = configuration.GetConnectionString(\"Default\");",
            "        if (string.IsNullOrWhiteSpace(connectionString))",
            "        {",
            "            throw new InvalidOperationException(\"No database connection string: set the ConnectionStrings__Default environment variable. In Development, appsettings.Development.json has one.\");",
            "        }",
            string.Empty,
            // Scoped, because the context's constructor takes the scoped IUserContext.
            $"        services.AddDbContextFactory<{dbContextName}>(options => {useCall}, ServiceLifetime.Scoped);",
        };
        if (context.HasSeparateInfrastructure)
        {
            lines.Add($"        services.AddScoped<{FactoryTypeName(context)}, RequestDbContextFactory>();");
        }

        // Only "on-startup" registers the hosted service that migrates/EnsureCreates automatically
        // at process start (docs/requirements/003-improvements.md §9, §11) — "manual" and
        // "on-generate" apply schema changes explicitly instead (a developer running migrations by
        // hand, or `generate` itself shelling out to `dotnet ef database update`), so a stray
        // deploy never mutates a shared database without the operator asking for it.
        // With a Migrations project, only that one applies them, and the app checks that it has.
        if (context.MigrationsProjectRoot is not null)
        {
            lines.Add("        services.AddHostedService<DatabaseSchemaCheck>();");
        }
        else if (applyMode == DatabaseApplyMode.OnStartup)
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
        /// Everything EF Core persistence registers: the DbContext factory (with connection resilience),
        /// the Application-owned factory interface (Clean Architecture), {{(context.MigrationsProjectRoot is null ? "a startup schema\n        /// initializer (only when database.applyMode is \"on-startup\"), and" : "a check at startup that the\n        /// Migrations project has run, and")}} a database readiness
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
                var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<{{DbContextName(context)}}>>();
                await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);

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
                        // The tables exist from an earlier start; the check below says if they are out of date.
                    }
                }

                await DatabaseSchemaCheck.EnsureUpToDateAsync(dbContext, cancellationToken);
            }

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
        """;

    private static string RenderDatabaseSchemaCheck(GenerationContext context)
    {
        var remedy = context.MigrationsProjectRoot is { } migrations
            ? $"Run: dotnet run --project {migrations}"
            : "Update it with an EF Core migration (dotnet ef migrations add).";
        return $$"""
        using System.Data;
        using System.Data.Common;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Infrastructure;
        using Microsoft.EntityFrameworkCore.Storage;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>
        /// Stops the app from starting on a database without the tables and columns it needs, instead of
        /// failing on the first request. Changes nothing. A database that can't be reached doesn't stop
        /// it: the readiness health check reports that.
        /// </summary>
        public sealed class DatabaseSchemaCheck : IHostedLifecycleService
        {
            private readonly IServiceProvider _services;

            public DatabaseSchemaCheck(IServiceProvider services)
            {
                _services = services;
            }

            public async Task StartingAsync(CancellationToken cancellationToken)
            {
                using var scope = _services.CreateScope();
                var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<{{DbContextName(context)}}>>();
                await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
                await EnsureUpToDateAsync(dbContext, cancellationToken);
            }

            public static async Task EnsureUpToDateAsync(DbContext dbContext, CancellationToken cancellationToken)
            {
                if (!await CanConnectNowAsync(dbContext, cancellationToken))
                {
                    return;
                }

                var sql = dbContext.GetService<ISqlGenerationHelper>();
                foreach (var table in dbContext.Model.GetRelationalModel().Tables)
                {
                    await using var command = dbContext.Database.GetDbConnection().CreateCommand();
                    command.CommandText = $"SELECT {string.Join(", ", table.Columns.Select(column => sql.DelimitIdentifier(column.Name)))} FROM {sql.DelimitIdentifier(table.Name, table.Schema)} WHERE 1 = 0";
                    try
                    {
                        await command.ExecuteNonQueryAsync(cancellationToken);
                    }
                    catch (DbException exception)
                    {
                        throw new InvalidOperationException($"The database is out of date. {{remedy}} ({exception.Message})", exception);
                    }
                }
            }

            public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            /// <summary>
            /// Whether the database answers now: one try, leaving its connection open. Not
            /// Database.CanConnectAsync, which goes through the connection resilience and retries for about
            /// a minute when nothing is listening; that held up every start (and test) without a database.
            /// </summary>
            public static async Task<bool> CanConnectNowAsync(DbContext dbContext, CancellationToken cancellationToken)
            {
                var connection = dbContext.Database.GetDbConnection();
                if (connection.State == ConnectionState.Open)
                {
                    return true;
                }

                try
                {
                    await connection.OpenAsync(cancellationToken);
                    return true;
                }
                catch (DbException)
                {
                    return false;
                }
            }

            public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
        """;
    }

    private static string RenderDatabaseHealthCheck(GenerationContext context) =>
        $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.Diagnostics.HealthChecks;

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>Readiness check: reports Unhealthy until the database is reachable (one try per check, no retries).</summary>
        public sealed class DatabaseHealthCheck : IHealthCheck
        {
            private readonly IDbContextFactory<{{DbContextName(context)}}> _dbContextFactory;

            public DatabaseHealthCheck(IDbContextFactory<{{DbContextName(context)}}> dbContextFactory)
            {
                _dbContextFactory = dbContextFactory;
            }

            public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
            {
                await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
                return await DatabaseSchemaCheck.CanConnectNowAsync(dbContext, cancellationToken)
                    ? HealthCheckResult.Healthy()
                    : HealthCheckResult.Unhealthy("The database is not reachable.");
            }
        }
        """;

    private static string DbContextName(GenerationContext context) => $"{context.RootNamespace}DbContext";

    private static string DbContextInterfaceName(GenerationContext context) => $"I{context.RootNamespace}DbContext";

    // Handlers get a factory, never a context. Vertical slice: EF Core's own IDbContextFactory<T>.
    // Clean Architecture: T would be Infrastructure's concrete type, so Application owns an interface.
    private static string FactoryTypeName(GenerationContext context) =>
        context.HasSeparateInfrastructure ? $"{DbContextInterfaceName(context)}Factory" : $"IDbContextFactory<{DbContextName(context)}>";

    private static List<string> HandlerUsings(GenerationContext context, FeatureModel feature)
    {
        var usings = new List<string>
        {
            context.HasSeparateInfrastructure ? $"{context.Application.RootNamespace}.Persistence" : context.Infrastructure.RootNamespace,
            $"{context.Application.RootNamespace}.Common.Results",
            "Microsoft.EntityFrameworkCore",
        };

        // Nothing declares the entity namespace until the solution has an entity.
        if (feature.Entities.Count > 0 || context.Entities.Count > 0)
        {
            usings.Add(EntityNamespace(context, feature));
        }

        return usings;
    }

    /// <summary>Where a feature's entity classes live: Entities under the feature's module, if any.</summary>
    private static string EntityNamespace(GenerationContext context, FeatureModel feature) =>
        $"{context.Domain.RootNamespace}.Entities";

    /// <summary>One using per distinct entity namespace (modules each have their own).</summary>
    private static IEnumerable<string> EntityNamespaces(GenerationContext context, IReadOnlyList<EntityReference> entities) =>
        entities.Select(e => EntityNamespace(context, e.Feature)).Distinct().OrderBy(n => n, StringComparer.Ordinal);

    /// <summary>
    /// No table or schema mapping: every table, whatever its module, goes in the database's default
    /// schema (public on PostgreSQL). Entity names are unique in a solution, so tables can't clash.
    /// The region comes last, so hand-written configuration can override what the spec gives.
    /// </summary>
    private string RenderEntityConfiguration(GenerationContext context, FeatureModel feature, EntityModel entity)
    {
        var softDelete = EntityBehaviours.IsSoftDeleted(entity) ? "\n        builder.HasQueryFilter(x => !x.IsDeleted);" : string.Empty;
        // The column default is only for rows from before the field was added: without it a migration would
        // give a required enum '', which can't be read. New rows always send their own value.
        // A string's MaximumLength sizes its column: varchar(n) on PostgreSQL, nvarchar(n) on SQL Server (gap 14).
        var columns = string.Concat(entity.Fields.Where(f => f.Values is not null || f.Default is not null || ColumnSizes.MaxLength(f) is not null).Select(f =>
            $"\n        builder.Property(x => x.{f.Name}){(f.Values is null ? string.Empty : ".HasConversion<string>()")}{(ColumnSizes.MaxLength(f) is { } size ? $".HasMaxLength({size})" : string.Empty)}{(FieldDefaults.InitialValue(f) is { } initial ? $".HasDefaultValue({initial}).ValueGeneratedNever()" : string.Empty)};"));
        var foreignKeys = string.Concat(entity.Fields.Where(f => f.References is not null).Select(f =>
            $"\n        builder.HasOne<{f.References}>().WithMany().HasForeignKey(x => x.{f.Name}).OnDelete(DeleteBehavior.Restrict);"));
        var uniqueIndexes = string.Concat(entity.Fields.Where(f => f.Unique).Select(f =>
            $"\n        builder.HasIndex(x => x.{f.Name}).IsUnique(){UniqueIndexFilter(entity, f)};"))
            // index: true. A unique field has its index already, and EF Core indexes a foreign key by itself.
            + string.Concat(entity.Fields.Where(f => f.Index && !f.Unique && f.References is null).Select(f =>
                $"\n        builder.HasIndex(x => x.{f.Name});"))
            + NoOverlapIndex(entity);
        return $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Metadata.Builders;
        using {{EntityNamespace(context, feature)}};

        namespace {{context.Infrastructure.RootNamespace}}.Configurations;

        public sealed class {{entity.Name}}Configuration : IEntityTypeConfiguration<{{entity.Name}}>
        {
            public void Configure(EntityTypeBuilder<{{entity.Name}}> builder)
            {
                builder.HasKey(x => x.Id);{{softDelete}}{{columns}}{{foreignKeys}}{{uniqueIndexes}}

                // Your own indexes and constraints. Kept when the solution is regenerated:
                // <architect:region name="configuration">
                // </architect:region>
            }
        }
        """;
    }

    /// <summary>
    /// noOverlap (docs/plans/022). On PostgreSQL an index under the name of the exclusion constraint, which `apply`
    /// turns into that constraint in the migration (EF Core has no exclusion constraints of its own); on SQL
    /// Server a plain index for the overlap check.
    /// </summary>
    private string NoOverlapIndex(EntityModel entity)
    {
        if (entity.NoOverlap is not { } rule)
        {
            return string.Empty;
        }

        var columns = string.Join(", ", NoOverlap.IndexColumns(rule).Select(c => $"x.{c}"));
        return _kind == EfCoreProviderKind.Postgres
            ? $"\n        builder.HasIndex(x => new {{ {columns} }}).HasDatabaseName(\"{NoOverlap.IndexName(entity)}\"); // noOverlap: the migration makes this an exclusion constraint"
            : $"\n        builder.HasIndex(x => new {{ {columns} }}); // noOverlap: for the overlap check";
    }

    /// <summary>
    /// Leaves soft-deleted rows out of a unique index. SQL Server allows only one NULL in one; EF Core
    /// filters those out by itself, but not when there is a filter already.
    /// </summary>
    private string UniqueIndexFilter(EntityModel entity, FieldModel field)
    {
        if (!EntityBehaviours.IsSoftDeleted(entity))
        {
            return string.Empty;
        }

        return _kind == EfCoreProviderKind.Postgres
            ? ".HasFilter(\"NOT \\\"IsDeleted\\\"\")"
            : $".HasFilter(\"[IsDeleted] = 0{(field.Type.EndsWith('?') ? $" AND [{field.Name}] IS NOT NULL" : string.Empty)}\")";
    }

    private string RenderDbContextInterface(GenerationContext context, IReadOnlyList<EntityReference> entities)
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
        sb.AppendLine($"public interface {DbContextInterfaceName(context)} : IAsyncDisposable");
        sb.AppendLine("{");

        foreach (var reference in entities.DistinctBy(e => e.Entity.Name))
        {
            var dbSetName = NamingConventions.Pluralize(reference.Entity.Name);
            sb.AppendLine($"    DbSet<{reference.Entity.Name}> {dbSetName} {{ get; }}");
        }

        sb.AppendLine();
        sb.AppendLine("    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);");
        if (NeedsRunLocked(entities))
        {
            sb.AppendLine();
            sb.AppendLine("    /// <summary>Runs <paramref name=\"work\"/> in one transaction holding an exclusive lock on <paramref name=\"key\"/> (noOverlap).</summary>");
            sb.AppendLine("    Task<T> RunLockedAsync<T>(string key, Func<Task<T>> work, CancellationToken cancellationToken = default);");
        }

        sb.Append('}');
        return sb.ToString();
    }

    private static string RenderFactoryInterface(GenerationContext context) =>
        $$"""
        namespace {{context.Application.RootNamespace}}.Persistence;

        /// <summary>
        /// Opens a short-lived {{DbContextInterfaceName(context)}} that carries the current request's user and
        /// correlation id. Handlers take this, never a context: open one with <c>await using</c>, use it, let it go.
        /// </summary>
        public interface {{FactoryTypeName(context)}}
        {
            Task<{{DbContextInterfaceName(context)}}> CreateDbContextAsync(CancellationToken cancellationToken = default);
        }
        """;

    private static string RenderRequestFactory(GenerationContext context) =>
        $$"""
        using Microsoft.EntityFrameworkCore;
        using {{context.Application.RootNamespace}}.Persistence;

        namespace {{context.Infrastructure.RootNamespace}}.Persistence;

        /// <summary>Hands Application its DbContext interface from EF Core's own factory.</summary>
        public sealed class RequestDbContextFactory : {{FactoryTypeName(context)}}
        {
            private readonly IDbContextFactory<{{DbContextName(context)}}> _dbContextFactory;

            public RequestDbContextFactory(IDbContextFactory<{{DbContextName(context)}}> dbContextFactory)
            {
                _dbContextFactory = dbContextFactory;
            }

            public async Task<{{DbContextInterfaceName(context)}}> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
                await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        }
        """;

    private string RenderDbContext(GenerationContext context, IReadOnlyList<EntityReference> entities)
    {
        var dbContextName = DbContextName(context);
        var sb = new StringBuilder();
        sb.AppendLine("using Microsoft.EntityFrameworkCore;");
        if (_kind == EfCoreProviderKind.Postgres)
        {
            sb.AppendLine("using Microsoft.EntityFrameworkCore.Storage.ValueConversion;");
        }

        sb.AppendLine($"using {context.Application.RootNamespace}.Common.Abstractions;");
        sb.AppendLine($"using {context.Domain.RootNamespace}.Common;");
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
        sb.AppendLine($$"""
                private readonly IUserContext _userContext;
                private readonly IDateTimeProvider _clock;

                /// <summary>Created through the DbContext factory, which always supplies the current request's context.</summary>
                public {{dbContextName}}(DbContextOptions<{{dbContextName}}> options, IUserContext userContext, IDateTimeProvider clock)
                    : base(options)
                {
                    _userContext = userContext;
                    _clock = clock;
                }
            """);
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
        sb.AppendLine();
        if (_kind == EfCoreProviderKind.Postgres)
        {
            sb.AppendLine("""
                    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
                    {
                        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcConverter>();
                    }

                    /// <summary>PostgreSQL stores a moment, not an offset, and Npgsql refuses any offset but UTC. The moment stays the same.</summary>
                    private sealed class UtcConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
                    {
                        public UtcConverter()
                            : base(value => value.ToUniversalTime(), value => value)
                        {
                        }
                    }
                """);
            sb.AppendLine();
        }

        if (NeedsRunLocked(entities))
        {
            sb.AppendLine("""
                    /// <summary>
                    /// Runs <paramref name="work"/> in one transaction that holds an exclusive application lock on
                    /// <paramref name="key"/> until it commits, so two requests for the same key take turns (noOverlap).
                    /// Through the execution strategy, which retries the whole unit after a transient failure.
                    /// </summary>
                    public Task<T> RunLockedAsync<T>(string key, Func<Task<T>> work, CancellationToken cancellationToken = default) =>
                        Database.CreateExecutionStrategy().ExecuteAsync(async () =>
                        {
                            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
                            await Database.ExecuteSqlAsync(
                                $"DECLARE @result int; EXEC @result = sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000; IF @result < 0 THROW 50000, 'Timed out waiting for another request on the same period.', 1;",
                                cancellationToken);
                            var result = await work();
                            await transaction.CommitAsync(cancellationToken);
                            return result;
                        });
                """);
            sb.AppendLine();
        }

        sb.AppendLine("""
                public override int SaveChanges(bool acceptAllChangesOnSuccess)
                {
                    StampEntities();
                    return base.SaveChanges(acceptAllChangesOnSuccess);
                }

                public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
                {
                    StampEntities();
                    return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
                }

                /// <summary>Audit fields, correlation id and soft delete for every entity that has them.</summary>
                private void StampEntities()
                {
                    foreach (var entry in ChangeTracker.Entries().ToList())
                    {
                        if (entry is { State: EntityState.Deleted, Entity: ISoftDelete deleted })
                        {
                            entry.State = EntityState.Unchanged;
                            deleted.IsDeleted = true;
                            entry.DetectChanges();
                        }

                        if (entry.State is EntityState.Added or EntityState.Modified)
                        {
                            EntityStamp.Apply(entry.Entity, entry.State == EntityState.Added, _clock.UtcNow, _userContext.UserId, _userContext.CorrelationId);
                        }
                    }
                }
            """);
        sb.Append('}');
        return sb.ToString();
    }

    /// <summary>
    /// Lets EF Core tooling create a <c>DbContext</c> without going through the app's runtime DI
    /// container (docs/requirements/003-improvements.md §10.2) — without this, `dotnet ef
    /// migrations add`/`database update` fail trying to resolve `DbContextOptions&lt;T&gt;` from a
    /// container that only exists once `WebApplication.CreateBuilder` runs. The connection
    /// string is read from the environment, never written into the code.
    /// </summary>
    private string RenderDbContextFactory(GenerationContext context)
    {
        var dbContextName = DbContextName(context);
        var useCall = $"optionsBuilder.{(_kind == EfCoreProviderKind.Postgres ? "UseNpgsql" : "UseSqlServer")}(Environment.GetEnvironmentVariable(\"ConnectionStrings__Default\"))";

        return $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Design;
        using {{context.Infrastructure.RootNamespace}};

        namespace {{context.Infrastructure.RootNamespace}}.Persistence;

        /// <summary>
        /// Design-time factory so `dotnet ef migrations add`/`database update` can create a
        /// {{dbContextName}} without the app's runtime DI container. The connection string comes from the
        /// ConnectionStrings__Default environment variable (adding a migration doesn't need one), or --connection.
        /// </summary>
        public sealed class {{dbContextName}}Factory : IDesignTimeDbContextFactory<{{dbContextName}}>
        {
            public {{dbContextName}} CreateDbContext(string[] args)
            {
                var optionsBuilder = new DbContextOptionsBuilder<{{dbContextName}}>();
                {{useCall}};
                return new {{dbContextName}}(optionsBuilder.Options, userContext: null!, clock: null!); // the tooling never saves entities
            }
        }
        """;
    }

    private static string RenderCreateBody(EntityModel entity, string resultName, string dbSetName, string links)
    {
        var sb = new StringBuilder();
        sb.Append(links);
        sb.AppendLine($"var entity = new {entity.Name}");
        sb.AppendLine("{");
        sb.AppendLine("    Id = Guid.NewGuid(),");
        foreach (var field in entity.Fields.Where(f => !f.ReadOnly))
        {
            sb.AppendLine($"    {field.Name} = message.{field.Name},");
        }

        sb.AppendLine("};");
        sb.AppendLine($"dbContext.{dbSetName}.Add(entity);");
        sb.AppendLine("await dbContext.SaveChangesAsync(cancellationToken);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(entity.Id));");
        return sb.ToString();
    }

    private static string RenderUpdateBody(EntityModel entity, string resultName, string dbSetName, string links)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = await dbContext.{dbSetName}.FindAsync(new object[] {{ message.Id }}, cancellationToken);");
        sb.AppendLine("if (entity is null)");
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.Append(links);
        foreach (var field in entity.Fields.Where(f => !f.ReadOnly))
        {
            sb.AppendLine($"entity.{field.Name} = message.{field.Name};");
        }

        sb.AppendLine("await dbContext.SaveChangesAsync(cancellationToken);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(entity.Id));");
        return sb.ToString();
    }

    private static string RenderDeleteBody(EntityModel entity, string resultName, string dbSetName, string usages)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = await dbContext.{dbSetName}.FindAsync(new object[] {{ message.Id }}, cancellationToken);");
        sb.AppendLine("if (entity is null)");
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.Append(usages);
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

    private static string RenderGetAllPagedBody(EntityModel entity, string resultName, string dbSetName, IReadOnlyList<FieldModel> filters)
    {
        var args = string.Join(", ", new[] { "entity.Id" }.Concat(entity.Fields.Select(f => $"entity.{f.Name}")));
        var sb = new StringBuilder();
        sb.AppendLine("var page = message.Page <= 0 ? 1 : message.Page;");
        // Capped, not just defaulted: an unbounded ?pageSize= is a resource-exhaustion vector.
        sb.AppendLine("var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);");
        if (filters.Count == 0)
        {
            sb.AppendLine($"var totalCount = await dbContext.{dbSetName}.LongCountAsync(cancellationToken);");
            sb.AppendLine($"var entities = await dbContext.{dbSetName}.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);");
        }
        else
        {
            sb.AppendLine($"var query = dbContext.{dbSetName}.AsNoTracking();");
            sb.Append(ListFilters.Apply(filters, "query"));
            sb.AppendLine("var totalCount = await query.LongCountAsync(cancellationToken);");
            sb.AppendLine("var entities = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);");
        }

        sb.AppendLine($"var items = entities.Select(entity => new {resultName}({args})).ToList();");
        sb.Append($"return Result<PagedResult<{resultName}>>.Success(new PagedResult<{resultName}>(items, page, pageSize, totalCount));");
        return sb.ToString();
    }
}
