namespace AutoWorkshop.Application.Features.Vehicles.GetVehicleById.Contracts;

public sealed record GetVehicleByIdResponse(Guid Id, Guid CustomerId, string Registration, string Make, short Year, int Mileage, string? Colour, string Vin);
