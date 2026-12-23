namespace AutoWorkshop.Application.Features.Vehicles.GetAllVehicles.Contracts;

public sealed record GetAllVehiclesResponse(Guid Id, Guid CustomerId, string Registration, string Make, short Year, int Mileage, string? Colour, string Vin);
