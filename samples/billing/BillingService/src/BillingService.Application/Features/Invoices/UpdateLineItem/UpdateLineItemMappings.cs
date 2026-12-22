
using BillingService.Application.Features.Invoices.UpdateLineItem.Contracts;


namespace BillingService.Application.Features.Invoices.UpdateLineItem;

public static class UpdateLineItemMappings
{

    public static UpdateLineItemCommand ToCommand(this UpdateLineItemRequest request, Guid id) =>
        new(id, request.InvoiceId, request.Description, request.Quantity);



    public static UpdateLineItemResponse ToResponse(this UpdateLineItemResult result) =>
        new(result.Id);

}
