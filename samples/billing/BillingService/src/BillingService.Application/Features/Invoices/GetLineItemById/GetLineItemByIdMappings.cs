
using BillingService.Application.Features.Invoices.GetLineItemById.Contracts;


namespace BillingService.Application.Features.Invoices.GetLineItemById;

public static class GetLineItemByIdMappings
{


    public static GetLineItemByIdResponse ToResponse(this GetLineItemByIdResult result) =>
        new(result.Id, result.InvoiceId, result.Description, result.Quantity);

}
