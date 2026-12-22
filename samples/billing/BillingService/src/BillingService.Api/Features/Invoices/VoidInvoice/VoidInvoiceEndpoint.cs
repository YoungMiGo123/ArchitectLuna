using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Invoices.VoidInvoice;
using BillingService.Application.Features.Invoices.VoidInvoice.Contracts;
using FluentValidation;
using Mediator;


namespace BillingService.Api.Features.Invoices.VoidInvoice;

public sealed class VoidInvoiceEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/invoices/{id}/void-invoice", async (Guid id, VoidInvoiceRequest request, IValidator<VoidInvoiceCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<VoidInvoiceResponse>>(StatusCodes.Status200OK)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
