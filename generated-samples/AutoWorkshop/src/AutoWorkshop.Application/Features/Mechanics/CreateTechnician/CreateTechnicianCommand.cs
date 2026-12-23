using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.CreateTechnician;

public sealed record CreateTechnicianCommand(string FullName, long HourlyRateCents) : IRequest<Result<CreateTechnicianResult>>;
