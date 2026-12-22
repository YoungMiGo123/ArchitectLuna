using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Cli.Adapters;

/// <summary>
/// Messaging framework × database integration (docs/plans/012-modules-split-specs-wolverine-db.md).
/// Lives in the CLI because it is the one place that knows both the adapter and the provider names
/// (AGENTS.md invariant 2). Today only Wolverine integrates: with EF Core it keeps its durable
/// inbox/outbox in the same database (PostgreSQL or SQL Server); with Marten it uses Marten's store
/// (IntegrateWithWolverine). Handlers open and save their own short-lived context (plan 013), so
/// Wolverine's AutoApplyTransactions policy is deliberately not used: it only supports an injected
/// context, and generated handlers are marked [NonTransactional] to say so. A handler that also publishes messages enlists its
/// context explicitly with IDbContextOutbox / IMartenOutbox.
/// </summary>
public static class MessagingIntegration
{
    public static bool Applies(string adapter, PersistenceProvider persistence) =>
        adapter == "wolverine"
        && persistence is PersistenceProvider.EfCorePostgres or PersistenceProvider.EfCoreSqlServer or PersistenceProvider.Marten;

    /// <summary>Packages the project that owns persistence (Infrastructure, or the Api project for vertical slice) adds.</summary>
    public static IReadOnlyList<string> Packages(string adapter, PersistenceProvider persistence) =>
        !Applies(adapter, persistence)
            ? Array.Empty<string>()
            : persistence switch
            {
                PersistenceProvider.EfCorePostgres => new[] { "WolverineFx.EntityFrameworkCore", "WolverineFx.Postgresql" },
                PersistenceProvider.EfCoreSqlServer => new[] { "WolverineFx.EntityFrameworkCore", "WolverineFx.SqlServer" },
                _ => new[] { "WolverineFx.Marten" },
            };

    /// <summary>Usings and lines inside Program.cs's <c>UseWolverine(opts => ...)</c>.</summary>
    public static (IReadOnlyList<string> Usings, IReadOnlyList<string> Lines) WolverineOptions(PersistenceProvider persistence)
    {
        const string connection = "builder.Configuration.GetConnectionString(\"Default\") ?? throw new InvalidOperationException(\"No database connection string: set the ConnectionStrings__Default environment variable. In Development, appsettings.Development.json has one.\")";
        return persistence switch
        {
            PersistenceProvider.EfCorePostgres => (
                new[] { "Wolverine.EntityFrameworkCore", "Wolverine.Postgresql" },
                new[]
                {
                    $"    opts.PersistMessagesWithPostgresql({connection}, \"wolverine\");",
                    "    opts.UseEntityFrameworkCoreTransactions();",
                }),
            PersistenceProvider.EfCoreSqlServer => (
                new[] { "Wolverine.EntityFrameworkCore", "Wolverine.SqlServer" },
                new[]
                {
                    $"    opts.PersistMessagesWithSqlServer({connection}, \"wolverine\");",
                    "    opts.UseEntityFrameworkCoreTransactions();",
                }),
            // Marten's message storage comes from IntegrateWithWolverine() in the generated AddPersistence.
            PersistenceProvider.Marten => (Array.Empty<string>(), Array.Empty<string>()),
            _ => (Array.Empty<string>(), Array.Empty<string>()),
        };
    }
}
