
using BillingService.Application.Features.Invoices.CreateLineItem.Contracts;


namespace BillingService.Application.Features.Invoices.CreateLineItem;

public static class CreateLineItemMappings
{

    public static CreateLineItemCommand ToCommand(this CreateLineItemRequest request) =>
        new(request.InvoiceId, request.Description, request.Quantity);



    public static CreateLineItemResponse ToResponse(this CreateLineItemResult result) =>
        new(result.Id);

}
