
using BillingService.Application.Features.Invoices.GetAllLineItems.Contracts;


namespace BillingService.Application.Features.Invoices.GetAllLineItems;

public static class GetAllLineItemsMappings
{


    public static GetAllLineItemsResponse ToResponse(this GetAllLineItemsResult result) =>
        new(result.Id, result.InvoiceId, result.Description, result.Quantity);

}
