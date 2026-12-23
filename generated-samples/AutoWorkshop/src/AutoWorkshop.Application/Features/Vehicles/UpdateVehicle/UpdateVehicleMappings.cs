using AutoWorkshop.Application.Features.Vehicles.UpdateVehicle.Contracts;

namespace AutoWorkshop.Application.Features.Vehicles.UpdateVehicle;

public static class UpdateVehicleMappings
{
    public static UpdateVehicleCommand ToCommand(this UpdateVehicleRequest request, Guid id) =>
        new(id, request.CustomerId, request.Registration, request.Make, request.Year, request.Mileage, request.Colour, request.Vin);

    public static UpdateVehicleResponse ToResponse(this UpdateVehicleResult result) =>
        new(result.Id);
}
