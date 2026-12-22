using SupportDesk.Common.Abstractions;

namespace SupportDesk.Persistence.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
