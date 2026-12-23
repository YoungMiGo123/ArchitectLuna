using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.CompleteJob;

public sealed record CompleteJobCommand(Guid Id) : IRequest<Result<CompleteJobResult>>;
