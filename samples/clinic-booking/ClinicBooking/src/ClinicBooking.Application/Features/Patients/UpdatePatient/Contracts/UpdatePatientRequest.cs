namespace ClinicBooking.Application.Features.Patients.UpdatePatient.Contracts;

public sealed record UpdatePatientRequest(string FirstName, string LastName, DateOnly DateOfBirth, string Email, string PhoneNumber, string? MedicalAidNumber);
