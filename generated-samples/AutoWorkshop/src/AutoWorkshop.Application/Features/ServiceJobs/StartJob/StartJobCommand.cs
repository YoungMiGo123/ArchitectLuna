using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.StartJob;

public sealed record StartJobCommand(Guid Id) : IRequest<Result<StartJobResult>>;
