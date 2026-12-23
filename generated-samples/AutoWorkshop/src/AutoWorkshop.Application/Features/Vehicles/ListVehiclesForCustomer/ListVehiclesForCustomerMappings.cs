using AutoWorkshop.Application.Features.Vehicles.ListVehiclesForCustomer.Contracts;

namespace AutoWorkshop.Application.Features.Vehicles.ListVehiclesForCustomer;

public static class ListVehiclesForCustomerMappings
{
    public static ListVehiclesForCustomerResponse ToResponse(this ListVehiclesForCustomerResult result) =>
        new(result.Id, result.CustomerId, result.Registration, result.Make, result.Year, result.Mileage, result.Colour, result.Vin);
}
