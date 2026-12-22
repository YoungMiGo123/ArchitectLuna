using WarrantyService.Common.Abstractions;

namespace WarrantyService.Persistence.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
