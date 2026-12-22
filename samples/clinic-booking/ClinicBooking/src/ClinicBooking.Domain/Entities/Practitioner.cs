using ClinicBooking.Domain.Common;

namespace ClinicBooking.Domain.Entities;

public sealed class Practitioner : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string Specialty { get; set; } = string.Empty;

    public int ConsultationMinutes { get; set; }

    public bool AcceptingNewPatients { get; set; }
}
