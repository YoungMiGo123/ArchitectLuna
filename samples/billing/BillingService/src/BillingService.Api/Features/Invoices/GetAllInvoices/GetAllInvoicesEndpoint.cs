using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Invoices.GetAllInvoices;
using BillingService.Application.Features.Invoices.GetAllInvoices.Contracts;
using Mediator;


namespace BillingService.Api.Features.Invoices.GetAllInvoices;

public sealed class GetAllInvoicesEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/invoices", async ([AsParameters] GetAllInvoicesQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new BillingService.Api.Responses.PagedResponse<GetAllInvoicesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<BillingService.Api.Responses.PagedResponse<GetAllInvoicesResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
