using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Patients.FindPatientByEmail;

public sealed record FindPatientByEmailQuery(string Email) : IRequest<Result<FindPatientByEmailResult>>;
