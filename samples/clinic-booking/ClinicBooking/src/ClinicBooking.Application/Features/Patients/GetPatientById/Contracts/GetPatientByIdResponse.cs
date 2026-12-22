namespace ClinicBooking.Application.Features.Patients.GetPatientById.Contracts;

public sealed record GetPatientByIdResponse(Guid Id, string FirstName, string LastName, DateOnly DateOfBirth, string Email, string PhoneNumber, string? MedicalAidNumber);
