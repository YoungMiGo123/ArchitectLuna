using ClinicBooking.Application.Common.Abstractions;

namespace ClinicBooking.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
