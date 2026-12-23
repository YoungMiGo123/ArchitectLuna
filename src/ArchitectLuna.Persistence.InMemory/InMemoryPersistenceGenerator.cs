using System.Text;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Persistence.InMemory;

/// <summary>
/// In-memory persistence for entity-backed CRUD handlers — the zero-setup default. No NuGet
/// package, no connection string, no external process: a single process-lifetime
/// <c>InMemoryStore</c> (generated once per solution, registered as a singleton) backs every
/// entity's Create/Update/Delete/GetById/GetAll via a <c>ConcurrentDictionary</c> keyed by
/// (entity type, id). Data does not survive a restart — that tradeoff is what makes `new api`
/// produce a solution with real, runnable CRUD handlers without requiring Postgres/SQL Server
/// to be running first. Swapping to `efcore-postgres`, `efcore-sqlserver`, or `marten` later is a
/// model-level change (`--persistence`), not a rewrite: the entity shape and handler call sites
/// look the same, only the injected dependency and its backing store differ.
///
/// Entity classes go under <see cref="GenerationContext.Domain"/>/Entities and inherit the
/// scaffolded <c>BaseEntity</c> (Id + audit fields); the store itself goes under
/// <see cref="GenerationContext.Infrastructure"/>, matching EF Core's DbContext placement.
/// For vertical slice, Domain and Infrastructure are the same project (a "Persistence" subfolder
/// of the API project), so this produces the same files/namespaces as before this provider existed
/// alongside multi-root <see cref="GenerationContext"/>. For Clean Architecture, Domain and
/// Infrastructure are genuinely separate projects — Application must not reference Infrastructure
/// directly, so (like EF Core's DbContext) an <c>IInMemoryStore</c> interface is generated in
/// Application when <see cref="GenerationContext.HasSeparateInfrastructure"/> is true, and the
/// concrete <c>InMemoryStore</c> in Infrastructure implements it; handlers depend on the interface
/// instead of the concrete type.
///
/// Handlers get the store's factory (or its interface) injected (Mediator via constructor, Wolverine
/// via an extra static-method parameter) and open a store that carries the request context
/// (docs/plans/013). Bodies do straightforward Save/Find/Remove/GetAll calls — no
/// repository layer, matching the tool's "simplistic" generated-code philosophy — and return
/// <c>Result&lt;T&gt;</c> outcomes (NotFound as an explicit failure, never an exception for a
/// normal business outcome).
/// </summary>
public sealed class InMemoryPersistenceGenerator : IPersistenceGenerator
{
    private const string StoreClassName = "InMemoryStore";
    private const string StoreInterfaceName = "IInMemoryStore";

    public string Name => "in-memory";

    public IReadOnlyList<string> RequiredPackages { get; } = Array.Empty<string>();

    public IReadOnlyList<string> ApplicationRequiredPackages { get; } = Array.Empty<string>();

    public IReadOnlyList<GeneratedFile> GenerateEntityPersistence(GenerationContext context, FeatureModel feature, EntityModel entity)
    {
        var entityPath = $"{context.Domain.ProjectRoot}/Entities/{entity.Name}.cs";
        return new[] { new GeneratedFile(entityPath, EntityFiles.RenderClass(context, EntityNamespace(context, feature), entity)) };
    }

    public IReadOnlyList<GeneratedFile> GenerateSolutionPersistence(GenerationContext context, IReadOnlyList<EntityReference> entities, DatabaseApplyMode applyMode)
    {
        // Always emits the store (it's generic — Save<T>/Find<T>/etc. — so it needs no per-entity
        // content) rather than only once an entity exists: the generated AddPersistence references
        // this type unconditionally as soon as in-memory persistence is configured, so the freshly
        // scaffolded solution (before the first `generate`) needs it to already exist and compile.
        var files = new List<GeneratedFile>(EntityFiles.Common(context))
        {
            new($"{context.Infrastructure.ProjectRoot}/{StoreClassName}Factory.cs", RenderStoreFactory(context)),
            new($"{context.Infrastructure.ProjectRoot}/{StoreClassName}.cs", RenderStoreClass(context)),
            new($"{context.Infrastructure.ProjectRoot}/PersistenceRegistration.cs", RenderAddPersistence(context)),
        };

        if (context.HasSeparateInfrastructure)
        {
            files.Add(new GeneratedFile(
                $"{context.Application.ProjectRoot}/Persistence/{StoreInterfaceName}.cs",
                RenderStoreInterface(context)));
            files.Add(new GeneratedFile(
                $"{context.Application.ProjectRoot}/Persistence/{StoreInterfaceName}Factory.cs",
                $$"""
                namespace {{context.Application.RootNamespace}}.Persistence;

                /// <summary>Opens a view of the store that carries the current request's user and correlation id.</summary>
                public interface {{StoreInterfaceName}}Factory
                {
                    {{StoreInterfaceName}} CreateStore();
                }
                """));
        }

        return files;
    }

    public HandlerBinding BindBespokeHandler(GenerationContext context, FeatureModel feature) =>
        Bind(context, feature, HandlerBinding.Stub);

    private static HandlerBinding Bind(GenerationContext context, FeatureModel feature, string body) =>
        new(body, FactoryTypeName(context), "storeFactory", HandlerUsings(context, feature), factory => $"var store = {factory}.CreateStore();")
        {
            EntityAliases = EntityAliases.For(context, feature, EntityNamespace(context, feature), body),
        };

    public HandlerBinding BindCommandHandler(GenerationContext context, FeatureModel feature, EntityModel entity, CommandModel command)
    {
        var resultName = $"{command.Name}Result";

        var links = EntityLinks.TargetChecks(context, feature, entity, resultName, (target, id) =>
            $"store.Find<{target.Name}>({id}) is null")
            + UniqueFields.Checks(entity, command.Kind, resultName, match => $"store.GetAll<{entity.Name}>().Any({match})")
            + NoOverlap.Checks(entity, command.Kind, resultName, match => $"store.GetAll<{entity.Name}>().FirstOrDefault({match})");
        var usages = EntityLinks.UsageChecks(context, feature, entity, resultName, (user, field) =>
            $"store.GetAll<{user.Name}>().Any(x => x.{field.Name} == message.Id)");

        var body = command.Kind switch
        {
            CommandKind.Create => RenderCreateBody(entity, resultName, links),
            CommandKind.Update => RenderUpdateBody(entity, resultName, links),
            CommandKind.Delete => RenderDeleteBody(entity, resultName, usages),
            _ => "throw new NotImplementedException();",
        };

        if (entity.NoOverlap is not null && command.Kind is CommandKind.Create or CommandKind.Update)
        {
            // noOverlap: one check-and-save at a time, so two overlapping requests can't both pass the check.
            body = $"lock (typeof({entity.Name}))\n{{\n{Indent(body)}\n}}";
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

    private string RenderAddPersistence(GenerationContext context)
    {
        var lines = new List<string>
        {
            "        services.AddSingleton<InMemoryData>();",
            context.HasSeparateInfrastructure
                ? $"        services.AddScoped<{StoreInterfaceName}Factory, {StoreClassName}Factory>();"
                : $"        services.AddScoped<{StoreClassName}Factory>();",
        };
        var usings = new List<string> { "Microsoft.Extensions.Configuration", "Microsoft.Extensions.DependencyInjection" };
        if (context.HasSeparateInfrastructure)
        {
            usings.Add($"{context.Application.RootNamespace}.Persistence");
        }

        var usingBlock = string.Join("\n", usings.Distinct().Select(u => $"using {u};"));
        var body = string.Join("\n", lines);

        return $$"""
        {{usingBlock}}

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>
        /// Registers the in-memory data (a process-lifetime singleton) and the per-request store factory — no external database, so
        /// no schema initializer or DB health check is needed. Regenerated on every `generate`.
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

    private static string FactoryTypeName(GenerationContext context) =>
        context.HasSeparateInfrastructure ? $"{StoreInterfaceName}Factory" : $"{StoreClassName}Factory";

    private static List<string> HandlerUsings(GenerationContext context, FeatureModel feature)
    {
        var usings = new List<string>
        {
            context.HasSeparateInfrastructure ? $"{context.Application.RootNamespace}.Persistence" : context.Infrastructure.RootNamespace,
            $"{context.Application.RootNamespace}.Common.Results",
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

    private static string RenderStoreInterface(GenerationContext context) =>
        $$"""
        namespace {{context.Application.RootNamespace}}.Persistence;

        public interface {{StoreInterfaceName}}
        {
            void Save<T>(Guid id, T entity) where T : notnull;

            T? Find<T>(Guid id) where T : class;

            void Remove<T>(Guid id);

            IReadOnlyList<T> GetAll<T>();
        }
        """;

    private static string RenderStoreClass(GenerationContext context)
    {
        var usings = context.HasSeparateInfrastructure ? $"\nusing {context.Application.RootNamespace}.Persistence;" : string.Empty;
        var baseList = context.HasSeparateInfrastructure ? $" : {StoreInterfaceName}" : string.Empty;

        return $$"""
        using System.Collections.Concurrent;
        using {{context.Application.RootNamespace}}.Common.Abstractions;
        using {{context.Domain.RootNamespace}}.Common;{{usings}}

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>
        /// The data behind the "in-memory" provider: one dictionary keyed by (entity type, id) for every
        /// entity. A singleton, so data survives across requests but not across an app restart.
        /// </summary>
        public sealed class InMemoryData : ConcurrentDictionary<(Type EntityType, Guid Id), object>
        {
        }

        /// <summary>
        /// One request's view of the in-memory data. Saving fills in audit fields and the correlation id;
        /// entities that are <see cref="ISoftDelete"/> are marked instead of removed.
        /// </summary>
        public sealed class {{StoreClassName}}{{baseList}}
        {
            private readonly InMemoryData _data;
            private readonly IUserContext _userContext;
            private readonly IDateTimeProvider _clock;

            public {{StoreClassName}}(InMemoryData data, IUserContext userContext, IDateTimeProvider clock)
            {
                _data = data;
                _userContext = userContext;
                _clock = clock;
            }

            public void Save<T>(Guid id, T entity) where T : notnull
            {
                EntityStamp.Apply(entity, created: !_data.ContainsKey((typeof(T), id)), _clock.UtcNow, _userContext.UserId, _userContext.CorrelationId);
                _data[(typeof(T), id)] = entity;
            }

            public T? Find<T>(Guid id) where T : class =>
                _data.TryGetValue((typeof(T), id), out var value) && value is not ISoftDelete { IsDeleted: true } ? (T)value : null;

            public void Remove<T>(Guid id)
            {
                if (_data.TryGetValue((typeof(T), id), out var value) && value is ISoftDelete deleted)
                {
                    deleted.IsDeleted = true;
                    EntityStamp.Apply(value, created: false, _clock.UtcNow, _userContext.UserId, _userContext.CorrelationId);
                    return;
                }

                _data.TryRemove((typeof(T), id), out _);
            }

            public IReadOnlyList<T> GetAll<T>() =>
                _data.Where(kv => kv.Key.EntityType == typeof(T) && kv.Value is not ISoftDelete { IsDeleted: true }).Select(kv => (T)kv.Value).ToList();
        }
        """;
    }

    private static string RenderStoreFactory(GenerationContext context)
    {
        var (usings, baseList, returns) = context.HasSeparateInfrastructure
            ? ($"\nusing {context.Application.RootNamespace}.Persistence;", $" : {StoreInterfaceName}Factory", StoreInterfaceName)
            : (string.Empty, string.Empty, StoreClassName);

        return $$"""
        using {{context.Application.RootNamespace}}.Common.Abstractions;{{usings}}

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>Opens a view of the store that carries the current request's user and correlation id.</summary>
        public sealed class {{StoreClassName}}Factory{{baseList}}
        {
            private readonly InMemoryData _data;
            private readonly IUserContext _userContext;
            private readonly IDateTimeProvider _clock;

            public {{StoreClassName}}Factory(InMemoryData data, IUserContext userContext, IDateTimeProvider clock)
            {
                _data = data;
                _userContext = userContext;
                _clock = clock;
            }

            public {{returns}} CreateStore() => new {{StoreClassName}}(_data, _userContext, _clock);
        }
        """;
    }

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
        sb.AppendLine("store.Save(entity.Id, entity);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(entity.Id));");
        return sb.ToString();
    }

    private static string RenderUpdateBody(EntityModel entity, string resultName, string links)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = store.Find<{entity.Name}>(message.Id);");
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

        sb.AppendLine("store.Save(entity.Id, entity);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(entity.Id));");
        return sb.ToString();
    }

    private static string RenderDeleteBody(EntityModel entity, string resultName, string usages)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = store.Find<{entity.Name}>(message.Id);");
        sb.AppendLine("if (entity is null)");
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.NotFound($\"{entity.Name} '{{message.Id}}' was not found.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.Append(usages);
        sb.AppendLine($"store.Remove<{entity.Name}>(message.Id);");
        sb.Append($"return Result<{resultName}>.Success(new {resultName}(message.Id));");
        return sb.ToString();
    }

    private static string RenderGetByIdBody(EntityModel entity, string resultName)
    {
        var args = string.Join(", ", new[] { "entity.Id" }.Concat(entity.Fields.Select(f => $"entity.{f.Name}")));
        var sb = new StringBuilder();
        sb.AppendLine($"var entity = store.Find<{entity.Name}>(message.Id);");
        sb.AppendLine("if (entity is null)");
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
        sb.AppendLine($"var entities = store.GetAll<{entity.Name}>();");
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
            sb.AppendLine($"var all = store.GetAll<{entity.Name}>();");
        }
        else
        {
            sb.AppendLine($"IEnumerable<{entity.Name}> query = store.GetAll<{entity.Name}>();");
            sb.Append(ListFilters.Apply(filters, "query"));
            sb.AppendLine("var all = query.ToList();");
        }

        sb.AppendLine("var totalCount = (long)all.Count;");
        sb.AppendLine($"var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new {resultName}({args})).ToList();");
        sb.Append($"return Result<PagedResult<{resultName}>>.Success(new PagedResult<{resultName}>(items, page, pageSize, totalCount));");
        return sb.ToString();
    }

    private static string Indent(string code) =>
        string.Join("\n", code.Split('\n').Select(line => line.Length == 0 ? line : "    " + line));
}
