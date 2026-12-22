using EventsApi.Application.Common.Abstractions;

namespace EventsApi.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
