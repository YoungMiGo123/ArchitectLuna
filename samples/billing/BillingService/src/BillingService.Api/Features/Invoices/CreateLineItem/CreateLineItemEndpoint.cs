using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Invoices.CreateLineItem;
using BillingService.Application.Features.Invoices.CreateLineItem.Contracts;
using Mediator;


namespace BillingService.Api.Features.Invoices.CreateLineItem;

public sealed class CreateLineItemEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/invoices/line-items", async (CreateLineItemRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/invoices/line-items/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateLineItemResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
