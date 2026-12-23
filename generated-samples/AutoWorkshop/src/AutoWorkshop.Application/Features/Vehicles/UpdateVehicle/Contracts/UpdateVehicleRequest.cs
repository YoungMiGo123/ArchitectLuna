namespace AutoWorkshop.Application.Features.Vehicles.UpdateVehicle.Contracts;

public sealed record UpdateVehicleRequest(Guid CustomerId, string Registration, string Make, short Year, int Mileage, string? Colour, string Vin);
