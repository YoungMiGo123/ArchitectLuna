using CatalogService.Common.Abstractions;

namespace CatalogService.Persistence.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
