namespace CatalogService.Persistence.Common;

/// <summary>Fills in the common-behaviour properties an entity has. Called by the persistence layer on every save.</summary>
public static class EntityStamp
{
    public static void Apply(object entity, bool created, DateTime utcNow, string? userId, string? correlationId)
    {
        if (entity is IAudit audit)
        {
            if (created)
            {
                audit.CreatedAt = utcNow;
                audit.CreatedBy = userId;
            }
            else
            {
                audit.UpdatedAt = utcNow;
                audit.UpdatedBy = userId;
            }
        }

        if (entity is ICorrelation correlation)
        {
            correlation.CorrelationId = correlationId;
        }
    }
}
