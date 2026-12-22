using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Invoices.GetInvoiceById;
using BillingService.Application.Features.Invoices.GetInvoiceById.Contracts;
using Mediator;


namespace BillingService.Api.Features.Invoices.GetInvoiceById;

public sealed class GetInvoiceByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/invoices/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetInvoiceByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<GetInvoiceByIdResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
