using LedgerService.Application.Common.Abstractions;

namespace LedgerService.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
