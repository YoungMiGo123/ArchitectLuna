using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Cli.Adapters;

/// <summary>
/// Messaging framework × database integration (docs/plans/008-modules-split-specs-wolverine-db.md).
/// Lives in the CLI because it is the one place that knows both the adapter and the provider names
/// (AGENTS.md invariant 2). Today only Wolverine integrates: with EF Core it keeps its durable
/// inbox/outbox in the same database (PostgreSQL or SQL Server) and wraps handlers that use the
/// DbContext in a transaction; with Marten it uses Marten's store for both (IntegrateWithWolverine).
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
        const string connection = "builder.Configuration.GetConnectionString(\"Default\")!";
        return persistence switch
        {
            PersistenceProvider.EfCorePostgres => (
                new[] { "Wolverine.EntityFrameworkCore", "Wolverine.Postgresql" },
                new[]
                {
                    $"    opts.PersistMessagesWithPostgresql({connection}, \"wolverine\");",
                    "    opts.UseEntityFrameworkCoreTransactions();",
                    "    opts.Policies.AutoApplyTransactions();",
                }),
            PersistenceProvider.EfCoreSqlServer => (
                new[] { "Wolverine.EntityFrameworkCore", "Wolverine.SqlServer" },
                new[]
                {
                    $"    opts.PersistMessagesWithSqlServer({connection}, \"wolverine\");",
                    "    opts.UseEntityFrameworkCoreTransactions();",
                    "    opts.Policies.AutoApplyTransactions();",
                }),
            // Marten's message storage comes from IntegrateWithWolverine() in the generated AddPersistence.
            PersistenceProvider.Marten => (Array.Empty<string>(), new[] { "    opts.Policies.AutoApplyTransactions();" }),
            _ => (Array.Empty<string>(), Array.Empty<string>()),
        };
    }
}
