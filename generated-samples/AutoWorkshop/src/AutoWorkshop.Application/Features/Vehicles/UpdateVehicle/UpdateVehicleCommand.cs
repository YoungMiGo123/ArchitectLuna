using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Vehicles.UpdateVehicle;

public sealed record UpdateVehicleCommand(Guid Id, Guid CustomerId, string Registration, string Make, short Year, int Mileage, string? Colour, string Vin) : IRequest<Result<UpdateVehicleResult>>;
