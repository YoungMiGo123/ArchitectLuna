using AutoWorkshop.Application.Features.Vehicles.CreateVehicle.Contracts;

namespace AutoWorkshop.Application.Features.Vehicles.CreateVehicle;

public static class CreateVehicleMappings
{
    public static CreateVehicleCommand ToCommand(this CreateVehicleRequest request) =>
        new(request.CustomerId, request.Registration, request.Make, request.Year, request.Mileage, request.Colour, request.Vin);

    public static CreateVehicleResponse ToResponse(this CreateVehicleResult result) =>
        new(result.Id);
}
