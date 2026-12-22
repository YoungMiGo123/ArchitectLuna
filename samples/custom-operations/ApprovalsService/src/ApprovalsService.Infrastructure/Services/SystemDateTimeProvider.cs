using ApprovalsService.Application.Common.Abstractions;

namespace ApprovalsService.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
