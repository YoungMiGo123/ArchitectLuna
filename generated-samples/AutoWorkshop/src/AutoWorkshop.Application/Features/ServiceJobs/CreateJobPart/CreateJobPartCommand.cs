using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.CreateJobPart;

public sealed record CreateJobPartCommand(Guid ServiceJobId, Guid PartId, int Quantity, long UnitPriceCents) : IRequest<Result<CreateJobPartResult>>;
