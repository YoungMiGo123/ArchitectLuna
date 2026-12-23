namespace AutoWorkshop.Application.Features.Vehicles.CreateVehicle.Contracts;

public sealed record CreateVehicleRequest(Guid CustomerId, string Registration, string Make, short Year, int Mileage, string? Colour, string Vin);
