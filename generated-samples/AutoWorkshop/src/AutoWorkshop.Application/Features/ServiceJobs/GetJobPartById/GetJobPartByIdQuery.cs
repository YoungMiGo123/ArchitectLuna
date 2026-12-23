using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobPartById;

public sealed record GetJobPartByIdQuery(Guid Id) : IRequest<Result<GetJobPartByIdResult>>;
