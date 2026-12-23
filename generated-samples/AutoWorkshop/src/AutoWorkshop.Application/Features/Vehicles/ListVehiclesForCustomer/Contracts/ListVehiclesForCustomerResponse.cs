namespace AutoWorkshop.Application.Features.Vehicles.ListVehiclesForCustomer.Contracts;

public sealed record ListVehiclesForCustomerResponse(Guid Id, Guid CustomerId, string Registration, string Make, short Year, int Mileage, string? Colour, string Vin);
