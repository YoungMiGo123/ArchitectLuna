using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Customers.CreateCustomer;
using AutoWorkshop.Application.Features.Customers.CreateCustomer.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Customers.CreateCustomer;

public sealed class CreateCustomerEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/customers", async (CreateCustomerRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/v1/customers/{value.Id}", value => value.ToResponse());
        })
            .Produces<ApiResponse<CreateCustomerResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Customers");
    }
}
