namespace ClinicBooking.Application.Features.Patients.CreatePatient.Contracts;

public sealed record CreatePatientRequest(string FirstName, string LastName, DateOnly DateOfBirth, string Email, string PhoneNumber, string? MedicalAidNumber);
