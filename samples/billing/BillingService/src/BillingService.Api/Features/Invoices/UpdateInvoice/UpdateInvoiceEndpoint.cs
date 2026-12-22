using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Invoices.UpdateInvoice;
using BillingService.Application.Features.Invoices.UpdateInvoice.Contracts;
using Mediator;


namespace BillingService.Api.Features.Invoices.UpdateInvoice;

public sealed class UpdateInvoiceEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/invoices/{id}", async (Guid id, UpdateInvoiceRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateInvoiceResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
