using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.DeleteTechnician;

public sealed record DeleteTechnicianCommand(Guid Id) : IRequest<Result<DeleteTechnicianResult>>;
