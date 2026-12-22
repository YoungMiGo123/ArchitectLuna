namespace ClinicBooking.Application.Features.Patients.GetAllPatients.Contracts;

public sealed record GetAllPatientsResponse(Guid Id, string FirstName, string LastName, DateOnly DateOfBirth, string Email, string PhoneNumber, string? MedicalAidNumber);
