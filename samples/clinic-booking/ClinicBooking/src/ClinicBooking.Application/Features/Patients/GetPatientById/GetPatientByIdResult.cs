namespace ClinicBooking.Application.Features.Patients.GetPatientById;

public sealed record GetPatientByIdResult(Guid Id, string FirstName, string LastName, DateOnly DateOfBirth, string Email, string PhoneNumber, string? MedicalAidNumber);
