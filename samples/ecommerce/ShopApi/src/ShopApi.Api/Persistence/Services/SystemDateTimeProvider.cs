using ShopApi.Common.Abstractions;

namespace ShopApi.Persistence.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
