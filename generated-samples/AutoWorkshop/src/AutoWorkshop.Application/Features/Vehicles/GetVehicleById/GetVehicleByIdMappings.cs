using AutoWorkshop.Application.Features.Vehicles.GetVehicleById.Contracts;

namespace AutoWorkshop.Application.Features.Vehicles.GetVehicleById;

public static class GetVehicleByIdMappings
{
    public static GetVehicleByIdResponse ToResponse(this GetVehicleByIdResult result) =>
        new(result.Id, result.CustomerId, result.Registration, result.Make, result.Year, result.Mileage, result.Colour, result.Vin);
}
