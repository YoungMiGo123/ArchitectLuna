using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Patients.CreatePatient;

public sealed record CreatePatientCommand(string FirstName, string LastName, DateOnly DateOfBirth, string Email, string PhoneNumber, string? MedicalAidNumber) : IRequest<Result<CreatePatientResult>>;
