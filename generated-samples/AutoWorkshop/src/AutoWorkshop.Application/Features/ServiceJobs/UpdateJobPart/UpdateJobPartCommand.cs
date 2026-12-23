using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateJobPart;

public sealed record UpdateJobPartCommand(Guid Id, Guid ServiceJobId, Guid PartId, int Quantity, long UnitPriceCents) : IRequest<Result<UpdateJobPartResult>>;
