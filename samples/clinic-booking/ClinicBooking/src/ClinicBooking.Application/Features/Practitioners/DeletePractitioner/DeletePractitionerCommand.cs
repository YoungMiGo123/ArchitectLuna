using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Practitioners.DeletePractitioner;

public sealed record DeletePractitionerCommand(Guid Id) : IRequest<Result<DeletePractitionerResult>>;
