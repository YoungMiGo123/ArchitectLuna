using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Vehicles.DeleteVehicle;

public sealed record DeleteVehicleCommand(Guid Id) : IRequest<Result<DeleteVehicleResult>>;
