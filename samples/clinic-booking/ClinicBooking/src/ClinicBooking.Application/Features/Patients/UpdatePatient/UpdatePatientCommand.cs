using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Patients.UpdatePatient;

public sealed record UpdatePatientCommand(Guid Id, string FirstName, string LastName, DateOnly DateOfBirth, string Email, string PhoneNumber, string? MedicalAidNumber) : IRequest<Result<UpdatePatientResult>>;
