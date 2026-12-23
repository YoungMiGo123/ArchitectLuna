using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.DeleteServiceJob;

public sealed record DeleteServiceJobCommand(Guid Id) : IRequest<Result<DeleteServiceJobResult>>;
