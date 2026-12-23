using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Vehicles.CreateVehicle;

public sealed record CreateVehicleCommand(Guid CustomerId, string Registration, string Make, short Year, int Mileage, string? Colour, string Vin) : IRequest<Result<CreateVehicleResult>>;
