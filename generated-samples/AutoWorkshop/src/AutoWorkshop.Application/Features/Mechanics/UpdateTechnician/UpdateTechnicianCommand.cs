using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.UpdateTechnician;

public sealed record UpdateTechnicianCommand(Guid Id, string FullName, long HourlyRateCents) : IRequest<Result<UpdateTechnicianResult>>;
