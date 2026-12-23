using AutoWorkshop.Application.Common.Abstractions;

namespace AutoWorkshop.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
