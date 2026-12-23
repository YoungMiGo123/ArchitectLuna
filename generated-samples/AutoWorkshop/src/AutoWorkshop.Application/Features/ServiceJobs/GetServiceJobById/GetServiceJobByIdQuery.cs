using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetServiceJobById;

public sealed record GetServiceJobByIdQuery(Guid Id) : IRequest<Result<GetServiceJobByIdResult>>;
