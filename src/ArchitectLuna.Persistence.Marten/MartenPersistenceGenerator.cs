using System.Text;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;

namespace ArchitectLuna.Persistence.Marten;

/// <summary>
/// Marten persistence for entity-backed CRUD handlers. Marten is a Postgres-native document
/// database, so there is no separate mapping/configuration step and no DbContext-equivalent
/// aggregate file — each entity is just a document class (inheriting the scaffolded
/// <c>BaseEntity</c>, whose Guid "Id" property Marten auto-detects as the document identity).
/// Document classes go under <see cref="GenerationContext.Domain"/>/Documents; for vertical slice
/// that's a "Persistence" subfolder of the API project (byte-identical to pre-multi-root output),
/// for Clean Architecture it's the Domain project itself.
///
/// Handlers get the generated <c>DocumentSessionFactory</c> injected (Mediator via constructor,
/// Wolverine via an extra static-method parameter) and open one short-lived session per message,
/// which always carries the request context (docs/plans/013). Bodies do straightforward Store/Load/Delete/Query calls — no
/// repository layer, matching the tool's "simplistic" generated-code philosophy — and return
/// <c>Result&lt;T&gt;</c> outcomes (NotFound as an explicit failure, never an exception for a
/// normal business outcome). IDocumentSession also implements IQuerySession, so the same single
/// dependency covers both commands and queries. It's already an interface owned by Marten, so
/// unlike EF Core's DbContext there's no need to generate an abstraction for Clean Architecture's
/// Application→Infrastructure dependency rule.
/// </summary>
public sealed class MartenPersistenceGenerator : IPersistenceGenerator
{
    public string Name => "marten";

    // Marten covers the store; the HealthChecks abstractions are needed because — under Clean
    // Architecture — the generated MartenHealthCheck (IHealthCheck) lives in the Infrastructure
    // class library, which doesn't get them from the web framework. (Marten brings the hosting
    // abstractions its own ApplyAllDatabaseChangesOnStartup hosted service needs.)
    public IReadOnlyList<string> RequiredPackages { get; } = new[] { "Marten", "Microsoft.Extensions.Diagnostics.HealthChecks" };

    // Handler bodies (session.Store/Load/Query/SaveChangesAsync, IDocumentSession) live in the
    // Application project, so it needs the same single package Infrastructure does — Marten has no
    // separate "abstractions-only" package the way EF Core does.
    public IReadOnlyList<string> ApplicationRequiredPackages { get; } = new[] { "Marten" };

    public IReadOnlyList<GeneratedFile> GenerateEntityPersistence(GenerationContext context, FeatureModel feature, EntityModel entity)
    {
        var documentPath = $"{context.Domain.ProjectRoot}/Documents/{entity.Name}.cs";
        return new[] { new GeneratedFile(documentPath, EntityFiles.RenderClass(context, DocumentNamespace(context, feature), entity)) };
    }

    public IReadOnlyList<GeneratedFile> GenerateSolutionPersistence(GenerationContext context, IReadOnlyList<EntityReference> entities, DatabaseApplyMode applyMode)
    {
        var files = new List<GeneratedFile>(EntityFiles.Common(context))
        {
            new GeneratedFile($"{context.Application.ProjectRoot}/Persistence/DocumentSessionFactory.cs", RenderSessionFactory(context)),
            new GeneratedFile($"{context.Infrastructure.ProjectRoot}/MartenHealthCheck.cs", RenderMartenHealthCheck(context)),
            new GeneratedFile($"{context.Infrastructure.ProjectRoot}/PersistenceRegistration.cs", RenderAddPersistence(context, entities, applyMode)),
        };
        if (context.MigrationsProjectRoot is { } migrations)
        {
            files.Add(new GeneratedFile($"{context.Infrastructure.ProjectRoot}/DatabaseSchemaCheck.cs", RenderSchemaCheck(context, migrations)));
        }

        return files;
    }

    public HandlerBinding BindBespokeHandler(GenerationContext context, FeatureModel feature) =>
        Bind(context, feature, HandlerBinding.Stub);

    private static HandlerBinding Bind(GenerationContext context, FeatureModel feature, string body) =>
        new(body, "DocumentSessionFactory", "sessionFactory", HandlerUsings(context, feature), factory => $"await using var session = {factory}.CreateSession();")
        {
            EntityAliases = EntityAliases.For(context, feature, DocumentNamespace(context, feature), body),
        };

    public HandlerBinding BindCommandHandler(GenerationContext context, FeatureModel feature, EntityModel entity, CommandModel command)
    {
        var resultName = $"{command.Name}Result";

        var links = EntityLinks.TargetChecks(context, feature, entity, resultName, (target, id) =>
            $"await session.LoadAsync<{target.Name}>({id}, cancellationToken) {(EntityBehaviours.IsSoftDeleted(target) ? "is not { IsDeleted: false }" : "is null")}")
            + UniqueFields.Checks(entity, command.Kind, resultName, match => $"await session.Query<{entity.Name}>(){Filter(entity)}.AnyAsync({match}, cancellationToken)")
            + NoOverlap.Checks(entity, command.Kind, resultName, match => $"await session.Query<{entity.Name}>(){Filter(entity)}.Where({match}).FirstOrDefaultAsync(cancellationToken)");
        var usages = EntityLinks.UsageChecks(context, feature, entity, resultName, (user, field) =>
            $"await session.Query<{user.Name}>().AnyAsync(x => x.{field.Name} == message.Id, cancellationToken)");

        var body = command.Kind switch
        {
            CommandKind.Create => RenderCreateBody(entity, resultName, links),
            CommandKind.Update => RenderUpdateBody(entity, resultName, links),
            CommandKind.Delete => RenderDeleteBody(entity, resultName, usages),
            _ => "throw new NotImplementedException();",
        };

        if (entity.NoOverlap is not null && command.Kind is CommandKind.Create or CommandKind.Update)
        {
            // Documents have no exclusion constraint. A transaction-scoped advisory lock on the group, taken
            // before the check and released when SaveChangesAsync commits, makes overlapping requests take turns.
            body = "// noOverlap: the check and the save hold a lock on the group until they commit.\n"
                + "await session.BeginTransactionAsync(cancellationToken);\n"
                + $"await session.QueryAsync<int>(\"select 1 from pg_advisory_xact_lock(hashtextextended(?, 0))\", cancellationToken, {NoOverlap.LockKey(entity)});\n\n"
                + body;
        }

        return Bind(context, feature, body);
    }

    public HandlerBinding BindQueryHandler(GenerationContext context, FeatureModel feature, EntityModel entity, QueryModel query)
    {
        var resultName = $"{query.Name}Result";

        var body = query.IsPaged
            ? RenderGetAllPagedBody(entity, resultName, ListFilters.For(entity, query))
            : query.IsCollection
                ? RenderGetAllBody(entity, resultName)
                : RenderGetByIdBody(entity, resultName);

        return Bind(context, feature, body);
    }

    private static string RenderAddPersistence(GenerationContext context, IReadOnlyList<EntityReference> entities, DatabaseApplyMode applyMode)
    {
        var usings = new List<string>
        {
            "Marten",
            "Microsoft.Extensions.Configuration",
            "Microsoft.Extensions.DependencyInjection",
            $"{context.Application.RootNamespace}.Persistence",
        };
        usings.AddRange(entities.Select(e => DocumentNamespace(context, e.Feature)).Distinct().OrderBy(n => n, StringComparer.Ordinal));

        var registrations = entities
            .DistinctBy(e => e.Entity.Name)
            .Select(e => $"            options.RegisterDocumentType<{e.Entity.Name}>();")
            .Concat(entities.SelectMany(e => UniqueIndexes(e.Entity)))
            .Concat(entities.SelectMany(e => e.Entity.Fields.Where(f => f.Index && !f.Unique).Select(f => $"            options.Schema.For<{e.Entity.Name}>().Index(x => x.{f.Name});")))
            .ToList();
        if (context.EnumUsings.Count > 0)
        {
            // The enums write themselves as text; this makes queries compare text too.
            registrations.Insert(0, "            options.UseSystemTextJsonForSerialization(Weasel.Core.EnumStorage.AsString);");
        }

        var registrationBlock = registrations.Count > 0 ? "\n" + string.Join("\n", registrations) : string.Empty;

        // Fully qualified: StoreOptions.AutoCreateSchemaObjects is JasperFx.AutoCreate (moved out
        // of the Marten package itself in Marten 9.x), not Marten.AutoCreate — qualifying avoids
        // needing a "using JasperFx;" the caller may not otherwise have any reason to add.
        // manual/on-generate leave Marten's default (only creates schema objects that don't exist
        // yet, applied lazily on first use — no automatic startup mutation of a shared database);
        // on-startup additionally allows Marten to update existing schema objects and applies them
        // eagerly via ApplyAllDatabaseChangesOnStartup (docs/requirements/003-improvements.md §11).
        // With a Migrations project only that one changes the schema, in every mode.
        var hasMigrations = context.MigrationsProjectRoot is not null;
        var autoCreate = hasMigrations ? "JasperFx.AutoCreate.None" : applyMode == DatabaseApplyMode.OnStartup ? "JasperFx.AutoCreate.All" : "JasperFx.AutoCreate.CreateOrUpdate";
        var applyOnStartupCall = !hasMigrations && applyMode == DatabaseApplyMode.OnStartup ? ".ApplyAllDatabaseChangesOnStartup()" : string.Empty;

        // Wolverine on Marten (plan 012): Wolverine's durable inbox/outbox lives in this store.
        if (context.MessagingIntegration)
        {
            // Documents stay in public; without this Wolverine would put its own tables there too.
            applyOnStartupCall += ".IntegrateWithWolverine(integration => integration.MessageStorageSchemaName = \"wolverine\")";
            usings.Add("Wolverine.Marten");
        }

        var schemaCheck = hasMigrations ? "\n        services.AddHostedService<DatabaseSchemaCheck>();" : string.Empty;
        var usingBlock = string.Join("\n", usings.Distinct().Select(u => $"using {u};"));

        // RegisterDocumentType makes Marten aware of every generated document up front;
        // ApplyAllDatabaseChangesOnStartup (when database.applyMode is "on-startup") creates/
        // updates each document's table at startup, so a freshly generated solution has its schema
        // without any manual migration step.
        return $$"""
        {{usingBlock}}

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>
        /// Everything Marten persistence registers: the document store (with every generated
        /// document type registered), {{(hasMigrations ? "a check at startup that the Migrations project has\n        /// run," : "startup schema application (only when database.applyMode is\n        /// \"on-startup\"),")}} and a database readiness health check. Regenerated on every `generate` so
        /// newly added documents are registered.
        /// </summary>
        public static class PersistenceRegistration
        {
            public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
            {
                var connectionString = configuration.GetConnectionString("Default");
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException("No database connection string: set the ConnectionStrings__Default environment variable. In Development, appsettings.Development.json has one.");
                }

                services.AddMarten(options =>
                {
                    options.Connection(connectionString);{{registrationBlock}}
                    options.AutoCreateSchemaObjects = {{autoCreate}};
                }){{applyOnStartupCall}};

                services.AddScoped<DocumentSessionFactory>();{{schemaCheck}}
                services.AddHealthChecks().AddCheck<MartenHealthCheck>("database", tags: new[] { "ready" });
                return services;
            }
        }
        """;
    }

    private static string RenderSchemaCheck(GenerationContext context, string migrationsProject) =>
        $$"""
        using Marten;
        using Microsoft.Extensions.Hosting;
        using Npgsql;

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>
        /// Stops the app from starting on a database without its document tables, instead of failing on the
        /// first request. Changes nothing. A database that can't be reached doesn't stop it: the readiness
        /// health check reports that.
        /// </summary>
        public sealed class DatabaseSchemaCheck : IHostedLifecycleService
        {
            private readonly IDocumentStore _store;

            public DatabaseSchemaCheck(IDocumentStore store)
            {
                _store = store;
            }

            public async Task StartingAsync(CancellationToken cancellationToken)
            {
                var expected = _store.Options.AllKnownDocumentTypes().Select(type => type.TableName.QualifiedName);
                List<string> missing;
                try
                {
                    var existing = await _store.Storage.Database.DocumentTables();
                    missing = expected.Except(existing.Select(table => table.QualifiedName)).ToList();
                }
                catch (NpgsqlException)
                {
                    return;
                }

                if (missing.Count > 0)
                {
                    throw new InvalidOperationException($"The database is out of date. Run: dotnet run --project {{migrationsProject}} (not found: {string.Join(", ", missing)})");
                }
            }

            public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
        """;

    /// <summary>Marten's soft-deleted documents here are ordinary ones with IsDeleted set, so the index leaves them out itself.</summary>
    private static IEnumerable<string> UniqueIndexes(EntityModel entity) =>
        entity.Fields.Where(f => f.Unique).Select(f =>
        {
            var index = $"            options.Schema.For<{entity.Name}>().Index(x => x.{f.Name}, index =>";
            return EntityBehaviours.IsSoftDeleted(entity)
                ? $"{index}\n            {{\n                index.IsUnique = true;\n                index.Predicate = \"(data ->> 'IsDeleted') = 'false'\";\n            }});"
                : $"{index} index.IsUnique = true);";
        });

    private static string RenderMartenHealthCheck(GenerationContext context) =>
        $$"""
        using Marten;
        using Microsoft.Extensions.Diagnostics.HealthChecks;

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>Readiness check: reports Unhealthy until the Marten/Postgres store is reachable.</summary>
        public sealed class MartenHealthCheck : IHealthCheck
        {
            private readonly IDocumentStore _store;

            public MartenHealthCheck(IDocumentStore store)
            {
                _store = store;
            }

            public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
            {
                try
                {
                    await using var session = _store.QuerySession();
                    await session.QueryAsync<int>("select 1", cancellationToken);
                    return HealthCheckResult.Healthy();
                }
                catch (Exception ex)
                {
                    return HealthCheckResult.Unhealthy("The Marten store is not reachable.", ex);
                }
            }
        }
        """;

    private static List<string> HandlerUsings(GenerationContext context, FeatureModel feature)
    {
        var usings = new List<string>
        {
            $"{context.Application.RootNamespace}.Persistence",
            $"{context.Application.RootNamespace}.Common.Results",
            "Marten",
        };

        // Nothing declares the entity namespace until the solution has an entity.
        if (feature.Entities.Count > 0 || context.Entities.Count > 0)
        {
            usings.Add(DocumentNamespace(context, feature));
        }

        return usings;
    }

    /// <summary>Where a feature's document classes live: Documents under the feature's module, if any.</summary>
    private static string DocumentNamespace(GenerationContext context, FeatureModel feature) =>
        $"{context.Domain.RootNamespace}.Documents";

    private static string NotFoundCheck(EntityModel entity) =>
        EntityBehaviours.IsSoftDeleted(entity) ? "if (entity is null || entity.IsDeleted)" : "if (entity is null)";

    private static string Filter(EntityModel entity) =>
        EntityBehaviours.IsSoftDeleted(entity) ? ".Where(x => !x.IsDeleted)" : string.Empty;

    private static string RenderSessionFactory(GenerationContext context) =>
        $$"""
        using Marten;
        using {{context.Application.RootNamespace}}.Common.Abstractions;
        using {{context.Domain.RootNamespace}}.Common;

        namespace {{context.Application.RootNamespace}}.Persistence;

        /// <summary>
        /// Opens a short-lived Marten session that carries the current request's user and correlation id.
        /// Handlers take this, never a session: open one with <c>await using</c>, use it, let it go.
        /// </summary>
        public sealed class DocumentSessionFactory
        {
            private readonly IDocumentStore _store;
            private readonly IUserContext _userContext;
            private readonly IDateTimeProvider _clock;

            public DocumentSessionFactory(IDocumentStore store, IUserContext userContext, IDateTimeProvider clock)
            {
                _store = store;
                _userContext = userContext;
                _clock = clock;
            }

            public IDocumentSession CreateSession()
            {
                var options = new Marten.Services.SessionOptions { Tracking = DocumentTracking.None };
                options.Listeners.Add(new StampDocuments(_userContext, _clock));
                return _store.OpenSession(options);
            }

            /// <summary>Fills in audit fields and the correlation id just before documents are written.</summary>
            private sealed class StampDocuments : DocumentSessionListenerBase
            {
                private readonly IUserContext _userContext;
                private readonly IDateTimeProvider _clock;

                public StampDocuments(IUserContext userContext, IDateTimeProvider clock)
                {
                    _userContext = userContext;
                    _clock = clock;
                }

                public override Task BeforeSaveChangesAsync(IDocumentSession session, CancellationToken token)
                {
                    foreach (var document in session.PendingChanges.AllChangedFor<object>())
                    {
                        var created = document is IAudit audit && audit.CreatedAt == default;
                        EntityStamp.Apply(document, created, _clock.UtcNow, _userContext.UserId, _userContext.CorrelationId);
                    }

                    return Task.CompletedTask;
                }
            }
        }
        """;

    private static string RenderCreateBody(EntityModel entity, string resultName, string links)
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
        sb.AppendLine("session.Store(entity);");
        sb.AppendLine("await session.SaveChangesAsync(cancellationToken);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(entity.Id));");
        return sb.ToString();
    }

    private static string RenderUpdateBody(EntityModel entity, string resultName, string links)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = await session.LoadAsync<{entity.Name}>(message.Id, cancellationToken);");
        sb.AppendLine(NotFoundCheck(entity));
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.Append(links);
        foreach (var field in entity.Fields.Where(f => !f.ReadOnly))
        {
            sb.AppendLine($"entity.{field.Name} = message.{field.Name};");
        }

        sb.AppendLine("session.Store(entity);");
        sb.AppendLine("await session.SaveChangesAsync(cancellationToken);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(entity.Id));");
        return sb.ToString();
    }

    private static string RenderDeleteBody(EntityModel entity, string resultName, string usages)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = await session.LoadAsync<{entity.Name}>(message.Id, cancellationToken);");
        sb.AppendLine(NotFoundCheck(entity));
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.Append(usages);
        sb.AppendLine(EntityBehaviours.IsSoftDeleted(entity)
            ? "entity.IsDeleted = true;\nsession.Store(entity);"
            : $"session.Delete<{entity.Name}>(message.Id);");
        sb.AppendLine("await session.SaveChangesAsync(cancellationToken);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(message.Id));");
        return sb.ToString();
    }

    private static string RenderGetByIdBody(EntityModel entity, string resultName)
    {
        var args = string.Join(", ", new[] { "entity.Id" }.Concat(entity.Fields.Select(f => $"entity.{f.Name}")));
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = await session.LoadAsync<{entity.Name}>(message.Id, cancellationToken);");
        sb.AppendLine(NotFoundCheck(entity));
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.Append($"return Result<{resultName}>.Success(new {resultName}({args}));");
        return sb.ToString();
    }

    private static string RenderGetAllBody(EntityModel entity, string resultName)
    {
        var args = string.Join(", ", new[] { "entity.Id" }.Concat(entity.Fields.Select(f => $"entity.{f.Name}")));
        var sb = new StringBuilder();
        sb.AppendLine($"var entities = await session.Query<{entity.Name}>(){Filter(entity)}.ToListAsync(cancellationToken);");
        sb.Append($"return Result<IReadOnlyList<{resultName}>>.Success(entities.Select(entity => new {resultName}({args})).ToList());");
        return sb.ToString();
    }

    private static string RenderGetAllPagedBody(EntityModel entity, string resultName, IReadOnlyList<FieldModel> filters)
    {
        var args = string.Join(", ", new[] { "entity.Id" }.Concat(entity.Fields.Select(f => $"entity.{f.Name}")));
        var sb = new StringBuilder();
        sb.AppendLine("var page = message.Page <= 0 ? 1 : message.Page;");
        // Capped, not just defaulted: an unbounded ?pageSize= is a resource-exhaustion vector.
        sb.AppendLine("var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);");
        if (filters.Count == 0)
        {
            sb.AppendLine($"var totalCount = await session.Query<{entity.Name}>(){Filter(entity)}.CountAsync(cancellationToken);");
            sb.AppendLine($"var entities = await session.Query<{entity.Name}>(){Filter(entity)}.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);");
        }
        else
        {
            sb.AppendLine($"IQueryable<{entity.Name}> query = session.Query<{entity.Name}>(){Filter(entity)};");
            sb.Append(ListFilters.Apply(filters, "query"));
            sb.AppendLine("var totalCount = await query.CountAsync(cancellationToken);");
            sb.AppendLine("var entities = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);");
        }

        sb.AppendLine($"var items = entities.Select(entity => new {resultName}({args})).ToList();");
        sb.Append($"return Result<PagedResult<{resultName}>>.Success(new PagedResult<{resultName}>(items, page, pageSize, (long)totalCount));");
        return sb.ToString();
    }
}
