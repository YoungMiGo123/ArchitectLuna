using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Vehicles.ListVehiclesForCustomer;
using AutoWorkshop.Application.Features.Vehicles.ListVehiclesForCustomer.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Vehicles.ListVehiclesForCustomer;

public sealed class ListVehiclesForCustomerEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/customers/{customerId}/vehicles", async (Guid customerId, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListVehiclesForCustomerQuery(customerId), cancellationToken);
            return result.ToOkResponse(value => value.Select(item => item.ToResponse()).ToList());
        })
            .Produces<ApiResponse<IReadOnlyList<ListVehiclesForCustomerResponse>>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Vehicles");
    }
}
