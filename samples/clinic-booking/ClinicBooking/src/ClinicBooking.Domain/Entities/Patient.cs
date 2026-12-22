using ClinicBooking.Domain.Common;

namespace ClinicBooking.Domain.Entities;

public sealed class Patient : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public DateOnly DateOfBirth { get; set; }

    public string Email { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string? MedicalAidNumber { get; set; }
}
