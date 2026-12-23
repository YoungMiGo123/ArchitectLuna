using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Customers.GetCustomerById;
using AutoWorkshop.Application.Features.Customers.GetCustomerById.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Customers.GetCustomerById;

public sealed class GetCustomerByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/customers/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetCustomerByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })
            .Produces<ApiResponse<GetCustomerByIdResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Customers");
    }
}
