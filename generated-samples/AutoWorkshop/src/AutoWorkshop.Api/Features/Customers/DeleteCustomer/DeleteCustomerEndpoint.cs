using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Customers.DeleteCustomer;
using Mediator;

namespace AutoWorkshop.Api.Features.Customers.DeleteCustomer;

public sealed class DeleteCustomerEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/v1/customers/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeleteCustomerCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Customers");
    }
}
