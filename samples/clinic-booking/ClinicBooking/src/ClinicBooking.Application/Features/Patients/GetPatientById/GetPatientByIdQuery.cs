using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Patients.GetPatientById;

public sealed record GetPatientByIdQuery(Guid Id) : IRequest<Result<GetPatientByIdResult>>;
