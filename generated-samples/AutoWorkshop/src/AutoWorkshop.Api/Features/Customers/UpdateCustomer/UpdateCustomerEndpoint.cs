using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Customers.UpdateCustomer;
using AutoWorkshop.Application.Features.Customers.UpdateCustomer.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Customers.UpdateCustomer;

public sealed class UpdateCustomerEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/v1/customers/{id}", async (Guid id, UpdateCustomerRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })
            .Produces<ApiResponse<UpdateCustomerResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Customers");
    }
}
