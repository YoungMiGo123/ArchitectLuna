using LedgerService.Domain.Documents;
using Marten;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LedgerService.Infrastructure;

/// <summary>
/// Everything Marten persistence registers: the document store (with every generated
/// document type registered), startup schema application (only when database.applyMode is
/// "on-startup"), and a database readiness health check. Regenerated on every `generate` so
/// newly added documents are registered.
/// </summary>
public static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMarten(options =>
        {
            options.Connection(configuration.GetConnectionString("Default")!);
            options.RegisterDocumentType<LedgerAccount>();
            options.RegisterDocumentType<JournalEntry>();
            options.RegisterDocumentType<Posting>();
            options.AutoCreateSchemaObjects = JasperFx.AutoCreate.All;
        }).ApplyAllDatabaseChangesOnStartup();

        services.AddHealthChecks().AddCheck<MartenHealthCheck>("database", tags: new[] { "ready" });
        return services;
    }
}
