namespace ClinicBooking.Application.Features.Patients.GetAllPatients;

public sealed record GetAllPatientsResult(Guid Id, string FirstName, string LastName, DateOnly DateOfBirth, string Email, string PhoneNumber, string? MedicalAidNumber);
