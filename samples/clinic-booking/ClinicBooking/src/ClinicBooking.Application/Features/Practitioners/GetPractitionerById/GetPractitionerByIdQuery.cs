using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Practitioners.GetPractitionerById;

public sealed record GetPractitionerByIdQuery(Guid Id) : IRequest<Result<GetPractitionerByIdResult>>;
