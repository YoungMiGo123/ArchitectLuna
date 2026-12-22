using ClinicBooking.Domain.Common;

namespace ClinicBooking.Domain.Entities;

public sealed class AppointmentNote : BaseEntity
{
    public Guid AppointmentId { get; set; }

    public Guid AuthorId { get; set; }

    public string Text { get; set; } = string.Empty;
}
