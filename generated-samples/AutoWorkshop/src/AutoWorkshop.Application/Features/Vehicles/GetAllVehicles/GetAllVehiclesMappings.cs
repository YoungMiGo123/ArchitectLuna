using AutoWorkshop.Application.Features.Vehicles.GetAllVehicles.Contracts;

namespace AutoWorkshop.Application.Features.Vehicles.GetAllVehicles;

public static class GetAllVehiclesMappings
{
    public static GetAllVehiclesResponse ToResponse(this GetAllVehiclesResult result) =>
        new(result.Id, result.CustomerId, result.Registration, result.Make, result.Year, result.Mileage, result.Colour, result.Vin);
}
