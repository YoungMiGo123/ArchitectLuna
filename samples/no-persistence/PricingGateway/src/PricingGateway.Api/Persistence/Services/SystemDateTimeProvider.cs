using PricingGateway.Common.Abstractions;

namespace PricingGateway.Persistence.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
