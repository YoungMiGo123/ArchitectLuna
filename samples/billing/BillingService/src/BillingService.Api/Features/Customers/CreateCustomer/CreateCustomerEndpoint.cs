using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Customers.CreateCustomer;
using BillingService.Application.Features.Customers.CreateCustomer.Contracts;
using Mediator;


namespace BillingService.Api.Features.Customers.CreateCustomer;

public sealed class CreateCustomerEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/customers", async (CreateCustomerRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/customers/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateCustomerResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
