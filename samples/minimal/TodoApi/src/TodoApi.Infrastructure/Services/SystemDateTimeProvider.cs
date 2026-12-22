using TodoApi.Application.Common.Abstractions;

namespace TodoApi.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
