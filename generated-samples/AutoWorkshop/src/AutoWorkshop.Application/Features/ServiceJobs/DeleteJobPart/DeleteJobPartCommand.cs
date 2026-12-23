using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.DeleteJobPart;

public sealed record DeleteJobPartCommand(Guid Id) : IRequest<Result<DeleteJobPartResult>>;
