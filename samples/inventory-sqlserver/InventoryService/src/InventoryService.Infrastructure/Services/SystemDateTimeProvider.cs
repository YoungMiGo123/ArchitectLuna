using InventoryService.Application.Common.Abstractions;

namespace InventoryService.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
