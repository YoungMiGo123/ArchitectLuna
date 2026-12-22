using ClinicBooking.Domain.Common;

namespace ClinicBooking.Domain.Entities;

public sealed class Appointment : BaseEntity
{
    public Guid PatientId { get; set; }

    public Guid PractitionerId { get; set; }

    public DateTimeOffset StartsAt { get; set; }

    public DateTimeOffset EndsAt { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Reason { get; set; }
}
